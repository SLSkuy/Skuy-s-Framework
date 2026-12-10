using System;
using System.Collections.Generic;
using System.Linq;
using Framework;
using UnityEditor;
using UnityEngine;
using Utils;
using BattlePreviewViewport = global::Editor.BattlePreviewViewport;
using MathUtils = Utils.MathUtils;

namespace GamePlay.BattleSystem.Editor
{
    /// <summary>
    /// 配置普通实体的生成参数，并管理战局中已注册到模拟核的实体。
    /// </summary>
    public sealed class BattleEntityManagerWindow : EditorWindow
    {
        private const string ENTITY_TABLE_PATH = "Assets/CombatConfigs/ResConfigs/EntityTable.asset";
        private const string ENTITY_PREFAB_DIRECTORY = "Assets/Prefabs/Entity";
        private const float LOCAL_PLAYER_SPAWN_DISTANCE = 3f;

        private enum Section
        {
            Entities,
            Spawn,
        }

        private static readonly string[] SectionLabels = { "实体列表", "生成实体" };
        private static readonly EntityType[] FilterTypes = Enum.GetValues(typeof(EntityType))
            .Cast<EntityType>().Where(type => type != EntityType.Player).ToArray();
        private static readonly string[] FilterTypeLabels = FilterTypes
            .Select(type => type == EntityType.None ? "全部" : type.ToString()).ToArray();

        [SerializeField] private Section section = Section.Spawn;

        private BattlePreviewViewport _preview;
        private string _previewPath;
        private string _previewError;

        private EntityType _spawnType;
        private uint _spawnResourceId;
        private Vector3 _spawnPosition;
        private string _nameFilter = string.Empty;
        private int _typeFilterIndex;
        private string _resourceIdFilter = string.Empty;
        private Vector2 _scrollPosition;
        private string _operationError;

        [MenuItem("Tools/BattleSystem/战局实体管理器")]
        public static void ShowWindow()
        {
            GetWindow<BattleEntityManagerWindow>("战局实体管理器").minSize = new Vector2(480, 320);
        }

        private void DrawNavigation()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                Section selected = (Section)GUILayout.Toolbar((int)section, SectionLabels,
                    EditorStyles.toolbarButton, GUILayout.Width(176));
                if (selected != section)
                {
                    section = selected;
                    _operationError = null;
                    GUI.FocusControl(null);
                }

