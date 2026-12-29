using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GamePlay.BattleSystem;
using UnityEditor;
using UnityEngine;

namespace Editor
{
    /// <summary>
    /// 分配战局实体资源 ID，维护实体表和每个实体独占的资源
    /// </summary>
    internal static class EntityAssetUtils
    {
        public static ushort? FindAvailableId(EntityTable table, EntityType type)
        {
            HashSet<ushort> used = table.entityResConfigs.Select(entry => entry.id).ToHashSet();
            for (int i = 0; i <= EntityIdUtils.MAX_INDEX; i++)
            {
                ushort id = EntityIdUtils.Compose(type, i);
                if (!used.Contains(id)) return id;
            }
            return null;
        }

        public static void SaveEntries(EntityTable table, EntityResConfig[] entries)
        {
            EntityResConfig[] previous = table.entityResConfigs;
            table.entityResConfigs = entries;
            try
            {
                Undo.ClearUndo(table);
                EditorUtility.SetDirty(table);
                AssetDatabase.SaveAssetIfDirty(table);
                if (EditorUtility.IsDirty(table)) throw new IOException("无法保存实体表，请检查文件是否可写。");
            }
            catch
            {
                table.entityResConfigs = previous;
                EditorUtility.SetDirty(table);
                throw;
            }
        }

        public static bool Delete(EntityTable table, EntityResConfig entry)
        {
            List<string> paths = CollectAssets(table, entry);
            string message = $"将 {entry.resName}（{entry.id}）从实体表中移除，并将以下资源移到回收站。\n\n" +
                $"{paths[0]}\n{paths[1]}\n独占动作目录共 {paths.Count - 2} 个\n\n此操作无法通过 Unity 撤销。";
            if (!EditorUtility.DisplayDialog("删除实体", message, "删除实体", "取消")) return false;

            // 集中到临时目录后一次回收，移动或保存失败时原路还原。
            EntityResConfig[] previous = table.entityResConfigs;
            string guid = AssetDatabase.CreateFolder(CharacterCreator.CONFIG_ROOT, $"@移除_{entry.id}");
            if (string.IsNullOrEmpty(guid)) throw new IOException("无法创建临时目录。");
            string staging = AssetDatabase.GUIDToAssetPath(guid);
            List<(string source, string destination)> moved = new();
            try
            {
                foreach (string source in paths)
                {
                    string destination = $"{staging}/{Path.GetFileName(source)}";
                    string error = AssetDatabase.MoveAsset(source, destination);
                    if (!string.IsNullOrEmpty(error)) throw new IOException(error);
                    moved.Add((source, destination));
                }

                SaveEntries(table, previous.Where(item => item != entry).ToArray());
                if (!AssetDatabase.MoveAssetToTrash(staging))
                    throw new IOException($"无法将 {staging} 移到回收站。");
                return true;
            }
            catch
            {
                foreach ((string source, string destination) in moved)
                {
                    string error = AssetDatabase.MoveAsset(destination, source);
                    if (!string.IsNullOrEmpty(error)) Debug.LogError($"无法还原 {source}，请检查 {destination}。{error}");
                }
                if (table.entityResConfigs != previous) SaveEntries(table, previous);
                if (!Directory.EnumerateFileSystemEntries(staging).Any()) AssetDatabase.DeleteAsset(staging);
                throw;
            }
        }

        private static List<string> CollectAssets(EntityTable table, EntityResConfig entry)
        {
            if (!entry.config || !table.entityResConfigs.Contains(entry) ||
                table.entityResConfigs.Any(other => other != entry &&
                    (other.id == entry.id || other.config == entry.config || other.resName == entry.resName)))
                throw new InvalidOperationException("实体记录缺失或与其他记录重复，无法确定资源归属。");

            string folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(entry.config)).Replace('\\', '/');
            if (Path.GetDirectoryName(folder)?.Replace('\\', '/') != CharacterCreator.CONFIG_ROOT ||
                Path.GetFileName(folder).StartsWith("@") || AssetDatabase.FindAssets("t:EntityConfig", new[] { folder }).Length != 1)
                throw new InvalidOperationException($"配置必须位于独立的角色目录中。请检查 {folder}。");

            string prefabPath = $"{CharacterCreator.PREFAB_ROOT}/{entry.resName}.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (!prefab || prefab.name != entry.resName || !prefab.name.StartsWith($"{entry.Type}_") ||
                !prefab.TryGetComponent(out EntityCharacter character) || character.config != entry.config)
                throw new InvalidOperationException($"预制体与实体配置不匹配。请检查 {prefabPath}。");

            List<string> paths = new() { folder, prefabPath };
            ActionTable actionTable = entry.config.actionTable;
            if (!actionTable || !AssetDatabase.GetAssetPath(actionTable).StartsWith(folder + "/", StringComparison.Ordinal))
                throw new InvalidOperationException("实体动作表缺失或位于其他目录，请先检查配置。");
            HashSet<ActionConfig> ownedActions = ActionAssetUtils.LoadOwnedActions(entry.id).ToHashSet();
            if (!ownedActions.SetEquals(actionTable.actions) || ownedActions.Count != actionTable.actions.Length)
                throw new InvalidOperationException("动作表与该实体 ID 下的动作资源不一致，请检查是否有遗漏、重复或跨实体引用。");
            foreach (ActionConfig action in actionTable.actions)
            {
                string error = ActionAssetUtils.ValidateEntryFolder(action);
                if (error != null) throw new InvalidOperationException(error);
                paths.Add(ActionAssetUtils.GetFolder(action));
            }

            // 已登记的实体以外也可能有动作表、场景或其他配置引用这些资源。
            bool Owned(string path) => paths.Any(root => path == root || path.StartsWith(root + "/", StringComparison.Ordinal));
            foreach (string path in AssetDatabase.GetAllAssetPaths())
            {
                if (!path.StartsWith("Assets/", StringComparison.Ordinal) || path == EntityTable.ASSET_PATH ||
                    AssetDatabase.IsValidFolder(path) || Owned(path)) continue;
                string dependency = AssetDatabase.GetDependencies(path, false).FirstOrDefault(Owned);
                if (dependency != null)
                    throw new InvalidOperationException($"{path} 仍在引用 {dependency}，请先解除引用。");
            }
            return paths;
        }
    }
}