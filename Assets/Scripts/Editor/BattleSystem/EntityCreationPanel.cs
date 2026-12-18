using System;
using GamePlay.BattleSystem;
using UnityEditor;
using UnityEngine;

namespace Editor
{
    /// <summary>
    /// 实体管理器内的角色创建和模型预览
    /// </summary>
    internal sealed class EntityCreationPanel : IDisposable
    {
        private static readonly string[] Types = { "敌人", "玩家" };
        private CharacterCreator _creator;
        private UnityEditor.Editor _preview;
        private GameObject _model;
        private int _characterType;
        private string _characterName;

        public void Dispose()
        {
            UnityEngine.Object.DestroyImmediate(_preview);
        }

        public void OnProjectChange()
        {
            _creator = null;
        }

        public EntityResConfig Draw(EntityTable table)
        {
            EditorGUI.BeginChangeCheck();
            _model = (GameObject)EditorGUILayout.ObjectField("角色模型", _model, typeof(GameObject), false);
            if (EditorGUI.EndChangeCheck())
            {
                UnityEngine.Object.DestroyImmediate(_preview);
                _characterName = _model ? _model.name : string.Empty;
                _creator = null;
                GUI.FocusControl(null);
            }
            EditorGUI.BeginChangeCheck();
            _characterType = GUILayout.Toolbar(_characterType, Types);
            if (EditorGUI.EndChangeCheck()) _creator = null;
            if (!_model)
            {
                EditorGUILayout.HelpBox("拖入带 Avatar 的模型或模型预制体。", MessageType.Info);
                return null;
            }

            EditorGUILayout.Space();
            Rect rect = GUILayoutUtility.GetRect(100, 150, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            UnityEditor.Editor.CreateCachedEditor(_model, null, ref _preview);
            _preview.OnInteractivePreviewGUI(rect, EditorStyles.helpBox);
            EditorGUILayout.Space();
            EditorGUI.BeginChangeCheck();
            _characterName = EditorGUILayout.TextField("角色名称", _characterName);
            if (EditorGUI.EndChangeCheck()) _creator = null;
            CharacterCreator creator = _creator ??= new CharacterCreator(table, _model,
                _characterType == 1 ? EntityType.Player : EntityType.Enemy, _characterName);
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField("Avatar", creator.Avatar, typeof(Avatar), false);
                EditorGUILayout.ObjectField("角色模板", creator.Template, typeof(GameObject), false);
                EditorGUILayout.ObjectField("配置模板", creator.Config, typeof(EntityConfig), false);
            }

            string error = creator.Validate();
            if (error != null)
            {
                EditorGUILayout.HelpBox(error, MessageType.Error);
                return null;
            }

            EditorGUILayout.LabelField("资源 ID", $"{creator.ResourceId}    {creator.ResourceName}", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (!GUILayout.Button("创建并加入实体表", GUILayout.Height(30))) return null;
            }

            try
            {
                return creator.Create();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("创建失败", exception.Message, "确定");
                return null;
            }
        }
    }
}