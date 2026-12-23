namespace GamePlay.BattleSystem
{
    public enum ActionInterruptCheckCode
    {
        /// <summary>
        /// 未知结果
        /// </summary>
        None,
        
        /// <summary>
        /// 中断成功
        /// </summary>
        Success,
        
        /// <summary>
        /// 当前没有执行的动作
        /// </summary>
        NoCasting,
        
        /// <summary>
        /// 当前没有匹配的中断窗口
        /// </summary>
        Failed,
    }
    
    /// <summary>
    /// 行为中断检查结果
    /// </summary>
    public struct ActionInterruptCheckResult
    {
        public ActionInterruptCheckCode code;
        public ActionInterruptReason reason;

        #region 属性
        public bool IsSuccess => code is ActionInterruptCheckCode.Success or ActionInterruptCheckCode.NoCasting;
        #endregion

        public ActionInterruptCheckResult(ActionInterruptCheckCode code, ActionInterruptReason reason)
        {
            this.code = code;
            this.reason = reason;
        }
    }
}