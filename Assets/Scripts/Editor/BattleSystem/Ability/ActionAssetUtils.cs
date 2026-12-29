using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BehaviorDesigner.Runtime;
using GamePlay.BattleSystem;
using GamePlay.BattleSystem.ActionEffects;
using GamePlay.BattleSystem.Combo;
using UnityEditor;
using UnityEngine;

namespace Editor
{
    internal static class ActionAssetUtils
    {
        private const string ACTION_CONFIG_FOLDER = "ActionConfigs";

        private static readonly Regex ActionIdPattern = new("\"UInt32actionId\":(\\d+)", RegexOptions.Compiled);

        public static event Action ActionsChanged;

        public static UnityEditorInternal.ReorderableList CreateActionList<T>(List<T> actions, bool draggable) where T : ActionConfig
        {
            return new UnityEditorInternal.ReorderableList(actions, typeof(T), draggable, false, false, false)
            {
                headerHeight = 0,
                footerHeight = 0,
                elementHeight = EditorGUIUtility.singleLineHeight + 4,
                drawElementCallback = (rect, index, active, focused) =>
                {
                    T action = actions[index];
                    EditorGUI.LabelField(rect, action ? action.actionName : "缺少配置");
                    if (index < actions.Count - 1 && Event.current.type == EventType.Repaint)
                    {
                        Color divider = EditorGUIUtility.isProSkin ? new Color(1f, 1f, 1f, .14f) : new Color(0f, 0f, 0f, .18f);
                        EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), divider);
                    }
                }
            };
        }

        public static IEnumerable<ActionConfig> LoadOwnedActions(ushort resourceId)
        {
            EntityTable entities = AssetDatabase.LoadAssetAtPath<EntityTable>(EntityTable.ASSET_PATH);
            EntityResConfig owner = entities ? entities.entityResConfigs.FirstOrDefault(entry => entry.id == resourceId) : null;
            if (owner?.config == null) return Enumerable.Empty<ActionConfig>();
            string root = GetActionRoot(owner);
            return AssetDatabase.IsValidFolder(root) ? LoadAssets<ActionConfig>(root) : Enumerable.Empty<ActionConfig>();
        }

        /// <summary>
        /// 创建动作配置并加入当前表
        /// </summary>
        public static string CreateAction(ActionTable table, string name, uint durationTicks, out ActionConfig config)
        {
            config = null;
            name = name.Trim();
            if (!IsValidName(name)) return "请填写有效的配置名称，名称将用于目录和资源文件。";
            string error = ValidateOwner(table, out EntityResConfig owner);
            if (error != null) return error;

            string root = GetActionRoot(owner);
            if (!AssetDatabase.IsValidFolder(root))
            {
                string characterFolder = GetCharacterFolder(owner);
                if (!AssetDatabase.IsValidFolder(characterFolder) ||
                    string.IsNullOrEmpty(AssetDatabase.CreateFolder(characterFolder, ACTION_CONFIG_FOLDER)))
                    return $"无法在 {characterFolder} 下创建 {ACTION_CONFIG_FOLDER} 目录。";
            }

            // 每个实体独立编号；从表中移除引用后，独立配置仍然占用该实体的原编号。
            uint lastId = LoadAssets<ActionConfig>(root)
                .Select(action => action.actionId)
                .DefaultIfEmpty(EntityIdUtils.MIN_ACTION_ID - 1).Max();
            if (lastId >= EntityIdUtils.MAX_ACTION_ID) return $"实体 {owner.resName} 的动作 ID 已用尽。";

            uint id = lastId + 1;
            string folderName = GetFolderName(id, name);
            if (AssetDatabase.IsValidFolder($"{root}/{folderName}"))
                return $"配置目录 {folderName} 已存在，请先检查该目录。";

            string folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(root, folderName));
            if (string.IsNullOrEmpty(folder)) return $"无法在 {root} 下创建配置目录。";

            ActionConfig created = ScriptableObject.CreateInstance<ActionConfig>();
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
            ArrayUtility.Add(ref table.actions, created);
            EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssetIfDirty(table);
            config = created;
            ActionsChanged?.Invoke();
            return null;
        }

        public static string ValidateEntryFolder(ActionConfig entry, EntityResConfig owner)
        {
            string folder = GetFolder(entry);
            string root = GetActionRoot(owner);
            if (!AssetDatabase.IsMainAsset(entry) ||
                !string.Equals(Path.GetDirectoryName(folder)?.Replace('\\', '/'), root, StringComparison.Ordinal))
                return $"配置必须位于 {root} 下的独立目录。";
            if (AssetDatabase.FindAssets("t:ActionConfig", new[] { folder }).Length != 1)
                return "动作配置必须独占一个资源目录。";
            return null;
        }

        public static string DeleteEntry(ActionTable table, ActionConfig entry)
        {
            string validation = ValidateOwner(table, out EntityResConfig owner);
            if (validation != null) return validation;
            string error = ValidateEntryFolder(entry, owner);
            if (error != null) return error;

            ActionConfig[] source = table.actions;
            if (!source.Contains(entry)) return "当前动作表未引用该配置。";
            ActionConfig[] remaining = source.Where(item => item != entry).ToArray();
            return ApplyOrder(table, remaining, entry);
        }

        public static string ApplyOrder(ActionTable table, ActionConfig[] order, ActionConfig deletedEntry = null)
        {
            string validation = ValidateOwner(table, out EntityResConfig owner);
            if (validation != null) return validation;

            HashSet<ActionConfig> entries = table.actions.Where(entry => entry).ToHashSet();
            if (LoadAssets<ActionTable>().Any(other => other != table && other.actions.Any(entries.Contains)))
                return "配置被其他动作表引用，无法重新编号。";

            ActionConfig[] remaining = order.Where(entry => entry).ToArray();
            if (remaining.Length > (int)(EntityIdUtils.MAX_ACTION_ID - EntityIdUtils.MIN_ACTION_ID + 1))
                return $"实体 {owner.resName} 的动作数量超出 ID 可用范围。";

            // 每个实体独立编号：按表内顺序从 1000 连续递增，其他实体及表外动作保持不变。
            uint[] ids = Enumerable.Range((int)EntityIdUtils.MIN_ACTION_ID, remaining.Length)
                .Select(index => (uint)index).ToArray();
            string root = GetActionRoot(owner);
            if (LoadAssets<ActionConfig>(root).Any(entry => !entries.Contains(entry) && ids.Contains(entry.actionId)))
                return "当前实体存在未加入动作表的配置，占用了本次重排的 ID，请先处理表外配置。";

            string deletedFolder = deletedEntry ? GetFolder(deletedEntry) : null;
            uint deletedId = deletedEntry ? deletedEntry.actionId : 0;
            var changedIds = new Dictionary<uint, uint>();
            var moves = new List<(string Source, string Destination)>();
            string trashFolder = deletedFolder;
            int index = 0;
            foreach (ActionConfig entry in remaining)
            {
                uint oldId = entry.actionId;
                uint newId = ids[index++];

                if (oldId != newId) changedIds.Add(oldId, newId);
                string source = GetFolder(entry);
                string destination = $"{root}/{GetFolderName(newId, entry.actionName)}";
                if (source == destination) continue;
                string error = ValidateEntryFolder(entry, owner);
                if (error != null) return error;
                if (string.Equals(destination, deletedFolder, StringComparison.OrdinalIgnoreCase))
                {
                    trashFolder = AssetDatabase.GenerateUniqueAssetPath($"{root}/待删除配置");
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
                string temp = AssetDatabase.GenerateUniqueAssetPath($"{root}/行为重排_{i}");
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
            table.actions = order;
            SaveChange(table);

            foreach (ActionConfig entry in remaining)
            {
                if (!changedIds.TryGetValue(entry.actionId, out uint newId)) continue;
                entry.actionId = newId;
                SaveChange(entry);
            }

            ActionsChanged?.Invoke();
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
                bool changed = Remap(ref reaction.born);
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
                }
                if (changed) SaveChange(config);

                if (config is EnemyEntityConfig enemy && enemy.skillTable)
                {
                    foreach (SkillConfig skill in enemy.skillTable.skills)
                        if (skill?.behaviorTree)
                            RemapBehaviorTree(skill.behaviorTree, changedIds, deletedId);
                }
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

            bool Remap(ref uint id)
            {
                uint next = id == deletedId ? 0 : changedIds.GetValueOrDefault(id, id);
                if (next == id) return false;
                id = next;
                return true;
            }
        }

        private static void RemapBehaviorTree(ExternalBehavior behavior, Dictionary<uint, uint> changedIds, uint deletedId)
        {
            TaskSerializationData data = behavior.GetBehaviorSource().TaskData;
            string json = data.JSONSerialization;
            if (string.IsNullOrEmpty(json)) return;

            string remapped = ActionIdPattern.Replace(json, match =>
            {
                uint id = uint.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
                if (id == deletedId) return "\"UInt32actionId\":0";
                return changedIds.TryGetValue(id, out uint newId) ? $"\"UInt32actionId\":{newId}" : match.Value;
            });
            if (remapped == json) return;

            data.JSONSerialization = remapped;
            SaveChange(behavior);
        }

        public static string GetFolder(ActionConfig action)
        {
            string path = AssetDatabase.GetAssetPath(action);
            return path.Substring(0, path.LastIndexOf('/'));
        }

        private static string GetCharacterFolder(EntityResConfig owner)
        {
            string path = AssetDatabase.GetAssetPath(owner.config);
            return Path.GetDirectoryName(path)?.Replace('\\', '/');
        }

        private static string GetActionRoot(EntityResConfig owner)
        {
            return $"{GetCharacterFolder(owner)}/{ACTION_CONFIG_FOLDER}";
        }

        public static string RenameEntry(ActionConfig entry, string name)
        {
            if (!IsValidName(name)) return "请使用有效的配置名称。";

            EntityTable entities = AssetDatabase.LoadAssetAtPath<EntityTable>(EntityTable.ASSET_PATH);
            if (!entities) return $"找不到实体表 {EntityTable.ASSET_PATH}。";
            string current = GetFolder(entry);
            string currentRoot = Path.GetDirectoryName(current)?.Replace('\\', '/');
            EntityResConfig owner = entities.entityResConfigs.FirstOrDefault(item =>
                item.config && string.Equals(GetActionRoot(item), currentRoot, StringComparison.Ordinal));
            if (owner == null) return "动作目录不属于任何已登记的角色。";
            string root = GetActionRoot(owner);
            if (!AssetDatabase.IsMainAsset(entry) || AssetDatabase.FindAssets("t:ActionConfig", new[] { current }).Length != 1)
                return "动作配置必须独占一个资源目录。";
            string destination = $"{root}/{GetFolderName(entry.actionId, name)}";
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
                if (!string.Equals(currentRoot, root, StringComparison.Ordinal))
                    return $"配置必须位于 {root} 下的独立目录。";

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
            ActionsChanged?.Invoke();
            return null;
        }

        public static bool ApplyEffectProperties(SerializedObject serialized)
        {
            if (!serialized.hasModifiedProperties) return false;

            if (serialized.targetObject is not ActionConfig action) return serialized.ApplyModifiedProperties();
            var oldClips = new HashSet<AnimationClip>();
            var oldMotionData = new HashSet<BakedAnimMotionData>();
            SerializedProperty effects = serialized.FindProperty(nameof(ActionConfig.effects));
            for (int i = 0; i < effects.arraySize; i++)
            {
                SerializedProperty effect = effects.GetArrayElementAtIndex(i);
                if (effect.managedReferenceValue is not AnimationEffect) continue;

                uint id = effect.FindPropertyRelative(nameof(ActionEffect.effectId)).uintValue;
                AnimationEffect previous = action.effects.OfType<AnimationEffect>()
                    .FirstOrDefault(animation => animation.effectId == id);
                SerializedProperty clipField = effect.FindPropertyRelative(nameof(AnimationEffect.clip));
                SerializedProperty motionField = effect.FindPropertyRelative(nameof(AnimationEffect.motionData));
                var sourceClip = (AnimationClip)clipField.objectReferenceValue;
                var localClip = (AnimationClip)LocalizeAsset(sourceClip, action);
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
                motionField.objectReferenceValue = LocalizeAsset(data, action);
            }

            if (!serialized.ApplyModifiedProperties()) return false;
            if (oldClips.Count == 0 && oldMotionData.Count == 0) return true;

            AssetDatabase.SaveAssetIfDirty(action);
            // 烘焙数据可以引用旧动画，先回收已失去引用的烘焙数据。
            bool movedAsset = false;
            foreach (BakedAnimMotionData data in oldMotionData)
                movedAsset |= MoveUnusedLocalAssetToTrash(action, data);
            foreach (AnimationClip clip in oldClips)
                movedAsset |= MoveUnusedLocalAssetToTrash(action, clip);
            if (movedAsset) Undo.ClearUndo(action);
            return true;
        }

        private static bool MoveUnusedLocalAssetToTrash(ActionConfig action, UnityEngine.Object asset)
        {
            string path = AssetDatabase.GetAssetPath(asset);
            if (!AssetDatabase.IsMainAsset(asset) ||
                !string.Equals(Path.GetDirectoryName(path)?.Replace('\\', '/'), GetFolder(action), StringComparison.Ordinal))
                return false;

            foreach (string other in AssetDatabase.GetAllAssetPaths())
            {
                if (other == path || (!other.StartsWith("Assets/", StringComparison.Ordinal) &&
                                      !other.StartsWith("Packages/", StringComparison.Ordinal)) ||
                    AssetDatabase.IsValidFolder(other)) continue;
                if (AssetDatabase.GetDependencies(other, false).Contains(path)) return false;
            }

            if (AssetDatabase.MoveAssetToTrash(path)) return true;
            Debug.LogWarning($"无法将旧动作资源移到回收站：{path}", action);
            return false;
        }

        public static UnityEngine.Object LocalizeAsset(UnityEngine.Object asset, ActionConfig action)
        {
            if (!asset) return null;
            string folder = GetFolder(action);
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
                if (owner != null) return "多个实体引用了同一张动作表，请先为每个实体指定独立的动作表。";
                owner = entry;
            }
            if (owner == null) return "请先在实体管理器中为这张动作表绑定实体。";

            HashSet<uint> ids = new();
            foreach (ActionConfig action in table.actions)
            {
                if (!action) continue;
                if (!EntityIdUtils.IsValidActionId(action.actionId))
                    return $"动作 {action.actionName} 的 ID 应在 1000–9999 范围内。";
                string folderError = ValidateEntryFolder(action, owner);
                if (folderError != null) return $"动作 {action.actionName}：{folderError}";
                if (!ids.Add(action.actionId)) return $"动作 ID {action.actionId} 重复，请先检查动作表。";
            }
            return null;
        }

        private static bool IsValidName(string name)
        {
            return !string.IsNullOrWhiteSpace(name) && !name.StartsWith(".") && !name.EndsWith(".") &&
                name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
        }

        private static string GetFolderName(uint id, string name)
        {
            return $"{id}_{name}";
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
