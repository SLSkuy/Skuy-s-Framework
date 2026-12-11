using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GamePlay.BattleSystem;
using UnityEditor;
using UnityEngine;

namespace Editor
{
    internal static class SkillAssetUtils
    {
        private const string COMBAT_CONFIG_ROOT = "Assets/CombatConfigs";
        private const string ABILITY_CONFIG_FOLDER = "AbilityConfigs";
        private const string ROOT = COMBAT_CONFIG_ROOT + "/" + ABILITY_CONFIG_FOLDER;
        private const string DEFAULT_NAME = "新技能";

        public static event Action SkillsChanged;

        public static SkillConfig CreateSkill(uint durationTicks)
        {
            if (!AssetDatabase.IsValidFolder(ROOT))
                AssetDatabase.CreateFolder(COMBAT_CONFIG_ROOT, ABILITY_CONFIG_FOLDER);

            var usedIds = new HashSet<uint>();
            foreach (SkillConfig skill in LoadAssets<SkillConfig>())
                usedIds.Add(skill.skillId);

            uint id = 1;
            while (usedIds.Contains(id) || AssetDatabase.IsValidFolder(GetExpectedFolder(id, DEFAULT_NAME)))
                id = checked(id + 1);

            string folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(ROOT, $"{id}_{DEFAULT_NAME}"));
            if (string.IsNullOrEmpty(folder))
            {
                EditorUtility.DisplayDialog("新建技能失败", $"无法在 {ROOT} 下创建技能目录。", "确定");
                return null;
            }

            SkillConfig config = ScriptableObject.CreateInstance<SkillConfig>();
            config.skillId = id;
            config.skillName = DEFAULT_NAME;
            config.durationTicks = durationTicks;
            AssetDatabase.CreateAsset(config, $"{folder}/{DEFAULT_NAME}.asset");
            AssetDatabase.SaveAssetIfDirty(config);
            return config;
        }

        public static string DeleteSkill(SkillConfig deletedSkill)
        {
            string deletedFolder = GetFolder(deletedSkill);
            if (!AssetDatabase.IsMainAsset(deletedSkill) ||
                !string.Equals(Path.GetDirectoryName(deletedFolder)?.Replace('\\', '/'), ROOT, StringComparison.Ordinal))
                return $"技能配置必须位于 {ROOT} 下的独立目录。";
            SkillConfig[] remaining = LoadAssets<SkillConfig>().Where(skill => skill != deletedSkill)
                .OrderBy(skill => skill.skillId).ToArray();
            if (remaining.Any(skill => AssetDatabase.GetAssetPath(skill).StartsWith(deletedFolder + "/", StringComparison.OrdinalIgnoreCase)))
                return "此目录还包含其他技能配置，无法删除整个技能目录。";

            uint deletedId = deletedSkill.skillId;
            var changedIds = new Dictionary<uint, uint>();
            var moves = new List<(string Source, string Destination)>();
            string trashFolder = deletedFolder;
            for (int i = 0; i < remaining.Length; i++)
            {
                SkillConfig skill = remaining[i];
                uint oldId = skill.skillId;
                uint newId = (uint)i + 1;
                if (oldId == deletedId || (i > 0 && remaining[i - 1].skillId == oldId))
                    return $"技能 ID {oldId} 重复，无法准确更新行为图引用。";
                if (oldId == newId) continue;

                changedIds.Add(oldId, newId);
                string source = GetFolder(skill);
                if (source != GetExpectedFolder(oldId, skill.skillName)) continue;

                string destination = GetExpectedFolder(newId, skill.skillName);
                if (string.Equals(destination, deletedFolder, StringComparison.OrdinalIgnoreCase))
                {
                    trashFolder = AssetDatabase.GenerateUniqueAssetPath($"{ROOT}/待删除技能");
                    moves.Insert(0, (deletedFolder, trashFolder));
                }
                moves.Add((source, destination));
            }

            var tables = LoadAssets<SkillTable>().Where(table => table.skills.Contains(deletedSkill))
                .ToDictionary(table => table, table => table.skills.Where(skill => skill != deletedSkill).ToArray());
            var graphs = LoadAssets<BehaviourConfig>().Where(graph => graph.skillTable)
                .ToDictionary(graph => graph, graph => graph.skillTable.skills.Where(skill => skill)
                    .Select(skill => skill.skillId).ToHashSet());
            foreach (var (graph, oldIds) in graphs)
            {
                var newIds = oldIds.Where(id => id != deletedId)
                    .Select(id => changedIds.TryGetValue(id, out uint newId) ? newId : id).ToHashSet();
                if (graph.nodes.Any(node => !oldIds.Contains(node.skillId) && newIds.Contains(node.skillId)))
                    return $"行为图「{graph.name}」中存在缺失技能的节点，重排后会指向其他技能。请先处理这些节点。";
            }

            int movedCount = 0;
            for (; movedCount < moves.Count; movedCount++)
            {
                var (source, destination) = moves[movedCount];
                string error = MoveAsset(source, destination);
                if (!string.IsNullOrEmpty(error)) return RollBackMoves(error, moves, movedCount);
            }

            if (!AssetDatabase.MoveAssetToTrash(trashFolder))
                return RollBackMoves($"无法将技能目录移到回收站：{trashFolder}", moves, movedCount);

            foreach (var (graph, oldIds) in graphs)
                UpdateGraph(graph, deletedId, changedIds, oldIds);

            foreach (var (table, skills) in tables)
            {
                table.skills = skills;
                SaveChange(table);
            }

            foreach (SkillConfig skill in remaining)
            {
                if (!changedIds.TryGetValue(skill.skillId, out uint newId)) continue;
                skill.skillId = newId;
                SaveChange(skill);
            }

            SkillsChanged?.Invoke();
            return null;
        }

