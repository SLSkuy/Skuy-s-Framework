using UnityEditor;
using UnityEngine;
using Utils.DataStruct;

namespace Editor
{
    /// <summary>
    /// 在同一行编辑闭区间的两个端点
    /// </summary>
    [CustomPropertyDrawer(typeof(Interval))]
    [CustomPropertyDrawer(typeof(IntervalInt))]
    [CustomPropertyDrawer(typeof(IntervalUInt))]
    public sealed class IntervalDrawer : PropertyDrawer
    {
        private static readonly GUIContent StartLabel = new GUIContent("Start");
        private static readonly GUIContent EndLabel = new GUIContent("End");

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUIUtility.singleLineHeight;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            using EditorGUI.PropertyScope scope = new EditorGUI.PropertyScope(position, label, property);
            Rect fields = EditorGUI.PrefixLabel(position, GUIUtility.GetControlID(FocusType.Passive), scope.content);
            const float spacing = 6f;
            float width = (fields.width - spacing) * 0.5f;
            Rect startRect = new Rect(fields.x, fields.y, width, fields.height);
            Rect endRect = new Rect(startRect.xMax + spacing, fields.y, width, fields.height);

            using EditorGUI.IndentLevelScope indent = new EditorGUI.IndentLevelScope(-EditorGUI.indentLevel);
            SerializedProperty start = property.FindPropertyRelative("start");
            SerializedProperty end = property.FindPropertyRelative("end");
            Color color = GUI.backgroundColor;
            float labelWidth = EditorGUIUtility.labelWidth;
            try
            {
                if (!start.hasMultipleDifferentValues && !end.hasMultipleDifferentValues)
                {
                    bool valid = start.propertyType == SerializedPropertyType.Float
                        ? start.floatValue <= end.floatValue
                        : start.longValue <= end.longValue;
                    if (!valid)
                        GUI.backgroundColor = new Color(1f, 0.45f, 0.45f);
                }

                EditorGUIUtility.labelWidth = 36f;
                EditorGUI.PropertyField(startRect, start, StartLabel);
                EditorGUI.PropertyField(endRect, end, EndLabel);
            }
            finally
            {
                GUI.backgroundColor = color;
                EditorGUIUtility.labelWidth = labelWidth;
            }
        }
    }
}