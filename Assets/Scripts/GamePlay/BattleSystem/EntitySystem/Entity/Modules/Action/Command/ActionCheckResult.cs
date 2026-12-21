using GamePlay.BattleSystem.ActionEffects;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 动作释放检查结果，记录请求的动作及首个未通过的条件
    /// </summary>
    public readonly struct ActionCheckResult
    {
        #region 属性
        public uint ActionId { get; }
        public ActionCheckCode Code { get; }
        public ConditionBase FailedCondition { get; }
        
        public bool IsSuccess => Code == ActionCheckCode.Ready;
        #endregion

        public ActionCheckResult(uint actionId, ActionCheckCode code, ConditionBase failedCondition = null)
        {
            ActionId = actionId;
            Code = code;
            FailedCondition = failedCondition;
        }
    }
}