        public static string GetFolder(SkillConfig skill)
        {
            string path = AssetDatabase.GetAssetPath(skill);
            return path.Substring(0, path.LastIndexOf('/'));
        }

        public static bool DrawIdentity(SkillConfig skill)
        {
            EditorGUILayout.LabelField("技能 ID", skill.skillId.ToString());
            EditorGUI.BeginChangeCheck();
            string name = EditorGUILayout.DelayedTextField("名称", skill.skillName).Trim();
            if (!EditorGUI.EndChangeCheck() || name == skill.skillName)
                return false;

            string error = RenameSkill(skill, name);
            if (string.IsNullOrEmpty(error)) return true;

            EditorUtility.DisplayDialog("修改技能失败", error, "确定");
            return false;
        }

        public static void DrawLocalAsset(SerializedProperty field, GUIContent label, Type assetType)
        {
            EditorGUI.BeginChangeCheck();
            UnityEngine.Object asset = EditorGUILayout.ObjectField(label, field.objectReferenceValue, assetType, false);
            if (EditorGUI.EndChangeCheck())
                field.objectReferenceValue = asset;
        }

        public static bool ApplyEffectProperties(SerializedObject serialized)
        {
            if (!serialized.hasModifiedProperties) return false;

            var skill = (SkillConfig)serialized.targetObject;
            var oldClips = new HashSet<AnimationClip>();
            var oldMotionData = new HashSet<BakedAnimMotionData>();
            SerializedProperty effects = serialized.FindProperty(nameof(SkillConfig.effects));
            for (int i = 0; i < effects.arraySize; i++)
            {
                SerializedProperty effect = effects.GetArrayElementAtIndex(i);
                if (effect.managedReferenceValue is not AnimationSkillEffect) continue;

                uint id = effect.FindPropertyRelative(nameof(SkillEffect.effectId)).uintValue;
                AnimationSkillEffect previous = skill.effects.OfType<AnimationSkillEffect>()
                    .FirstOrDefault(animation => animation.effectId == id);
                SerializedProperty clipField = effect.FindPropertyRelative(nameof(AnimationSkillEffect.clip));
                SerializedProperty motionField = effect.FindPropertyRelative(nameof(AnimationSkillEffect.motionData));
                var sourceClip = (AnimationClip)clipField.objectReferenceValue;
                var localClip = (AnimationClip)LocalizeAsset(sourceClip, skill);
                if (sourceClip && !localClip)
                {
                    clipField.objectReferenceValue = previous?.clip;
                    continue;
                }

                clipField.objectReferenceValue = localClip;
                var data = (BakedAnimMotionData)motionField.objectReferenceValue;
                if (previous != null && previous.clip != localClip)
                {
                    if (previous.clip) oldClips.Add(previous.clip);
                    if (previous.motionData && previous.motionData.sourceClip == previous.clip)
                        oldMotionData.Add(previous.motionData);
                    if (data && (!sourceClip || (data.sourceClip != sourceClip && data.sourceClip != localClip)))
                    {
                        motionField.objectReferenceValue = null;
                        effect.FindPropertyRelative(nameof(AnimationSkillEffect.enableRootMotion)).boolValue = false;
                        continue;
                    }
                }
                motionField.objectReferenceValue = LocalizeAsset(data, skill);
            }

            if (!serialized.ApplyModifiedProperties()) return false;
            if (oldClips.Count == 0 && oldMotionData.Count == 0) return true;

            AssetDatabase.SaveAssetIfDirty(skill);
            // 烘焙数据可以引用旧动画，先回收已失去引用的烘焙数据。
            bool movedAsset = false;
            foreach (BakedAnimMotionData data in oldMotionData)
                movedAsset |= MoveUnusedLocalAssetToTrash(skill, data);
            foreach (AnimationClip clip in oldClips)
                movedAsset |= MoveUnusedLocalAssetToTrash(skill, clip);
            if (movedAsset) Undo.ClearUndo(skill);
            return true;
        }

