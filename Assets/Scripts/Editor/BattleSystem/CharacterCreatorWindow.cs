using System;
using UnityEditor;
using UnityEngine;

namespace Editor
{
    public class CharacterCreatorWindow : EditorWindow
    {
        [SerializeField] private GameObject model;
        [SerializeField] private int characterType;
        private CharacterCreator _creator;

        [MenuItem("Tools/BattleSystem/角色创建工具")]
        private static void Open()
        {
            GetWindow<CharacterCreatorWindow>("角色创建工具").minSize = new Vector2(360, 215);
        }

        private void OnProjectChange()
        {
            _creator = null;
        }

        private void OnGUI()
        {
            EditorGUI.BeginChangeCheck();
            model = (GameObject)EditorGUILayout.ObjectField("角色模型", model, typeof(GameObject), false);
            characterType = GUILayout.Toolbar(characterType, new[] { "敌人", "玩家" });
            if (EditorGUI.EndChangeCheck()) _creator = null;
            if (!model)
            {
                EditorGUILayout.HelpBox("拖入带 Avatar 的模型或模型预制体。", MessageType.Info);
                return;
            }

            CharacterCreator creator = _creator ??= new CharacterCreator(model, characterType == 1);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("角色名称", model.name);
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField("Avatar", creator.Avatar, typeof(Avatar), false);
                EditorGUILayout.ObjectField("角色模板", creator.Template, typeof(GameObject), false);
                EditorGUILayout.ObjectField("配置模板", creator.Config, typeof(GamePlay.BattleSystem.EntityConfig), false);
            }

            string error = creator.Validate();
            if (error != null)
            {
                EditorGUILayout.HelpBox(error, MessageType.Error);
                return;
            }

            if (!GUILayout.Button("创建角色", GUILayout.Height(30))) return;
            try
            {
                GameObject prefab = creator.Create();
                Selection.activeObject = prefab;
                EditorGUIUtility.PingObject(prefab);
                model = null;
                _creator = null;
                ShowNotification(new GUIContent($"已创建 {prefab.name}"));
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("创建失败", exception.Message, "确定");
            }
        }
    }
}
