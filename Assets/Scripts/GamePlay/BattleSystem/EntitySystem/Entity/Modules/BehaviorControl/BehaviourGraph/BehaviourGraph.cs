using System;
using System.Collections.Generic;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 只读使用的有向连招图，允许循环及多个节点复用同一技能
    /// </summary>
    [Serializable]
    public class BehaviourGraph
    {
        /// <summary>
        /// 按入口类型索引的节点
        /// </summary>
        public readonly Dictionary<EntryNodeType, BehaviourEntryNode> entryNodes = new();

        /// <summary>
        /// 行为节点
        /// </summary>
        public BehaviourAbilityNode[] nodes = Array.Empty<BehaviourAbilityNode>();

        public void Dispose()
        {
            foreach (var node in entryNodes.Values) node.Dispose();
            foreach (var node in nodes) node.Dispose();
        }

        public BehaviourEntryNode GetEntryNode(EntryNodeType type)
        {
            return entryNodes.GetValueOrDefault(type);
        }
        
        public bool TryGetEntryNode(EntryNodeType type, out BehaviourEntryNode entryNode)
        {
            return entryNodes.TryGetValue(type, out entryNode);
        }
    }
}