        private static bool MoveUnusedLocalAssetToTrash(SkillConfig skill, UnityEngine.Object asset)
        {
            string path = AssetDatabase.GetAssetPath(asset);
            if (!AssetDatabase.IsMainAsset(asset) ||
                !string.Equals(Path.GetDirectoryName(path)?.Replace('\\', '/'), GetFolder(skill), StringComparison.Ordinal))
                return false;

            foreach (string other in AssetDatabase.GetAllAssetPaths())
            {
                if (other == path || (!other.StartsWith("Assets/", StringComparison.Ordinal) &&
                                      !other.StartsWith("Packages/", StringComparison.Ordinal)) ||
                    AssetDatabase.IsValidFolder(other)) continue;
                if (AssetDatabase.GetDependencies(other, false).Contains(path)) return false;
            }

            if (AssetDatabase.MoveAssetToTrash(path)) return true;
            Debug.LogWarning($"无法将旧技能资源移到回收站：{path}", skill);
            return false;
        }

        public static UnityEngine.Object LocalizeAsset(UnityEngine.Object asset, SkillConfig skill)
        {
            if (!asset) return null;
            string folder = GetFolder(skill);
            string path = AssetDatabase.GetAssetPath(asset);
            if (path.StartsWith(folder + "/", StringComparison.Ordinal)) return asset;

            UnityEngine.Object copy = UnityEngine.Object.Instantiate(asset);
            copy.name = asset.name;
            copy.hideFlags = HideFlags.None;
            string extension = asset is AnimationClip ? ".anim" : ".asset";
            string fileName = string.Join("_", asset.name.Split(Path.GetInvalidFileNameChars())).TrimEnd(' ', '.');
            AssetDatabase.CreateAsset(copy, AssetDatabase.GenerateUniqueAssetPath($"{folder}/{fileName}{extension}"));
            return AssetDatabase.Contains(copy) ? copy : null;
        }

        private static string GetExpectedFolder(uint id, string name)
        {
            return $"{ROOT}/{id}_{name}";
        }

