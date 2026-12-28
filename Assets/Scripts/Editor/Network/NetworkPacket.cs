using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using Events;
using Framework;
using Google.Protobuf;
using NetConnect;
using Network;
using Newtonsoft.Json;

namespace Editor
{
    /// <summary>
    /// 窗口捕获的一条应用层消息，正文仅在查看或导出时解析
    /// </summary>
    internal sealed class NetworkPacket
    {
        private readonly byte[] _data;
        private readonly string _handshake;

        #region 属性

        public DateTime Time { get; } = DateTime.Now;
        public bool IsServer { get; }
        public bool IsSend { get; }
        public TransportType Channel { get; }
        public uint ClientId { get; }
        public uint SessionId { get; }
        public ushort? Id { get; }
        public string Name { get; }
        public int Size { get; }
        public NetworkProtocol Protocol { get; }
        public bool HasBytes => _data != null;
        public string Peer => ClientId != 0 ? $"#{ClientId}" : SessionId != 0 ? $"S{SessionId}" : "未绑定";

        #endregion

        public NetworkPacket(bool isServer, bool isSend, TransportType channel, uint sessionId, byte[] packet)
        {
            IsServer = isServer;
            IsSend = isSend;
            Channel = channel;
            SessionId = sessionId;
            NetServer server = Global.Get<NetServer>();
            NetClient client = Global.Get<NetClient>();
            ClientId = isServer ? server?.GetDebugClientId(channel, sessionId) ?? 0 : client?.DebugClientId ?? 0;
            Size = packet.Length;
            NetEvent id = Size >= sizeof(ushort) ? (NetEvent)BinaryPrimitives.ReadUInt16LittleEndian(packet) : NetEvent.ERROR;
            if (Size >= sizeof(uint) || NetworkProtocol.IsHandshakeId(id))
            {
                Id = (ushort)id;
                NetworkProtocol.Refresh(server, client);
                Protocol = NetworkProtocol.Find(id);
            }
            if (NetworkProtocol.IsHandshakeId(id))
            {
                Name = id.ToString();
                if (Size < sizeof(uint)) return;
                // 只保留允许展示的握手信息，原始令牌不能进入历史、剪贴板或导出文件
                try
                {
                    ReadOnlySpan<byte> body = packet.AsSpan(sizeof(uint));
                    if (id == NetEvent.RELIABLE_CONNECT_RESPONSE)
                    {
                        Client_Reliable_Connect_Response response = Client_Reliable_Connect_Response.Parser.ParseFrom(body);
                        ClientId = response.ClientId;
                        _handshake = JsonConvert.SerializeObject(new { clientId = ClientId, fastPort = response.FastPort },
                            Formatting.Indented);
                    }
                    else
                    {
                        uint requestedId = id == NetEvent.FAST_CONNECT_REQUEST
                            ? Client_Fast_Connect_Request.Parser.ParseFrom(body).ClientId
                            : Client_Reliable_Connect_Request.Parser.ParseFrom(body).ClientId;
                        _handshake = JsonConvert.SerializeObject(new { clientId = requestedId }, Formatting.Indented);
                    }
                }
                catch (InvalidProtocolBufferException)
                {
                    // 损坏的握手也不能回退到原始字节
                }
                return;
            }

            Name = Protocol != null ? Protocol.Id.ToString() : Id.HasValue ? "未知消息" : "包头不完整";
            _data = (byte[])packet.Clone();
        }

        public string Hex()
        {
            return HasBytes ? BitConverter.ToString(_data).Replace('-', ' ') : "握手消息已隐藏原始数据";
        }

        public string Json(out string error)
        {
            error = null;
            if (!HasBytes)
            {
                if (_handshake == null) error = "握手消息解析失败";
                return _handshake;
            }
            if (Protocol == null)
            {
                error = Id.HasValue ? $"未识别的消息 ID {Id}" : Name;
                return null;
            }
            try
            {
                return Protocol.Decode(_data);
            }
            catch (Exception exception)
            {
                error = "消息解析失败  " + exception.Message;
                return null;
            }
        }

        public static void Export(string path, IEnumerable<NetworkPacket> packets)
        {
            using StreamWriter file = new StreamWriter(path);
            using JsonTextWriter writer = new JsonTextWriter(file) { Formatting = Formatting.Indented };
            JsonSerializer serializer = JsonSerializer.CreateDefault();
            writer.WriteStartArray();
            foreach (NetworkPacket packet in packets)
            {
                string json = packet.Json(out string error);
                writer.WriteStartObject();
                writer.WritePropertyName("meta");
                serializer.Serialize(writer, new
                {
                    time = packet.Time,
                    side = packet.IsServer ? "server" : "client",
                    direction = packet.IsSend ? "send" : "receive",
                    channel = packet.Channel.ToString(),
                    clientId = packet.ClientId,
                    sessionId = packet.SessionId,
                    id = packet.Id,
                    name = packet.Name,
                    bytes = packet.Size,
                    redacted = !packet.HasBytes
                });
                if (error == null)
                {
                    writer.WritePropertyName("body");
                    writer.WriteRawValue(json);
                }
                else
                {
                    writer.WritePropertyName("error");
                    writer.WriteValue(error);
                    if (packet.HasBytes)
                    {
                        writer.WritePropertyName("hex");
                        writer.WriteValue(packet.Hex());
                    }
                }
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
        }
    }
}
