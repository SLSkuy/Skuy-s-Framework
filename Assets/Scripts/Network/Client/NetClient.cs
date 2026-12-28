using System;
#if UNITY_EDITOR
using System.Collections.Generic;
#endif
using Events;
using Framework;
using Google.Protobuf;
using NetConnect;
using UnityEngine;
using Utils;
using YooAsset;
using Ping = NetConnect.Ping;

namespace Network
{
    /// <summary>
    /// 客户端网络传输入口
    /// </summary>
    public class NetClient : SubSystemBase
    {
        private IClientTransport _reliableTransport;
        private IClientTransport _fastTransport;
        private MessageProcessor _messageProcessor;
        private NetClientConfig _clientConfig;
        private AssetHandle _assetHandle;

        // ========== 连接标识 ==========
        private uint _clientId;
        private ulong _token;
        private bool _tryReconnect;
        private float _reconnectAccumulator;
        private int _reconnectTimes;
        // ========== 连接标识 ==========

        // ========== 网络心跳 ==========
        private float _heartbeatAccumulator;
        private int _heartbeatMissCount;
        // ========== 网络心跳 ==========

        // ========== RTT ==========
        private float _pingAccumulator;
        private int _pingMissCount;
        private float _lastRtt;
        private bool _connectionFailed;
        // ========== RTT ==========

        #region 属性

        public override int Priority => (int)SubSystemPriority.NetWorkManager;

        /// <summary>
        /// 当前网络延迟
        /// </summary>
        public float RTT => _lastRtt;
        
        #endregion

        #region 事件
        public event Action OnConnectionFailed; // 连接失败
        public event Action<int, int> OnReconnect;  // 尝试重连
        public event Action OnReconnectFailed;  // 重连失败
        #endregion