        private static IEnumerable<T> LoadAssets<T>() where T : UnityEngine.Object
        {
            foreach (string guid in AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { "Assets" }))
                yield return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
        }

        private static string RollBackMoves(string error, List<(string Source, string Destination)> moves, int movedCount)
        {
            for (int i = movedCount - 1; i >= 0; i--)
            {
                var (source, destination) = moves[i];
                string rollbackError = MoveAsset(destination, source);
                if (!string.IsNullOrEmpty(rollbackError)) error += $"\n目录恢复失败：{rollbackError}";
            }
            return error;
        }

        private static void UpdateGraph(BehaviourConfig graph, uint deletedId,
            Dictionary<uint, uint> changedIds, HashSet<uint> oldIds)
        {
            bool changed = false;
            if (oldIds.Contains(deletedId))
            {
                var removedNodes = graph.nodes.Where(node => node.skillId == deletedId).Select(node => node.nodeId).ToHashSet();
                if (removedNodes.Count > 0)
                {
                    graph.nodes.RemoveAll(node => removedNodes.Contains(node.nodeId));
                    graph.rootTransitions.RemoveAll(TargetWasRemoved);
                    graph.jumpTransitions.RemoveAll(TargetWasRemoved);
                    graph.dodgeTransitions.RemoveAll(TargetWasRemoved);
                    graph.injuredTransitions.RemoveAll(TargetWasRemoved);
                    graph.landTransitions.RemoveAll(TargetWasRemoved);
                    graph.deathTransitions.RemoveAll(TargetWasRemoved);
                    foreach (var node in graph.nodes) node.transitions.RemoveAll(TargetWasRemoved);
                    changed = true;
                }
                bool TargetWasRemoved(BehaviourConfig.TransitionData transition) => removedNodes.Contains(transition.targetNodeId);
            }

            foreach (var node in graph.nodes)
            {
                if (!oldIds.Contains(node.skillId) || !changedIds.TryGetValue(node.skillId, out uint newId)) continue;
                node.skillId = newId;
                changed = true;
            }

            if (changed) SaveChange(graph);
        }

        private static void SaveChange(UnityEngine.Object asset)
        {
            Undo.ClearUndo(asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
        }

        private static string RenameSkill(SkillConfig skill, string name)
        {
            if (string.IsNullOrEmpty(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name.EndsWith("."))
                return "请使用有效的技能名称。";

            string current = GetFolder(skill);
            string destination = GetExpectedFolder(skill.skillId, name);
            string fileName = Path.GetFileName(AssetDatabase.GetAssetPath(skill));
            string newFileName = $"{name}.asset";
            if (!string.Equals(fileName, newFileName, StringComparison.OrdinalIgnoreCase))
            {
                string error = AssetDatabase.ValidateMoveAsset($"{current}/{fileName}", $"{current}/{newFileName}");
                if (!string.IsNullOrEmpty(error)) return error;
            }

            bool moveFolder = !string.Equals(current, destination, StringComparison.Ordinal);
            if (moveFolder)
            {
                if (!string.Equals(Path.GetDirectoryName(current)?.Replace('\\', '/'), ROOT, StringComparison.Ordinal))
                    return $"技能配置必须位于 {ROOT} 下的独立目录。";

                string error = MoveAsset(current, destination);
                if (!string.IsNullOrEmpty(error)) return error;
            }

            if (!string.Equals(fileName, newFileName, StringComparison.Ordinal))
            {
                string error = MoveAsset($"{destination}/{fileName}", $"{destination}/{newFileName}");
                if (!string.IsNullOrEmpty(error))
                {
                    string rollbackError = moveFolder ? MoveAsset(destination, current) : null;
                    return string.IsNullOrEmpty(rollbackError) ? error : $"{error}\n目录恢复失败：{rollbackError}";
                }
            }

            skill.skillName = name;
            EditorUtility.SetDirty(skill);
            AssetDatabase.SaveAssetIfDirty(skill);
            return null;
        }

        private static string MoveAsset(string source, string destination)
        {
            if (!string.Equals(source, destination, StringComparison.OrdinalIgnoreCase))
                return AssetDatabase.MoveAsset(source, destination);

            string name = AssetDatabase.IsValidFolder(source)
                ? Path.GetFileName(destination)
                : Path.GetFileNameWithoutExtension(destination);
            return AssetDatabase.RenameAsset(source, name);
        }
    }
}
