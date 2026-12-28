using System;
using System.Collections.Generic;
using System.Linq;
using Events;
using GamePlay.BattleSystem;
using Google.Protobuf;
using NetConnect;
using NetSync;
using Network;
using Unity.Scripting.LifecycleManagement;

namespace Editor
{
    /// <summary>
    /// 合并接收端注册和源码声明的编辑器收发协议目录
    /// </summary>
    [NoAutoStaticsCleanup]
    internal sealed class NetworkProtocol
    {
        private const string SAMPLE_PLAYER_ID = "00000000-0000-0000-0000-000000000001";

        private static readonly Dictionary<NetEvent, NetworkProtocol> ById = new();
        private static readonly JsonFormatter _formatter = new(JsonFormatter.Settings.Default
            .WithFormatDefaultValues(true).WithIndentation("  "));
        private static IReadOnlyDictionary<NetEvent, NetworkProtocolCatalog.Entry> _entries;
        private static readonly WeakReference _server = new(null);
        private static readonly WeakReference _client = new(null);
        private static int _serverVersion;
        private static int _clientVersion;

        private readonly bool _clientSends;
        private readonly bool _serverSends;

        #region 属性
        public static IReadOnlyList<NetworkProtocol> All { get; private set; } = Array.Empty<NetworkProtocol>();
        public static bool CatalogChanged => !ReferenceEquals(_entries, NetworkProtocolCatalog.Entries);
        public NetEvent Id { get; }
        public MessageParser Parser { get; }
        public TransportType Channel { get; }
        public bool IsHandshake => IsHandshakeId(Id);
        public bool IsRoutine => Id is NetEvent.HEART_BEAT_REQUEST or NetEvent.HEART_BEAT_RESPONSE
            or NetEvent.PING or NetEvent.PONG;
        public bool IsGameplay => !IsHandshake && !IsRoutine && Id != NetEvent.CHAT_TEST;
        #endregion

        private NetworkProtocol(NetEvent id, MessageParser parser, bool clientSends, bool serverSends, TransportType channel)
        {
            Id = id;
            Parser = parser;
            _clientSends = clientSends;
            _serverSends = serverSends;
            Channel = channel;
        }

        /// <summary>
        /// 以当前接收端注册为准，补齐尚未绑定的协议和发送方向。历史包持有原来的协议对象
        /// </summary>
        public static void Refresh(NetServer server, NetClient client)
        {
            IReadOnlyDictionary<NetEvent, NetworkProtocolCatalog.Entry> entries = NetworkProtocolCatalog.Entries;
            int serverVersion = server?.DebugProtocolVersion ?? 0;
            int clientVersion = client?.DebugProtocolVersion ?? 0;
            if (ReferenceEquals(_server.Target, server) && ReferenceEquals(_client.Target, client) &&
                _serverVersion == serverVersion && _clientVersion == clientVersion && !CatalogChanged) return;

            Dictionary<NetEvent, MessageParser> serverReceives = new();
            Dictionary<NetEvent, MessageParser> clientReceives = new();
            server?.GetDebugProtocols(serverReceives);
            client?.GetDebugProtocols(clientReceives);

            ById.Clear();
            foreach (NetEvent id in entries.Keys.Union(serverReceives.Keys).Union(clientReceives.Keys))
            {
                bool clientSends = serverReceives.TryGetValue(id, out MessageParser serverParser);
                bool serverSends = clientReceives.TryGetValue(id, out MessageParser clientParser);
                MessageParser parser = serverParser ?? clientParser;
                TransportType channel = TransportType.TCP;
                if (entries.TryGetValue(id, out NetworkProtocolCatalog.Entry entry))
                {
                    parser ??= entry.Parser;
                    clientSends |= entry.ClientSends;
                    serverSends |= entry.ServerSends;
                    channel = entry.Channel;
                }
                ById.Add(id, new NetworkProtocol(id, parser, clientSends, serverSends, channel));
            }
            All = ById.Values.OrderBy(protocol => protocol.Id).ToArray();
            _server.Target = server;
            _client.Target = client;
            _serverVersion = serverVersion;
            _clientVersion = clientVersion;
            _entries = entries;
        }

        public static NetworkProtocol Find(NetEvent id) => ById.GetValueOrDefault(id);

        public static bool IsHandshakeId(NetEvent id) => id is NetEvent.RELIABLE_CONNECT_REQUEST
            or NetEvent.RELIABLE_CONNECT_RESPONSE or NetEvent.FAST_CONNECT_REQUEST;

        public bool CanSend(bool isServer) => !IsHandshake && (isServer ? _serverSends : _clientSends);

        public static string Format(IMessage message) => _formatter.Format(message);

        /// <summary>
        /// 解码包含四字节协议头的应用层消息，保留收到的原始字段值
        /// </summary>
        public string Decode(byte[] packet)
        {
            if (IsHandshake) throw new InvalidOperationException("握手消息包含连接凭据，已隐藏正文");
            if (packet.Length < sizeof(uint)) throw new FormatException("消息头不足 4 字节");
            return Format(Parser.ParseFrom(packet, sizeof(uint), packet.Length - sizeof(uint)));
        }

