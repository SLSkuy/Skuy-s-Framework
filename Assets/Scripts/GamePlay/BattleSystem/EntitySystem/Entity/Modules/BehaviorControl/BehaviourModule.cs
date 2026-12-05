using System;
using System.Collections.Generic;

namespace GamePlay.BattleSystem
{
    public abstract class BehaviourModule : EntityModuleBase
    {
        private BehaviourConfig _config;
        
        protected EntityStateMachineModule _stateMachine;
        protected AttributeModule _attribute;
        protected AbilityModule _ability;
        
        /// <summary> 条件解释器，按条件配置的实际类型注册 </summary>
        protected Dictionary<Type, ITransitionConditionInterpreter> _conditionInterpreters;
        
        /// <summary>当前连招节点</summary>
        protected BehaviourNodeBase _currentNode;
        private uint _deathSkillId;
        
        #region 属性
        public override ModuleType Type => ModuleType.BehaviourGraph;
        public BehaviourGraph Graph { get; private set; }
        #endregion

        #region 事件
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
        protected bool CheckTransitionAndCast(BehaviourNodeBase node, SkillInterruptReason reason, out uint id)
        {
            TransitionCheckResult transition = node.CheckTransition();
            if (transition.IsSuccess)
            {
                BehaviourAbilityNode abilityNode = (BehaviourAbilityNode)transition.Target;
                uint skillId = abilityNode.SkillId;
                
                SkillExecutionCheckResult execution = _ability.CheckCast(skillId, reason);
                if (execution.IsSuccess)
                {
                    id = skillId;
                    _ability.CastSkill(skillId, reason);
                    _currentNode = abilityNode;
                    return true;
                }
            }

            id = 0;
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
                [typeof(StateTransitionCondition)] = new EntityStateTransitionConditionInterpreter(_stateMachine),
            };
            
            InitConditionInterpreters();
        }
        
        /// <summary>
        /// 初始化实体特有条件
        /// </summary>
        protected virtual void InitConditionInterpreters() { }
        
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

            if (result.Code != SkillEndCode.Replaced) Reset();
        }

        #endregion

        #endregion
        
        #region 事件节点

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
                CheckTransitionAndCast(node, SkillInterruptReason.Death, out uint skillId))
            {
                _deathSkillId = skillId;
                return;
            }

            // 没有可播放的死亡技能，直接完成死亡表现
            DeathPresentationFinished?.Invoke();
        }
        
        #endregion

        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            _config = Config.behaviourConfig;
            
            _stateMachine = Context.Get<EntityStateMachineModule>();
            _attribute = Context.Get<AttributeModule>();
            _ability = Context.Get<AbilityModule>();

            _stateMachine.OnLand += OnLandEvent;
            _attribute.OnDamage += OnInjuredEvent;
            _attribute.OnHealthEmpty += OnHealthEmptyEvent;
            _ability.OnSkillEnded += OnSkillEnded;
            
            InitBehaviourGraph();
            InitCommonConditionInterpreters();

            Reset();
        }

        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            DisposeGraph();
            
            _ability.OnSkillEnded -= OnSkillEnded;

            DeathPresentationFinished = null;
        }
        
        public override void Reset()
        {
            _currentNode = Graph.GetEntryNode(EntryNodeType.Combat);
        }

        private void DisposeGraph()
        {
            _currentNode = null;
            Graph?.Dispose();
        }

        #endregion
    }
}
