using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Events;
using Framework;
using Google.Protobuf;
using Network;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using Issue = Editor.HandlerConfigurationValidator.Issue;

namespace Editor
{
    /// <summary>
    /// 按项目 Handler 结构生成网络消息收发与事件适配代码。
    /// </summary>
    // 静态数据仅包含只读的协议名，跨播放阶段保留。
    [NoAutoStaticsCleanup]
    public sealed class HandlerGeneratorWindow : EditorWindow
    {
        internal enum HandlerSide { Client, Server, RoomPlayer }
        internal enum ProtocolDirection { Receive, Send, Both }

        [Serializable]
        internal class ProtocolField
        {
            public NetEvent eventId;
            public string messageType = "";
            public string memberName = "";
            public ProtocolDirection direction;
            public bool directionOverridden;
            public bool reliable = true;
        }

        [SerializeField] private string className = "FeatureClientHandler";
        [SerializeField] private string namespaceName = "GamePlay";
        [SerializeField] private string outputPath = "Assets/Scripts/GamePlay/Handler";
        [SerializeField] private HandlerSide side;
        [SerializeField] private List<ProtocolField> protocols = new();
        [SerializeField] private int selectedIndex;
        [SerializeField] private string searchText = "";
        [SerializeField] private bool problemsOnly;
        [SerializeField] private Page page;

        private enum Page { List, Details, Preview }
        private const string STYLE_PATH = "Assets/Scripts/Editor/Handler/HandlerGeneratorWindow.uss";
        private readonly List<int> _visible = new();
        private List<Issue> _issues;
        private IReadOnlyList<NetworkProtocol> _known;
        private VisualElement _library, _details, _preview, _form;
        private ToolbarToggle _listTab, _detailsTab, _previewTab;
        private ToolbarSearchField _search;
        private Toggle _problems;
        private ListView _list;
        private Label _count, _empty, _noSelection, _detailsTitle, _members, _target, _code;
        private HelpBox _rowError;
        private Button _add, _event, _message, _jump, _generate;
        private DropdownField _direction, _channel;
        private TextField _member;
        private string _lastResult = "";

        private ProtocolDropdown _protocolDropdown;
        private Type[] _messageTypes;
        private string[] _messageLabels;
        private Dictionary<string, Type> _messageLookup;
        private readonly Dictionary<MessageParser, Type> _activeTypes = new();
        private static readonly string[] EventNames = Enum.GetNames(typeof(NetEvent)).Where(name => name != nameof(NetEvent.ERROR)).ToArray();
        #region 属性
        private ProtocolField Selected => selectedIndex >= 0 && selectedIndex < protocols.Count ? protocols[selectedIndex] : null;
        #endregion

        [MenuItem("Tools/Framework/Handler代码生成器 " + EditorShortcuts.HANDLER_GENERATOR)]
        public static void ShowWindow()
        {
            GetWindow<HandlerGeneratorWindow>("Handler 生成器").minSize = new Vector2(420f, 480f);
        }

        private void OnEnable()
        {
            minSize = new Vector2(420f, 480f);
            RefreshMessageTypes();
        }

        private void RefreshMessageTypes()
        {
            _messageTypes = NetworkProtocolCatalog.MessageTypes;
            _messageLookup = _messageTypes.ToDictionary(type => type.FullName, type => type);
            _messageLabels = new[] { "选择协议名称…" }.Concat(_messageTypes.Select(type => type.FullName)).ToArray();
        }

        private static void SelectMessage(ProtocolField protocol, Type type)
        {
            protocol.messageType = type?.FullName ?? "";
            protocol.memberName = type?.Name.Replace("_", "") ?? "";
        }

        private void SelectEvent(ProtocolField protocol, NetEvent id)
        {
            if (protocol.eventId != id) protocol.directionOverridden = false;
            protocol.eventId = id;
            NetworkProtocol entry = FindProtocol(id);
            SelectMessage(protocol, GetMessageType(entry));
            if (entry == null) return;
            if (!protocol.directionOverridden) protocol.direction = DefaultDirection(entry, side);
            protocol.reliable = entry.Channel == TransportType.TCP;
        }

