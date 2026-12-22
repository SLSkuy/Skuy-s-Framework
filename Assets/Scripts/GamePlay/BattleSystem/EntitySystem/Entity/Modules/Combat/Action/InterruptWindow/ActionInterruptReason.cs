namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体主动行为中断其他行为原因
    /// </summary>
    public enum ActionInterruptReason
    {
        /// <summary>
        /// 无打断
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
        Hurt,
        
        /// <summary>
        /// 角色受击（暴击/强力攻击）
        /// </summary>
        Critical,
        
        /// <summary>
        /// 连招派生
        /// </summary>
        Combo,
        
        /// <summary>
        /// 角色死亡
        /// </summary>
        Death,

        /// <summary>
        /// 主动技能请求释放
        /// </summary>
        Skill,
    }
}