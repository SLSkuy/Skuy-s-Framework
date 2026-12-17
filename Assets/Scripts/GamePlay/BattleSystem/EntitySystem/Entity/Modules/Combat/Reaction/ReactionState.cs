namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 受击状态
    /// </summary>
    public enum ReactionState
    {
        /// <summary>
        /// 未受到伤害/无位移效果
        /// </summary>
        None,
        
        /// <summary>
        /// 原地不动
        /// </summary>
        Stay,
        
        /// <summary>
        /// 击退（轻击）
        /// </summary>
        Knockback,
        
        /// <summary>
        /// 击飞（重击）
        /// </summary>
        Launched,
    }
}