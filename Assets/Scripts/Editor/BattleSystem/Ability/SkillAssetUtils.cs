using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GamePlay.BattleSystem;
using GamePlay.BattleSystem.Abilities;
using GamePlay.BattleSystem.BehaviourTreeNode;
using Opsive.BehaviorDesigner.Runtime;
using Opsive.GraphDesigner.Runtime;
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

        public static UnityEditorInternal.ReorderableList CreateSkillList(List<SkillConfig> skills, bool draggable)
        {
            return new UnityEditorInternal.ReorderableList(skills, typeof(SkillConfig), draggable, false, false, false)
            {
                headerHeight = 0,
                footerHeight = 0,
                elementHeight = EditorGUIUtility.singleLineHeight + 4,
                drawElementCallback = (rect, index, active, focused) =>
                {
                    SkillConfig skill = skills[index];
                    EditorGUI.LabelField(rect, skill ? skill.skillName : "缺少技能配置");
                    if (index < skills.Count - 1 && Event.current.type == EventType.Repaint)
                    {
                        Color divider = EditorGUIUtility.isProSkin ? new Color(1f, 1f, 1f, .14f) : new Color(0f, 0f, 0f, .18f);
                        EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), divider);
                    }
                }
            };
        }

        public static IEnumerable<SkillConfig> LoadOwnedSkills(ushort resourceId)
        {
            return LoadAssets<SkillConfig>().Where(skill => EntityIdUtils.GetSkillResourceId(skill.skillId) == resourceId);
        }

        public static SkillConfig CreateSkill(SkillTable table, uint durationTicks)
        {
            string error = ValidateOwner(table, out EntityResConfig owner);
            if (error != null)
            {
                EditorUtility.DisplayDialog("新建技能失败", error, "确定");
                return null;
            }

            int index = 1;
            foreach (SkillConfig skill in LoadOwnedSkills(owner.id))
                index = Math.Max(index, EntityIdUtils.GetSkillIndex(skill.skillId) + 1);
            if (index > EntityIdUtils.MAX_SKILL_INDEX)
            {
                EditorUtility.DisplayDialog("新建技能失败", $"实体 {owner.resName} 的技能序号已用尽。", "确定");
                return null;
            }

            uint id = EntityIdUtils.ComposeSkillId(owner.id, index);
            if (AssetDatabase.IsValidFolder(GetExpectedFolder(id, DEFAULT_NAME)))
            {
                EditorUtility.DisplayDialog("新建技能失败", $"技能 {id} 的目录已存在，请先检查该目录。", "确定");
                return null;
            }

            if (!AssetDatabase.IsValidFolder(ROOT))
                AssetDatabase.CreateFolder(COMBAT_CONFIG_ROOT, ABILITY_CONFIG_FOLDER);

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

        public static string GetDeletionError(SkillConfig skill)
        {
            string folder = GetFolder(skill);
            if (!AssetDatabase.IsMainAsset(skill) ||
                !string.Equals(Path.GetDirectoryName(folder)?.Replace('\\', '/'), ROOT, StringComparison.Ordinal))
                return $"技能配置必须位于 {ROOT} 下的独立目录。";
            if (AssetDatabase.FindAssets("t:SkillConfig", new[] { folder }).Length != 1)
                return "此目录还包含其他技能配置，无法删除整个技能目录。";
            return null;
        }

        public static string DeleteSkill(SkillTable table, SkillConfig deletedSkill)
        {
            string error = GetDeletionError(deletedSkill);
            if (error != null) return error;

            SkillConfig[] remaining = table.skills.Where(skill => skill != deletedSkill).ToArray();
            return ApplySkillOrder(table, remaining, deletedSkill);
        }

        public static string ApplySkillOrder(SkillTable table, SkillConfig[] updatedSkills, SkillConfig deletedSkill = null)
        {
            string validation = ValidateOwner(table, out EntityResConfig owner);
            if (validation != null) return validation;

            HashSet<SkillConfig> entries = table.skills.Where(skill => skill).ToHashSet();
            if (LoadAssets<SkillTable>().Any(other => other != table && other.skills.Any(entries.Contains)))
                return "当前实体的技能被其他技能表引用，无法重新编号。";

            string deletedFolder = deletedSkill ? GetFolder(deletedSkill) : null;
            SkillConfig[] remaining = updatedSkills.Where(skill => skill).ToArray();
            uint deletedId = deletedSkill ? deletedSkill.skillId : 0;
            var changedIds = new Dictionary<uint, uint>();
            var moves = new List<(string Source, string Destination)>();
            string trashFolder = deletedFolder;
            for (int i = 0; i < remaining.Length; i++)
            {
                SkillConfig skill = remaining[i];
                uint oldId = skill.skillId;
                uint newId = EntityIdUtils.ComposeSkillId(owner.id, i + 1);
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

            HashSet<uint> oldIds = entries.Select(skill => skill.skillId).ToHashSet();
            HashSet<uint> newIds = changedIds.Values.ToHashSet();
            if (LoadOwnedSkills(owner.id).Any(skill => !entries.Contains(skill) && newIds.Contains(skill.skillId)))
                return "重排后的技能 ID 已被表外的技能占用，请先检查技能配置。";
            foreach (BehaviourConfig graph in LoadAssets<BehaviourConfig>().Where(graph => graph.skillTable == table))
            {
                if (graph.nodes.Any(node => !oldIds.Contains(node.skillId) && newIds.Contains(node.skillId)))
                    return $"行为图「{graph.name}」中存在缺失技能的节点，重排后会指向其他技能。请先处理这些节点。";
            }

            // 同名技能互换时先腾出目标目录，回滚时按相反顺序恢复。
            HashSet<string> destinations = moves.Select(move => move.Destination).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var staging = new List<(string Source, string Destination)>();
            for (int i = 0; i < moves.Count; i++)
            {
                var (source, destination) = moves[i];
                if (!destinations.Contains(source) || source == deletedFolder) continue;
                string temp = AssetDatabase.GenerateUniqueAssetPath($"{ROOT}/技能重排_{i}");
                staging.Add((source, temp));
                moves[i] = (temp, destination);
            }
            moves.InsertRange(0, staging);

            int movedCount = 0;
            for (; movedCount < moves.Count; movedCount++)
            {
                var (source, destination) = moves[movedCount];
                string error = MoveAsset(source, destination);
                if (!string.IsNullOrEmpty(error)) return RollBackMoves(error, moves, movedCount);
            }

            if (deletedSkill && !AssetDatabase.MoveAssetToTrash(trashFolder))
                return RollBackMoves($"无法将技能目录移到回收站：{trashFolder}", moves, movedCount);

            UpdateReferences(owner.config, changedIds, deletedId);
            table.skills = updatedSkills;
            SaveChange(table);

            foreach (SkillConfig skill in remaining)
            {
                if (!changedIds.TryGetValue(skill.skillId, out uint newId)) continue;
                skill.skillId = newId;
                SaveChange(skill);
            }

            SkillsChanged?.Invoke();
            return null;
        }

        /// <summary>
        /// 同步实体的行为图、被动行为及敌人行为树所引用的技能 ID
        /// </summary>
        private static void UpdateReferences(EntityConfig config, Dictionary<uint, uint> changedIds, uint deletedId)
        {
            foreach (BehaviourConfig graph in LoadAssets<BehaviourConfig>().Where(graph => graph.skillTable == config.skillTable))
                UpdateGraph(graph, deletedId, changedIds);

            using SerializedObject data = new(config);
            foreach (SerializedProperty field in data.FindProperty(nameof(EnemyEntityConfig.reactionConfig)))
            {
                if (field.propertyType != SerializedPropertyType.Integer) continue;
                uint id = Remap(field.uintValue);
                if (id != field.uintValue) field.uintValue = id;
            }
            if (data.ApplyModifiedPropertiesWithoutUndo()) SaveChange(config);

            if (config is not EnemyEntityConfig) return;
            string folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(config)).Replace('\\', '/');
            foreach (Subtree tree in LoadAssets<Subtree>(folder))
            {
                tree.Deserialize();
                if (tree.LogicNodes == null) continue;
                bool changed = false;
                foreach (ILogicNode node in tree.LogicNodes)
                {
                    if (node is CastActionTask cast) changed |= UpdateSkillId(ref cast.skillId);
                    if (node is CanCastAction check) changed |= UpdateSkillId(ref check.skillId);
                }
                if (!changed) continue;
                tree.Serialize();
                SaveChange(tree);
            }

            uint Remap(uint id) => id == deletedId ? 0 : changedIds.GetValueOrDefault(id, id);

            bool UpdateSkillId(ref uint id)
            {
                uint next = Remap(id);
                if (next == id) return false;
                id = next;
                return true;
            }
        }

        public static string GetFolder(SkillConfig skill)
        {
            string path = AssetDatabase.GetAssetPath(skill);
            return path.Substring(0, path.LastIndexOf('/'));
        }

        public static bool DrawIdentity(SkillConfig skill)
        {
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
                if (effect.managedReferenceValue is not AnimationEffect) continue;

                uint id = effect.FindPropertyRelative(nameof(SkillEffect.effectId)).uintValue;
                AnimationEffect previous = skill.effects.OfType<AnimationEffect>()
                    .FirstOrDefault(animation => animation.effectId == id);
                SerializedProperty clipField = effect.FindPropertyRelative(nameof(AnimationEffect.clip));
                SerializedProperty motionField = effect.FindPropertyRelative(nameof(AnimationEffect.motionData));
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
                        effect.FindPropertyRelative(nameof(AnimationEffect.enableRootMotion)).boolValue = false;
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

        private static string ValidateOwner(SkillTable table, out EntityResConfig owner)
        {
            owner = null;
            EntityTable entities = AssetDatabase.LoadAssetAtPath<EntityTable>(EntityTable.ASSET_PATH);
            if (!entities) return $"找不到实体表 {EntityTable.ASSET_PATH}。";
            foreach (EntityResConfig entry in entities.entityResConfigs)
            {
                if (!entry.config || entry.config.skillTable != table) continue;
                if (owner != null) return "多个实体引用了同一张技能表，请先为每个实体指定独立的技能表。";
                owner = entry;
            }
            if (owner == null) return "请先在实体管理器中为这张技能表绑定实体。";

            HashSet<uint> ids = new();
            foreach (SkillConfig skill in table.skills)
            {
                if (!skill) continue;
                if (EntityIdUtils.GetSkillResourceId(skill.skillId) != owner.id || EntityIdUtils.GetSkillIndex(skill.skillId) == 0)
                    return $"技能 {skill.skillName} 的 ID 不属于实体 {owner.resName}，请先检查技能表。";
                if (!ids.Add(skill.skillId)) return $"技能 ID {skill.skillId} 重复，请先检查技能表。";
            }
            return null;
        }

        private static string GetExpectedFolder(uint id, string name)
        {
            return $"{ROOT}/{id}_{name}";
        }

        private static IEnumerable<T> LoadAssets<T>(string root = "Assets") where T : UnityEngine.Object
        {
            foreach (string guid in AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { root }))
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

        private static void UpdateGraph(BehaviourConfig graph, uint deletedId, Dictionary<uint, uint> changedIds)
        {
            bool changed = false;
            if (deletedId != 0)
            {
                var removedNodes = graph.nodes.Where(node => node.skillId == deletedId).Select(node => node.nodeId).ToHashSet();
                if (removedNodes.Count > 0)
                {
                    graph.nodes.RemoveAll(node => removedNodes.Contains(node.nodeId));
                    graph.rootTransitions.RemoveAll(TargetWasRemoved);
                    graph.jumpTransitions.RemoveAll(TargetWasRemoved);
                    graph.dodgeTransitions.RemoveAll(TargetWasRemoved);
                    foreach (var node in graph.nodes) node.transitions.RemoveAll(TargetWasRemoved);
                    changed = true;
                }
                bool TargetWasRemoved(BehaviourConfig.TransitionData transition) => removedNodes.Contains(transition.targetNodeId);
            }

            foreach (var node in graph.nodes)
            {
                if (!changedIds.TryGetValue(node.skillId, out uint newId)) continue;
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
