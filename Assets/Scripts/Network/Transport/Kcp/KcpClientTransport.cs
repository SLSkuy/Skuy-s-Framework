using System;
using System.Net;
using System.Net.Sockets;

namespace Network
{
    /// <summary>
    /// KCP客户端传输封装
    /// </summary>
    public sealed class KcpClientTransport : IClientTransport
    {
        private UdpClient _udpClient;
        private KcpSession _session;
        private IPEndPoint _serverEndPoint;
        private bool _isDisposed;
        private bool _disconnected;

        #region 属性
        public TransportType Type => TransportType.KCP;
        public bool IsRunning { get; private set; }
        #endregion

        #region 事件
        public event Action<byte[]> OnDataReceived;
        public event Action<string> OnTransportError;
        public event Action OnConnected;
        public event Action OnDisconnected;
        #endregion

        #region 暴露接口

        public void StartClient(string host, ushort port)
        {
            ThrowIfDisposed();
            Stop();

            try
            {
                IPAddress[] addresses = Dns.GetHostAddresses(host);
                if (addresses.Length == 0)
                {
                    RaiseError($"KCP client failed to resolve host: {host}");
                    return;
                }

                IPAddress address = SelectAddress(addresses);
                _serverEndPoint = new IPEndPoint(address, port);
                _udpClient = new UdpClient(address.AddressFamily);
                _udpClient.Connect(_serverEndPoint);
                _session = new KcpSession(_serverEndPoint, Send);
                IsRunning = true;
                OnConnected?.Invoke();
            }
            catch (Exception ex)
            {
                RaiseError($"KCP client start failed: {ex.Message}");
                Stop();
            }
        }

        public void Send(byte[] data)
        {
            if (!IsRunning || _session == null)
            {
                RaiseError("KCP client is not running.");
                return;
            }

            try
            {
                int result = _session.Send(data);
                if (result < 0)
                {
                    RaiseError($"KCP client send failed with code: {result}");
                }
#if UNITY_EDITOR
                else
                {
                    NetworkDebug.Record(isServer: false, isSend: true, Type, 0, data);
                }
#endif
            }
            catch (Exception ex)
            {
                RaiseError($"KCP client send failed: {ex.Message}");
            }
        }

        public void Update(float deltaTime)
        {
            if (!IsRunning || _udpClient == null || _session == null)
            {
                return;
            }

            try
            {
                ReceiveDatagrams();
                DateTimeOffset now = DateTimeOffset.UtcNow;
                _session.Update(now);
                DispatchMessages();
            }
            catch (SocketException ex)
            {
                RaiseError($"KCP client socket error: {ex.Message}");
                _disconnected = true;
            }
            catch (ObjectDisposedException)
            {
                // 正常退出
            }
            catch (Exception ex)
            {
                RaiseError($"KCP client update failed: {ex.Message}");
            }

            // 断连事件延迟派发，保持与TCP传输一致的语义
            if (_disconnected)
            {
                _disconnected = false;
                IsRunning = false;
                OnDisconnected?.Invoke();
            }
        }

        public void Stop()
        {
            IsRunning = false;
            _disconnected = false;  // 清除挂起的断线标记，防止显式Stop后Update仍触发OnDisconnected

            _session?.Dispose();
            _session = null;

            _udpClient?.Close();
            _udpClient?.Dispose();
            _udpClient = null;
            _serverEndPoint = null;
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            Stop();
            _isDisposed = true;
        }

        #endregion

        #region 内部管理方法

        private void ReceiveDatagrams()
        {
            while (_udpClient.Available > 0)
            {
                IPEndPoint remoteEndPoint = null;
                byte[] datagram = _udpClient.Receive(ref remoteEndPoint);
                int result = _session.Input(datagram);
                if (result < 0)
                {
                    RaiseError($"KCP client input failed with code: {result}");
                }
            }
        }

        private void DispatchMessages()
        {
            while (_session.TryReceive(out byte[] data))
            {
#if UNITY_EDITOR
                NetworkDebug.Record(isServer: false, isSend: false, Type, 0, data);
#endif
                OnDataReceived?.Invoke(data);
            }
        }

        private void Send(KcpSession session, byte[] data, int length)
        {
            if (!IsRunning || _udpClient == null)
            {
                return;
            }

            _udpClient.Send(data, length);
        }

        private void RaiseError(string message)
        {
            OnTransportError?.Invoke(message);
        }

        private static IPAddress SelectAddress(IPAddress[] addresses)
        {
            foreach (IPAddress address in addresses)
            {
                if (address.AddressFamily == AddressFamily.InterNetwork)
                {
                    return address;
                }
            }

            return addresses[0];
        }

        private void ThrowIfDisposed()
        {
            if (_isDisposed)
            {
                throw new ObjectDisposedException(nameof(KcpClientTransport));
            }
        }

        #endregion
    }
}
