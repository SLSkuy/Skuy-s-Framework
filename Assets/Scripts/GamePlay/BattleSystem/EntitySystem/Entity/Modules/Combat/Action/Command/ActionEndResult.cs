namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 主动行为结束标识
    /// </summary>
    public enum ActionEndCode
    {
        /// <summary>
        /// 主动行为释放完毕 
        /// </summary>
        Completed,
        
        /// <summary>
        /// 主动行为被替换
        /// </summary>
        Replaced,
        
        /// <summary>
        /// 主动行为被中断
        /// </summary>
        Interrupted,
        
        /// <summary>
        /// 主动行为重置
        /// </summary>
        Reset
    }
    
    /// <summary>
    /// 按执行编号区分同一动作的多次播放
    /// </summary>
    public readonly struct ActionEndResult
    {
        #region 属性
        public uint ActionId { get; }
        /// <summary>执行ID，用于对应脱手技能的结束</summary>
        public uint ExecutionId { get; }
        public ActionType Type { get; }
        public ActionEndCode Code { get; }
        public ActionInterruptReason Reason { get; }
        #endregion

        public ActionEndResult(in ActionContext context, ActionEndCode code, ActionInterruptReason reason)
        {
            ActionId = context.ActionId;
            ExecutionId = context.ExecutionId;
            Type = context.Type;
            Code = code;
            Reason = reason;
        }
    }
}