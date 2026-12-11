using GamePlay.BattleSystem;
using UnityEditor;
using UnityEngine;

namespace Editor
{
    [CustomEditor(typeof(SkillConfig))]
    internal sealed class SkillConfigEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var skill = (SkillConfig)target;
            EditorGUILayout.LabelField("技能 ID", skill.skillId.ToString());
            EditorGUILayout.LabelField("名称", skill.skillName);
            serializedObject.Update();
            EditorGUI.BeginChangeCheck();
            DrawPropertiesExcluding(serializedObject, "m_Script", nameof(SkillConfig.skillId), nameof(SkillConfig.skillName));
            if (EditorGUI.EndChangeCheck())
                SkillAssetUtils.ApplyEffectProperties(serializedObject);

            EditorGUILayout.Space();
            if (GUILayout.Button("打开技能编辑器")) SkillEditorWindow.Open(skill);
        }

    }
}
