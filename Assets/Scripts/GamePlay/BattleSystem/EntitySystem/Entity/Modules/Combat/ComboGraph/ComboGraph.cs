using System;

namespace GamePlay.BattleSystem.Combo
{
    /// <summary>
    /// 只读使用的有向连招图，允许循环及多个节点复用同一技能
    /// </summary>
    [Serializable]
    public class ComboGraph
    {
        /// <summary>连招入口</summary>
        public ComboNode Entry { get; } = new(ComboConfig.ROOT_NODE_ID);

        /// <summary>
        /// 行为节点
        /// </summary>
        public ComboActionNode[] nodes = Array.Empty<ComboActionNode>();

        public void Dispose()
        {
            foreach (ComboActionNode node in nodes) node.Dispose();
            Entry.Dispose();
        }
    }
}