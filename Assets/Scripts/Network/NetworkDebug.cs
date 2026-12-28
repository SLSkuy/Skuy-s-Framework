#if UNITY_EDITOR
using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Network
{
    /// <summary>
    /// 向编辑器提供完整的应用层消息和只读连接信息
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class NetworkDebug
    {
        /// <summary>
        /// 主机上已建立的客户端连接快照
        /// </summary>
        public readonly struct Peer
        {
            #region 属性
            public uint Id { get; }
            public uint ReliableSessionId { get; }
            public uint FastSessionId { get; }
            /// <summary>往返延迟，单位为秒</summary>
            public float Rtt { get; }
            #endregion

            internal Peer(Connection connection)
            {
                Id = connection.Id;
                ReliableSessionId = connection.ReliableSessionId;
                FastSessionId = connection.FastSessionId;
                Rtt = connection.RTT;
            }
        }

        #region 事件
        /// <summary>参数依次为主机端、发送方向、通道、会话 ID（客户端为 0）、只读消息字节（留存时需复制）</summary>
        public static event Action<bool, bool, TransportType, uint, byte[]> Packet;
        #endregion

        internal static void Record(bool isServer, bool isSend, TransportType channel, uint sessionId, byte[] data)
        {
            try
            {
                Packet?.Invoke(isServer, isSend, channel, sessionId, data);
            }
            catch (Exception exception)
            {
                // 调试窗口异常不能中断业务分发或让已提交的消息被判为发送失败
                Debug.LogException(exception);
            }
        }
    }
}
#endif