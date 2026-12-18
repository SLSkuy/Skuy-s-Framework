using GamePlay.BattleSystem;
using UnityEditor;
using UnityEngine;

namespace Editor
{
    /// <summary>允许从武器预制体选择资源地址，仅序列化字符串。</summary>
    [CustomEditor(typeof(WeaponConfig))]
    public sealed class WeaponConfigEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            SerializedProperty type = serializedObject.FindProperty(nameof(WeaponConfig.weaponType));
            EditorGUILayout.PropertyField(type, new GUIContent("武器类型"));
            if (type.intValue == (int)WeaponType.Melee)
            {
                SerializedProperty location = serializedObject.FindProperty(nameof(WeaponConfig.resLocation));
                EditorGUILayout.PropertyField(location, new GUIContent("资源地址", "可填写 YooAsset 地址或预制体资源路径"));
                GameObject prefab = WeaponPreviewUtils.Resolve(location.stringValue, out string warning);
                EditorGUI.BeginChangeCheck();
                GameObject selected = (GameObject)EditorGUILayout.ObjectField("武器预制体", prefab, typeof(GameObject), false);
                if (EditorGUI.EndChangeCheck())
                {
                    string address = selected ? WeaponPreviewUtils.GetLocation(selected) : string.Empty;
                    if (address != null) location.stringValue = address;
                    else EditorUtility.DisplayDialog("无法绑定武器", "请从 Assets/Prefabs/Weapon 中选择已收集的武器预制体。", "确定");
                }
                if (warning != null) EditorGUILayout.HelpBox(warning, MessageType.Warning);
            }
            serializedObject.ApplyModifiedProperties();
        }
    }
}