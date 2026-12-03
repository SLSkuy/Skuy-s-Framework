using System;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 玩家在某一Tick上模拟处理完成后的Tick帧状态
    /// </summary>
    public struct PlayerProcessedSnapshot
    {
        public Guid playerId;
        public uint lastProcessedInputTick;
        public PlayerSnapshot snapshot;
    }
}
