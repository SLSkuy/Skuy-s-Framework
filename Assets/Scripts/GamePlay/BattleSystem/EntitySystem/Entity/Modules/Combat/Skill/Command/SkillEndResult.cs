namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 技能结束结果，记录本次执行编号和结束原因
    /// </summary>
    public readonly struct SkillEndResult
    {
        #region 属性
        /// <summary>
        /// 本次结束技能ID
        /// </summary>
        public uint SkillId { get; }
        
        public uint ExecutionId { get; }
        
        /// <summary>结束原因</summary>
        public SkillEndCode Code { get; }
        
        /// <summary>如果为中断结束，记录中断原因</summary>
        public ActionInterruptReason Reason { get; }
        #endregion

        public SkillEndResult(uint skillId, uint executionId, SkillEndCode code, ActionInterruptReason reason)
        {
            SkillId = skillId;
            ExecutionId = executionId;
            Reason = reason;
            Code = code;
        }
    }
}
