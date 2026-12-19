using System;
using System.Collections.Generic;
using GamePlay.BattleSystem.GraphTransitions;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 行为图基础节点
    /// </summary>
    [Serializable]
    public abstract class BehaviourNodeBase : IDisposable
    {
        [Header("基础节点信息")] 
        [SerializeField] private uint nodeId;

        /// <summary>当前节点的所有转换边</summary>
        private List<BehaviourGraphTransition> _transitions = new();
        
        #region 属性
        public uint NodeId => nodeId;
        #endregion

        #region 事件
        /// <summary>行为控制器检测返回条件检测结果</summary>
        public event Func<ConditionBase[], bool> OnTransitionCheck;
        #endregion
        
        public BehaviourNodeBase(uint id)
        {
            nodeId = id;
        }

        public void AddTransition(BehaviourGraphTransition transition)
        {
            if (transition.targetNode is not BehaviourAbilityNode)
            {
                throw new ArgumentException("连招转换的目标必须是技能节点", nameof(transition));
            }

            _transitions.Add(transition);
        }

        public TransitionCheckResult CheckTransition()
        {
            foreach (BehaviourGraphTransition transition in _transitions)
            {
                if (OnTransitionCheck == null) throw new InvalidOperationException("技能条件检测没有绑定处理器");
                if (OnTransitionCheck(transition.conditions))
                {
                    // 当前Transition的所有条件满足，返回当前Transition
                    return new TransitionCheckResult(TransitionCheckCode.Success, transition.targetNode);
                }
            }
            
            // 所有的转换条件都不满足
            return new TransitionCheckResult(TransitionCheckCode.ConditionFailed);
        }

        public virtual void Dispose()
        {
            _transitions.Clear();
            
            OnTransitionCheck = null;
        }
    }
}