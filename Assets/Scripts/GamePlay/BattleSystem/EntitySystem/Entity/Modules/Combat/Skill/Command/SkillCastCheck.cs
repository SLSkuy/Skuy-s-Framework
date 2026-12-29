namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 技能释放请求的结果码，成功仅表示已开始释放
    /// </summary>
    public enum SkillCastCheckCode
    {
        /// <summary>
        /// 未知原因
        /// </summary>
        None,
        
        /// <summary>
        /// 技能检测释放通过，可以进行释放
        /// </summary>
        Success,
        
        /// <summary>
        /// 当前技能已经释放
        /// </summary>
        Casting,
        
        /// <summary>
        /// 不存在对应技能
        /// </summary>
        SkillNotFound,

        /// <summary>
        /// 技能冷却中
        /// </summary>
        Cooldown,
        
        /// <summary>
        /// 条件检测失败
        /// </summary>
        ConditionFailed,
        
        /// <summary>
        /// 当前禁止替换其他正在释放的技能
        /// </summary>
        ReplaceNotAllowed,
    }
    
    /// <summary>
    /// 技能释放结果，记录技能、结果码以及未通过的条件
    /// </summary>
    public readonly struct SkillCastCheckResult
    {
        #region 属性
        /// <summary>
        /// 本次请求释放的技能ID
        /// </summary>
        public uint SkillId { get; }
        
        /// <summary>
        /// 释放结果码
        /// </summary>
        public SkillCastCheckCode Code { get; }

        /// <summary>
        /// 失败的条件
        /// </summary>
        // public ICondition FailedCondition { get; }

        public bool IsSuccess => Code == SkillCastCheckCode.Success;
        #endregion

        // public SkillExecutionResult(uint skillId, SkillExecutionCode code, ICondition failedCondition = null)
        public SkillCastCheckResult(uint skillId, SkillStateCheckCode code)
        {
            SkillId = skillId;
            // FailedCondition = failedCondition;

            switch (code)
            {
                case SkillStateCheckCode.Casting:
                    Code = SkillCastCheckCode.Casting;
                    break;
                case SkillStateCheckCode.Cooldown:
                    Code = SkillCastCheckCode.Cooldown;
                    break;
                case SkillStateCheckCode.ConditionFailed:
                    Code = SkillCastCheckCode.ConditionFailed;
                    break;
                case SkillStateCheckCode.ReplaceNotAllowed:
                    Code = SkillCastCheckCode.ReplaceNotAllowed;
                    break;
                default:
                    Code = SkillCastCheckCode.None;
                    break;
            }
        }

        public SkillCastCheckResult(uint skillId, SkillCastCheckCode code)
        {
            SkillId = skillId;
            Code = code;
        }
    }
}
