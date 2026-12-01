using System;
using System.Collections.Generic;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 只读使用的有向连招图，允许循环及多个节点复用同一技能
    /// </summary>
    [Serializable]
    public class CombatGraph : IDisposable
    {
        /// <summary>
        /// 按入口类型索引的节点
        /// </summary>
        public readonly Dictionary<EntryNodeType, CombatGraphEntryNode> entryNodes = new();

        /// <summary>
        /// 行为节点
        /// </summary>
        public CombatGraphAbilityNode[] nodes = Array.Empty<CombatGraphAbilityNode>();

        public void Dispose()
        {
            foreach (var node in entryNodes.Values) node.Dispose();
            foreach (var node in nodes) node.Dispose();
        }

        public CombatGraphEntryNode GetEntryNode(EntryNodeType type)
        {
            return entryNodes.GetValueOrDefault(type);
        }
        
        public bool TryGetEntryNode(EntryNodeType type, out CombatGraphEntryNode entryNode)
        {
            return entryNodes.TryGetValue(type, out entryNode);
        }
    }
}
