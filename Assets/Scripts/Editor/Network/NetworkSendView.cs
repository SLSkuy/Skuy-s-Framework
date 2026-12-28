using System;
using System.Collections.Generic;
using System.Linq;
using Events;
using Framework;
using GamePlay.Room;
using Google.Protobuf;
using Network;
using UnityEditor;
using UnityEngine.UIElements;
using Utils;

namespace Editor
{
    /// <summary>
    /// 用当前游戏连接发送协议消息，复用游戏的序列化和传输入口
    /// </summary>
    internal sealed class NetworkSendView : VisualElement
    {
        private const long PICK_CLIENT = 0;
        private const long BROADCAST = -1;
        private const long HOST = -2;

        private readonly PopupField<NetworkProtocol> _protocol = new("协议")
        {
            formatSelectedValueCallback = FormatName, formatListItemCallback = FormatName
        };
        private readonly PopupField<long> _target = new("发往", new List<long> { HOST }, 0, TargetName, TargetName);
        private readonly DropdownField _channel = new("通道", new List<string> { "TCP", "KCP" }, 0);
        private readonly TextField _body = new() { name = "compose", multiline = true };
        private readonly Label _hint = new() { name = "send-hint" };
        private readonly Label _feedback = new() { name = "send-feedback", enableRichText = false };
        private readonly Button _send;
        private readonly List<NetworkDebug.Peer> _peers = new();
        private IReadOnlyList<NetworkProtocol> _protocols;
        private NetServer _server;
        private NetClient _client;
        private string _timeTemplate;
        private NetEvent? _unboundId;

        #region 属性

        public bool ProtocolsChanged => NetworkProtocol.CatalogChanged || !ReferenceEquals(_protocols, NetworkProtocol.All);
        private bool Reliable => _channel.index == 0;
        private bool Broadcast => _target.value == BROADCAST;

        #endregion

        public NetworkSendView()
        {
            name = "sender";
            AddToClassList("pane");
            Add(_protocol);
            Add(_target);
            Add(_channel);
            _hint.AddToClassList("wrap");
            Add(_hint);
            _body.verticalScrollerVisibility = ScrollerVisibility.Auto;
            Add(_body);
            _feedback.AddToClassList("wrap");
            Add(_feedback);
            VisualElement actions = new VisualElement();
            actions.AddToClassList("actions");
            actions.Add(new Button(LoadTemplate) { text = "重置模板" });
            actions.Add(new Button(FormatBody) { text = "校验并格式化" });
            _send = new Button(Send) { name = "submit", text = "发送" };
            actions.Add(_send);
            Add(actions);

            _protocol.RegisterValueChangedCallback(_ => LoadTemplate());
            _target.RegisterValueChangedCallback(_ => OnRouteChanged());
            _channel.RegisterValueChangedCallback(_ => OnRouteChanged());
            _body.RegisterValueChangedCallback(_ => _feedback.text = string.Empty);
            RefreshProtocols();
        }

        public void Refresh(NetServer server, NetClient client, List<NetworkDebug.Peer> peers)
        {
            bool changed = server != _server || client != _client;
            _server = server;
            _client = client;
            RefreshProtocols();
            _peers.Clear();
            _peers.AddRange(peers);
            List<long> choices = new List<long>();
            if (server != null)
            {
                choices.Add(PICK_CLIENT);
                choices.Add(BROADCAST);
                foreach (NetworkDebug.Peer peer in peers) choices.Add(peer.Id);
            }
            else
            {
                choices.Add(HOST);
            }

            if (changed || !_target.choices.SequenceEqual(choices))
            {
                long previous = _target.value;
                _target.choices = choices;
                _target.SetValueWithoutNotify(!changed && choices.Contains(previous) ? previous : choices[0]);
                _feedback.text = string.Empty;
            }
            _target.SetEnabled(server != null);
            UpdateRoute();
        }

        public void Target(uint clientId)
        {
            if (_server == null) return;
            _target.value = _target.choices.Contains(clientId) ? clientId : PICK_CLIENT;
        }

        public void Load(NetworkPacket packet, string json)
        {
            if (!packet.HasBytes || packet.Protocol == null || packet.Protocol.IsHandshake) return;
            RefreshProtocols(packet.Protocol);
            _timeTemplate = null;
            _channel.SetValueWithoutNotify(packet.Channel.ToString());
            Target(packet.ClientId);
            _body.value = json;
            OnRouteChanged();
        }

        private void RefreshProtocols(NetworkProtocol loaded = null)
        {
            NetworkProtocol.Refresh(_server, _client);
            if (loaded == null && !ProtocolsChanged) return;

            _protocols = NetworkProtocol.All;
            List<NetworkProtocol> choices = _protocols.Where(protocol => !protocol.IsHandshake).ToList();
            NetEvent? previous = loaded?.Id ?? _protocol.value?.Id ?? _unboundId;
            NetworkProtocol selected = previous.HasValue ? NetworkProtocol.Find(previous.Value) : choices.FirstOrDefault();
            // 临时解绑时保留当前草稿供查看，恢复注册后重新使用当前映射。
            _unboundId = selected == null ? previous : null;
            _protocol.choices = choices;
            _protocol.SetValueWithoutNotify(selected);
            _protocol.SetEnabled(choices.Count > 0);
            if (!previous.HasValue) LoadTemplate();
        }

        private static string FormatName(NetworkProtocol protocol) => protocol?.Id.ToString() ?? "选择协议";

        private static string TargetName(long id) => id switch
        {
            HOST => "主机",
            BROADCAST => "广播到所有客户端",
            PICK_CLIENT => "选择客户端",
            _ => $"客户端 #{id}"
        };

