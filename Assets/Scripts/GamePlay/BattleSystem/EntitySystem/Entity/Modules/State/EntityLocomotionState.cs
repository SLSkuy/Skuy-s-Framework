namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体运动状态状态
    /// </summary>
    public enum EntityLocomotionState : uint
    {
        /// <summary>
        /// 用于状态比对时的空条件匹配
        /// </summary>
        None = 1 << 2,  // 神了，默认取0，设为0时初始化状态机没有None状态
        
        /// <summary>
        /// 待机，无输入
        /// </summary>
        IDLE = 0,
        
        /// <summary>
        /// 行走/慢速移动
        /// </summary>
        WALK = 1 << 0,
        
        /// <summary>
        /// 奔跑/快速移动
        /// </summary>
        RUN = 1 << 1,
    }
}
