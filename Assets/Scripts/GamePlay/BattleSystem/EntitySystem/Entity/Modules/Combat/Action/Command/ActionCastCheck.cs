using GamePlay.BattleSystem.ActionEffects;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 主动行为释放检查结果码
    /// </summary>
    public enum ActionCheckCode
    {
        /// <summary>
        /// 未知原因
        /// </summary>
        None,

        /// <summary>
        /// 可以执行动作
        /// </summary>
        Ready,

        /// <summary>
        /// 模块正在派发、未启用或角色已死亡
        /// </summary>
        Unavailable,

        /// <summary>
        /// 动作未注册
        /// </summary>
        ActionNotFound,

        /// <summary>
        /// 动作类型或中断原因不适用于主动释放
        /// </summary>
        InvalidRequest,

        /// <summary>
        /// 动作释放条件不满足
        /// </summary>
        ConditionFailed,

        /// <summary>
        /// 当前动作不允许被替换
        /// </summary>
        ReplaceNotAllowed,
    }
    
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