using System;
using GamePlay.BattleSystem;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Editor
{
    /// <summary>
    /// 实体管理器内的角色创建和模型预览
    /// </summary>
    internal sealed class EntityCreationPanel : IDisposable
    {
        private const float PADDING = 12;
        private const float FORM_HEIGHT = 330;
        private static readonly string[] Types = { "敌人", "玩家" };

        private CharacterCreator _creator;
        private BattlePreviewViewport _preview;
        private GUIStyle _emptyTitle;
        private string _previewError;
        private Bounds _bounds;
        private GameObject _model;
        private string _characterName = string.Empty;
        private string _error;
        private int _characterType;
        private bool _customName;
        private bool _dirty = true;
        private ushort? _resourceId;
        private Vector2 _scroll;

        public void Dispose()
        {
            ReleasePreview();
        }

        public void OnProjectChange()
        {
            ReleasePreview();
            _dirty = true;
        }

        public EntityResConfig Draw(EditorWindow window, EntityTable table, out bool cancelled)
        {
            Vector2 size = window.position.size;
            bool stacked = size.x < 820;
            float formWidth = stacked ? size.x - PADDING * 2 : Mathf.Clamp(size.x * 0.38f, 390, 472);
            float left = size.x - formWidth - PADDING;
            GUI.Label(new Rect(PADDING, 7, size.x - PADDING * 2, 23), "添加实体", EditorStyles.boldLabel);
            EditorGUI.DrawRect(new Rect(0, 35, size.x, 1), new Color(0, 0, 0, 0.35f));

            if (!stacked)
                DrawPreview(window, new Rect(PADDING, 46, left - PADDING * 2, size.y - 46 - PADDING));

            Rect body = new Rect(left, 46, formWidth, size.y - 46 - 94);
            float previewHeight = stacked ? Mathf.Clamp(size.y * 0.32f, 150, 280) : 0;
            float formTop = stacked ? previewHeight + PADDING : 0;
            float contentHeight = formTop + FORM_HEIGHT;
            float contentWidth = formWidth - (contentHeight > body.height ? 18 : 0);
            _scroll = GUI.BeginScrollView(body, _scroll, new Rect(0, 0, contentWidth, contentHeight));
            if (stacked) DrawPreview(window, new Rect(0, 0, contentWidth, previewHeight));
            DrawForm(table, formTop, contentWidth);
            GUI.EndScrollView();

            bool playing = EditorApplication.isPlayingOrWillChangePlaymode;
            string reason = playing ? "请退出播放模式后再创建实体。" : _error;
            EditorGUI.HelpBox(new Rect(left, size.y - 88, formWidth, 41), reason ?? "检查通过，可以创建实体。",
                reason == null || !_model ? MessageType.Info : MessageType.Warning);
            cancelled = GUI.Button(new Rect(left, size.y - 39, 90, 28), "取消");
            using (new EditorGUI.DisabledScope(reason != null))
            {
                if (!GUI.Button(new Rect(left + 96, size.y - 39, formWidth - 96, 28), "创建并加入实体表"))
                    return null;
            }

            try
            {
                return _creator.Create();
            }
            catch (Exception exception)
            {
                _dirty = true;
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("创建失败", exception.Message, "确定");
                return null;
            }
        }

        private void SetModel(GameObject model)
        {
            ReleasePreview();
            _model = model;
            if (!_customName) _characterName = model ? model.name : string.Empty;
            _dirty = true;
        }

        private void ReleasePreview()
        {
            _preview?.Dispose();
            _preview = null;
            _previewError = null;
        }

        private void BuildPreview()
        {
            if (!AssetDatabase.IsMainAsset(_model) || !PrefabUtility.IsPartOfPrefabAsset(_model))
            {
                _previewError = "请选择模型或预制体根资源。";
                return;
            }

            _preview = new BattlePreviewViewport(showAxes: false, studio: true);
            GameObject holder = new GameObject("Character Preview");
            holder.SetActive(false);
            _preview.AddSingleGO(holder);
            GameObject instance = Object.Instantiate(_model, holder.transform);
            instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            instance.transform.localScale = Vector3.one;

            // 只在隔离的预览场景中激活模型，避免预制体脚本参与预览。
            foreach (MonoBehaviour script in instance.GetComponentsInChildren<MonoBehaviour>(true))
                if (script) Object.DestroyImmediate(script);
            foreach (Behaviour behaviour in instance.GetComponentsInChildren<Behaviour>(true))
                if (behaviour) behaviour.enabled = false;
            foreach (SkinnedMeshRenderer renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                renderer.updateWhenOffscreen = true;
            instance.SetActive(true);
            holder.SetActive(true);

            bool visible = false;
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || renderer is not (MeshRenderer or SkinnedMeshRenderer)) continue;
                if (visible) _bounds.Encapsulate(renderer.bounds);
                else _bounds = renderer.bounds;
                visible = true;
            }
            if (!visible)
            {
                ReleasePreview();
                _previewError = "此资源没有可预览的模型。";
                return;
            }

            Vector3 offset = Vector3.down * _bounds.min.y;
            holder.transform.position = offset;
            _bounds.center += offset;
            _preview.Frame(_bounds);
        }

        private void DrawPreview(EditorWindow window, Rect rect)
        {
            Event current = Event.current;
            bool dragging = (current.type == EventType.DragUpdated || current.type == EventType.DragPerform) &&
                rect.Contains(current.mousePosition);
            bool accepted = false;
            if (dragging)
            {
                Object[] objects = DragAndDrop.objectReferences;
                GameObject model = objects.Length == 1 ? objects[0] as GameObject : null;
                accepted = model && AssetDatabase.IsMainAsset(model) && PrefabUtility.IsPartOfPrefabAsset(model);
                DragAndDrop.visualMode = accepted ? DragAndDropVisualMode.Copy : DragAndDropVisualMode.Rejected;
                if (current.type == EventType.DragPerform && accepted)
                {
                    DragAndDrop.AcceptDrag();
                    GUI.FocusControl(null);
                    SetModel(model);
                }
                current.Use();
            }

            EntityTableEditorWindow.DrawBackground(rect, accepted, false);
            GUI.Label(new Rect(rect.x + PADDING, rect.y + 6, rect.width - 84, 20),
                _model ? $"模型预览    ·    {_model.name}" : "模型预览", EditorStyles.boldLabel);
            Rect canvas = new Rect(rect.x + 3, rect.y + 31, rect.width - 6, rect.height - 34);
            if (_model)
            {
                if (_preview == null && _previewError == null)
                {
                    try
                    {
                        BuildPreview();
                    }
                    catch (Exception exception)
                    {
                        ReleasePreview();
                        _previewError = $"无法预览模型。{exception.Message}";
                    }
                }
                if (_previewError != null)
                {
                    EditorGUI.HelpBox(canvas, _previewError, MessageType.Warning);
                    return;
                }
                if (GUI.Button(new Rect(rect.xMax - 63, rect.y + 5, 56, 21), "聚焦")) _preview.Frame(_bounds);
                _preview.Draw(canvas, window);
                return;
            }

            EditorGUI.DrawRect(canvas, EditorGUIUtility.isProSkin
                ? new Color32(45, 45, 45, 255) : new Color32(208, 208, 208, 255));
            Vector2 center = canvas.center;
            Texture icon = EditorGUIUtility.IconContent("PrefabModel Icon").image;
            if (icon) GUI.DrawTexture(new Rect(center.x - 18, center.y - 43, 36, 36), icon, ScaleMode.ScaleToFit);
            _emptyTitle ??= new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(canvas.x, center.y, canvas.width, 21), "从 Project 拖入角色模型或预制体", _emptyTitle);
            GUI.Label(new Rect(canvas.x, center.y + 22, canvas.width, 18),
                "选择带有有效 Avatar 的根资源", EditorStyles.centeredGreyMiniLabel);
        }

        private void DrawForm(EntityTable table, float top, float width)
        {
            DrawGroup(top, 124, "角色信息");
            EditorGUI.BeginChangeCheck();
            _characterType = GUI.Toolbar(Row(top + 30, "角色类型"), _characterType, Types);
            if (EditorGUI.EndChangeCheck()) _dirty = true;

            EditorGUI.BeginChangeCheck();
            _characterName = EditorGUI.TextField(Row(top + 60, "角色名称"), _characterName);
            if (EditorGUI.EndChangeCheck())
            {
                _customName = _characterName.Length > 0;
                _dirty = true;
            }

            EditorGUI.BeginChangeCheck();
            GameObject model = (GameObject)EditorGUI.ObjectField(Row(top + 89, "角色模型"), _model, typeof(GameObject), false);
            if (EditorGUI.EndChangeCheck())
            {
                GUI.FocusControl(null);
                SetModel(model);
            }

            EntityType type = _characterType == 1 ? EntityType.Player : EntityType.Enemy;
            if (_dirty)
            {
                _creator = _model ? new CharacterCreator(table, _model, type, _characterName) : null;
                _error = _creator == null ? "请选择带有有效 Avatar 的模型或预制体。" : _creator.Validate();
                _resourceId = _creator == null ? EntityAssetUtils.FindAvailableId(table, type) : _creator.ResourceId;
                _dirty = false;
            }

            DrawGroup(top + 134, 112, "资源检查");
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUI.ObjectField(Row(top + 162, "Avatar"), _creator?.Avatar, typeof(Avatar), false);
                EditorGUI.ObjectField(Row(top + 187, "角色模板"), _creator?.Template, typeof(GameObject), false);
                EditorGUI.ObjectField(Row(top + 212, "配置模板"), _creator?.Config, typeof(EntityConfig), false);
            }

            DrawGroup(top + 256, 74, "预计创建");
            string name = _creator?.ResourceName ?? $"{type}_{_characterName}";
            if (string.IsNullOrWhiteSpace(_characterName)) name += "〈角色名称〉";
            GUI.Label(Row(top + 279, "资源名"), new GUIContent(name, name), EditorStyles.boldLabel);
            GUI.Label(Row(top + 302, "资源 ID"), _resourceId?.ToString() ?? "无可用 ID", EditorStyles.boldLabel);

            void DrawGroup(float y, float height, string title)
            {
                EntityTableEditorWindow.DrawBackground(new Rect(0, y, width, height), false, false);
                GUI.Label(new Rect(PADDING, y + 5, width - 24, 20), title, EditorStyles.boldLabel);
            }

            Rect Row(float y, string label)
            {
                GUI.Label(new Rect(PADDING, y, 80, 21), label);
                return new Rect(94, y, width - 94 - PADDING, 21);
            }
        }
    }
}
