using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GamePlay.BattleSystem;
using GamePlay.BattleSystem.ActionEffects;
using GamePlay.BattleSystem.BehaviourTreeNode;
using GamePlay.BattleSystem.Combo;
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

        public static event Action SkillsChanged;

        public static UnityEditorInternal.ReorderableList CreateSkillList<T>(List<T> skills, bool draggable) where T : ActionConfig
        {
            return new UnityEditorInternal.ReorderableList(skills, typeof(T), draggable, false, false, false)
            {
                headerHeight = 0,
                footerHeight = 0,
                elementHeight = EditorGUIUtility.singleLineHeight + 4,
                drawElementCallback = (rect, index, active, focused) =>
                {
                    T skill = skills[index];
                    EditorGUI.LabelField(rect, skill ? skill.actionName : "缺少配置");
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
            return LoadAssets<SkillConfig>().Where(skill => EntityIdUtils.GetSkillResourceId(skill.actionId) == resourceId);
        }

        private static int NextIndex(IEnumerable<ActionConfig> entries, ushort resourceId, bool isSkill)
        {
            int index = 1;
            foreach (ActionConfig action in entries)
            {
                if (action && EntityIdUtils.GetSkillResourceId(action.actionId) == resourceId &&
                    EntityIdUtils.MatchesActionType(action.actionId, isSkill))
                    index = Math.Max(index, EntityIdUtils.GetSkillIndex(action.actionId) + 1);
            }
            return index;
        }

        /// <summary>
        /// 按动作和技能各自的序号创建配置并加入当前表
        /// </summary>
        public static string CreateAction(ActionTable table, string name, uint durationTicks, bool isSkill, out ActionConfig config)
        {
            config = null;
            name = name.Trim();
            if (!IsValidName(name)) return "请填写有效的配置名称，名称将用于目录和资源文件。";
            string error = ValidateOwner(table, out EntityResConfig owner);
            if (error != null) return error;

            // 从表中移除引用后，独立配置仍然占用原编号。
            IEnumerable<ActionConfig> entries = table.actions.Concat(table.skills)
                .Concat(LoadAssets<ActionConfig>()).Concat(LoadOwnedSkills(owner.id));
            int index = NextIndex(entries, owner.id, isSkill);
            if (index > EntityIdUtils.MAX_SKILL_INDEX)
                return $"实体 {owner.resName} 的{(isSkill ? "技能" : "动作")}序号已用尽。";

            uint id = EntityIdUtils.ComposeActionId(owner.id, index, isSkill);
            if (AssetDatabase.IsValidFolder(GetExpectedFolder(id, name)))
                return $"配置目录 {id}_{name} 已存在，请先检查该目录。";

            if (!AssetDatabase.IsValidFolder(ROOT))
                AssetDatabase.CreateFolder(COMBAT_CONFIG_ROOT, ABILITY_CONFIG_FOLDER);

            string folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(ROOT, $"{id}_{name}"));
            if (string.IsNullOrEmpty(folder)) return $"无法在 {ROOT} 下创建配置目录。";

            ActionConfig created = isSkill ? ScriptableObject.CreateInstance<SkillConfig>() : ScriptableObject.CreateInstance<ActionConfig>();
            created.actionId = id;
            created.durationTicks = durationTicks;
            created.actionName = name;
            AssetDatabase.CreateAsset(created, $"{folder}/{name}.asset");
            if (!AssetDatabase.Contains(created))
            {
                UnityEngine.Object.DestroyImmediate(created);
                AssetDatabase.MoveAssetToTrash(folder);
                return $"无法创建配置 {name}，请检查文件名和目录权限。";
            }

            AssetDatabase.SaveAssetIfDirty(created);
            if (created is SkillConfig skill) ArrayUtility.Add(ref table.skills, skill);
            else ArrayUtility.Add(ref table.actions, created);
            EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssetIfDirty(table);
            config = created;
            SkillsChanged?.Invoke();
            return null;
        }

        public static string GetDeletionError(ActionConfig entry)
        {
            string folder = GetFolder(entry);
            if (!AssetDatabase.IsMainAsset(entry) ||
                !string.Equals(Path.GetDirectoryName(folder)?.Replace('\\', '/'), ROOT, StringComparison.Ordinal))
                return $"配置必须位于 {ROOT} 下的独立目录。";
            if (AssetDatabase.FindAssets("t:ActionConfig", new[] { folder }).Length != 1)
                return "此目录还包含其他动作或技能配置，无法删除整个目录。";
            return null;
        }

        public static string DeleteEntry(ActionTable table, ActionConfig entry)
        {
            string error = GetDeletionError(entry);
            if (error != null) return error;

            bool isSkill = entry is SkillConfig;
            ActionConfig[] source = isSkill ? table.skills : table.actions;
            if (!source.Contains(entry)) return "当前动作表未引用该配置。";
            ActionConfig[] remaining = source.Where(item => item != entry).ToArray();
            return ApplyOrder(table, remaining, isSkill, entry);
        }

        public static string ApplyOrder(ActionTable table, ActionConfig[] order, bool isSkill, ActionConfig deletedEntry = null)
        {
            string validation = ValidateOwner(table, out EntityResConfig owner);
            if (validation != null) return validation;

            ActionConfig[] sourceEntries = isSkill ? table.skills : table.actions;
            HashSet<ActionConfig> entries = sourceEntries.Where(entry => entry).ToHashSet();
            if (LoadAssets<ActionTable>().Any(other => other != table &&
                (other.actions.Any(entries.Contains) || other.skills.Any(entries.Contains))))
                return "配置被其他动作表引用，无法重新编号。";

            var oldIds = new HashSet<uint>();
            foreach (ActionConfig entry in sourceEntries)
            {
                if (!entry) continue;
                uint id = entry.actionId;
                if ((entry is SkillConfig) != isSkill || EntityIdUtils.GetSkillResourceId(id) != owner.id ||
                    !EntityIdUtils.MatchesActionType(id, isSkill) || EntityIdUtils.GetSkillIndex(id) == 0)
                    return $"配置 {entry.actionName} 的 ID 与所属实体或类型不匹配。";
                if (!oldIds.Add(id)) return $"行为 ID {id} 重复，无法重新编号。";
            }

            // 移除动作引用后，独立资源仍然占用原编号。
            HashSet<uint> reserved = LoadAssets<ActionConfig>().Concat(LoadOwnedSkills(owner.id))
                .Where(entry => entry && !entries.Contains(entry)).Select(entry => entry.actionId).ToHashSet();
            if (reserved.Overlaps(oldIds)) return "表外配置使用了相同的行为 ID，无法区分引用。";
            string deletedFolder = deletedEntry ? GetFolder(deletedEntry) : null;
            ActionConfig[] remaining = order.Where(entry => entry).ToArray();
            uint deletedId = deletedEntry ? deletedEntry.actionId : 0;
            var changedIds = new Dictionary<uint, uint>();
            var moves = new List<(string Source, string Destination)>();
            string trashFolder = deletedFolder;
            int index = 0;
            foreach (ActionConfig entry in remaining)
            {
                uint oldId = entry.actionId;
                uint newId;
                do
                {
                    if (++index > EntityIdUtils.MAX_SKILL_INDEX) return "行为序号已用尽。";
                    newId = EntityIdUtils.ComposeActionId(owner.id, index, isSkill);
                } while (!isSkill && reserved.Contains(newId));
                if (reserved.Contains(newId)) return "重排后的技能 ID 已被表外的技能占用。";
                if (oldId == newId) continue;

                changedIds.Add(oldId, newId);
                string source = GetFolder(entry);
                string prefix = $"{ROOT}/{oldId}_";
                if (!source.StartsWith(prefix, StringComparison.Ordinal) || source.IndexOf('/', prefix.Length) >= 0)
                    return $"配置 {entry.name} 的目录应为 {prefix}名称，无法安全重命名。";

                string destination = GetExpectedFolder(newId, source.Substring(prefix.Length));
                if (string.Equals(destination, deletedFolder, StringComparison.OrdinalIgnoreCase))
                {
                    trashFolder = AssetDatabase.GenerateUniqueAssetPath($"{ROOT}/待删除配置");
                    moves.Insert(0, (deletedFolder, trashFolder));
                }
                moves.Add((source, destination));
            }

            // 同名配置互换时先腾出目标目录，回滚时按相反顺序恢复。
            HashSet<string> destinations = moves.Select(move => move.Destination).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var staging = new List<(string Source, string Destination)>();
            for (int i = 0; i < moves.Count; i++)
            {
                var (source, destination) = moves[i];
                if (!destinations.Contains(source) || source == deletedFolder) continue;
                string temp = AssetDatabase.GenerateUniqueAssetPath($"{ROOT}/行为重排_{i}");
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

            if (deletedEntry && !AssetDatabase.MoveAssetToTrash(trashFolder))
                return RollBackMoves($"无法将配置目录移到回收站：{trashFolder}", moves, movedCount);

            UpdateReferences(table, changedIds, deletedId);
            if (isSkill) table.skills = order.Cast<SkillConfig>().ToArray();
            else table.actions = order;
            SaveChange(table);

            foreach (ActionConfig entry in remaining)
            {
                if (!changedIds.TryGetValue(entry.actionId, out uint newId)) continue;
                entry.actionId = newId;
                SaveChange(entry);
            }

            SkillsChanged?.Invoke();
            return null;
        }

        /// <summary>
        /// 使用原始 ID 映射一次性更新角色、连招和行为树引用
        /// </summary>
        private static void UpdateReferences(ActionTable table, Dictionary<uint, uint> changedIds, uint deletedId)
        {
            if (changedIds.Count == 0 && deletedId == 0) return;
            foreach (EntityConfig config in LoadAssets<EntityConfig>())
            {
                if (config.actionTable != table) continue;
                ReactionConfig reaction = config.Reaction;
                bool changed = Remap(ref reaction.birth);
                changed |= Remap(ref reaction.death);
                changed |= Remap(ref reaction.hurtFront);
                changed |= Remap(ref reaction.hurtBack);
                changed |= Remap(ref reaction.hurtLeft);
                changed |= Remap(ref reaction.hurtRight);
                changed |= Remap(ref reaction.launchFront);
                changed |= Remap(ref reaction.launchBack);
                changed |= Remap(ref reaction.launchLeft);
                changed |= Remap(ref reaction.launchRight);
                if (config is PlayerEntityConfig player)
                {
                    changed |= Remap(ref player.reactionConfig.lightLand);
                    changed |= Remap(ref player.reactionConfig.heavyLand);
                    changed |= Remap(ref player.reactionConfig.launchLand);
                    changed |= Remap(ref player.jumpAction);
                    changed |= Remap(ref player.dodgeAction);
                    changed |= Remap(ref player.skillQ);
                    changed |= Remap(ref player.skillE);
                    changed |= Remap(ref player.skillX);
                }
                if (changed) SaveChange(config);
            }

            foreach (ComboConfig combo in LoadAssets<ComboConfig>())
            {
                if (combo.actionTable != table) continue;
                // 删除的动作 ID 可能马上被后续动作复用，先按旧 ID 移除节点及其入边。
                HashSet<uint> removed = combo.nodes.Where(node => deletedId != 0 && node.actionId == deletedId)
                    .Select(node => node.nodeId).ToHashSet();
                bool changed = removed.Count > 0;
                if (changed)
                {
                    combo.nodes.RemoveAll(node => removed.Contains(node.nodeId));
                    combo.rootTransitions.RemoveAll(edge => removed.Contains(edge.targetNodeId));
                }
                foreach (ComboConfig.NodeData node in combo.nodes)
                {
                    if (removed.Count > 0) node.transitions.RemoveAll(edge => removed.Contains(edge.targetNodeId));
                    changed |= Remap(ref node.actionId);
                }
                if (changed) SaveChange(combo);
            }

            foreach (Subtree tree in LoadAssets<Subtree>())
            {
                tree.Deserialize();
                if (tree.LogicNodes == null) continue;
                bool changed = false;
                foreach (ILogicNode node in tree.LogicNodes)
                {
                    if (node is CastActionTask cast) changed |= Remap(ref cast.skillId);
                    if (node is CanCastAction check) changed |= Remap(ref check.skillId);
                    if (node is CastSkillTask castSkill) changed |= Remap(ref castSkill.skillId);
                    if (node is CanCastSkill checkSkill) changed |= Remap(ref checkSkill.skillId);
                }
                if (!changed) continue;
                tree.Serialize();
                SaveChange(tree);
            }

            bool Remap(ref uint id)
            {
                uint next = id == deletedId ? 0 : changedIds.GetValueOrDefault(id, id);
                if (next == id) return false;
                id = next;
                return true;
            }
        }

        public static string GetFolder(ActionConfig skill)
        {
            string path = AssetDatabase.GetAssetPath(skill);
            return path.Substring(0, path.LastIndexOf('/'));
        }

        public static string RenameEntry(ActionConfig entry, string name)
        {
            if (!IsValidName(name)) return "请使用有效的配置名称。";

            string current = GetFolder(entry);
            if (!AssetDatabase.IsMainAsset(entry) || AssetDatabase.FindAssets("t:ActionConfig", new[] { current }).Length != 1)
                return "动作或技能配置必须独占一个资源目录。";
            string destination = GetExpectedFolder(entry.actionId, name);
            string fileName = Path.GetFileName(AssetDatabase.GetAssetPath(entry));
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
                    return $"配置必须位于 {ROOT} 下的独立目录。";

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

            entry.actionName = name;
            EditorUtility.SetDirty(entry);
            AssetDatabase.SaveAssetIfDirty(entry);
            SkillsChanged?.Invoke();
            return null;
        }

        public static bool ApplyEffectProperties(SerializedObject serialized)
        {
            if (!serialized.hasModifiedProperties) return false;

            if (serialized.targetObject is not ActionConfig skill) return serialized.ApplyModifiedProperties();
            var oldClips = new HashSet<AnimationClip>();
            var oldMotionData = new HashSet<BakedAnimMotionData>();
            SerializedProperty effects = serialized.FindProperty(nameof(ActionConfig.effects));
            for (int i = 0; i < effects.arraySize; i++)
            {
                SerializedProperty effect = effects.GetArrayElementAtIndex(i);
                if (effect.managedReferenceValue is not AnimationEffect) continue;

                uint id = effect.FindPropertyRelative(nameof(ActionEffect.effectId)).uintValue;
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

        private static bool MoveUnusedLocalAssetToTrash(ActionConfig skill, UnityEngine.Object asset)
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

        public static UnityEngine.Object LocalizeAsset(UnityEngine.Object asset, ActionConfig skill)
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

        private static string ValidateOwner(ActionTable table, out EntityResConfig owner)
        {
            owner = null;
            EntityTable entities = AssetDatabase.LoadAssetAtPath<EntityTable>(EntityTable.ASSET_PATH);
            if (!entities) return $"找不到实体表 {EntityTable.ASSET_PATH}。";
            foreach (EntityResConfig entry in entities.entityResConfigs)
            {
                if (!entry.config || entry.config.actionTable != table) continue;
                if (owner != null) return "多个实体引用了同一张技能表，请先为每个实体指定独立的技能表。";
                owner = entry;
            }
            if (owner == null) return "请先在实体管理器中为这张技能表绑定实体。";

            HashSet<uint> ids = new();
            foreach (SkillConfig skill in table.skills)
            {
                if (!skill) continue;
                if (EntityIdUtils.GetSkillResourceId(skill.actionId) != owner.id ||
                    !EntityIdUtils.MatchesActionType(skill.actionId, true) || EntityIdUtils.GetSkillIndex(skill.actionId) == 0)
                    return $"技能 {skill.actionName} 的 ID 不属于实体 {owner.resName}，请先检查技能表。";
                if (!ids.Add(skill.actionId)) return $"技能 ID {skill.actionId} 重复，请先检查技能表。";
            }
            return null;
        }

        private static bool IsValidName(string name)
        {
            return !string.IsNullOrWhiteSpace(name) && !name.StartsWith(".") && !name.EndsWith(".") &&
                name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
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

        private static void SaveChange(UnityEngine.Object asset)
        {
            Undo.ClearUndo(asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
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
