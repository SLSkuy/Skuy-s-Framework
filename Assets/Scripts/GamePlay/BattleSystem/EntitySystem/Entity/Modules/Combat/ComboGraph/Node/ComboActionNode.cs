using System;

namespace GamePlay.BattleSystem.Combo
{
    /// <summary>
    /// 连招行为节点，决定具体释放的行为
    /// </summary>
    [Serializable]
    public class ComboActionNode : ComboNode
    {
        #region 属性
        /// <summary>节点引用的动作 ID</summary>
        public uint ActionId { get; }
        public uint ExecutionId { get; internal set; }
        
        /// <summary>是否为连招末尾节点</summary>
        public bool IsTail { get; internal set; }
        #endregion
        
        public ComboActionNode(uint id, uint actionId) : base(id)
        {
            ActionId = actionId;
        }
    }
}
