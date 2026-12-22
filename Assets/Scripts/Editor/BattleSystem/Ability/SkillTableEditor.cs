using GamePlay.BattleSystem;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Editor
{
    /// <summary>
    /// 只读预览动作表绑定的模型、技能和动作
    /// </summary>
    [CustomEditor(typeof(ActionTable))]
    public sealed class SkillTableEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            ActionTable table = (ActionTable)target;
            SkillLibraryView library = new(readOnly: true);
            ObjectField preview = new("预览模型")
            {
                objectType = typeof(GameObject),
                allowSceneObjects = false,
                bindingPath = nameof(ActionTable.previewPrefab),
                style = { marginTop = 8, marginLeft = 8, marginRight = 8 }
            };
            preview.SetEnabled(false);
            library.Insert(0, preview);
            library.Refresh(table, null, 60);
            library.TrackSerializedObjectValue(serializedObject, _ => library.Refresh(table, null, 60));
            return library;
        }
    }
}
