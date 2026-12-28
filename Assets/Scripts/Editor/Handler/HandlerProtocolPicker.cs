using System;
using System.Collections.Generic;
using System.Linq;
using Events;
using Framework;
using Network;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using static Editor.HandlerGeneratorWindow;

namespace Editor
{
    /// <summary>
    /// 批量选择 Handler 协议，确认前只在弹窗内保存勾选状态
    /// </summary>
    internal sealed class HandlerProtocolPicker : EditorWindow
    {
        private const string STYLE_PATH = "Assets/Scripts/Editor/Handler/HandlerProtocolPicker.uss";

        private sealed class Option
        {
            public NetEvent id;
            public string title;
            public string message;
            public string route;
            public bool configured;
        }

        private readonly List<Option> _options = new();
        private readonly List<Option> _visible = new();
        private readonly HashSet<NetEvent> _selected = new();
        private Action<IReadOnlyList<NetEvent>> _onAdd;
        private ListView _list;
        private Label _empty;
        private Label _count;
        private Button _select;
        private Button _clear;
        private Button _add;

        /// <summary>
        /// 在屏幕坐标指定的按钮下方打开选择器，提交顺序与协议编号一致
        /// </summary>
        public static void Show(Rect screenRect, HandlerSide side, IReadOnlyList<ProtocolField> protocols,
            Action<IReadOnlyList<NetEvent>> onAdd)
        {
            HandlerProtocolPicker picker = CreateInstance<HandlerProtocolPicker>();
            picker._onAdd = onAdd;
            picker.ReadOptions(side, protocols);
            picker.ShowAsDropDown(screenRect, new Vector2(520, 470));
        }

        private void ReadOptions(HandlerSide side, IReadOnlyList<ProtocolField> protocols)
        {
            if (EditorApplication.isPlaying) NetworkProtocol.Refresh(Global.Get<NetServer>(), Global.Get<NetClient>());
            else NetworkProtocol.Refresh(null, null);
            HashSet<NetEvent> configured = new(protocols.Select(protocol => protocol.eventId));
            foreach (NetEvent id in Enum.GetValues(typeof(NetEvent)))
            {
                if (id == NetEvent.ERROR) continue;
                Option option = new()
                {
                    id = id, title = $"{(ushort)id}   {id}", configured = configured.Contains(id),
                    message = "尚未映射，添加后请选择消息类型", route = "待配置"
                };
                NetworkProtocol protocol = NetworkProtocol.Find(id);
                if (protocol != null)
                {
                    Type type = NetworkProtocolCatalog.Entries.TryGetValue(id, out NetworkProtocolCatalog.Entry entry)
                        && entry.Parser == protocol.Parser ? entry.MessageType : protocol.Parser.ParseFrom(Array.Empty<byte>()).GetType();
                    option.message = type.FullName;
                    string direction = DefaultDirection(protocol, side) switch
                    {
                        ProtocolDirection.Send => "发送",
                        ProtocolDirection.Receive => "接收",
                        _ => "双向"
                    };
                    option.route = $"{direction} · {protocol.Channel}";
                }
                _options.Add(option);
            }
        }

        private void CreateGUI()
        {
            VisualElement root = rootVisualElement;
            // 脚本重载后提交委托已失效，按取消处理。
            if (_onAdd == null)
            {
                root.schedule.Execute(Close);
                return;
            }
            root.AddToClassList("protocol-picker");
            root.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(STYLE_PATH));
            root.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode != KeyCode.Escape) return;
                evt.StopPropagation();
                Close();
            }, TrickleDown.TrickleDown);

            ToolbarSearchField search = new() { name = "search", placeholderText = "搜索事件名、编号或消息类型" };
            search.RegisterValueChangedCallback(evt => Filter(evt.newValue));
            root.Add(search);
            Toolbar tools = new();
            tools.Add(new Label("批量添加协议"));
            tools.Add(new ToolbarSpacer { flex = true });
            _select = new ToolbarButton(() => SelectVisible(true)) { text = "全选当前结果" };
            _clear = new ToolbarButton(() => SelectVisible(false)) { text = "取消全选", tooltip = "仅取消当前搜索结果中的勾选" };
            tools.Add(_select);
            tools.Add(_clear);
            root.Add(tools);

            _list = new ListView(_visible, 44, MakeRow, BindRow)
            {
                selectionType = SelectionType.None,
                showAlternatingRowBackgrounds = AlternatingRowBackground.ContentOnly
            };
            root.Add(_list);
            _empty = new Label("没有匹配的协议") { name = "empty" };
            root.Add(_empty);

            VisualElement footer = new() { name = "footer" };
            _count = new Label();
            footer.Add(_count);
            footer.Add(new Button(Close) { text = "取消" });
            _add = new Button(Submit) { text = "添加" };
            footer.Add(_add);
            root.Add(footer);
            Filter(string.Empty);
            search.schedule.Execute(() => search.Q<TextField>().Focus());
        }

        private VisualElement MakeRow()
        {
            VisualElement row = new();
            row.AddToClassList("option");
            Toggle check = new();
            row.Add(check);
            VisualElement names = new() { name = "names" };
            names.Add(new Label { name = "event" });
            names.Add(new Label { name = "message" });
            row.Add(names);
            row.Add(new Label { name = "route" });
            check.RegisterValueChangedCallback(evt =>
            {
                Option option = (Option)row.userData;
                if (evt.newValue) _selected.Add(option.id);
                else _selected.Remove(option.id);
                row.EnableInClassList("checked", evt.newValue);
                UpdateActions();
            });
            row.RegisterCallback<ClickEvent>(evt =>
            {
                if (evt.target == check || check.Contains((VisualElement)evt.target)) return;
                if (check.enabledSelf) check.value = !check.value;
            });
            return row;
        }

        private void BindRow(VisualElement row, int index)
        {
            Option option = _visible[index];
            row.userData = option;
            row.tooltip = option.title + "\n" + option.message;
            Toggle check = row.Q<Toggle>();
            check.SetEnabled(!option.configured);
            check.SetValueWithoutNotify(_selected.Contains(option.id));
            row.EnableInClassList("checked", check.value);
            row.Q<Label>("event").text = option.title;
            row.Q<Label>("message").text = option.message;
            row.Q<Label>("route").text = option.configured ? "已配置    " + option.route : option.route;
        }

        private void Filter(string value)
        {
            string query = value.Trim();
            bool byId = ushort.TryParse(query, out ushort id);
            _visible.Clear();
            foreach (Option option in _options)
            {
                if (byId ? (ushort)option.id == id : option.title.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                    || option.message.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) _visible.Add(option);
            }
            _empty.style.display = _visible.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _list.style.display = _visible.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            _list.RefreshItems();
            if (_visible.Count > 0) _list.ScrollToItem(0);
            UpdateActions();
        }

        private void SelectVisible(bool select)
        {
            foreach (Option option in _visible)
            {
                if (option.configured) continue;
                if (select) _selected.Add(option.id);
                else _selected.Remove(option.id);
            }
            _list.RefreshItems();
            UpdateActions();
        }

        private void UpdateActions()
        {
            _select.SetEnabled(_visible.Any(option => !option.configured && !_selected.Contains(option.id)));
            _clear.SetEnabled(_visible.Any(option => _selected.Contains(option.id)));
            _count.text = $"共选 {_selected.Count} 条";
            _add.SetEnabled(_selected.Count > 0);
        }

        private void Submit()
        {
            NetEvent[] ids = _selected.OrderBy(id => id).ToArray();
            Action<IReadOnlyList<NetEvent>> onAdd = _onAdd;
            Close();
            onAdd(ids);
        }
    }
}
