namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 主动行为结束标识
    /// </summary>
    public enum ActionEndCode
    {
        /// <summary>
        /// 主动行为释放完毕 
        /// </summary>
        Completed,
        
        /// <summary>
        /// 主动行为被替换
        /// </summary>
        Replaced,
        
        /// <summary>
        /// 主动行为被中断
        /// </summary>
        Interrupted,
        
        /// <summary>
        /// 主动行为重置
        /// </summary>
        Reset
    }
}