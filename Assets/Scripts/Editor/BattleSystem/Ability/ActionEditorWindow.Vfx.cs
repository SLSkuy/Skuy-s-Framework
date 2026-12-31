using System.Collections.Generic;
using System.Linq;
using GamePlay.BattleSystem.ActionEffects;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Editor
{
    public partial class ActionEditorWindow
    {
        private readonly Dictionary<PlayVfxEffect, (ActionVfx view, Pose origin)> _vfxViews = new();
        private Button _moveVfx;
        private Button _rotateVfx;
        private PlayVfxEffect _selectedVfx;
        private Tool _vfxTool = Tool.None;
        private int _vfxUndoGroup = -1;

        private void BindVfxTools(VisualElement root)
        {
            _moveVfx = root.Q<Button>("vfx-move");
            _rotateVfx = root.Q<Button>("vfx-rotate");
            _moveVfx.clicked += () => SetVfxTool(Tool.Move);
            _rotateVfx.clicked += () => SetVfxTool(Tool.Rotate);
            _moveVfx.style.display = _rotateVfx.style.display = DisplayStyle.None;
            _selectedVfx = null;
        }

        private void RefreshVfxTools()
        {
            PlayVfxEffect effect = _timeline?.SelectedEffect as PlayVfxEffect;
            if (effect == _selectedVfx) return;
            FinishVfxDrag();
            _selectedVfx = effect;
            _moveVfx.style.display = _rotateVfx.style.display = effect == null ? DisplayStyle.None : DisplayStyle.Flex;
            SetVfxTool(Tool.None);
        }

        private void SetVfxTool(Tool tool)
        {
            _vfxTool = tool;
            _moveVfx.EnableInClassList("se-on", tool == Tool.Move);
            _rotateVfx.EnableInClassList("se-on", tool == Tool.Rotate);
            rootVisualElement.Q("empty-model").style.display = !_model && tool == Tool.None
                ? DisplayStyle.Flex : DisplayStyle.None;
            _monitor.MarkDirtyRepaint();
            if (tool == Tool.None || _selectedVfx == null) return;

            if (!_selectedVfx.isActive || _selectedVfx.effectInterval.IsEmpty ||
                string.IsNullOrEmpty(_selectedVfx.VFXResLocation))
            {
                _status.text = "请启用特效并配置预制体和有效的时间区间";
                return;
            }
            float tick = _selectedVfx.effectInterval.Contains((uint)_tick) ? _tick :
                _selectedVfx.effectInterval.Start + _selectedVfx.effectInterval.Length * 0.5f;
            SetPlayback(tick, false);
            _monitor.parent.Focus();
        }

        private void ClearVfxViews()
        {
            FinishVfxDrag();
            foreach ((ActionVfx view, Pose _) in _vfxViews.Values)
                if (view) DestroyImmediate(view.gameObject);
            _vfxViews.Clear();
        }

        private void PreviewVfx(IEnumerable<ActionEffect> effects)
        {
            foreach (PlayVfxEffect effect in _vfxViews.Keys.Where(e =>
                         !effects.Contains(e) || !e.effectInterval.Contains((uint)_tick)).ToArray())
            {
                DestroyImmediate(_vfxViews[effect].view.gameObject);
                _vfxViews.Remove(effect);
            }

            foreach (PlayVfxEffect effect in effects.OfType<PlayVfxEffect>())
            {
                if (!effect.effectInterval.Contains((uint)_tick)) continue;
                if (!_vfxViews.TryGetValue(effect, out (ActionVfx view, Pose origin) preview))
                {
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ActionClipUtils.VfxPath(effect.VFXResLocation));
                    if (!prefab || !prefab.TryGetComponent(out ActionVfx source) || !source.clip) continue;
                    SamplePreviewPose(effects, effect.effectInterval.Start, out Vector3 position, out Quaternion facing);
                    Pose pose = effect.GetPose(position, facing);
                    ActionVfx view = Instantiate(source, pose.position, pose.rotation);
                    _preview.AddSingleGO(view.gameObject);
                    view.transform.localScale = Vector3.one * effect.scale;
                    view.gameObject.SetActive(true);
                    preview = (view, new Pose(position, facing));
                    _vfxViews.Add(effect, preview);
                }
                preview.view.Sample((_tick - effect.effectInterval.Start) / effect.effectInterval.Length);
            }
        }

        private void DrawVfxHandle(Rect rect)
        {
            Event current = Event.current;
            if (_playing || _vfxTool == Tool.None || _selectedVfx == null || EditorApplication.isPlayingOrWillChangePlaymode ||
                !_vfxViews.TryGetValue(_selectedVfx, out (ActionVfx view, Pose origin) preview)) return;
            if (current.type == EventType.MouseDown && (current.alt || current.button != 0 || !rect.Contains(current.mousePosition))) return;

            Transform target = preview.view.transform;
            Pose pose = new(target.position, target.rotation);
            Camera camera = _preview.Camera;
            Rect previousRect = camera.rect;
            Camera previousCamera = Camera.current;
            // 预览相机仍指向纹理时，Handles 会忽略窗口内的视口偏移。
            RenderTexture texture = camera.targetTexture;
            bool changed;
            try
            {
                if (current.type == EventType.Repaint)
                {
                    camera.targetTexture = null;
                    rect.position += _monitor.worldBound.position;
                }
                Handles.SetCamera(rect, camera);
                EditorGUI.BeginChangeCheck();
                if (_vfxTool == Tool.Move)
                    pose.position = Handles.PositionHandle(pose.position, preview.origin.rotation);
                else
                    pose.rotation = Handles.RotationHandle(pose.rotation, pose.position);
                changed = EditorGUI.EndChangeCheck();
            }
            finally
            {
                camera.targetTexture = texture;
                camera.rect = previousRect;
                Camera.SetupCurrent(previousCamera);
            }

            if (changed)
            {
                if (_vfxUndoGroup < 0)
                {
                    Undo.IncrementCurrentGroup();
                    _vfxUndoGroup = Undo.GetCurrentGroup();
                    Undo.RegisterCompleteObjectUndo(selectedAction, _vfxTool == Tool.Move ? "移动刀光" : "旋转刀光");
                }
                Quaternion inverse = Quaternion.Inverse(preview.origin.rotation);
                if (_vfxTool == Tool.Move)
                    _selectedVfx.localOffset = inverse * (pose.position - preview.origin.position);
                else
                    _selectedVfx.localEuler = (inverse * pose.rotation).eulerAngles;
                target.SetPositionAndRotation(pose.position, pose.rotation);
                EditorUtility.SetDirty(selectedAction);
                UpdateDirty();
                _monitor.MarkDirtyRepaint();
            }
            if (GUIUtility.hotControl == 0 || current.rawType == EventType.MouseUp) FinishVfxDrag();
        }

        private void FinishVfxDrag()
        {
            if (_vfxUndoGroup < 0) return;
            Undo.CollapseUndoOperations(_vfxUndoGroup);
            _vfxUndoGroup = -1;
        }
    }
}