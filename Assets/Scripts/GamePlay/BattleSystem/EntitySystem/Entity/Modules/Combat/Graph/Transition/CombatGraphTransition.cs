using System;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 连招图节点转换条件
    /// </summary>
    [Serializable]
    public class CombatGraphTransition
    {
        /// <summary>转换目标节点</summary>
        public ICombatGraphNode targetNode;
        
        /// <summary>单个节点转换所需满足条件</summary>
        public ITransitionCondition[] conditions;
    }
}
