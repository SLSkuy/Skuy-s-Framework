namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 主动行为释放检查结果码
    /// </summary>
    public enum ActionCheckCode
    {
        /// <summary>未知原因</summary>
        None,

        /// <summary>可以执行动作</summary>
        Ready,

        /// <summary>模块正在派发、未启用或角色已死亡</summary>
        Unavailable,

        /// <summary>动作未注册</summary>
        ActionNotFound,

        /// <summary>动作类型或中断原因不适用于主动释放</summary>
        InvalidRequest,

        /// <summary>动作释放条件不满足</summary>
        ConditionFailed,

        /// <summary>当前动作不允许被替换</summary>
        ReplaceNotAllowed,
    }
}