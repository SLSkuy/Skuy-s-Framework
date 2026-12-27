using System;
using System.Collections.Generic;
using System.Linq;
using GamePlay.BattleSystem;
using UnityEditor;
using UnityEngine;
using Utils;
using MathUtils = Utils.MathUtils;

namespace Editor
{
    /// <summary>
    /// 编辑生成参数并管理战局中注册到模拟核的非玩家实体
    /// </summary>
    [Serializable]
    internal sealed class EntityBattlePanel
    {
        private static readonly EntityType[] FilterTypes = Enum.GetValues(typeof(EntityType))
            .Cast<EntityType>().Where(type => type != EntityType.Player).ToArray();
        private static readonly string[] TypeLabels = FilterTypes
            .Select(type => type == EntityType.None ? "全部类型" : type.ToString()).ToArray();

        [SerializeField] private Vector3 spawnPosition;
        [SerializeField] private string nameFilter = string.Empty;
        [SerializeField] private int typeIndex;
        [SerializeField] private string resourceFilter = string.Empty;

        private readonly HashSet<SimulationEntity> _pending = new();
        private readonly List<SimulationEntity> _matches = new();
        private SimulationEntity _latest;
        private Vector2 _scroll;
        private string _error;
        private int _total;
        private bool _invalidId;

        internal static bool CanSpawn(EntityResConfig entry)
        {
            return entry != null && entry.Type != EntityType.None && entry.Type != EntityType.Player;
        }

        internal void ResetSession()
        {
            _latest = null;
            _pending.Clear();
            _matches.Clear();
            _error = null;
        }

