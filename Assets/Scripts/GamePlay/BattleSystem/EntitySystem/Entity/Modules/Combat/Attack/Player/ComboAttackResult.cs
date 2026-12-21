using GamePlay.BattleSystem.Combo;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 连招攻击结果，区分节点转换、动作检查与实际启动
    /// </summary>
    public readonly struct ComboAttackResult
    {
        #region 属性
        public ComboAttackCode Code { get; }
        public TransitionCheckResult Transition { get; }
        public ActionCheckResult ActionCheck { get; }
        
        public bool IsSuccess => Code == ComboAttackCode.Success;
        /// <summary>动作预检查失败时，除释放条件不满足外保留输入</summary>
        public bool WaitForWindow => Code == ComboAttackCode.ActionCheckFailed && ActionCheck.Code != ActionCheckCode.ConditionFailed;
        #endregion

        public ComboAttackResult(ComboAttackCode code, TransitionCheckResult transition, ActionCheckResult actionCheck = default)
        {
            Code = code;
            Transition = transition;
            ActionCheck = actionCheck;
        }
    }
}