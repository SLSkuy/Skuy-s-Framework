using System;
using System.Collections.Generic;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 行为图解释器，提供行为图的解析与执行节点能力操作
    /// </summary>
    public abstract class BehaviourModule : EntityModuleBase
    {
        private BehaviourConfig _config;
        
        protected LocomotionStateMachineModule _stateMachine;
        protected AttributeModule _attribute;
        protected AbilityModule _ability;
        
        /// <summary> 条件解释器，按条件配置的实际类型注册 </summary>
        protected Dictionary<Type, ITransitionConditionInterpreter> _conditionInterpreters;
        
        /// <summary>当前连招节点</summary>
        protected BehaviourNodeBase _attackNode;
        private uint _deathSkillId;
        
        #region 属性
        public BehaviourGraph Graph { get; private set; }
        
        /// <summary>当前主动行为状态</summary>
        public ActionState ActionState { get; protected set; }
        /// <summary>当前受击状态</summary>
        public ReactionState ReactionState { get; protected set; }
        #endregion
        
        #region 事件
        /// <summary>连招段数重置</summary>
        public event Action AttackReset;
        /// <summary>死亡动画播放完毕</summary>
        public event Action DeathPresentationFinished;
        #endregion

        /// <summary>
        /// 检测转换条件和释放条件是否都满足并执行对应节点行为
        /// </summary>
        protected bool CheckTransitionAndCast(BehaviourNodeBase node, SkillInterruptReason reason)
        {
            return CheckTransitionAndCast(node, reason, out _);
        }

        /// <summary>
        /// 检测转换条件和释放条件是否都满足并执行对应节点行为
        /// </summary>
        protected bool CheckTransitionAndCast(BehaviourNodeBase node, SkillInterruptReason reason, out BehaviourNodeBase nextNode)
        {
            TransitionCheckResult transition = node.CheckTransition();
            if (transition.IsSuccess)
            {
                BehaviourAbilityNode abilityNode = (BehaviourAbilityNode)transition.Target;
                uint skillId = abilityNode.SkillId;
                
                SkillExecutionCheckResult execution = _ability.CheckCast(skillId, reason);
                if (execution.IsSuccess)
                {
                    nextNode = abilityNode;
                    _ability.CastSkill(skillId, reason);
                    return true;
                }
            }

            nextNode = null;
            return false;
        }

        #region 初始化

        private void InitBehaviourGraph()
        {
            Graph = _config.CreateRuntimeGraph();
            foreach (BehaviourAbilityNode node in Graph.nodes)
            {
                SkillInstance instance = _ability.RegisterSkill(node.SkillId);
                node.BindSkillInstance(instance);     
                node.OnTransitionCheck += OnTransitionCheck;
            }

            foreach (BehaviourEntryNode node in Graph.entryNodes.Values)
            {
                node.OnTransitionCheck += OnTransitionCheck;
            }
        }
        
        /// <summary>
        /// 初始化通用条件执行器
        /// </summary>
        private void InitCommonConditionInterpreters()
        {
            _conditionInterpreters = new Dictionary<Type, ITransitionConditionInterpreter>
            {
                [typeof(StateTransitionCondition)] = new StateTransitionConditionInterpreter(Character),
            };
            
            InitConditionInterpreters();
        }
        
        /// <summary>
        /// 初始化实体特有条件
        /// </summary>
        protected virtual void InitConditionInterpreters() { }
        
        #endregion
        
        #region 被动行为入口

        /// <summary>落地事件</summary>
        protected virtual void OnLandEvent()
        {
            BehaviourNodeBase node = Graph.GetEntryNode(EntryNodeType.Land);
            CheckTransitionAndCast(node, SkillInterruptReason.Bridge);
        }

        /// <summary>受伤事件</summary>
        protected virtual void OnInjuredEvent(DamageResult result)
        {
            if (result.fatalDamage) return; // 致命伤害动画不做处理，交由死亡动画处理
            
            // TODO: 处理受伤事件
            BehaviourNodeBase node = Graph.GetEntryNode(EntryNodeType.Injured);
            CheckTransitionAndCast(node, SkillInterruptReason.Injured);
        }

        /// <summary>死亡事件</summary>
        protected virtual void OnHealthEmptyEvent()
        {
            if (Graph.TryGetEntryNode(EntryNodeType.Death, out BehaviourEntryNode node) &&
                CheckTransitionAndCast(node, SkillInterruptReason.Death, out BehaviourNodeBase deathNode))
            {
                _deathSkillId = ((BehaviourAbilityNode)deathNode).SkillId;
                return;
            }

            // 没有可播放的死亡技能，直接完成死亡表现
            DeathPresentationFinished?.Invoke();
        }
        
        #endregion
        
        #region 事件回调

        private bool OnTransitionCheck(TransitionConditionBase[] conditions)
        {
            foreach (TransitionConditionBase condition in conditions)
            {
                if(!condition.isActive) continue;
                if (!_conditionInterpreters[condition.GetType()].Evaluate(condition))
                {
                    // 某一个条件不满足，节点不能进行该转换
                    return false;
                }
            }
            
            // 所有条件满足。可以进行转换
            return true;
        }

        private void OnSkillEnded(SkillEndResult result)
        {
            if (result.SkillId == _deathSkillId && result.Code == SkillEndCode.Completed)
            {
                _deathSkillId = 0;
                DeathPresentationFinished?.Invoke();
            }

            if (result.Code != SkillEndCode.Replaced)
            {
                // 非派生，连招重头开始
                ResetAttackNode();
            }
        }

        #endregion
        
        /// <summary>
        /// 重置连招节点
        /// </summary>
        private void ResetAttackNode()
        {
            _attackNode = Graph.GetEntryNode(EntryNodeType.Combat);
            AttackReset?.Invoke();
        }

        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            _config = Config.behaviourConfig;
            
            _stateMachine = Context.Get<LocomotionStateMachineModule>();
            _attribute = Context.Get<AttributeModule>();
            _ability = Context.Get<AbilityModule>();

            _stateMachine.OnLand += OnLandEvent;
            _attribute.OnDamage += OnInjuredEvent;
            _attribute.OnHealthEmpty += OnHealthEmptyEvent;
            _ability.OnSkillEnded += OnSkillEnded;
            
            InitBehaviourGraph();
            InitCommonConditionInterpreters();
            
            ResetAttackNode();
        }

        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            DisposeGraph();
            
            _ability.OnSkillEnded -= OnSkillEnded;
        }

        private void DisposeGraph()
        {
            _attackNode = null;
            Graph?.Dispose();
        }

        #endregion
    }
}