        internal void DrawSpawn(BattleManager battle, EntityResConfig selected)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label(CanSpawn(selected) ? $"生成并注册   ·   {selected.resName}" : "请选择非玩家资源进行生成",
                    EditorStyles.boldLabel);
                spawnPosition = EditorGUILayout.Vector3Field(GUIContent.none, spawnPosition);
                SimulationPlayer player = null;
                bool nearby = battle != null && battle.TryGetLocalPlayer(out player);
                using (new EditorGUILayout.HorizontalScope())
                using (new EditorGUI.DisabledScope(battle == null || !CanSpawn(selected)))
                {
                    if (GUILayout.Button(new GUIContent("按世界坐标生成", "使用上方 X、Y、Z 世界坐标"), GUILayout.Height(24)))
                        Spawn(battle, selected.id, spawnPosition);
                    using (new EditorGUI.DisabledScope(!nearby))
                    {
                        GUIContent label = new GUIContent("主控前方 3 米生成",
                            nearby ? "按主控玩家的水平视角生成并注册" : "主控玩家进入战局后可用");
                        if (GUILayout.Button(label, GUILayout.Height(24)))
                        {
                            PlayerCharacter character = player.Character;
                            Vector3 forward = MathUtils.ToVector2(character.Yaw).ToWorld();
                            Spawn(battle, selected.id, character.transform.position + forward * 3f);
                        }
                    }
                }
            }
        }

        internal void DrawInstances(BattleManager battle, EntityTable table, EntityResConfig selected,
            Action<EntityConfig> open)
        {
            if (battle == null)
            {
                EditorGUILayout.HelpBox("进入战局后即可生成和管理实例。", MessageType.Info);
                return;
            }

            if (Event.current.type == EventType.Layout) Refresh(battle);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label($"非玩家实例   {_matches.Count} / {_total}", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                using (new EditorGUI.DisabledScope(!CanSpawn(selected)))
                {
                    if (GUILayout.Button("只看当前资源", GUILayout.Width(92)))
                    {
                        ClearFilters();
                        resourceFilter = selected.id.ToString();
                    }
                }
                if (GUILayout.Button("重置", GUILayout.Width(48))) ClearFilters();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("名称", GUILayout.Width(30));
                nameFilter = EditorGUILayout.TextField(nameFilter, EditorStyles.toolbarSearchField, GUILayout.MinWidth(50));
                typeIndex = EditorGUILayout.Popup(typeIndex, TypeLabels, GUILayout.Width(84));
                GUILayout.Label("资源 ID", GUILayout.Width(48));
                resourceFilter = EditorGUILayout.TextField(resourceFilter, GUILayout.Width(60));
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            if (_error != null) EditorGUILayout.HelpBox(_error, MessageType.Error);
            if (_invalidId)
                EditorGUILayout.HelpBox($"资源 ID 请输入 0 到 {ushort.MaxValue} 之间的整数。", MessageType.Info);
            else if (_matches.Count == 0)
                GUILayout.Label(_total == 0 ? "战局中暂无非玩家实例" : "没有匹配的实例", EditorStyles.centeredGreyMiniLabel);
            foreach (SimulationEntity entity in _matches)
            {
                Rect row = EditorGUILayout.GetControlRect(false, 58);
                if (entity.Character) DrawRow(row, battle, table, entity, open);
            }
            EditorGUILayout.EndScrollView();
        }

        private void ClearFilters()
        {
            GUI.FocusControl(null);
            nameFilter = resourceFilter = string.Empty;
            typeIndex = 0;
            _scroll = Vector2.zero;
        }

        private void Spawn(BattleManager battle, ushort id, Vector3 position)
        {
            try
            {
                _latest = battle.SpawnEntity(new EntitySpawnRequest(id, position, Quaternion.identity));
                ClearFilters();
                _error = null;
            }
            catch (Exception exception)
            {
                _scroll = Vector2.zero;
                _error = $"生成失败。{exception.Message}";
                Debug.LogException(exception);
            }
            GUIUtility.ExitGUI();
        }

        // 在布局阶段固定行集合，避免模拟更新导致同一帧内控件数量变化。
        private void Refresh(BattleManager battle)
        {
            _matches.Clear();
            _total = 0;
            bool hasId = !string.IsNullOrWhiteSpace(resourceFilter);
            ushort id = 0;
            _invalidId = hasId && !ushort.TryParse(resourceFilter, out id);
            EntityType type = FilterTypes[typeIndex];
            string name = nameFilter.Trim();
            SimulationEntity[] entities = battle.GetActiveEntities();
            _pending.RemoveWhere(entity => !entities.Contains(entity));
            if (_latest != null && !entities.Contains(_latest)) _latest = null;
            foreach (SimulationEntity entity in entities)
            {
                if (entity is SimulationPlayer) continue;
                _total++;
                if (_invalidId || (type != EntityType.None && entity.Identity.EntityType != type) ||
                    (hasId && entity.ResourceId != id) ||
                    entity.Character.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (entity == _latest) _matches.Insert(0, entity);
                else _matches.Add(entity);
            }
        }

        private void DrawRow(Rect rect, BattleManager battle, EntityTable table, SimulationEntity entity,
            Action<EntityConfig> open)
        {
            GameObject instance = entity.Character.gameObject;
            uint id = entity.Identity.EntityId;
            bool pending = _pending.Contains(entity);
            bool latest = entity == _latest;
            EntityTableEditorWindow.DrawBackground(rect, latest, false);
            string status = pending ? "   等待销毁" : latest ? "   新生成" : string.Empty;
            GUI.Label(new Rect(rect.x + 8, rect.y + 4, rect.width - 16, 20),
                $"{entity.Identity.EntityType}    资源 ID {entity.ResourceId}    实体 ID {id}{status}", EditorStyles.boldLabel);
            float y = rect.y + 29;
            EditorGUI.ObjectField(new Rect(rect.x + 8, y, rect.width - 194, 20), instance, typeof(GameObject), true);
            if (GUI.Button(new Rect(rect.xMax - 180, y, 50, 21), "定位"))
            {
                Selection.activeGameObject = instance;
                EditorGUIUtility.PingObject(instance);
            }

            EntityResConfig entry = table ? Array.Find(table.entityResConfigs, item => item.id == entity.ResourceId) : null;
            using (new EditorGUI.DisabledScope(entry == null || !entry.config))
            {
                if (GUI.Button(new Rect(rect.xMax - 126, y, 64, 21), "查配置"))
                    open(entry.config);
            }
            using (new EditorGUI.DisabledScope(pending))
            {
                if (!GUI.Button(new Rect(rect.xMax - 58, y, 50, 21), "销毁")) return;
                try
                {
                    battle.DestroyEntity(new EntityDestroyRequest(id));
                    _pending.Add(entity);
                    _error = null;
                }
                catch (Exception exception)
                {
                    _scroll = Vector2.zero;
                    _error = $"销毁失败。{exception.Message}";
                    Debug.LogException(exception);
                }
            }
        }
    }
}