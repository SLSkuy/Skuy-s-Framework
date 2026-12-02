using System;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 玩家实体快照集合
    /// </summary>
    [Serializable]
    public struct PlayerSnapshot
    {
        public StateSnapshot state;
        public MovementSnapshot movement;
        public ViewSnapshot view;
    }
}