using System;
using System.Collections.Generic;

namespace GamePlay.BattleSystem.Combo
{
    /// <summary>
    /// 行为图单个节点的单条转换定义
    /// </summary>
    [Serializable]
    public class ComboTransition
    {
        /// <summary>转换目标节点</summary>
        public ComboNode targetNode;

        /// <summary>单个节点转换所需满足条件</summary>
        public ConditionBase[] conditions;

        public bool Matches(in EntityControlCommand command, IReadOnlyDictionary<Type, ITransitionInterpreter> interpreters)
        {
            foreach (ConditionBase condition in conditions)
            {
                if (!condition.isActive) continue;
                if (!interpreters[condition.GetType()].Evaluate(condition, command)) return false;
            }

            return true;
        }
    }
}