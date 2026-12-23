namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 技能结束原因
    /// </summary>
    public enum SkillEndCode
    {
        /// <summary>
        /// 未知原因
        /// </summary>
        None,
        
        /// <summary>
        /// 技能释放完毕
        /// </summary>
        Completed,
        
        /// <summary>
        /// 技能中断
        /// </summary>
        Interrupted,
    }
    
    /// <summary>
    /// 技能结束结果，记录本次执行编号和结束原因
    /// </summary>
    public struct SkillEndResult
    {
        /// <summary>本次结束技能ID</summary>
        public uint skillId;

        /// <summary>结束原因</summary>
        public SkillEndCode code;

        public SkillEndResult(uint skillId, SkillEndCode code)
        {
            this.skillId = skillId;
            this.code = code;
        }
    }
}
