namespace GamePlay.BattleSystem.ActionEffects
{
    /// <summary>
    /// 行为效果结束策略
    /// </summary>
    public enum ActionEffectEndPolicy
    {
        /// <summary>
        /// 以技能结束同步结束
        /// </summary>
        WithSkill, 
        
        /// <summary>
        /// 效果拥有独立的生命周期
        /// </summary>
        Independent
    }
}