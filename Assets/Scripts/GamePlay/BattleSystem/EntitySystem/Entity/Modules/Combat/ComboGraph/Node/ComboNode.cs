using System;
using System.Collections.Generic;
using UnityEngine;

namespace GamePlay.BattleSystem.Combo
{
    /// <summary>
    /// 连招图基础节点
    /// </summary>
    [Serializable]
    public class ComboNode : IDisposable
    {
        [Header("基础节点信息")] 
        [SerializeField] private uint nodeId;

        /// <summary>当前节点的所有转换边</summary>
        private readonly List<ComboTransition> _transitions = new();
        
        #region 属性
        public uint NodeId => nodeId;
        #endregion
        
        public ComboNode(uint id)
        {
            nodeId = id;
        }

        public void AddTransition(ComboTransition transition)
        {
            if (transition.targetNode is not ComboActionNode)
            {
                throw new ArgumentException("连招转换的目标必须是动作节点", nameof(transition));
            }

            _transitions.Add(transition);
        }

        /// <summary>
        /// 按连线顺序选择首条满足全部条件的派生
        /// </summary>
        public TransitionCheckResult CheckTransition(in EntityControlCommand command,
            IReadOnlyDictionary<Type, ITransitionInterpreter> interpreters)
        {
            foreach (ComboTransition transition in _transitions)
            {
                if (transition.Matches(command, interpreters))
                    return new TransitionCheckResult(TransitionCheckCode.Success, transition.targetNode);
            }

            return new TransitionCheckResult(TransitionCheckCode.ConditionFailed);
        }

        public virtual void Dispose()
        {
            _transitions.Clear();
        }
    }
}