        internal static ProtocolDirection DefaultDirection(NetworkProtocol entry, HandlerSide handlerSide)
        {
            bool server = handlerSide != HandlerSide.Client;
            bool sends = entry.CanSend(server);
            bool receives = entry.CanSend(!server);
            if (entry.IsHandshake && NetworkProtocolCatalog.Entries.TryGetValue(entry.Id, out NetworkProtocolCatalog.Entry declared))
            {
                sends = server ? declared.ServerSends : declared.ClientSends;
                receives = server ? declared.ClientSends : declared.ServerSends;
            }
            return sends && receives ? ProtocolDirection.Both : sends ? ProtocolDirection.Send : ProtocolDirection.Receive;
        }

        private void ChangeSide(HandlerSide nextSide)
        {
            foreach (ProtocolField protocol in protocols)
            {
                if (protocol.directionOverridden) continue;
                NetworkProtocol entry = FindProtocol(protocol.eventId);
                if (entry == null) continue;
                // 旧窗口保存的行没有手调标记，在首次切端前识别并记住自定义方向。
                if (protocol.direction != DefaultDirection(entry, side)) protocol.directionOverridden = true;
                else protocol.direction = DefaultDirection(entry, nextSide);
            }
            side = nextSide;
        }

        private static NetworkProtocol FindProtocol(NetEvent id)
        {
            if (EditorApplication.isPlaying) NetworkProtocol.Refresh(Global.Get<NetServer>(), Global.Get<NetClient>());
            else NetworkProtocol.Refresh(null, null);
            return NetworkProtocol.Find(id);
        }

        private Type GetMessageType(NetworkProtocol protocol)
        {
            if (protocol == null) return null;
            MessageParser parser = protocol.Parser;
            if (!_activeTypes.TryGetValue(parser, out Type type))
                _activeTypes[parser] = type = parser.ParseFrom(Array.Empty<byte>()).GetType();
            return type;
        }

        private void CreateGUI()
        {
            VisualElement root = rootVisualElement;
            root.Clear();
#if UNITY_EDITOR_WIN
            FontAsset chinese = Array.Find(Resources.FindObjectsOfTypeAll<FontAsset>(), font => font.name == "Microsoft YaHei SDF");
            if (chinese) root.style.unityFontDefinition = FontDefinition.FromSDFFont(chinese);
#endif
            root.AddToClassList("handler");
            root.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(STYLE_PATH));
            BuildConfiguration(root);
            Toolbar tabs = new() { name = "navigation" };
            _listTab = AddTab(tabs, "协议清单", Page.List);
            _detailsTab = AddTab(tabs, "编辑协议", Page.Details);
            _previewTab = AddTab(tabs, "代码预览", Page.Preview);
            root.Add(tabs);

            VisualElement workspace = new() { name = "workspace" };
            root.Add(workspace);
            workspace.Add(_library = BuildLibrary());
            workspace.Add(_details = BuildDetails());
            workspace.Add(_preview = BuildPreview());
            BuildFooter(root);
            root.UnregisterCallback<GeometryChangedEvent>(OnResize);
            root.RegisterCallback<GeometryChangedEvent>(OnResize);
            Layout(position.width);
            Refresh();
            workspace.schedule.Execute(() =>
            {
                if (EditorApplication.isPlaying)
                {
                    NetworkProtocol.Refresh(Global.Get<NetServer>(), Global.Get<NetClient>());
                    if (!ReferenceEquals(_known, NetworkProtocol.All)) Refresh();
                }
                UpdateFooter();
            }).Every(500);
        }

        private void BuildConfiguration(VisualElement root)
        {
            VisualElement config = new() { name = "config" };
            root.Add(config);
            VisualElement names = new() { name = "names" };
            config.Add(names);
            DropdownField handlerSide = new("处理端", new List<string> { "客户端", "服务端", "房间服务端" },
                Enum.IsDefined(typeof(HandlerSide), side) ? (int)side : -1) { name = "side" };
            handlerSide.RegisterValueChangedCallback(_ =>
            {
                ChangeSide((HandlerSide)handlerSide.index);
                Refresh();
            });
            names.Add(handlerSide);
            TextField type = new("类名") { name = "className", value = className };
            type.RegisterValueChangedCallback(evt => { className = evt.newValue; Refresh(); });
            names.Add(type);
            TextField space = new("命名空间") { name = "namespaceName", value = namespaceName };
            space.RegisterValueChangedCallback(evt => { namespaceName = evt.newValue; Refresh(); });
            names.Add(space);
            VisualElement path = new() { name = "path" };
            config.Add(path);
            TextField directory = new("输出目录") { name = "outputPath", value = outputPath };
            directory.RegisterValueChangedCallback(evt => { outputPath = evt.newValue; Refresh(); });
            path.Add(directory);
            path.Add(new Button(() =>
            {
                string selected = EditorUtility.OpenFolderPanel("选择 Handler 输出目录", Application.dataPath, "");
                if (string.IsNullOrEmpty(selected)) return;
                string relative = FileUtil.GetProjectRelativePath(selected);
                if (relative.StartsWith("Assets/", StringComparison.Ordinal)) directory.value = relative;
                else EditorUtility.DisplayDialog("输出目录", "请选择当前项目 Assets 内的子目录。", "确定");
            }) { text = "浏览…" });
        }

