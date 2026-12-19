using System;
using GamePlay.BattleSystem.GraphTransitions;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 行为图单个节点的单条转换定义
    /// </summary>
    [Serializable]
    public class BehaviourGraphTransition
    {
        /// <summary>转换目标节点</summary>
        public BehaviourNodeBase targetNode;

        /// <summary>单个节点转换所需满足条件</summary>
        public ConditionBase[] conditions;
    }
}