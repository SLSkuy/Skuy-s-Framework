namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 当前玩家移动模式
    /// </summary>
    public enum EntityMovementMode : uint
    {
        /// <summary>
        /// 用于状态比对时的空条件匹配
        /// </summary>
        None = 0,
        
        /// <summary>
        /// 地面移动
        /// </summary>
        Grounded = 1 << 0,
        
        /// <summary>
        /// 空中移动
        /// </summary>
        Airborne = 1 << 1,
    }
}