        // ReSharper disable Unity.PerformanceAnalysis
        /// <summary>
        /// 开启可靠连接
        /// </summary>
        public void StartReliableConnect()
        {
            try
            {
                if (_reliableTransport == null)
                {
                    Debug.LogError("[NetClient] Transport not initialized.");
                    return;
                }
                
                _reliableTransport.StartClient(_clientConfig.ip, _clientConfig.reliablePort);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        /// <summary>
        /// 开启即使相应连接
        /// </summary>
        public void StartFastConnect(string ip, ushort port)
        {
            try
            {
                if (_fastTransport == null)
                {
                    Debug.LogError("[NetClient] Transport not initialized.");
                    return;
                }

                _fastTransport.StartClient(ip, port);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        public void StopClient()
        {
            _fastTransport?.Stop();
            _reliableTransport?.Stop();

            // 重置标识
            _clientId = 0;
            _token = 0;
            
            _heartbeatAccumulator = 0f;
            _heartbeatMissCount = 0;
            _pingAccumulator = 0f;
            _pingMissCount = 0;
            _lastRtt = 0f;
            
            _tryReconnect = false;
            _reconnectAccumulator = 0f;
            _reconnectTimes = 0;
        }
        
        /// <summary>
        /// 登记客户端消息回调（按方法组，可多播）。
        /// </summary>
        public void RegisterHandler<T>(NetEvent eventId, Action<T> callback) where T : class, IMessage, new()
        {
            _messageProcessor?.Register(eventId, callback);
        }

        /// <summary>
        /// 从指定事件拆除客户端回调。
        /// </summary>
        public void UnregisterHandler<T>(NetEvent eventId, Action<T> callback)
        {
            _messageProcessor?.Unregister(eventId, callback);
        }

        #region 消息发送

        /// <summary>
        /// 发送消息
        /// </summary>
        /// <param name="evt">事件类型</param>
        /// <param name="message">消息体</param>
        public void Send(NetEvent evt, IMessage message)
        {
            _fastTransport?.Send(NetUtils.Proto2Bytes(evt, message));
        }

        /// <summary>
        /// 使用可靠传输发送
        /// </summary>
        public void SendReliable(NetEvent evt, IMessage message)
        {
            _reliableTransport?.Send(NetUtils.Proto2Bytes(evt, message));
        }

        public void Send(byte[] data)
        {
            _fastTransport?.Send(data);
        }

        /// <summary>
        /// 使用可靠传输(TCP)发送
        /// </summary>
        public void SendReliable(byte[] data)
        {
            _reliableTransport?.Send(data);
        }

        #endregion

        #region 传输回调

        /// <summary>
        /// 处理接收到的消息
        /// </summary>
        /// <param name="data"></param>
        private void HandleDataReceived(byte[] data)
        {
            var msg = NetUtils.Bytes2Proto(data);
            _messageProcessor.HandleMessage(msg.Item1, msg.Item2);
        }

        private void HandleTransportError(string error)
        {
            Debug.LogError("[NetClient] Transport error: " + error);
            if (_clientId == 0)
            {
                _connectionFailed = true;
            }
        }

        #endregion

        #region 事件回调

        private void HandleDebugChat(Chat_Test msg)
        {
            Debug.Log($"[NetClient] Chat Test From Server: {msg}");
        }
        
        /// <summary>
        /// 发送连接请求
        /// </summary>
        private void HandleConnected()
        {
#if UNITY_EDITOR
            // 重连会沿用旧 ID，收到这次握手的响应后才允许手动发包
            _debugHandshakeCompleted = false;
#endif
            // 重置重连状态
            _tryReconnect = false;
            
            Client_Reliable_Connect_Request request = new Client_Reliable_Connect_Request()
            {
                ClientId = _clientId,
                Token = _token,
            };
            SendReliable(NetEvent.RELIABLE_CONNECT_REQUEST, request);
        }

        private void HandleReliableConnectResponse(Client_Reliable_Connect_Response response)
        {
            _clientId = response.ClientId;
            _token = response.Token;
#if UNITY_EDITOR
            _debugHandshakeCompleted = true;
#endif
            
            // 重置心跳和Ping状态
            _heartbeatAccumulator = 0f;
            _heartbeatMissCount = 0;
            _pingAccumulator = 0f;
            _pingMissCount = 0;
            _lastRtt = 0f;
            
            // 开启实时连接
            StartFastConnect(_clientConfig.ip, (ushort)response.FastPort);
            SendFastConnectRequest();
        }

        /// <summary>
        /// TCP心跳响应：服务器确认存活，重置丢失计数
        /// </summary>
        private void HandleHeartBeatResponse(Heart_Beat_Response response)
        {
            _heartbeatMissCount = 0;
        }

        /// <summary>
        /// KCP Pong响应：计算RTT
        /// </summary>
        private void HandlePong(Pong pong)
        {
            // 添加帧驱动延时
            long sendMs = pong.Timestamp + (long)(Time.deltaTime * 1000f);
            long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            
            // 帧间隔存在误差，防止延迟小于零 
            _lastRtt = Math.Clamp((nowMs - sendMs) / 1000f, 0f, float.MaxValue);
            _pingMissCount = 0;
        }

        /// <summary>
        /// 服务端Ping：回Pong，供服务端独立测量RTT
        /// </summary>
        private void HandleServerPing(Ping ping)
        {
            long timeOffset = ping.Timestamp + (long)(Time.deltaTime * 1000f);
            Pong pong = new Pong { Timestamp = timeOffset };
            Send(NetEvent.PONG, pong);
        }

        #endregion

        #region 心跳 / Ping

        // ReSharper disable Unity.PerformanceAnalysis
        /// <summary>
        /// 网络心跳：通过可靠通道发送HeartBeat，检测服务器存活
        /// </summary>
        private void SendHeartbeat()
        {
            _heartbeatMissCount++;

            if (_heartbeatMissCount >= _clientConfig.maxMissCount)
            {
                Debug.LogWarning("[NetClient] Server heartbeat timeout, disconnecting...");
                
                // 尝试重连
                if (_clientConfig.autoReconnect) TryReconnect();
                else StopClient();
                
                return;
            }
            
            Heart_Beat_Request request = new Heart_Beat_Request();
            SendReliable(NetEvent.HEART_BEAT_REQUEST, request);
        }

        /// <summary>
        /// 延迟计算：通过快速通道测量RTT延迟
        /// </summary>
        private void SendPing()
        {
            _pingMissCount++;

            if (_pingMissCount >= _clientConfig.maxMissCount)
            {
                _pingMissCount = 0;
                SendFastConnectRequest();
                return;
            }
            
            long nowTicks = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            nowTicks += (long)(Time.deltaTime * 1000f); // 添加帧驱动延时
            Ping ping = new Ping { Timestamp = nowTicks };
            Send(NetEvent.PING, ping);
        }

        private void SendFastConnectRequest()
        {
            // 发送快速连接请求
            Client_Fast_Connect_Request request = new Client_Fast_Connect_Request()
            {
                ClientId = _clientId,
                Token = _token
            };
            Send(NetEvent.FAST_CONNECT_REQUEST, request);
        }
        
        /// <summary>
        /// 网络心跳：检测连接存活
        /// </summary>
        /// <param name="deltaTime"></param>
        private void HeartBeat(float deltaTime)
        {
            if (_clientConfig.heartBeatStep > 0f)
            {
                _heartbeatAccumulator += deltaTime;
                if (_heartbeatAccumulator >= _clientConfig.heartBeatStep)
                {
                    _heartbeatAccumulator -= _clientConfig.heartBeatStep;
                    SendHeartbeat();
                }
            }
        }
        
        /// <summary>
        /// 网络延迟计算：测量RTT
        /// </summary>
        /// <param name="deltaTime"></param>
        private void ComputeRTT(float deltaTime)
        {
            if (_clientConfig.rttStep > 0f)
            {
                _pingAccumulator += deltaTime;
                if (_pingAccumulator >= _clientConfig.rttStep)
                {
                    _pingAccumulator -= _clientConfig.rttStep;
                    SendPing();
                }
            }
        }

        #endregion

        #region 重连逻辑

        /// <summary>
        /// TCP断线回调：根据配置决定重连或停止
        /// </summary>
        private void HandleDisconnected()
        {
            if (_clientId == 0)
            {
                StopClient();
                _connectionFailed = true;
                return;
            }

            if (_clientConfig.autoReconnect) TryReconnect();
            else StopClient();
        }

        private void TryReconnect()
        {
            _tryReconnect = true;
            _reconnectTimes = 0;
            _reconnectAccumulator = _clientConfig.reconnectInterval;
            
            _reliableTransport?.Stop();
            _fastTransport?.Stop();
        }

        private void DoReconnect(float deltaTime)
        {
            if (_clientConfig.reconnectInterval > 0f)
            {
                _reconnectAccumulator += deltaTime;
                if (_reconnectAccumulator >= _clientConfig.reconnectInterval)
                {
                    _reconnectAccumulator -= _clientConfig.reconnectInterval;
                    StartReliableConnect();
                    
                    _reconnectTimes++;
                    Debug.Log($"[NetClient] Reconnecting {_reconnectTimes} / {_clientConfig.maxReconnectCount}");
                    OnReconnect?.Invoke(_reconnectTimes, _clientConfig.maxReconnectCount);
                    
                    if (_reconnectTimes >= _clientConfig.maxReconnectCount)
                    {
                        // 连接次数超时
                        Debug.Log("[NetClient] Reconnect failed, client disconnected");
                        OnReconnectFailed?.Invoke();
                        StopClient();
                    }
                }
            }
        }

        #endregion

        #region 生命周期

        public override void Init()
        {
            // 获取数据配置
            _assetHandle = Global.Load<NetClientConfig>("FrameworkConfig_NetClientConfig");
            _clientConfig = _assetHandle.AssetObject as NetClientConfig;
            
            _messageProcessor = new MessageProcessor();

            _reliableTransport = new TcpClientTransport();
            _reliableTransport.OnDataReceived += HandleDataReceived;
            _reliableTransport.OnTransportError += HandleTransportError;
            _reliableTransport.OnConnected += HandleConnected;
            _reliableTransport.OnDisconnected += HandleDisconnected;

            _fastTransport = new KcpClientTransport();
            _fastTransport.OnDataReceived += HandleDataReceived;
            _fastTransport.OnTransportError += HandleTransportError;
        }

        public override void BindEvents()
        {
            RegisterHandler<Pong>(NetEvent.PONG, HandlePong);
            RegisterHandler<Ping>(NetEvent.PING, HandleServerPing);
            RegisterHandler<Chat_Test>(NetEvent.CHAT_TEST, HandleDebugChat);
            RegisterHandler<Client_Reliable_Connect_Response>(NetEvent.RELIABLE_CONNECT_RESPONSE, HandleReliableConnectResponse);
            RegisterHandler<Heart_Beat_Response>(NetEvent.HEART_BEAT_RESPONSE, HandleHeartBeatResponse);
        }

        public override void Update(float deltaTime)
        {
            _reliableTransport?.Update(deltaTime);
            _fastTransport?.Update(deltaTime);

            if (_connectionFailed)
            {
                _connectionFailed = false;
                OnConnectionFailed?.Invoke();
                return;
            }

            // 重连逻辑优先，不受 _clientId==0 影响
            // 避免首次握手前断线导致 _tryReconnect=true 却永远不执行 DoReconnect
            if (_tryReconnect)
            {
                DoReconnect(deltaTime);
                return;
            }

            // 仅在可靠连接建立后（已获得clientId）才启用心跳/Ping
            if (_clientId == 0)
            {
                return;
            }

            // 网络心跳
            HeartBeat(deltaTime);
            
            // 只有可靠连接时可用时才计算RTT，确保有可靠连接才启用快速连接
            // 防止服务端有无主的KCP会话连接
            if(_reliableTransport is { IsRunning: true }) ComputeRTT(deltaTime);
        }

        public override void Destroy()
        {
            _assetHandle.Dispose();
            
            if (_reliableTransport != null)
            {
                _reliableTransport.OnDataReceived -= HandleDataReceived;
                _reliableTransport.OnTransportError -= HandleTransportError;
                _reliableTransport.OnConnected -= HandleConnected;
                _reliableTransport.OnDisconnected -= HandleDisconnected;
                _reliableTransport.Dispose();
                _reliableTransport = null;
            }
            
            if (_fastTransport != null)
            {
                _fastTransport.OnDataReceived -= HandleDataReceived;
                _fastTransport.OnTransportError -= HandleTransportError;
                _fastTransport.Dispose();
                _fastTransport = null;
            }
            
            UnregisterHandler<Pong>(NetEvent.PONG, HandlePong);
            UnregisterHandler<Ping>(NetEvent.PING, HandleServerPing);
            UnregisterHandler<Chat_Test>(NetEvent.CHAT_TEST, HandleDebugChat);
            UnregisterHandler<Client_Reliable_Connect_Response>(NetEvent.RELIABLE_CONNECT_RESPONSE, HandleReliableConnectResponse);
            UnregisterHandler<Heart_Beat_Response>(NetEvent.HEART_BEAT_RESPONSE, HandleHeartBeatResponse);
            _messageProcessor = null;
            _clientConfig = null;
            
            StopClient();
        }

        #endregion

        #region DEBUG

#if UNITY_EDITOR
        private bool _debugHandshakeCompleted;

        public uint DebugClientId => DebugReliableReady ? _clientId : 0;
        public bool DebugReliableReady => _debugHandshakeCompleted && _clientId != 0 && _reliableTransport?.IsRunning == true;
        public bool DebugFastReady => DebugReliableReady && _fastTransport?.IsRunning == true;
        public int DebugProtocolVersion => _messageProcessor?.DebugProtocolVersion ?? 0;

        /// <summary>
        /// 追加客户端当前绑定的接收协议
        /// </summary>
        public void GetDebugProtocols(Dictionary<NetEvent, MessageParser> protocols)
        {
            _messageProcessor?.GetDebugProtocols(protocols, server: false);
        }
#endif

        #endregion
    }
}