                GUILayout.FlexibleSpace();
            }
        }

        private void DrawSpawnForm(BattleManager battle, bool isRunning)
        {
            var table = AssetDatabase.LoadAssetAtPath<EntityTable>(ENTITY_TABLE_PATH);
            if (!table)
            {
                ClearPreview();
                EditorGUILayout.HelpBox($"找不到实体资源表。{ENTITY_TABLE_PATH}", MessageType.Warning);
                return;
            }

            IReadOnlyList<EntityResConfig> resources = table.entityResConfigs;
            EntityType[] types = resources.Select(resource => resource.type)
                .Where(type => type != EntityType.None && type != EntityType.Player)
                .Distinct().OrderBy(type => type).ToArray();
            if (types.Length == 0)
            {
                ClearPreview();
                EditorGUILayout.HelpBox("实体资源表中没有可生成的非玩家实体。", MessageType.Info);
                return;
            }

            EntityResConfig selectedResource;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                int typeIndex = Math.Max(0, Array.IndexOf(types, _spawnType));
                string[] typeLabels = types.Select(type => type.ToString()).ToArray();
                _spawnType = types[EditorGUILayout.Popup("实体类型", typeIndex, typeLabels)];

                EntityResConfig[] matchingResources = resources.Where(resource => resource.type == _spawnType)
                    .OrderBy(resource => resource.id).ToArray();
                int resourceIndex = Math.Max(0, Array.FindIndex(matchingResources, resource => resource.id == _spawnResourceId));
                string[] resourceLabels = matchingResources.Select(resource => $"{resource.id} · {resource.resName}").ToArray();
                selectedResource = matchingResources[EditorGUILayout.Popup("资源 ID", resourceIndex, resourceLabels)];
                _spawnResourceId = selectedResource.id;
                _spawnPosition = EditorGUILayout.Vector3Field("世界坐标", _spawnPosition);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                using (new EditorGUI.DisabledScope(!isRunning))
                {
                    if (GUILayout.Button("生成并注册", GUILayout.Width(110)))
                    {
                        SpawnEntity(battle, _spawnPosition);
                    }
                }

                SimulationPlayer localPlayer = null;
                bool hasLocalPlayer = battle != null && battle.TryGetLocalPlayer(out localPlayer);
                var nearbyButton = new GUIContent("在主控玩家附近生成",
                    hasLocalPlayer ? "在主控玩家视角的水平前方 3 米生成并注册。" : "主控玩家进入战局后可用。");
                using (new EditorGUI.DisabledScope(!hasLocalPlayer))
                {
                    if (GUILayout.Button(nearbyButton, GUILayout.Width(154)))
                    {
                        PlayerCharacter character = localPlayer.Character;
                        float yaw = character.Context.Get<ViewModule>().Yaw;
                        Vector3 forward = MathUtils.ToVector2(yaw).ToWorld();
                        SpawnEntity(battle, character.transform.position + forward * LOCAL_PLAYER_SPAWN_DISTANCE);
                    }
                }
            }

            DrawModelPreview($"{ENTITY_PREFAB_DIRECTORY}/{selectedResource.resName}.prefab");
        }

        private void DrawModelPreview(string prefabPath)
        {
            Rect rect = GUILayoutUtility.GetRect(100, 120, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (_previewPath != prefabPath && Event.current.type == EventType.Repaint)
            {
                ClearPreview();
                try
                {
                    BuildModelPreview(prefabPath);
                }
                catch (Exception exception)
                {
                    ClearPreview();
                    _previewError = $"模型预览失败。{exception.Message}";
                    Debug.LogException(exception);
                }

                _previewPath = prefabPath;
            }

            if (_preview != null)
            {
                _preview.Draw(rect, this);
            }
            else if (!string.IsNullOrEmpty(_previewError))
            {
                EditorGUI.HelpBox(new Rect(rect.x, rect.y, rect.width, 44), _previewError, MessageType.Warning);
            }
        }

        private void BuildModelPreview(string prefabPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (!prefab)
            {
                throw new InvalidOperationException($"无法加载预制体 {prefabPath}。");
            }

            _preview = new BattlePreviewViewport(showAxes: false);
            var holder = new GameObject("Battle Entity Preview");
            holder.SetActive(false);
            _preview.AddSingleGO(holder);
            GameObject instance = Instantiate(prefab, holder.transform);
            instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

            // 预览副本激活前移除游戏脚本，避免触发战局逻辑。
            foreach (MonoBehaviour behaviour in instance.GetComponentsInChildren<MonoBehaviour>(true))
                DestroyImmediate(behaviour);
            foreach (Behaviour behaviour in instance.GetComponentsInChildren<Behaviour>(true))
                behaviour.enabled = false;
            foreach (SkinnedMeshRenderer renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                renderer.updateWhenOffscreen = true;
            holder.SetActive(true);

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                throw new InvalidOperationException($"预制体 {prefabPath} 没有可预览的渲染组件。");
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            // 用模型包围盒底部对齐预览地面。
            Vector3 offset = Vector3.down * bounds.min.y;
            holder.transform.position = offset;
            bounds.center += offset;
            _preview.Frame(bounds);
        }

        private void ClearPreview()
        {
            _preview?.Dispose();
            _preview = null;
            _previewPath = null;
            _previewError = null;
        }

        private void SpawnEntity(BattleManager battle, Vector3 position)
        {
            _operationError = null;
            try
            {
                var request = new EntitySpawnRequest(_spawnType, _spawnResourceId, position, Quaternion.identity);
                battle.SpawnEntity(request);
            }
            catch (Exception exception)
            {
                _operationError = $"生成失败。{exception.Message}";
                Debug.LogException(exception);
            }
        }

        private void DrawEntityList(BattleManager battle)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("名称", EditorStyles.miniLabel, GUILayout.Width(28));
                _nameFilter = GUILayout.TextField(_nameFilter, EditorStyles.toolbarSearchField, GUILayout.ExpandWidth(true));
                GUILayout.Label("类型", EditorStyles.miniLabel, GUILayout.Width(28));
                _typeFilterIndex = EditorGUILayout.Popup(_typeFilterIndex, FilterTypeLabels, GUILayout.Width(85));
                GUILayout.Label("资源 ID", EditorStyles.miniLabel, GUILayout.Width(48));
                _resourceIdFilter = GUILayout.TextField(_resourceIdFilter, GUILayout.Width(76));
            }

            bool hasResourceFilter = !string.IsNullOrWhiteSpace(_resourceIdFilter);
            uint resourceId = 0;
            if (hasResourceFilter && !uint.TryParse(_resourceIdFilter, out resourceId))
            {
                EditorGUILayout.HelpBox("资源 ID 请输入无符号整数。", MessageType.Info);
                return;
            }

            EntityType type = FilterTypes[_typeFilterIndex];
            string nameFilter = _nameFilter.Trim();
            SimulationEntity[] entities = battle.GetActiveEntities();

            int count = 0;
            using (var scroll = new EditorGUILayout.ScrollViewScope(_scrollPosition, GUILayout.ExpandHeight(true)))
            {
                _scrollPosition = scroll.scrollPosition;
                foreach (SimulationEntity entity in entities)
                {
                    if (entity is SimulationPlayer ||
                        (type != EntityType.None && entity.Identity.EntityType != type) ||
                        (hasResourceFilter && entity.ResourceId != resourceId) ||
                        entity.Character.name.IndexOf(nameFilter, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    count++;
                    DrawEntity(battle, entity);
                }

                if (count == 0)
                {
                    EditorGUILayout.LabelField("没有符合条件的非玩家实体。");
                }
            }

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label($"匹配 {count} 个非玩家实体", EditorStyles.miniLabel);
            }
        }

        private void DrawEntity(BattleManager battle, SimulationEntity entity)
        {
            var instance = entity.Character.gameObject;
            uint entityId = entity.Identity.EntityId;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField($"{entity.Identity.EntityType}   资源 ID {entity.ResourceId}   实体 ID {entityId}");
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.ObjectField(instance, typeof(GameObject), true);
                    if (GUILayout.Button("定位", GUILayout.Width(52)))
                    {
                        Selection.activeGameObject = instance;
                        EditorGUIUtility.PingObject(instance);
                    }

                    if (GUILayout.Button("删除", GUILayout.Width(52)))
                    {
                        _operationError = null;
                        try
                        {
                            battle.DestroyEntity(new EntityDestroyRequest(entityId));
                        }
                        catch (Exception exception)
                        {
                            _operationError = $"删除失败。{exception.Message}";
                            Debug.LogException(exception);
                        }
                    }
                }
            }
        }

        #region 生命周期

        private void OnGUI()
        {
            BattleManager battle = Application.isPlaying ? Global.Get<BattleManager>() : null;
            bool isRunning = battle != null && battle.IsRunning;
            DrawNavigation();

            if (!isRunning)
            {
                _operationError = null;
            }

            if (section == Section.Spawn)
            {
                DrawSpawnForm(battle, isRunning);
            }
            else
            {
                ClearPreview();
                if (isRunning)
                {
                    DrawEntityList(battle);
                }
                else
                {
                    EditorGUILayout.HelpBox("启动战局后即可查看实体列表。", MessageType.Info);
                }
            }

            if (!string.IsNullOrEmpty(_operationError))
            {
                EditorGUILayout.HelpBox(_operationError, MessageType.Error);
            }
        }

        private void OnInspectorUpdate()
        {
            Repaint();
        }

        private void OnDisable()
        {
            ClearPreview();
        }

        private void OnProjectChange()
        {
            ClearPreview();
            Repaint();
        }

        #endregion
    }
}