        private ToolbarToggle AddTab(Toolbar toolbar, string text, Page target)
        {
            ToolbarToggle tab = new() { text = text };
            tab.RegisterValueChangedCallback(_ => ShowPage(target));
            toolbar.Add(tab);
            return tab;
        }

        private void ShowPage(Page target)
        {
            page = target;
            Layout(rootVisualElement.contentRect.width);
        }

        private void OnResize(GeometryChangedEvent evt) => Layout(evt.newRect.width);

        private void Layout(float width)
        {
            bool narrow = width < 720;
            bool wide = width >= 1180;
            rootVisualElement.EnableInClassList("compact", narrow);
            rootVisualElement.EnableInClassList("wide", wide);
            _listTab.style.display = narrow ? DisplayStyle.Flex : DisplayStyle.None;
            _listTab.SetValueWithoutNotify(page == Page.List);
            _detailsTab.SetValueWithoutNotify(page == Page.Details || (!narrow && page == Page.List));
            _previewTab.SetValueWithoutNotify(page == Page.Preview);
            _library.style.display = !narrow || page == Page.List ? DisplayStyle.Flex : DisplayStyle.None;
            _details.style.display = wide || page == Page.Details || (!narrow && page == Page.List) ? DisplayStyle.Flex : DisplayStyle.None;
            _preview.style.display = wide || page == Page.Preview ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private VisualElement BuildLibrary()
        {
            VisualElement panel = new() { name = "library" };
            VisualElement title = new() { name = "list-title" };
            title.Add(_count = new Label());
            title.Add(new Button(() =>
            {
                NetworkProtocolCatalog.Refresh();
                RefreshMessageTypes();
                Refresh();
            }) { text = "刷新", tooltip = "重新扫描协议绑定和消息类型" });
            _add = new Button(OpenPicker) { text = "添加协议…", name = "protocols" };
            title.Add(_add);
            panel.Add(title);
            VisualElement filters = new() { name = "filters" };
            _search = new ToolbarSearchField { value = searchText, placeholderText = "搜索事件、类型或成员名" };
            _search.RegisterValueChangedCallback(evt => { searchText = evt.newValue; RefreshList(); });
            _problems = new Toggle("只看问题") { value = problemsOnly };
            _problems.RegisterValueChangedCallback(evt => { problemsOnly = evt.newValue; RefreshList(); });
            filters.Add(_search);
            filters.Add(_problems);
            panel.Add(filters);
            _list = new ListView(_visible, 54, MakeRow, BindRow) { selectionType = SelectionType.Single };
            _list.selectionChanged += _ =>
            {
                if (_list.selectedIndex < 0 || _list.selectedIndex >= _visible.Count) return;
                selectedIndex = _visible[_list.selectedIndex];
                RefreshDetails();
            };
            _list.itemsChosen += _ => ShowPage(Page.Details);
            panel.Add(_list);
            panel.Add(_empty = new Label { name = "empty" });
            return panel;
        }

        private static VisualElement MakeRow()
        {
            VisualElement row = new();
            row.AddToClassList("protocol-row");
            VisualElement heading = new();
            heading.Add(new Image { image = EditorGUIUtility.IconContent("console.erroricon.sml").image });
            heading.Add(new Label());
            row.Add(heading);
            VisualElement summary = new();
            Label type = new();
            type.AddToClassList("protocol-type");
            summary.Add(type);
            Label route = new();
            route.AddToClassList("protocol-route");
            summary.Add(route);
            row.Add(summary);
            return row;
        }

        private void BindRow(VisualElement row, int visibleIndex)
        {
            int index = _visible[visibleIndex];
            ProtocolField item = protocols[index];
            string error = _issues.FirstOrDefault(issue => issue.Index == index).Message;
            row.EnableInClassList("invalid", error != null);
            row[0][0].style.display = error == null ? DisplayStyle.None : DisplayStyle.Flex;
            ((Label)row[0][1]).text = item.eventId.ToString();
            ((Label)row[1][0]).text = string.IsNullOrEmpty(item.messageType) ? "待选消息类型" : item.messageType;
            string direction = item.direction == ProtocolDirection.Both ? "双向" : Sends(item) ? "发送" : "接收";
            string channel = Sends(item) ? item.reliable ? "TCP" : "KCP" : NetworkProtocol.Find(item.eventId)?.Channel.ToString();
            ((Label)row[1][1]).text = channel == null ? direction : $"{direction} · {channel}";
            row.tooltip = error ?? $"{item.eventId}\n{item.messageType}\n{item.memberName}";
        }

        private VisualElement BuildDetails()
        {
            ScrollView panel = new() { name = "details" };
            panel.Add(_noSelection = new Label("请从协议清单中选择一条协议") { name = "no-selection" });
            panel.Add(_form = new VisualElement { name = "form" });
            _form.Add(_detailsTitle = new Label("协议详情") { name = "detail-title" });
            _form.Add(_rowError = new HelpBox("", HelpBoxMessageType.Error));
            _form.Add(new Label("协议事件 · NetEvent"));
            _event = new Button(() => OpenDropdown(_event, "选择协议事件", EventNames, index =>
            {
                SelectEvent(Selected, Enum.Parse<NetEvent>(EventNames[index]));
                Refresh();
            })) { name = "eventId" };
            _form.Add(_event);
            _form.Add(new Label("消息类型 · Protobuf"));
            _message = new Button(() => OpenDropdown(_message, "选择消息类型", _messageLabels, index =>
            {
                SelectMessage(Selected, index == 0 ? null : _messageTypes[index - 1]);
                Refresh();
            })) { name = "messageType" };
            _form.Add(_message);
            _direction = new DropdownField("方向", new List<string> { "接收", "发送", "接收与发送" }, 0) { name = "direction" };
            _direction.RegisterValueChangedCallback(_ =>
            {
                Selected.direction = (ProtocolDirection)_direction.index;
                Selected.directionOverridden = true;
                Refresh();
            });
            _form.Add(_direction);
            _channel = new DropdownField("发送通道", new List<string> { "TCP · 可靠发送", "KCP · 快速发送" }, 0);
            _channel.RegisterValueChangedCallback(_ => { Selected.reliable = _channel.index == 0; Refresh(); });
            _form.Add(_channel);
            _member = new TextField("成员名") { name = "memberName" };
            _member.RegisterValueChangedCallback(evt => { Selected.memberName = evt.newValue; Refresh(); });
            _form.Add(_member);
            _form.Add(new Label("生成成员"));
            _form.Add(_members = new Label { name = "members" });
            _form.Add(new Button(() =>
            {
                protocols.RemoveAt(selectedIndex);
                selectedIndex = Math.Min(selectedIndex, protocols.Count - 1);
                Refresh();
                if (Selected == null) ShowPage(Page.List);
            }) { text = "移除此协议", name = "remove" });
            return panel;
        }

        private void OpenDropdown(Button button, string title, string[] labels, Action<int> select)
        {
            _protocolDropdown = new ProtocolDropdown(title, labels, select);
            // AdvancedDropdown 接收 IMGUI 坐标，窗口位置和 UI Toolkit 边界先合并为屏幕坐标。
            Rect anchor = button.worldBound;
            anchor.position = GUIUtility.ScreenToGUIPoint(position.position + anchor.position);
            _protocolDropdown.Show(anchor);
        }

        private void OpenPicker()
        {
            Rect anchor = _add.worldBound;
            anchor.position += position.position;
            HandlerProtocolPicker.Show(anchor, side, protocols, AddProtocols);
        }

        private void AddProtocols(IReadOnlyList<NetEvent> events)
        {
            HashSet<NetEvent> existing = new(protocols.Select(item => item.eventId));
            int first = protocols.Count;
            foreach (NetEvent id in events)
            {
                if (id == NetEvent.ERROR || !existing.Add(id)) continue;
                ProtocolField item = new();
                SelectEvent(item, id);
                protocols.Add(item);
            }
            if (first == protocols.Count) return;
            selectedIndex = first;
            ClearFilters();
            Refresh();
            ShowPage(Page.Details);
            _list.ScrollToItem(first);
        }

        private void ClearFilters()
        {
            _search.SetValueWithoutNotify(searchText = "");
            _problems.SetValueWithoutNotify(problemsOnly = false);
        }

        private VisualElement BuildPreview()
        {
            VisualElement panel = new() { name = "preview" };
            panel.Add(new Label("代码预览") { name = "preview-title" });
            ScrollView scroll = new(ScrollViewMode.VerticalAndHorizontal);
            _code = new Label { name = "code", focusable = true, enableRichText = false };
            Font mono = EditorGUIUtility.Load("Fonts/RobotoMono/RobotoMono-Regular.ttf") as Font;
            if (mono) _code.style.unityFontDefinition = FontDefinition.FromFont(mono);
            _code.selection.isSelectable = true;
            scroll.Add(_code);
            panel.Add(scroll);
            return panel;
        }

        private void BuildFooter(VisualElement root)
        {
            VisualElement footer = new() { name = "footer" };
            footer.Add(_target = new Label { name = "target" });
            _jump = new Button(JumpToIssue) { name = "jump" };
            footer.Add(_jump);
            VisualElement actions = new() { name = "actions" };
            actions.Add(new Button(() =>
            {
                EditorGUIUtility.systemCopyBuffer = BuildSource();
                ShowNotification(new GUIContent("已复制代码"));
            }) { text = "复制代码" });
            actions.Add(_generate = new Button(() => { Generate(); UpdateFooter(); }));
            footer.Add(actions);
            root.Add(footer);
        }

        private void Refresh()
        {
            _lastResult = "";
            _issues = Validate();
            _known = NetworkProtocol.All;
            RefreshList();
            RefreshDetails();
            _code.text = BuildSource();
            UpdateFooter();
        }

        private void RefreshList()
        {
            _list.SetSelectionWithoutNotify(Array.Empty<int>());
            _visible.Clear();
            string filter = searchText.Trim();
            for (int i = 0; i < protocols.Count; i++)
            {
                ProtocolField item = protocols[i];
                if (problemsOnly && !_issues.Any(issue => issue.Index == i)) continue;
                string text = $"{item.eventId} {item.messageType} {item.memberName}";
                if (text.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0) _visible.Add(i);
            }
            _count.text = _visible.Count == protocols.Count ? $"协议清单  {protocols.Count}" : $"协议清单  {_visible.Count}/{protocols.Count}";
            _list.RefreshItems();
            _empty.text = protocols.Count == 0 ? "点击「添加协议」批量选择事件" : "没有符合筛选条件的协议";
            _empty.style.display = _visible.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _list.style.display = _visible.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            int selected = _visible.IndexOf(selectedIndex);
            if (selected >= 0) _list.SetSelectionWithoutNotify(new[] { selected });
            UpdateDetailsTitle();
        }

        private void UpdateDetailsTitle()
        {
            _detailsTitle.text = _visible.Contains(selectedIndex) ? "协议详情" : "协议详情 · 当前项不在筛选结果中";
        }

        private void RefreshDetails()
        {
            ProtocolField item = Selected;
            _form.style.display = item != null ? DisplayStyle.Flex : DisplayStyle.None;
            _noSelection.style.display = item == null ? DisplayStyle.Flex : DisplayStyle.None;
            if (item == null) return;
            UpdateDetailsTitle();
            _event.text = "▾  " + item.eventId;
            _event.tooltip = "搜索协议事件 · " + item.eventId;
            _message.text = "▾  " + (string.IsNullOrEmpty(item.messageType) ? "搜索消息类型…" : item.messageType);
            _message.tooltip = "搜索消息类型 · " + item.messageType;
            _member.SetValueWithoutNotify(item.memberName);
            _direction.SetValueWithoutNotify(Enum.IsDefined(typeof(ProtocolDirection), item.direction)
                ? _direction.choices[(int)item.direction] : null);
            _channel.SetValueWithoutNotify(_channel.choices[item.reliable ? 0 : 1]);
            _channel.style.display = Sends(item) ? DisplayStyle.Flex : DisplayStyle.None;
            string member = item.memberName;
            _members.text = ((Receives(item) ? $"{member}Received\nHandle{member}\n" : "") + (Sends(item) ? $"Send{member}" : "")).TrimEnd();
            _rowError.text = string.Join("\n", _issues.Where(issue => issue.Index == selectedIndex).Select(issue => issue.Message));
            _rowError.style.display = _rowError.text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void UpdateFooter()
        {
            string path = outputPath.TrimEnd('/', '\\') + "/" + className + ".cs";
            bool overwrite = File.Exists(path);
            _target.text = _target.tooltip = _lastResult.Length != 0 ? _lastResult : (overwrite ? "将覆盖整个文件 · " : "目标 · ") + path;
            _jump.style.display = _issues.Count > 0 && _issues[0].Field != "protocols" ? DisplayStyle.Flex : DisplayStyle.None;
            if (_issues.Count > 0)
            {
                Issue issue = _issues[0];
                string row = issue.Index < 0 ? "" : $"第 {issue.Index + 1} 条 · ";
                _jump.text = _jump.tooltip = $"定位问题 ({_issues.Count})   {row}{issue.Message}";
            }
            _generate.text = overwrite ? "覆盖 Handler…" : "生成 Handler";
            _generate.SetEnabled(_issues.Count == 0 && !EditorApplication.isCompiling && !EditorApplication.isPlayingOrWillChangePlaymode);
        }

        private void JumpToIssue()
        {
            Issue issue = _issues[0];
            if (issue.Index >= 0)
            {
                ClearFilters();
                selectedIndex = issue.Index;
                RefreshList();
                RefreshDetails();
                ShowPage(Page.Details);
                _list.ScrollToItem(selectedIndex);
            }
            VisualElement field = rootVisualElement.Q(issue.Field);
            field?.schedule.Execute(() => field.Focus());
        }

        private List<Issue> Validate() => HandlerConfigurationValidator.Validate(className, namespaceName, outputPath,
            side, protocols, id => GetMessageType(FindProtocol(id)), _messageLookup);

        private string ValidateConfiguration() => Validate().FirstOrDefault().Message;

        /// <summary>使用 Unity 原生搜索下拉窗口，支持关键字筛选与键盘选择。</summary>
        private sealed class ProtocolDropdown : AdvancedDropdown
        {
            private readonly string _title;
            private readonly string[] _labels;
            private readonly Action<int> _onSelected;
            private readonly Dictionary<string, int> _indices = new(StringComparer.Ordinal);

            public ProtocolDropdown(string title, string[] labels, Action<int> onSelected) : base(new AdvancedDropdownState())
            {
                _title = title;
                _labels = labels;
                _onSelected = onSelected;
                for (int i = 0; i < labels.Length; i++) _indices.Add(labels[i], i);
                minimumSize = new Vector2(380f, 320f);
            }

            protected override AdvancedDropdownItem BuildRoot()
            {
                var root = new AdvancedDropdownItem(_title);
                for (int i = 0; i < _labels.Length; i++)
                    root.AddChild(new AdvancedDropdownItem(_labels[i]));
                return root;
            }

            protected override void ItemSelected(AdvancedDropdownItem item)
            {
                // Unity 的下拉项 ID 不代表原始数组下标，搜索结果也按唯一名称映射。
                _onSelected(_indices[item.name]);
            }
        }

        internal static bool Receives(ProtocolField protocol) => protocol.direction != ProtocolDirection.Send;
        internal static bool Sends(ProtocolField protocol) => protocol.direction != ProtocolDirection.Receive;

        private string BuildSource() => HandlerSourceBuilder.Build(className, namespaceName, side, protocols);

        private void Generate()
        {
            string error = ValidateConfiguration();
            if (error != null)
            {
                EditorUtility.DisplayDialog("无法生成", error, "确定");
                return;
            }
            string path = Path.Combine(outputPath, className + ".cs").Replace('\\', '/');
            bool overwrite = File.Exists(path);
            if (overwrite && !EditorUtility.DisplayDialog("覆盖 Handler",
                "将替换以下脚本的全部内容（包含手动修改），保留原有 .meta：\n" + path, "覆盖", "取消")) return;
            try
            {
                string source = BuildSource();
                Directory.CreateDirectory(outputPath);
                using (var stream = new FileStream(path, overwrite ? FileMode.Create : FileMode.CreateNew, FileAccess.Write))
                using (var writer = new StreamWriter(stream, new UTF8Encoding(true))) writer.Write(source);
                AssetDatabase.Refresh();
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
                EditorGUIUtility.PingObject(Selection.activeObject);
                _lastResult = (overwrite ? "已覆盖 · " : "已生成 · ") + path;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException || exception is ArgumentException)
            {
                _lastResult = "生成失败 · " + exception.Message;
                EditorUtility.DisplayDialog("生成失败", exception.Message, "确定");
            }
        }
    }
}