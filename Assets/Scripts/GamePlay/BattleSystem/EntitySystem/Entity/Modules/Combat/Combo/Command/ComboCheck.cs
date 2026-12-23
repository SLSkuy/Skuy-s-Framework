using GamePlay.BattleSystem.Combo;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 连招攻击结果码
    /// </summary>
    public enum ComboCheckCode
    {
        /// <summary>
        /// 未知原因
        /// </summary>
        None,
        
        /// <summary>
        /// 连招成功
        /// </summary>
        Success,
        
        /// <summary>
        /// 连招派生失败
        /// </summary>
        TransitionFailed,
        
        /// <summary>
        /// 动作检测失败
        /// </summary>
        ActionCheckFailed,
    }
    
    /// <summary>
    /// 连招攻击结果，区分节点转换、动作检查与实际启动
    /// </summary>
    public readonly struct ComboCheckResult
    {
        #region 属性
        public ComboCheckCode Code { get; }
        public TransitionCheckResult Transition { get; }
        public ActionCheckResult ActionCheck { get; }
        
        public bool IsSuccess => Code == ComboCheckCode.Success;
        /// <summary>动作预检查失败时，除释放条件不满足外保留输入</summary>
        public bool WaitForWindow => Code == ComboCheckCode.ActionCheckFailed && ActionCheck.Code != ActionCheckCode.ConditionFailed;
        #endregion

        public ComboCheckResult(ComboCheckCode code, TransitionCheckResult transition, ActionCheckResult actionCheck = default)
        {
            Code = code;
            Transition = transition;
            ActionCheck = actionCheck;
        }
    }
}