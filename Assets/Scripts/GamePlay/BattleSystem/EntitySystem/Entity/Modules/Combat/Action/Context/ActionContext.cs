namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 角色动作启动时的目标及起始快照
    /// </summary>
    public readonly struct ActionContext
    {
        #region 属性
        public uint ActionId { get; }
        public uint ExecutionId { get; }
        public ActionType Type { get; }
        #endregion

        public ActionContext(uint executionId, in ActionRequest request)
        {
            ActionId = request.ActionId;
            ExecutionId = executionId;
            Type = request.Type;
        }
    }
}
