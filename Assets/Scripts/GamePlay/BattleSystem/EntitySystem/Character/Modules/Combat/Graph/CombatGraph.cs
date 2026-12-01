using System;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 只读使用的有向连招图，允许循环及多个节点复用同一技能
    /// </summary>
    [Serializable]
    public class CombatGraph : IDisposable
    {
        /// <summary>
        /// 行为节点
        /// </summary>
        public CombatGraphAbilityNode[] nodes = Array.Empty<CombatGraphAbilityNode>();

        public void Dispose()
        {
            foreach (var node in nodes) node.Dispose();
        }
    }
}