        /// <summary>
        /// 按协议生成可编辑的 JSON，填入接收端需要的嵌套字段
        /// </summary>
        public string Template()
        {
            IMessage message = Parser.ParseFrom(Array.Empty<byte>());
            switch (message)
            {
                case Chat_Test chat:
                    chat.Content = "hello";
                    break;
                case Ping ping:
                    ping.Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    break;
                case Pong pong:
                    pong.Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    break;
                case Room_Join_Request request:
                    request.Player = SamplePlayer();
                    break;
                case Room_Join_Response response:
                    response.Accepted = true;
                    response.RoomCfg = new RoomConfigProto
                    {
                        HostUUID = SAMPLE_PLAYER_ID, Capacity = 4, AcceptRemoteJoin = true
                    };
                    response.Remotes.Add(SamplePlayer());
                    break;
                case Room_Player_Joined_Notify joined:
                    joined.Player = SamplePlayer();
                    break;
                case Room_Player_Leave_Notify left:
                    left.UUID = SAMPLE_PLAYER_ID;
                    break;
                case Player_Spawn_Notify spawn:
                    spawn.EntityId = 1;
                    spawn.ResourceId = EntityIdUtils.Compose(EntityType.Player, 0);
                    spawn.PlayerId = SAMPLE_PLAYER_ID;
                    spawn.Snapshot = SampleSnapshot();
                    spawn.Position = spawn.Snapshot.Position;
                    spawn.Rotation = spawn.Snapshot.Rotation;
                    break;
                case Entity_Destroy_Notify destroy:
                    destroy.EntityId = 1;
                    break;
                case Player_Inputs inputs:
                    inputs.CurrentInputs = new Input_Command
                    {
                        InputTick = 1, MoveInput = new Vec2(), AimInput = new Vec2()
                    };
                    break;
                case World_Snapshot world:
                    world.SnapshotTick = 1;
                    world.PlayerSnapshots.Add(SampleSnapshot());
                    break;
            }

            return Format(message);
        }

        /// <summary>
        /// 解析待发送的 JSON，校验 Protobuf 允许省略但业务接收端直接使用的字段
        /// </summary>
        public IMessage Parse(string json)
        {
            if (IsHandshake) throw new InvalidOperationException("握手消息只能由连接流程发送");
            IMessage message = Parser.ParseJson(json);
            switch (message)
            {
                case Room_Join_Request request:
                    ValidateGuid(request.Player?.UUID, "player.UUID");
                    break;
                case Room_Join_Response response when response.Accepted:
                    ValidateGuid(response.RoomCfg?.HostUUID, "roomCfg.hostUUID");
                    HashSet<Guid> players = new HashSet<Guid>();
                    foreach (PlayerInfoDataProto player in response.Remotes)
                    {
                        Guid id = ValidateGuid(player.UUID, "remotes[].UUID");
                        if (!players.Add(id)) throw new FormatException("玩家列表中存在重复的 UUID");
                    }
                    break;
                case Room_Player_Joined_Notify joined:
                    ValidateGuid(joined.Player?.UUID, "player.UUID");
                    break;
                case Room_Player_Leave_Notify left:
                    ValidateGuid(left.UUID, "UUID");
                    break;
                case Player_Inputs inputs when inputs.CurrentInputs == null && inputs.RecentInputs.Count == 0:
                    throw new FormatException("请填写 currentInputs 或至少一条 recentInputs");
                case World_Snapshot world:
                    foreach (Player_Snapshot player in world.PlayerSnapshots)
                    {
                        ValidateGuid(player.PlayerId, "PlayerSnapshots[].playerId");
                    }
                    break;
                case Player_Spawn_Notify spawn:
                    ValidateEntityId(spawn.EntityId);
                    ValidateGuid(spawn.PlayerId, "playerId");
                    if (spawn.Snapshot == null) throw new FormatException("请填写 snapshot");
                    if (spawn.ResourceId > ushort.MaxValue ||
                        EntityIdUtils.GetEntityType((ushort)spawn.ResourceId) != EntityType.Player)
                    {
                        throw new FormatException("resourceId 应为玩家资源 ID");
                    }
                    break;
                case Entity_Destroy_Notify destroy:
                    ValidateEntityId(destroy.EntityId);
                    break;
            }

            return message;
        }

        private static PlayerInfoDataProto SamplePlayer()
        {
            return new PlayerInfoDataProto { UUID = SAMPLE_PLAYER_ID, PlayerName = "Player" };
        }

        private static Player_Snapshot SampleSnapshot()
        {
            return new Player_Snapshot
            {
                PlayerId = SAMPLE_PLAYER_ID,
                LastMoveInput = new Vec2(),
                LastAimInput = new Vec2(),
                Position = new Vec3(),
                Rotation = new Quat { W = 1 },
                LastMoveDirection = new Vec3(),
                ViewRotation = new Quat { W = 1 }
            };
        }

        private static Guid ValidateGuid(string value, string field)
        {
            if (!Guid.TryParse(value, out Guid id)) throw new FormatException($"请填写有效的 {field}，格式为 GUID");
            return id;
        }

        private static void ValidateEntityId(uint id)
        {
            if (id == 0 || id > int.MaxValue) throw new FormatException("网络 entityId 应在 1 到 2147483647 之间");
        }
    }
}
