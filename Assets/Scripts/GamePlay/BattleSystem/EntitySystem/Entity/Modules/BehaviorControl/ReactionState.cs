namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 受击状态
    /// </summary>
    public enum ReactionState
    {
        /// <summary>
        /// 未受到伤害
        /// </summary>
        None,
        
        /// <summary>
        /// 原地不动
        /// </summary>
        Stay,
        
        /// <summary>
        /// 击退
        /// </summary>
        Knockback,
        
        /// <summary>
        /// 击倒
        /// </summary>
        Knockdown,
    }
}