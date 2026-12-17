namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 技能中断方式
    /// </summary>
    public enum SkillInterruptReason
    {
        /// <summary>
        /// 不打断
        /// </summary>
        None,
        
        /// <summary>
        /// 衔接动画
        /// </summary>
        Bridge,
        
        /// <summary>
        /// 移动打断
        /// </summary>
        Locomotion,
        
        /// <summary>
        /// 跳跃打断
        /// </summary>
        Jump,
        
        /// <summary>
        /// 闪避/翻滚打断
        /// </summary>
        Dodge,
        
        /// <summary>
        /// 角色受击（普通攻击）
        /// </summary>
        Injured,
        
        /// <summary>
        /// 角色受击（暴击/强力攻击）
        /// </summary>
        Critical,
        
        /// <summary>
        /// 技能派生
        /// </summary>
        Replace,
        
        /// <summary>
        /// 角色死亡
        /// </summary>
        Death,
    }
}