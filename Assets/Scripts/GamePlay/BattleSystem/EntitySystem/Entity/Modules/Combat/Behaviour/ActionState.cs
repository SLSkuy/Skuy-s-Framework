namespace GamePlay.BattleSystem
{
    public enum ActionState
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
    }
}