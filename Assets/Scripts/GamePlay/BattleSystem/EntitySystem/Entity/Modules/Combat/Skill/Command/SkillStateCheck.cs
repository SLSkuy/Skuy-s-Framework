namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 技能检测状态
    /// </summary>
    public enum SkillStateCheckCode
    {
        /// <summary>
        /// 未知原因
        /// </summary>
        None,
        
        /// <summary>
        /// 技能准备完毕
        /// </summary>
        Ready,
        
        /// <summary>
        /// 技能正在释放中
        /// </summary>
        Casting,
        
        /// <summary>
        /// 技能冷却中
        /// </summary>
        Cooldown,
        
        /// <summary>
        /// 技能条件不满足
        /// </summary>
        ConditionFailed,
        
        /// <summary>
        /// 当前禁止替换其他正在释放的技能
        /// </summary>
        ReplaceNotAllowed,
    }

    /// <summary>
    /// 技能状态检测结果
    /// </summary>
    public struct SkillStateCheckResult
    {
        /// <summary>技能ID</summary>
        public uint skillId;
        
        /// <summary>技能状态</summary>
        public SkillStateCheckCode skillState;

        #region 属性
        public bool IsSuccess => skillState == SkillStateCheckCode.Ready;
        #endregion

        public SkillStateCheckResult(uint skillId, SkillStateCheckCode skillState)
        {
            this.skillId = skillId;
            this.skillState = skillState;
        }
    }
}