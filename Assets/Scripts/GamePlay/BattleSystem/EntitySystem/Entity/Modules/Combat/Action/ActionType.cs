namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 主动行为类型
    /// </summary>
    public enum ActionType
    {
        /// <summary>
        /// 当前没有主动行为
        /// </summary>
        None,
        
        /// <summary>
        /// 普通攻击释放
        /// </summary>
        Attack,
        
        /// <summary>
        /// 技能攻击释放
        /// </summary>
        Skill,
        
        /// <summary>
        /// 闪避释放
        /// </summary>
        Dodge,
        
        /// <summary>
        /// 跳跃释放
        /// </summary>
        Jump,
        
        /// <summary>
        /// 落地
        /// </summary>
        Landing,
        
        /// <summary>
        /// 受伤
        /// </summary>
        Hurt,
        
        /// <summary>
        /// 出生
        /// </summary>
        Birth,
        
        /// <summary>
        /// 死亡
        /// </summary>
        Death,
    }
}