        private void LoadTemplate()
        {
            if (_protocol.value == null)
            {
                UpdateRoute();
                return;
            }
            _channel.SetValueWithoutNotify(_protocol.value.Channel.ToString());
            _body.value = _protocol.value.Template();
            _timeTemplate = _protocol.value.Id is NetEvent.PING or NetEvent.PONG ? _body.value : null;
            OnRouteChanged();
        }

        private void OnRouteChanged()
        {
            _feedback.text = string.Empty;
            UpdateRoute();
        }

        private void UpdateRoute()
        {
            string error = RouteError();
            _send.SetEnabled(error == null);
            _send.text = Broadcast ? "广播" : "发送";
            _hint.text = error ?? (_timeTemplate != null ? "未修改的模板会使用发送时的时间戳。" :
                _protocol.value.IsGameplay ? "请核对当前房间的玩家和实体 ID，发送会影响游戏状态。" :
                "使用当前连接发送。提交成功仅表示本端已接受消息。");
        }

        private string RouteError()
        {
            if (_protocol.value == null) return _unboundId.HasValue ? $"{_unboundId} 已解绑，草稿已保留。" : "暂无可用协议。";
            if (!EditorApplication.isPlaying || !EditorApplication.isPlayingOrWillChangePlaymode)
                return "进入播放模式并建立连接后可发送。";
            if (_server == null && _client == null) return "等待主机或客户端建立连接。";
            if (!_protocol.value.CanSend(_server != null))
                return _server != null ? "这条消息只能由客户端发送。" : "这条消息只能由主机发送。";
            if (_server != null)
            {
                if (_target.value == PICK_CLIENT) return "请选择接收消息的客户端。";
                if (Recipients() == 0) return $"目标没有可用的 {_channel.value} 会话。";
                if (_protocol.value.Id == NetEvent.ROOM_JOIN_RESPONSE && Global.Get<RoomManager>() is { IsHost: true } room &&
                    Array.Exists(room.GetAllPlayerConnectionID(), id => Broadcast || id == _target.value))
                    return "目标已进房，重复发送入房响应可能造成重复登记或断线。";
            }
            else
            {
                if (!(Reliable ? _client.DebugReliableReady : _client.DebugFastReady))
                    return $"{_channel.value} 通道尚未就绪。";
                if (_protocol.value.Id == NetEvent.ROOM_JOIN_REQUEST && Global.Get<RoomManager>()?.IsClient == true)
                    return "当前连接已进房，无法重复申请加入。";
            }
            return null;
        }

        private int Recipients()
        {
            int count = 0;
            foreach (NetworkDebug.Peer peer in _peers)
            {
                if (!Broadcast && _target.value != peer.Id) continue;
                if ((Reliable ? peer.ReliableSessionId : peer.FastSessionId) != 0) count++;
            }
            return count;
        }

        private void FormatBody()
        {
            if (_protocol.value == null) return;
            try
            {
                IMessage message = _protocol.value.Parse(_body.value);
                _body.value = NetworkProtocol.Format(message);
                _feedback.text = $"校验通过，含包头共 {message.CalculateSize() + sizeof(uint)} B";
            }
            catch (Exception exception)
            {
                _feedback.text = "校验失败  " + exception.Message;
            }
        }

        private void Send()
        {
            if (_server != Global.Get<NetServer>() || (_server == null && _client != Global.Get<NetClient>()))
            {
                _feedback.text = "当前连接已变化，请重新选择目标。";
                return;
            }
            _server?.GetDebugConnections(_peers);
            RefreshProtocols();
            UpdateRoute();
            if (!_send.enabledSelf) return;

            NetworkProtocol protocol = _protocol.value;
            try
            {
                string body = _body.value == _timeTemplate ? protocol.Template() : _body.value;
                byte[] data = NetUtils.Proto2Bytes(protocol.Id, protocol.Parse(body));
                if (Reliable && data.Length > 512 * 1024) throw new FormatException("TCP 消息不能超过 512 KiB");
                int count = _server == null ? 1 : Recipients();
                if ((Broadcast || protocol.IsGameplay) &&
                    !EditorUtility.DisplayDialog("确认发送网络消息",
                        $"{protocol.Id}\n{_channel.value} → {TargetName(_target.value)}（{count} 个可用目标）\n消息将交给对端的游戏逻辑处理。",
                        "确认发送", "取消")) return;

                // Send 返回 void。仅计数此次提交被本地传输层接受的次数，暂停记录时也能反馈结果。
                int submitted = 0;
                void OnPacket(bool server, bool send, TransportType channel, uint session, byte[] packet)
                {
                    if (send && ReferenceEquals(packet, data)) submitted++;
                }

                NetworkDebug.Packet += OnPacket;
                try
                {
                    Submit(data);
                }
                finally
                {
                    NetworkDebug.Packet -= OnPacket;
                }
                _feedback.text = $"已提交 {submitted}/{count} 条，每条 {data.Length} B" +
                    (submitted == count ? string.Empty : "，请检查通道或包大小。");
            }
            catch (Exception exception)
            {
                _feedback.text = "发送失败  " + exception.Message;
            }
        }

        private void Submit(byte[] data)
        {
            if (_server == null)
            {
                if (Reliable) _client.SendReliable(data);
                else _client.Send(data);
            }
            else if (Broadcast)
            {
                if (Reliable) _server.BroadcastReliable(data);
                else _server.Broadcast(data);
            }
            else
            {
                uint clientId = (uint)_target.value;
                if (Reliable) _server.SendReliable(clientId, data);
                else _server.Send(clientId, data);
            }
        }
    }
}
