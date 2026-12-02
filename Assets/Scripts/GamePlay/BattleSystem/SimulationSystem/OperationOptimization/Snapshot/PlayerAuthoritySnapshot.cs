using System;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 可供远端角色插值使用的服务端快照
    /// </summary>
    [Serializable]
    public struct PlayerAuthoritySnapshot
    {
        public uint snapshotTick;
        public PlayerSnapshot state;
    }
}
