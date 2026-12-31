using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Editor
{
    /// <summary>战斗编辑器共用的预览场景、取景和鼠标操作。</summary>
    internal sealed class BattlePreviewViewport : IDisposable
    {
        private const int Y_AXIS_EXTENT = 10;
        private const float GRID_WIDTH = 0.008f;
        private const float AXIS_WIDTH = GRID_WIDTH * 2.5f;
        private readonly PreviewRenderUtility _preview = new();
        private readonly LineRenderer[] _axes = new LineRenderer[3];
        private readonly bool[] _axisVisible = new bool[3];
        private readonly List<Rect> _tickRects = new();
        private readonly List<Material> _materials = new();
        private readonly Vector2 _initialAngles;
        private readonly int _gridExtent;
        private Vector3 _viewPivot = Vector3.up;
        private Vector2 _viewAngles;
        private float _viewDistance = 7.5f;
        private int _viewButton;

        #region 属性
        public Camera Camera => _preview.camera;
        public float ViewHeight => 2 * _viewDistance * Mathf.Tan(_preview.camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        #endregion

        public BattlePreviewViewport(bool showAxes = true, bool studio = false, int gridExtent = 10)
        {
            _gridExtent = gridExtent;
            _initialAngles = studio ? new Vector2(13, 146) : new Vector2(15, 146);
            _viewAngles = _initialAngles;
            _preview.camera.fieldOfView = 35;
            _preview.camera.nearClipPlane = 0.01f;
            _preview.camera.farClipPlane = 1000;
            _preview.camera.useOcclusionCulling = false;
            _preview.lights[0].intensity = 1.2f;
            _preview.lights[0].transform.rotation = Quaternion.Euler(40, 30, 0);
            CreateEnvironment(showAxes, studio);
        }

        public void AddSingleGO(GameObject instance)
        {
            _preview.AddSingleGO(instance);
        }

        public void Frame(Bounds bounds)
        {
            _viewPivot = bounds.center;
            _viewAngles = _initialAngles;
            float halfFov = _preview.camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
            _viewDistance = Mathf.Max(1, bounds.extents.magnitude * 1.3f / Mathf.Sin(halfFov));
        }

        public void SetAxisVisible(int axis, bool visible)
        {
            _axisVisible[axis] = visible;
            LineRenderer line = _axes[axis];
            if (axis == 1)
                line.enabled = visible;
            else
                line.startWidth = line.endWidth = visible ? AXIS_WIDTH : GRID_WIDTH;
        }

        public void Draw(Rect rect, EditorWindow window, IReadOnlyList<Vector3> pointMarkers = null)
        {
            HandleInput(rect, window);
            if (Event.current.type != EventType.Repaint || rect.width <= 0 || rect.height <= 0)
                return;

            _preview.BeginPreview(rect, GUIStyle.none);
            Quaternion rotation = Quaternion.Euler(_viewAngles.x, _viewAngles.y, 0);
            _preview.camera.transform.SetPositionAndRotation(_viewPivot - rotation * Vector3.forward * _viewDistance, rotation);
            _preview.Render(true);
            GUI.DrawTexture(rect, _preview.EndPreview(), ScaleMode.StretchToFill, false);

            if (_axisVisible[0] || _axisVisible[1] || _axisVisible[2])
                DrawAxisTicks(rect);

            if (pointMarkers == null || pointMarkers.Count == 0) return;
            GUI.BeginClip(rect);
            foreach (Vector3 point in pointMarkers)
            {
                Vector3 viewportPoint = _preview.camera.WorldToViewportPoint(point);
                if (viewportPoint.z < _preview.camera.nearClipPlane) continue;

                const float markerSize = 5f;
                float x = viewportPoint.x * rect.width;
                float y = (1f - viewportPoint.y) * rect.height;
                EditorGUI.DrawRect(new Rect(x - markerSize * 0.5f, y - markerSize * 0.5f, markerSize, markerSize),
                    Color.yellow);
            }
            GUI.EndClip();
        }

        public void Dispose()
        {
            _preview.Cleanup();
            foreach (Material material in _materials)
                UnityEngine.Object.DestroyImmediate(material);
            _materials.Clear();
        }

        public LineRenderer CreateLine(Transform parent, string name, Color color, float width)
        {
            var instance = new GameObject(name);
            instance.transform.SetParent(parent, false);
            var line = instance.AddComponent<LineRenderer>();
            line.sharedMaterial = CreateMaterial("Universal Render Pipeline/Unlit", color);
            line.positionCount = 0;
            line.startWidth = line.endWidth = width;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private void DrawAxisTicks(Rect rect)
        {
            _tickRects.Clear();
            DrawTick(Vector3.zero, 0);
            int maxExtent = Mathf.Max(_gridExtent, Y_AXIS_EXTENT);
            for (int distance = 1; distance <= maxExtent; distance++)
            {
                for (int axis = 0; axis < 3; axis++)
                {
                    int extent = axis == 1 ? Y_AXIS_EXTENT : _gridExtent;
                    if (!_axisVisible[axis] || distance > extent) continue;
                    Vector3 point = Vector3.zero;
                    point[axis] = distance;
                    DrawTick(point, distance);
                    DrawTick(-point, -distance);
                }
            }

            void DrawTick(Vector3 point, int value)
            {
                Vector3 projected = _preview.camera.WorldToViewportPoint(point);
                if (projected.z < _preview.camera.nearClipPlane) return;

                float x = rect.x + projected.x * rect.width;
                float y = rect.y + (1f - projected.y) * rect.height;
                if (!rect.Contains(new Vector2(x, y))) return;
                Rect label = point.y != 0 || value == 0 && _axisVisible[1]
                    ? new Rect(x + 3, y - 8, 24, 16)
                    : new Rect(x - 12, y + 2, 24, 16);
                if (!rect.Contains(label.min) || !rect.Contains(label.max)) return;
                foreach (Rect other in _tickRects)
                {
                    if (other.Overlaps(label)) return;
                }

                _tickRects.Add(label);
                EditorGUI.DrawRect(new Rect(x - 1.5f, y - 1.5f, 3, 3), EditorStyles.miniLabel.normal.textColor);
                GUI.Label(label, value.ToString(), EditorStyles.centeredGreyMiniLabel);
            }
        }

        private void CreateEnvironment(bool showAxes, bool studio)
        {
            if (studio)
            {
                _preview.camera.clearFlags = CameraClearFlags.SolidColor;
                _preview.camera.backgroundColor = EditorGUIUtility.isProSkin
                    ? new Color32(48, 48, 48, 255) : new Color32(192, 192, 192, 255);
            }
            else
            {
                _preview.camera.gameObject.AddComponent<Skybox>().material = CreateMaterial("Skybox/Procedural");
                _preview.camera.clearFlags = CameraClearFlags.Skybox;
            }
            var grid = new GameObject("Preview Coordinates");
            AddSingleGO(grid);
            Color tint = Color.gray;
            if (studio)
                tint = EditorGUIUtility.isProSkin ? new Color32(77, 77, 77, 255) : new Color32(150, 150, 150, 255);
            Vector3 x = Vector3.right * _gridExtent;
            Vector3 y = Vector3.up * Y_AXIS_EXTENT;
            Vector3 z = Vector3.forward * _gridExtent;
            for (int i = -_gridExtent; i <= _gridExtent; i++)
            {
                if (i == 0 && showAxes)
                    continue;
                CreateGridLine(grid.transform, Vector3.right * i - z, Vector3.right * i + z, tint, GRID_WIDTH);
                CreateGridLine(grid.transform, Vector3.forward * i - x, Vector3.forward * i + x, tint, GRID_WIDTH);
            }

            if (!showAxes)
                return;

            _axes[0] = CreateGridLine(grid.transform, -x, x, tint, AXIS_WIDTH);
            _axes[1] = CreateGridLine(grid.transform, -y, y, tint, AXIS_WIDTH);
            _axes[2] = CreateGridLine(grid.transform, -z, z, tint, AXIS_WIDTH);
            Array.Fill(_axisVisible, true);
        }

        private LineRenderer CreateGridLine(Transform grid, Vector3 start, Vector3 end, Color color, float width)
        {
            LineRenderer line = CreateLine(grid, "Grid Line", color, width);
            line.positionCount = 2;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            return line;
        }

        private Material CreateMaterial(string shaderName, Color? color = null)
        {
            var material = new Material(Shader.Find(shaderName)) { hideFlags = HideFlags.HideAndDontSave };
            if (color.HasValue)
                material.SetColor("_BaseColor", color.Value);
            _materials.Add(material);
            return material;
        }

        private void HandleInput(Rect rect, EditorWindow window)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive);
            Event current = Event.current;
            EventType eventType = current.GetTypeForControl(control);
            if (eventType == EventType.MouseDown && rect.Contains(current.mousePosition) &&
                (current.button == 1 || current.button == 2 || (current.button == 0 && current.alt)))
            {
                GUIUtility.hotControl = control;
                _viewButton = current.button;
                current.Use();
            }
            else if (eventType == EventType.MouseDrag && GUIUtility.hotControl == control)
            {
                Quaternion rotation = Quaternion.Euler(_viewAngles.x, _viewAngles.y, 0);
                if (_viewButton == 2)
                {
                    float scale = ViewHeight / Mathf.Max(1, rect.height);
                    _viewPivot += rotation * new Vector3(-current.delta.x, current.delta.y, 0) * scale;
                }
                else if (_viewButton == 1 && current.alt)
                    _viewDistance = Mathf.Clamp(_viewDistance * Mathf.Exp(current.delta.x * 0.01f), 0.05f, 500);
                else
                {
                    Vector3 position = _viewPivot - rotation * Vector3.forward * _viewDistance;
                    _viewAngles += new Vector2(current.delta.y, current.delta.x) * 0.4f;
                    _viewAngles.x = Mathf.Clamp(_viewAngles.x, -89, 89);
                    if (_viewButton == 1)
                        _viewPivot = position + Quaternion.Euler(_viewAngles.x, _viewAngles.y, 0) * Vector3.forward * _viewDistance;
                }
                current.Use();
                window.Repaint();
            }
            else if (eventType == EventType.MouseUp && GUIUtility.hotControl == control)
            {
                GUIUtility.hotControl = 0;
                current.Use();
            }
            else if (eventType == EventType.ScrollWheel && rect.Contains(current.mousePosition))
            {
                _viewDistance = Mathf.Clamp(_viewDistance * Mathf.Exp(current.delta.y * 0.08f), 0.05f, 500);
                current.Use();
                window.Repaint();
            }
        }
    }
}
