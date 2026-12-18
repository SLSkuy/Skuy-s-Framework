using GamePlay.BattleSystem;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace Editor
{
    /// <summary>编辑实体配置并预览物理和搜索范围。</summary>
    public sealed class EntityConfigEditorWindow : EditorWindow
    {
        [SerializeField] private EntityConfig config;
        [SerializeField] private float previewRatio = 0.46f;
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
            EntityConfigEditorWindow window = GetWindow<EntityConfigEditorWindow>("实体属性编辑器");
            window.Bind(asset);
            window.Show();
        }

        [MenuItem("Tools/BattleSystem/实体属性编辑器")]
        private static void OpenWindow()
        {
            Open(Selection.activeObject as EntityConfig);
        }

        [OnOpenAsset]
        private static bool OnOpenAsset(EntityId instanceId, int line)
        {
            if (EditorUtility.EntityIdToObject(instanceId) is not EntityConfig asset) return false;
            Open(asset);
            return true;
        }

        private void OnEnable()
        {
            minSize = new Vector2(780, 480);
            Undo.undoRedoPerformed += Repaint;
            Undo.postprocessModifications += OnModifications;
            Bind(config);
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
            config = asset;
            _data?.Dispose();
            _data = asset ? new SerializedObject(asset) : null;
            _scroll = Vector2.zero;
            Repaint();
        }

        private void OnGUI()
        {
            EntityConfig next = (EntityConfig)EditorGUILayout.ObjectField("实体配置", config, typeof(EntityConfig), false);
            if (next != config)
            {
                GUI.FocusControl(null);
                Bind(next);
                GUIUtility.ExitGUI();
            }

            if (!config)
            {
                EditorGUILayout.HelpBox("选择实体配置，或双击项目中的玩家或敌人配置。", MessageType.Info);
                return;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                float width = Mathf.Clamp(position.width * previewRatio, 350, position.width - 370);
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(width)))
                    DrawPreview();

                DrawSplitter(width);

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

        private void DrawSplitter(float width)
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
                previewRatio = Mathf.Clamp(current.mousePosition.x - _dragOffset, 350, position.width - 370) / position.width;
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
