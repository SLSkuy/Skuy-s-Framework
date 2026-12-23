namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 已选定动作和目标的执行请求
    /// </summary>
    public readonly struct ActionRequest
    {
        #region 属性
        public uint ActionId { get; }
        public ActionType Type { get; }
        public ActionInterruptReason Reason { get; }
        #endregion

        public ActionRequest(uint actionId, ActionType type, ActionInterruptReason reason)
        {
            ActionId = actionId;
            Type = type;
            Reason = reason;
        }
    }
}
