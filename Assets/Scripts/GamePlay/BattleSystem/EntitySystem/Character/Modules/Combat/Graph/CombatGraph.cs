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
        /// 初始节点，不存储技能信息，提供初步的转换入口
        /// </summary>
        public CombatGraphRootNode rootNode;
        
        /// <summary>
        /// 跳跃输入入口节点
        /// </summary>
        public CombatGraphJumpNode jumpNode;
        
        /// <summary>
        /// 闪避输入入口节点
        /// </summary>
        public CombatGraphDodgeNode dodgeNode;
        
        /// <summary>
        /// 翻滚输入入口节点
        /// </summary>
        public CombatGraphRollNode rollNode;
        
        /// <summary>
        /// 行为节点
        /// </summary>
        public CombatGraphNode[] nodes = Array.Empty<CombatGraphNode>();

        public void Dispose()
        {
            foreach (var node in nodes) node.Dispose();
            
            rootNode.Dispose();
            jumpNode.Dispose();
            dodgeNode.Dispose();
            rollNode.Dispose();
        }
    }
}