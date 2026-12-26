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

        public ActionRequest(uint actionId, ActionType type)
        {
            ActionId = actionId;
            Type = type;
            
            switch (type)
            {
                case ActionType.Attack:
                    Reason = ActionInterruptReason.Combo;
                    break;
                case ActionType.Skill:
                    Reason = ActionInterruptReason.Skill;
                    break;
                case ActionType.Dodge:
                    Reason = ActionInterruptReason.Dodge;
                    break;
                case ActionType.Jump:
                    Reason = ActionInterruptReason.Jump;
                    break;
                case ActionType.Hurt:
                    // TODO: Critical通过另一种构造实现
                    Reason = ActionInterruptReason.Hurt;
                    break;
                default:
                    Reason = ActionInterruptReason.None;
                    break;
            }
        }
    }
}
