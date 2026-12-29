using GamePlay.BattleSystem;
using UnityEditor;
using UnityEngine.UIElements;

namespace Editor
{
    /// <summary>
    /// 使用与时间轴相同的分页属性面板编辑配置资产
    /// </summary>
    [CustomEditor(typeof(ActionConfig), true)]
    internal sealed class ActionConfigEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            ActionConfig action = (ActionConfig)target;
            ActionDetailsView view = new();
            view.AddToClassList("sd-inspector");
            view.BindAction(action, null);
            Button open = new(() => ActionEditorWindow.Open(action)) { text = "打开动作时间轴" };
            open.AddToClassList("sd-open");
            view.Insert(1, open);
            return view;
        }
    }
}