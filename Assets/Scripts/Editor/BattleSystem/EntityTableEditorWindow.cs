using System;
using GamePlay.BattleSystem;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace Editor
{
    /// <summary>
    /// 管理战局实体表，创建角色并编辑实体属性、预览物理和搜索范围
    /// </summary>
    public sealed class EntityTableEditorWindow : EditorWindow
    {
        private const float LIST_WIDTH = 224;

        [SerializeField] private EntityConfig config;
        [SerializeField] private float previewRatio = 0.46f;
        private EntityTable _table;
        private EntityCreationPanel _creation;
        private string _filter = string.Empty;
        private Vector2 _listScroll;
        private SerializedObject _data;
        private BattlePreviewViewport _viewport;
        private GameObject _prefab;
        private WeaponConfig _previewWeapon;
        private int _weaponRevision;
        private string _weaponWarning;
        private GameObject _model;
        private Transform _orientation;
        private readonly LineRenderer[] _capsuleLines = new LineRenderer[4];
        private readonly LineRenderer[] _searchLines = new LineRenderer[15];
        private readonly LineRenderer[] _pitchLines = new LineRenderer[15];
        private float _dragOffset;
        private Vector2 _scroll;
        private bool _capsule = true;
        private bool _search = true;
        private bool _pitch = true;

        public static void Open(EntityConfig asset)
        {
            EntityTableEditorWindow window = GetWindow<EntityTableEditorWindow>("实体管理器");
            window._filter = string.Empty;
            window.Bind(asset ? asset : window.FirstConfig());
            window.Show();
        }

        [MenuItem("Tools/BattleSystem/实体管理器")]
        private static void OpenWindow()
        {
            Open(Selection.activeObject as EntityConfig);
        }

        [OnOpenAsset]
        private static bool OnOpenAsset(EntityId instanceId, int line)
        {
            UnityEngine.Object asset = EditorUtility.EntityIdToObject(instanceId);
            if (asset is EntityConfig entity)
                Open(entity);
            else if (asset is EntityTable && AssetDatabase.GetAssetPath(asset) == EntityTable.ASSET_PATH)
                Open(null);
            else
                return false;
            return true;
        }

        private void OnEnable()
        {
            minSize = new Vector2(1000, 520);
            _table = AssetDatabase.LoadAssetAtPath<EntityTable>(EntityTable.ASSET_PATH);
            Undo.undoRedoPerformed += Repaint;
            Undo.postprocessModifications += OnModifications;
            Bind(config ? config : FirstConfig());
        }

        private EntityConfig FirstConfig()
        {
            return _table ? Array.Find(_table.entityResConfigs, entry => entry.config)?.config : null;
        }

        private void OnProjectChange()
        {
            _creation?.OnProjectChange();
            if (!_table) _table = AssetDatabase.LoadAssetAtPath<EntityTable>(EntityTable.ASSET_PATH);
            if (_creation == null && !config) Bind(FirstConfig());
            Repaint();
        }

        private UndoPropertyModification[] OnModifications(UndoPropertyModification[] changes)
        {
            foreach (UndoPropertyModification change in changes)
            {
                if (change.currentValue.target != config && change.currentValue.target != _previewWeapon) continue;
                Repaint();
                break;
            }
            return changes;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= Repaint;
            Undo.postprocessModifications -= OnModifications;
            _creation?.Dispose();
            _creation = null;
            _data?.Dispose();
            _data = null;
            _viewport?.Dispose();
            _viewport = null;
            _prefab = null;
            _previewWeapon = null;
            _weaponWarning = null;
            _model = null;
        }

        private void Bind(EntityConfig asset)
        {
            _creation?.Dispose();
            _creation = null;
            config = asset;
            _data?.Dispose();
            _data = asset ? new SerializedObject(asset) : null;
            _scroll = Vector2.zero;
            Repaint();
        }

        private void OnGUI()
        {
            if (!_table)
            {
                EditorGUILayout.HelpBox($"未找到战局实体表 {EntityTable.ASSET_PATH}", MessageType.Error);
                return;
            }

            EntityResConfig selected = config ? Array.Find(_table.entityResConfigs, entry => entry.config == config) : null;
            using (new EditorGUILayout.HorizontalScope())
            {
                DrawEntityList(selected);
                using (new EditorGUILayout.VerticalScope(GUILayout.ExpandWidth(true)))
                {
                    if (_creation != null)
                    {
                        DrawCreation();
                        return;
                    }

                    if (!config)
                    {
                        EditorGUILayout.HelpBox("从左侧选择实体，或添加一个新实体。", MessageType.Info);
                        return;
                    }

                    DrawDetails(selected);
                }
            }
        }

        private void DrawEntityList(EntityResConfig selected)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(LIST_WIDTH)))
            {
                using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
                {
                    GUILayout.Label($"实体列表  {_table.entityResConfigs.Length}", EditorStyles.boldLabel);
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("定位表", EditorStyles.toolbarButton)) EditorGUIUtility.PingObject(_table);
                }
                _filter = EditorGUILayout.TextField(_filter, EditorStyles.toolbarSearchField);
                _listScroll = EditorGUILayout.BeginScrollView(_listScroll);
                bool any = false;
                bool selectionVisible = false;
                foreach (EntityResConfig entry in _table.entityResConfigs)
                {
                    string label = $"{entry.id}    {entry.resName}";
                    if (label.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    any = true;
                    bool active = _creation == null && entry == selected;
                    selectionVisible |= active;
                    DrawRow(entry, active);
                }
                if (!any) GUILayout.Label(_filter.Length == 0 ? "尚无实体" : "没有匹配的实体", EditorStyles.centeredGreyMiniLabel);
                EditorGUILayout.EndScrollView();

                using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || _creation != null))
                {
                    if (GUILayout.Button("添加实体", GUILayout.Height(26)))
                    {
                        GUI.FocusControl(null);
                        _creation = new EntityCreationPanel();
                        GUIUtility.ExitGUI();
                    }
                    using (new EditorGUI.DisabledScope(!selectionVisible))
                    {
                        if (GUILayout.Button("删除选中实体", GUILayout.Height(24))) DeleteEntity(selected);
                    }
                }
            }
        }

        private void DrawRow(EntityResConfig entry, bool active)
        {
            Rect row = EditorGUILayout.GetControlRect(false, 28);
            bool hover = row.Contains(Event.current.mousePosition);
            if (active || hover)
            {
                Color background = EditorGUIUtility.isProSkin
                    ? new Color(0.20f, 0.36f, 0.53f) : new Color(0.63f, 0.79f, 0.96f);
                if (!active) background.a = 0.3f;
                EditorGUI.DrawRect(row, background);
            }

            GUI.Label(new Rect(row.x + 8, row.y, 48, row.height), entry.id.ToString(), EditorStyles.label);
            string name = entry.config ? entry.resName : $"{entry.resName}（缺少配置）";
            GUI.Label(new Rect(row.x + 56, row.y, row.width - 60, row.height),
                new GUIContent(name, name), active ? EditorStyles.boldLabel : EditorStyles.label);
            if (active) EditorGUI.DrawRect(new Rect(row.x, row.y, 3, row.height), EditorGUIUtility.isProSkin
                ? new Color(0.52f, 0.79f, 1) : new Color(0.12f, 0.36f, 0.65f));
            if (!entry.config || active || !GUI.Button(row, GUIContent.none, GUIStyle.none)) return;
            GUI.FocusControl(null);
            Bind(entry.config);
            GUIUtility.ExitGUI();
        }

        private void DeleteEntity(EntityResConfig selected)
        {
            try
            {
                if (!EntityAssetUtils.Delete(_table, selected)) return;
            }
            catch (Exception exception)
            {
                EditorUtility.DisplayDialog("无法删除实体", exception.Message, "确定");
                return;
            }
            GUI.FocusControl(null);
            Bind(FirstConfig());
            ShowNotification(new GUIContent($"已删除 {selected.resName}"));
            GUIUtility.ExitGUI();
        }

        private void DrawCreation()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("添加实体", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("取消", EditorStyles.toolbarButton))
                {
                    GUI.FocusControl(null);
                    Bind(config);
                    GUIUtility.ExitGUI();
                }
            }

            EntityResConfig created = _creation.Draw(_table);
            if (created == null) return;
            GUI.FocusControl(null);
            _filter = string.Empty;
            _listScroll.y = _table.entityResConfigs.Length * 32;
            Bind(created.config);
            EditorGUIUtility.PingObject(config.previewPrefab);
            ShowNotification(new GUIContent($"已创建 {created.resName}"));
            GUIUtility.ExitGUI();
        }

        private void DrawDetails(EntityResConfig selected)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label(selected == null ? $"{config.name}（未登记）" : selected.resName, EditorStyles.boldLabel);
                if (selected != null)
                    GUILayout.Label($"资源 ID  {selected.id}    类型  {selected.Type}    序号  {EntityIdUtils.GetIndex(selected.id)}");
                GUILayout.FlexibleSpace();
                if (config.skillTable && GUILayout.Button("编辑技能", EditorStyles.toolbarButton))
                    SkillEditorWindow.Open(config.skillTable);
                if (config is PlayerEntityConfig player && player.behaviourConfig &&
                    GUILayout.Button("编辑行为图", EditorStyles.toolbarButton))
                    BehaviourGraphEditorWindow.Open(player.behaviourConfig);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                float available = position.width - LIST_WIDTH - 12;
                float width = Mathf.Clamp(available * previewRatio, 350, available - 370);
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(width)))
                    DrawPreview();

                DrawSplitter(width, available);

                using (new EditorGUILayout.VerticalScope())
                {
                    _data.Update();
                    _scroll = EditorGUILayout.BeginScrollView(_scroll);
                    EntityConfigEditor.DrawModules(_data);
                    EditorGUILayout.EndScrollView();
                    if (_data.ApplyModifiedProperties()) Repaint();

                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("定位配置")) EditorGUIUtility.PingObject(config);
                        if (GUILayout.Button("保存配置")) AssetDatabase.SaveAssetIfDirty(config);
                    }
                }
            }
        }

        private void DrawSplitter(float width, float available)
        {
            Rect rect = GUILayoutUtility.GetRect(6, 6, GUILayout.ExpandHeight(true));
            int control = GUIUtility.GetControlID(FocusType.Passive);
            EditorGUIUtility.AddCursorRect(rect, MouseCursor.ResizeHorizontal, control);
            EditorGUI.DrawRect(rect, new Color(0.1f, 0.1f, 0.1f));
            EditorGUI.DrawRect(new Rect(rect.x + 2, rect.center.y - 18, 2, 36),
                GUIUtility.hotControl == control ? Color.white : Color.gray);

            Event current = Event.current;
            if (current.type == EventType.MouseDown && current.button == 0 && rect.Contains(current.mousePosition))
            {
                GUIUtility.hotControl = control;
                _dragOffset = current.mousePosition.x - width;
                current.Use();
            }
            else if (GUIUtility.hotControl == control && current.type == EventType.MouseDrag)
            {
                previewRatio = Mathf.Clamp(current.mousePosition.x - _dragOffset, 350, available - 370) / available;
                current.Use();
                Repaint();
            }
            else if (GUIUtility.hotControl == control && current.rawType == EventType.MouseUp)
            {
                GUIUtility.hotControl = 0;
                current.Use();
            }
        }

        private void DrawPreview()
        {
            if (_viewport == null)
            {
                _viewport = new BattlePreviewViewport(false);
                GameObject guides = new GameObject("Entity Guides");
                _viewport.AddSingleGO(guides);
                CreateLines(_capsuleLines, guides.transform, Color.cyan);
                CreateLines(_searchLines, guides.transform, new Color(1, 0.76f, 0.23f));
                CreateLines(_pitchLines, guides.transform, new Color(1, 0.48f, 0.76f));
                Frame(false);
            }

            GameObject prefab = config.previewPrefab;
            if (!prefab && config.skillTable) prefab = config.skillTable.previewPrefab;
            WeaponConfig weapon = config.equipmentConfig.weaponConfig;
            int revision = weapon ? EditorUtility.GetDirtyCount(weapon) : 0;
            if (_prefab != prefab || _previewWeapon != weapon || _weaponRevision != revision)
            {
                if (_model) DestroyImmediate(_model);
                _prefab = prefab;
                _previewWeapon = weapon;
                _weaponRevision = revision;
                _weaponWarning = null;
                _orientation = null;
                if (prefab)
                {
                    _model = new GameObject("Entity Preview");
                    _model.SetActive(false);
                    _viewport.AddSingleGO(_model);
                    GameObject instance = Instantiate(prefab, _model.transform);
                    instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    _orientation = instance.transform.Find($"{EntityVisualPresentation.VISUAL_CHILD_NAME}/orientation");
                    WeaponPreviewUtils.Mount(instance, weapon, out _weaponWarning);
                    foreach (MonoBehaviour script in instance.GetComponentsInChildren<MonoBehaviour>(true))
                        DestroyImmediate(script);
                    foreach (Camera camera in instance.GetComponentsInChildren<Camera>(true))
                        camera.enabled = false;
                    _model.SetActive(true);
                }
                Frame(false);
            }

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                _capsule = GUILayout.Toggle(_capsule, "胶囊体", EditorStyles.toolbarButton);
                _search = GUILayout.Toggle(_search, "搜索范围", EditorStyles.toolbarButton);
                _pitch = GUILayout.Toggle(_pitch, "俯仰角", EditorStyles.toolbarButton);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("聚焦实体", EditorStyles.toolbarButton)) Frame(false);
                if (GUILayout.Button("查看全貌", EditorStyles.toolbarButton)) Frame(true);
            }

            Rect rect = GUILayoutUtility.GetRect(1, 1, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

            if (Event.current.type == EventType.Repaint && rect.height > 0)
                UpdateGuides(rect.height);
            _viewport.Draw(rect, this);
            if (_weaponWarning != null) EditorGUILayout.HelpBox(_weaponWarning, MessageType.Warning);
            GUILayout.Label(!prefab ? "未指定预览预制体" : config.previewPrefab ? prefab.name : $"技能表预览 · {prefab.name}");
            GUILayout.Label("Alt + 左键旋转    中键平移    滚轮缩放", EditorStyles.miniLabel);
            GUILayout.Space(4);
        }

        private void Frame(bool includeSearch)
        {
            MovementConfig movement = config.movementConfig;
            Bounds bounds = new Bounds(Vector3.up * movement.height / 2,
                new Vector3(movement.radius * 2, movement.height, movement.radius * 2));
            if (_model)
            {
                foreach (Renderer renderer in _model.GetComponentsInChildren<Renderer>())
                    if (renderer is MeshRenderer or SkinnedMeshRenderer) bounds.Encapsulate(renderer.bounds);
            }
            if (includeSearch && _search)
                bounds.Encapsulate(new Bounds(Vector3.zero, Vector3.one * config.Attack.searchRange * 2));
            _viewport.Frame(bounds);
        }

        private void CreateLines(LineRenderer[] lines, Transform parent, Color color)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                lines[i] = _viewport.CreateLine(parent, "Guide", color, 1f);
                lines[i].loop = lines == _capsuleLines;
                lines[i].sharedMaterial.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            }
        }

        private void UpdateGuides(float height)
        {
            MovementConfig movement = config.movementConfig;
            Vector3 center = Vector3.up * movement.height / 2;
            float radius = movement.radius;
            float width = _viewport.ViewHeight / height * 1.8f;
            foreach (LineRenderer line in _capsuleLines)
            {
                line.enabled = _capsule && radius > 0;
                line.widthMultiplier = width;
            }

            if (_capsule && radius > 0)
            {
                Vector3 offset = Vector3.up * Mathf.Max(0, movement.height / 2 - radius);
                Vector3 top = center + offset;
                Vector3 bottom = center - offset;
                _capsuleLines[1].enabled = top != bottom;
                const int segments = 64;
                for (int i = 0; i < 4; i++)
                    _capsuleLines[i].positionCount = i < 2 ? segments : segments + 2;

                for (int i = 0; i < segments; i++)
                {
                    float angle = i * 2 * Mathf.PI / segments;
                    Vector3 ring = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
                    _capsuleLines[0].SetPosition(i, top + ring);
                    _capsuleLines[1].SetPosition(i, bottom + ring);
                }

                // 两条闭合轮廓各包含上下半圆，半圆端点之间直接连接为直边。
                for (int i = 0; i <= segments / 2; i++)
                {
                    float angle = i * 2 * Mathf.PI / segments;
                    Vector3 vertical = Vector3.up * (Mathf.Sin(angle) * radius);
                    Vector3 horizontal = Vector3.right * (Mathf.Cos(angle) * radius);
                    Vector3 depth = Vector3.forward * (Mathf.Cos(angle) * radius);
                    int j = i + segments / 2 + 1;
                    _capsuleLines[2].SetPosition(i, top + vertical + horizontal);
                    _capsuleLines[2].SetPosition(j, bottom - vertical - horizontal);
                    _capsuleLines[3].SetPosition(i, top + vertical + depth);
                    _capsuleLines[3].SetPosition(j, bottom - vertical - depth);
                }
            }

            Quaternion facing = _orientation ? Quaternion.Euler(0, _orientation.eulerAngles.y, 0) : Quaternion.identity;
            Vector3 forward = facing * Vector3.forward;
            float half = Mathf.Clamp(config.Attack.searchHalfAngle, 0, 180);
            UpdateSector(_searchLines, _search, Vector3.zero, forward, facing * Vector3.right,
                -half, half, config.Attack.searchRange, width);
            UpdateSector(_pitchLines, _pitch, _orientation ? _orientation.position : center, forward, Vector3.down,
                config.viewConfig.minAimPitch, config.viewConfig.maxAimPitch, Mathf.Max(1, movement.height * 0.72f), width);
        }

        private static void UpdateSector(LineRenderer[] lines, bool visible, Vector3 origin, Vector3 forward,
            Vector3 tangent, float min, float max, float length, float width)
        {
            LineRenderer outline = lines[0];
            outline.enabled = visible && length > 0;
            outline.widthMultiplier = width;
            bool full = max - min >= 360;
            outline.loop = full;
            lines[1].enabled = lines[2].enabled = outline.enabled && !full;
            Vector3 step = forward * (length / (2 * (lines.Length - 3)));
            for (int i = 3; i < lines.Length; i++)
            {
                LineRenderer dash = lines[i];
                dash.enabled = outline.enabled && min < 0 && max > 0;
                if (!dash.enabled) continue;
                dash.widthMultiplier = width * 0.65f;
                dash.positionCount = 2;
                dash.SetPosition(0, origin + step * (2 * (i - 3)));
                dash.SetPosition(1, origin + step * (2 * (i - 3) + 1));
            }

            if (!outline.enabled) return;
            int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(max - min) / 3), 12, 128);
            outline.positionCount = full ? steps : steps + 1;
            for (int i = 0; i < outline.positionCount; i++)
            {
                float angle = Mathf.Lerp(min, max, (float)i / steps) * Mathf.Deg2Rad;
                outline.SetPosition(i, origin + length * (forward * Mathf.Cos(angle) + tangent * Mathf.Sin(angle)));
            }
            if (full) return;
            for (int i = 1; i <= 2; i++)
            {
                LineRenderer edge = lines[i];
                edge.widthMultiplier = width;
                edge.positionCount = 2;
                edge.SetPosition(0, origin);
                edge.SetPosition(1, outline.GetPosition(i == 1 ? 0 : steps));
            }
        }
    }
}
