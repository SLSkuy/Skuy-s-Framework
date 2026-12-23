namespace GamePlay.BattleSystem.Combo
{
    public enum TransitionCheckCode
    {
        /// <summary>
        /// 未知原因
        /// </summary>
        None,
        
        /// <summary>
        /// 某一条转换条件检测通过，可以进行转换（只是转换条件满足，不代表释放条件满足）
        /// </summary>
        Success,
        
        /// <summary>
        /// 所有转换条件都不满足
        /// </summary>
        ConditionFailed,
    }
    
    /// <summary>
    /// 连招转换条件检测结果
    /// </summary>
    public readonly struct TransitionCheckResult
    {
        #region 属性
        public TransitionCheckCode Code { get; }
        public ComboNode Target { get; }
        
        public bool IsSuccess => Code == TransitionCheckCode.Success;
        #endregion

        public TransitionCheckResult(TransitionCheckCode code, ComboNode target = null)
        {
            Code = code;
            Target = target;
        }
    }
}