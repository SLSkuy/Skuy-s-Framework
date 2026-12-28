using System;
using System.Collections.Generic;
using Framework;
using GamePlay.Room;
using Network;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Editor
{
    /// <summary>
    /// 当前编辑器实例的网络消息记录、连接查看和协议调试窗口
    /// </summary>
    public sealed class NetworkDebugWindow : EditorWindow
    {
        private const string STYLE_PATH = "Assets/Scripts/Editor/Network/NetworkDebugWindow.uss";
        private const int MAX_PACKETS = 5000;
        private const int MAX_BYTES = 16 * 1024 * 1024;

        private readonly Queue<NetworkPacket> _history = new();
        private readonly List<NetworkPacket> _visible = new();
        private readonly List<NetworkDebug.Peer> _peers = new();
        private readonly List<ToolbarToggle> _tabs = new();
        private ToolbarToggle _pause;
        private ToolbarToggle _follow;
        private ToolbarButton _export;
        private ToolbarSearchField _search;
        private DropdownField _direction;
        private DropdownField _channel;
        private TextField _clientFilter;
        private Toggle _hideRoutine;
        private Label _status;
        private Label _stats;
        private Label _empty;
        private ListView _list;
        private NetworkPacketView _details;
        private NetworkSendView _sender;
        private ScrollView _connections;
        private NetworkPacket _selected;
        private int _bytes;
        private long _sent;
        private long _received;
        private long _sentBytes;
        private long _receivedBytes;
        private double _nextRefresh;
        private double _nextConnections;
        private bool _dirty;

        [MenuItem("Tools/Framework/网络消息调试器 " + EditorShortcuts.NETWORK_DEBUGGER)]
        public static void ShowWindow()
        {
            NetworkDebugWindow window = GetWindow<NetworkDebugWindow>("网络消息调试");
            window.minSize = new Vector2(910, 440);
        }

        private void CreateGUI()
        {
            VisualElement root = rootVisualElement;
            root.Clear();
#if UNITY_EDITOR_WIN
            // Windows 上 Inter 回退到中文字体时部分字形宽度异常，复用编辑器加载的中文字体
            FontAsset chinese = Array.Find(Resources.FindObjectsOfTypeAll<FontAsset>(), font => font.name == "Microsoft YaHei SDF");
            if (chinese) root.style.unityFontDefinition = FontDefinition.FromSDFFont(chinese);
#endif
            root.AddToClassList("network-debug");
            root.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(STYLE_PATH));
            Toolbar tools = new Toolbar();
            _pause = new ToolbarToggle { text = "暂停记录", tooltip = "暂停期间不再保存新消息，游戏照常运行" };
            _pause.RegisterValueChangedCallback(evt =>
            {
                _pause.text = evt.newValue ? "继续记录" : "暂停记录";
                RefreshConnections();
                RefreshList();
            });
            tools.Add(_pause);
            tools.Add(new ToolbarButton(ClearHistory) { text = "清空" });
            _follow = new ToolbarToggle { text = "跟随最新", value = true };
            _follow.RegisterValueChangedCallback(_ => RefreshList());
            tools.Add(_follow);
            _export = new ToolbarButton(Export) { text = "导出筛选结果", tooltip = "导出当前显示的消息为 JSON，握手令牌已隐藏" };
            tools.Add(_export);
            tools.Add(new ToolbarSpacer { flex = true });
            _status = new Label { name = "status" };
            tools.Add(_status);
            root.Add(tools);
            root.Add(BuildFilters());

            TwoPaneSplitView split = new TwoPaneSplitView(1, 340, TwoPaneSplitViewOrientation.Horizontal);
            split.Add(BuildList());
            split.Add(BuildInspector());
            root.Add(split);
            _stats = new Label { name = "stats", tooltip = "最多保留最近 5000 条或 16 MiB。统计从上次清空开始，包含已淘汰的消息。" };
            root.Add(_stats);
            RefreshConnections();
            RefreshList();
        }

        private VisualElement BuildFilters()
        {
            VisualElement filters = new VisualElement { name = "filters" };
            _search = new ToolbarSearchField { name = "search", placeholderText = "消息名称 / ID", value = string.Empty };
            _direction = new DropdownField(new List<string> { "全部方向", "接收", "发送" }, 0);
            _channel = new DropdownField(new List<string> { "全部通道", "TCP", "KCP" }, 0);
            _clientFilter = new TextField { name = "client-filter", value = string.Empty, tooltip = "填写客户端 ID，或 S 加会话 ID，例如 S3" };
            _clientFilter.textEdition.placeholder = "客户端 ID";
            _hideRoutine = new Toggle { text = "隐藏心跳和 Ping", tooltip = "同时隐藏心跳请求、响应、Ping 和 Pong" };
            _search.RegisterValueChangedCallback(_ => RefreshList());
            _direction.RegisterValueChangedCallback(_ => RefreshList());
            _channel.RegisterValueChangedCallback(_ => RefreshList());
            _clientFilter.RegisterValueChangedCallback(_ => RefreshList());
            _hideRoutine.RegisterValueChangedCallback(_ => RefreshList());
            filters.Add(_search);
            filters.Add(_direction);
            filters.Add(_channel);
            filters.Add(_clientFilter);
            filters.Add(_hideRoutine);
            filters.Add(new Button(() => FilterClient(string.Empty)) { text = "重置筛选" });
            return filters;
        }

        private VisualElement BuildList()
        {
            VisualElement left = new VisualElement { name = "log" };
            VisualElement header = MakeRow();
            header.name = "header";
            string[] columns = { "时间", "方向", "通道", "客户端", "ID", "消息名称", "字节" };
            for (int i = 0; i < columns.Length; i++) ((Label)header[i]).text = columns[i];
            left.Add(header);
            _list = new ListView(_visible, 24, MakeRow, BindRow)
            {
                name = "packets",
                selectionType = SelectionType.Single,
                showAlternatingRowBackgrounds = AlternatingRowBackground.ContentOnly
            };
            _list.selectionChanged += _ => OnSelectionChanged();
            _list.RegisterCallback<WheelEvent>(evt =>
            {
                if (evt.delta.y < 0) _follow.SetValueWithoutNotify(false);
            }, TrickleDown.TrickleDown);
            left.Add(_list);
            _empty = new Label { name = "empty" };
            left.Add(_empty);
            return left;
        }

        private VisualElement BuildInspector()
        {
            VisualElement right = new VisualElement { name = "inspector" };
            Toolbar tabs = new Toolbar();
            _tabs.Clear();
            foreach (string title in new[] { "消息详情", "快速发送", "连接" })
            {
                int index = _tabs.Count;
                ToolbarToggle tab = new ToolbarToggle { text = title };
                tab.RegisterValueChangedCallback(_ => SelectTab(index));
                _tabs.Add(tab);
                tabs.Add(tab);
            }
            right.Add(tabs);
            _details = new NetworkPacketView((packet, json) =>
            {
                _sender.Load(packet, json);
                SelectTab(1);
            });
            _details.Show(_selected);
            _sender = new NetworkSendView();
            _connections = new ScrollView { name = "connections" };
            right.Add(_details);
            right.Add(_sender);
            right.Add(_connections);
            SelectTab(0);
            return right;
        }

        private void SelectTab(int index)
        {
            for (int i = 0; i < _tabs.Count; i++) _tabs[i].SetValueWithoutNotify(i == index);
            _details.style.display = index == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _sender.style.display = index == 1 ? DisplayStyle.Flex : DisplayStyle.None;
            _connections.style.display = index == 2 ? DisplayStyle.Flex : DisplayStyle.None;
            if (index == 2) RefreshConnections();
        }

        private static VisualElement MakeRow()
        {
            VisualElement row = new VisualElement();
            row.AddToClassList("packet-row");
            foreach (string column in new[] { "time", "direction", "channel", "peer", "id", "event", "size" })
            {
                Label label = new Label();
                label.AddToClassList(column);
                row.Add(label);
            }
            return row;
        }

        private void BindRow(VisualElement row, int index)
        {
            NetworkPacket packet = _visible[index];
            ((Label)row[0]).text = packet.Time.ToString("HH:mm:ss.fff");
            ((Label)row[1]).text = packet.IsSend ? "↑ 发" : "↓ 收";
            row.EnableInClassList("outgoing", packet.IsSend);
            ((Label)row[2]).text = packet.Channel.ToString();
            ((Label)row[3]).text = packet.Peer;
            ((Label)row[4]).text = packet.Id?.ToString() ?? "—";
            ((Label)row[5]).text = packet.Name;
            ((Label)row[6]).text = packet.Size.ToString();
            row.tooltip = $"{packet.Name}   {(packet.IsServer ? "主机" : "客户端")}   会话 {packet.SessionId}";
        }

        private void OnSelectionChanged()
        {
            _selected = _list.selectedItem as NetworkPacket;
            _details.Show(_selected);
            if (_selected == null) return;
            _follow.SetValueWithoutNotify(false);
            SelectTab(0);
        }

        private void OnPacket(bool isServer, bool isSend, TransportType channel, uint sessionId, byte[] data)
        {
            if (_pause?.value == true) return;
            NetworkPacket packet = new NetworkPacket(isServer, isSend, channel, sessionId, data);
            _history.Enqueue(packet);
            _bytes += packet.Size;
            if (isSend)
            {
                _sent++;
                _sentBytes += packet.Size;
            }
            else
            {
                _received++;
                _receivedBytes += packet.Size;
            }
            while (_history.Count > MAX_PACKETS || _bytes > MAX_BYTES) _bytes -= _history.Dequeue().Size;
            _dirty = true;
        }

        private void ClearHistory()
        {
            _history.Clear();
            _bytes = 0;
            _sent = _received = _sentBytes = _receivedBytes = 0;
            _dirty = true;
            if (_list != null) RefreshList();
        }

        private void FilterClient(string client)
        {
            _search.SetValueWithoutNotify(string.Empty);
            _direction.SetValueWithoutNotify(_direction.choices[0]);
            _channel.SetValueWithoutNotify(_channel.choices[0]);
            _clientFilter.SetValueWithoutNotify(client);
            _hideRoutine.SetValueWithoutNotify(false);
            RefreshList();
        }

        private void RefreshList()
        {
            _dirty = false;
            string query = _search.value.Trim();
            string client = _clientFilter.value.Trim().TrimStart('#');
            bool bySession = client.StartsWith("S", StringComparison.OrdinalIgnoreCase);
            uint.TryParse(bySession ? client.Substring(1) : client, out uint peerId);
            bool byId = ushort.TryParse(query, out ushort id);
            int direction = _direction.index;
            int channel = _channel.index;
            _list.SetSelectionWithoutNotify(Array.Empty<int>());
            _visible.Clear();
            foreach (NetworkPacket packet in _history)
            {
                if (direction != 0 && packet.IsSend != (direction == 2)) continue;
                if (channel != 0 && (packet.Channel == TransportType.TCP) != (channel == 1)) continue;
                if (_hideRoutine.value && packet.Protocol?.IsRoutine == true) continue;
                if (client.Length > 0 && (peerId == 0 || (bySession ? packet.SessionId : packet.ClientId) != peerId)) continue;
                if (byId ? packet.Id != id : packet.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) continue;
                _visible.Add(packet);
            }
            int selected = _selected == null ? -1 : _visible.IndexOf(_selected);
            if (selected < 0 && _selected != null)
            {
                _selected = null;
                _details.Show(null);
            }
            bool empty = _visible.Count == 0;
            _list.style.display = empty ? DisplayStyle.None : DisplayStyle.Flex;
            _empty.style.display = empty ? DisplayStyle.Flex : DisplayStyle.None;
            _empty.text = _history.Count > 0 ? "没有符合筛选条件的消息" : _pause.value ? "记录已暂停" :
                EditorApplication.isPlaying ? "等待网络消息…" : "进入播放模式后，窗口将自动记录收发消息";
            _export.SetEnabled(!empty);
            _list.RefreshItems();
            if (selected >= 0) _list.SetSelectionWithoutNotify(new[] { selected });
            if (_follow.value && !empty) _list.ScrollToItem(-1);
            long dropped = _sent + _received - _history.Count;
            _stats.text = $"显示 {_visible.Count} / {_history.Count}    ·    收 {_received} 条  {EditorUtility.FormatBytes(_receivedBytes)}" +
                $"    ·    发 {_sent} 条  {EditorUtility.FormatBytes(_sentBytes)}" +
                (dropped == 0 ? string.Empty : $"    ·    已淘汰 {dropped} 条");
        }

        private void Export()
        {
            string path = EditorUtility.SaveFilePanel("导出筛选结果", "", $"Network-{DateTime.Now:yyyyMMdd-HHmmss}", "json");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                NetworkPacket.Export(path, _visible);
                ShowNotification(new GUIContent($"已导出 {_visible.Count} 条消息"));
            }
            catch (Exception exception)
            {
                EditorUtility.DisplayDialog("导出失败", exception.Message, "关闭");
            }
        }

        private void RefreshConnections()
        {
            bool playing = EditorApplication.isPlaying && EditorApplication.isPlayingOrWillChangePlaymode;
            NetServer server = playing ? Global.Get<NetServer>() : null;
            NetClient client = playing ? Global.Get<NetClient>() : null;
            _peers.Clear();
            server?.GetDebugConnections(_peers);
            _sender.Refresh(server, client, _peers);
            _tabs[2].text = server != null ? $"连接 ({_peers.Count})" : "连接";
            string state = !playing ? "未运行" : server != null ? $"主机 · {_peers.Count} 个连接" :
                client == null ? "等待连接" : client.DebugReliableReady ? $"客户端 #{client.DebugClientId}" : "客户端 · 未连接";
            _status.text = _pause.value ? $"已暂停记录    {state}" : state;
            if (!_tabs[2].value) return;

            if (_peers.Count > 0)
            {
                RoomManager room = Global.Get<RoomManager>();
                uint[] joined = room?.IsHost == true ? room.GetAllPlayerConnectionID() : Array.Empty<uint>();
                while (_connections.childCount > _peers.Count) _connections.RemoveAt(_connections.childCount - 1);
                for (int i = 0; i < _peers.Count; i++)
                {
                    NetworkDebug.Peer peer = _peers[i];
                    if (i == _connections.childCount || !Equals(_connections[i].userData, peer.Id))
                    {
                        if (i < _connections.childCount) _connections.RemoveAt(i);
                        _connections.Insert(i, CreateCard(peer.Id));
                    }
                    VisualElement card = _connections[i];
                    string roomState = Array.IndexOf(joined, peer.Id) >= 0 ? "已进房" : "未进房";
                    ((Label)card[0]).text = $"客户端 #{peer.Id}     {roomState}     RTT {peer.Rtt * 1000f:0.#} ms";
                    string tcp = peer.ReliableSessionId == 0 ? "未绑定" : $"会话 {peer.ReliableSessionId}";
                    string kcp = peer.FastSessionId == 0 ? "未绑定" : $"会话 {peer.FastSessionId}";
                    ((Label)card[1]).text = $"TCP  {tcp}      KCP  {kcp}";
                }
                return;
            }

            _connections.Clear();
            if (server != null) _connections.Add(new Label(server.IsRunning ? "等待客户端连接…" : "主机尚未监听"));
            else if (client != null)
            {
                _connections.Add(new Label($"{state}    {client.RTT * 1000f:0.#} ms"));
                _connections.Add(new Label($"TCP   {(client.DebugReliableReady ? "就绪" : "未就绪")}     KCP   {(client.DebugFastReady ? "已启动" : "未启动")}"));
            }
            else
            {
                _connections.Add(new Label(playing ? "当前没有网络会话" : "播放模式下可查看连接"));
            }
        }

        private VisualElement CreateCard(uint id)
        {
            VisualElement card = new VisualElement { userData = id };
            card.AddToClassList("peer-card");
            card.Add(new Label());
            card.Add(new Label());
            VisualElement actions = new VisualElement();
            actions.AddToClassList("actions");
            actions.Add(new Button(() => FilterClient(id.ToString())) { text = "筛选消息" });
            actions.Add(new Button(() =>
            {
                _sender.Target(id);
                SelectTab(1);
            })
            { text = "发给此客户端" });
            card.Add(actions);
            return card;
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode) ClearHistory();
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                NetworkDebug.Packet -= OnPacket;
                NetworkDebug.Packet += OnPacket;
            }
            if (_list == null) return;
            RefreshConnections();
            RefreshList();
        }

        private void OnEditorUpdate()
        {
            double now = EditorApplication.timeSinceStartup;
            if (_list == null || now < _nextRefresh) return;
            _nextRefresh = now + 0.1;
            if (_dirty) RefreshList();
            if (now < _nextConnections || (!EditorApplication.isPlaying && !_sender.ProtocolsChanged)) return;
            _nextConnections = now + 0.4;
            RefreshConnections();
        }

        #region 生命周期

        private void OnEnable()
        {
            NetworkDebug.Packet += OnPacket;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.update += OnEditorUpdate;
        }

        private void OnDisable()
        {
            NetworkDebug.Packet -= OnPacket;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.update -= OnEditorUpdate;
        }

        #endregion
    }
}
