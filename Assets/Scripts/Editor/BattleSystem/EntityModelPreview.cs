using System;
using GamePlay.BattleSystem;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Editor
{
    /// <summary>
    /// 预览实体配置中的模型、武器和辅助线
    /// </summary>
    internal sealed class EntityModelPreview : IDisposable
    {
        private EntityConfig _config;
        private string _error;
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
        private bool _capsule = true;
        private bool _search = true;
        private bool _pitch = true;

        internal WeaponConfig Weapon => _previewWeapon;

        public void Dispose()
        {
            _viewport?.Dispose();
            _viewport = null;
            _config = null;
            _model = null;
            _prefab = null;
            _previewWeapon = null;
            _orientation = null;
            _weaponWarning = _error = null;
        }

        internal void Draw(EditorWindow window, EntityConfig config)
        {
            GameObject prefab = config.previewPrefab;
            if (!prefab && config.actionTable) prefab = config.actionTable.previewPrefab;
            WeaponConfig weapon = config.equipmentConfig.weaponConfig;
            int revision = weapon ? EditorUtility.GetDirtyCount(weapon) : 0;
            if (_config != config || _prefab != prefab || _previewWeapon != weapon || _weaponRevision != revision)
            {
                Dispose();
                _config = config;
                _prefab = prefab;
                _previewWeapon = weapon;
                _weaponRevision = revision;
                _viewport = new BattlePreviewViewport(false);
                try
                {
                    BuildModel();
                }
                catch (Exception exception)
                {
                    _error = $"模型预览失败。{exception.Message}";
                    Debug.LogException(exception);
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("配置模型", EditorStyles.boldLabel, GUILayout.Height(23));
                GUILayout.FlexibleSpace();
                using (new EditorGUI.DisabledScope(_error != null))
                {
                    if (GUILayout.Button("聚焦", GUILayout.Width(51), GUILayout.Height(23))) Frame(false);
                    if (GUILayout.Button("全貌", GUILayout.Width(51), GUILayout.Height(23))) Frame(true);
                }
            }

            Rect rect = GUILayoutUtility.GetRect(1, 1, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (_error != null)
                EditorGUI.HelpBox(rect, _error, MessageType.Warning);
            else
            {
                if (Event.current.type == EventType.Repaint && rect.height > 0) UpdateGuides(rect.height);
                _viewport.Draw(rect, window);
            }

            if (_weaponWarning != null) EditorGUILayout.HelpBox(_weaponWarning, MessageType.Warning);
            using (new EditorGUILayout.HorizontalScope())
            {
                _capsule = GUILayout.Toggle(_capsule, "胶囊体", GUI.skin.button, GUILayout.Height(23));
                _search = GUILayout.Toggle(_search, "搜索范围", GUI.skin.button, GUILayout.Height(23));
                _pitch = GUILayout.Toggle(_pitch, "俯仰角", GUI.skin.button, GUILayout.Height(23));
            }
            string title = !prefab ? "未指定预览预制体" : config.previewPrefab ? prefab.name : $"动作表预览 · {prefab.name}";
            GUILayout.Label(title, EditorStyles.centeredGreyMiniLabel);
        }

        private void BuildModel()
        {
            GameObject guides = new GameObject("Entity Guides");
            _viewport.AddSingleGO(guides);
            CreateLines(_capsuleLines, guides.transform, Color.cyan);
            CreateLines(_searchLines, guides.transform, new Color(1, 0.76f, 0.23f));
            CreateLines(_pitchLines, guides.transform, new Color(1, 0.48f, 0.76f));

            if (!_prefab)
            {
                Frame(false);
                return;
            }

            _model = new GameObject("Entity Preview");
            _model.SetActive(false);
            _viewport.AddSingleGO(_model);
            GameObject instance = Object.Instantiate(_prefab, _model.transform);
            instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            _orientation = instance.transform.Find($"{EntityVisualPresentation.VISUAL_CHILD_NAME}/orientation");
            WeaponPreviewUtils.Mount(instance, _previewWeapon, out _weaponWarning);

            // 预览副本激活前移除游戏脚本，避免触发战局逻辑。
            foreach (MonoBehaviour script in instance.GetComponentsInChildren<MonoBehaviour>(true))
                Object.DestroyImmediate(script);
            foreach (Camera camera in instance.GetComponentsInChildren<Camera>(true))
                camera.enabled = false;
            foreach (SkinnedMeshRenderer renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                renderer.updateWhenOffscreen = true;
            _model.SetActive(true);
            Frame(false);
        }

        private void Frame(bool includeSearch)
        {
            MovementConfig movement = _config.movementConfig;
            Bounds bounds = new Bounds(Vector3.up * movement.height / 2,
                new Vector3(movement.radius * 2, movement.height, movement.radius * 2));
            if (_model)
            {
                foreach (Renderer renderer in _model.GetComponentsInChildren<Renderer>())
                    if (renderer is MeshRenderer or SkinnedMeshRenderer) bounds.Encapsulate(renderer.bounds);
            }
            if (includeSearch && _search)
                bounds.Encapsulate(new Bounds(Vector3.zero, Vector3.one * _config.Attack.searchRange * 2));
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
            MovementConfig movement = _config.movementConfig;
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
            float half = Mathf.Clamp(_config.Attack.searchHalfAngle, 0, 180);
            UpdateSector(_searchLines, _search, Vector3.zero, forward, facing * Vector3.right,
                -half, half, _config.Attack.searchRange, width);
            UpdateSector(_pitchLines, _pitch, _orientation ? _orientation.position : center, forward, Vector3.down,
                _config.viewConfig.minAimPitch, _config.viewConfig.maxAimPitch, Mathf.Max(1, movement.height * 0.72f), width);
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