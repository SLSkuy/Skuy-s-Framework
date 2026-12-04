using System;
using System.Collections.Generic;
using Framework;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 管理连招图和当前 Tick 的输入裁决，将合法派生交给技能系统执行
    /// </summary>
    public class CombatModule : EntityModuleBase
    {
        private BehaviourConfig _config;
        
        private PlayerContext _playerContext;
        private EntityStateMachineModule _stateMachine;
        private AbilityModule _ability;
        
        /// <summary> 条件解释器，按条件配置的实际类型注册 </summary>
        private Dictionary<Type, ITransitionConditionInterpreter> _conditionInterpreters;
        
        /// <summary>当前连招节点</summary>
        private BehaviourNodeBase _currentNode;

        #region 连招图管理
        /// <summary>连招图实例</summary>
        public BehaviourGraph Graph { get; private set; }
        
        /// <summary>当前是否处于根节点，即没有进行任何连招</summary>
        // public bool IsRootNode => CurrentNode == Graph.rootNode;
        #endregion

        #region 属性
        public override ModuleType Type => ModuleType.Combat;
        #endregion

        private void ResolveGraph()
        {
            if (ResolveDodge()) return;
            if (ResolveRoll()) return;
            if (ResolveCombat()) return;
            if (ResolveSkill()) return;
            if (ResolveJump()) return;
            
            // 处理移动输入的打断操作
            InputCommandState locomotionState = _playerContext.Command.GetCommandState(InputCommandFlag.Locomotion);
            if (locomotionState is InputCommandState.Pressed or InputCommandState.Held)
            {
                if (_ability.CheckInterrupt(SkillInterruptReason.Locomotion))
                {
                    _ability.InterruptSkill(SkillInterruptReason.Locomotion);
                    return;
                }
            }
        }

        private bool ResolveDodge()
        {
            if (_playerContext.Command.IsPressed(InputCommandFlag.Run))
            {
                BehaviourNodeBase node = Graph.GetEntryNode(EntryNodeType.Dodge);
                if (CheckTransitionAndCast(node, SkillInterruptReason.Dodge)) return true;
            }
            return false;
        }

        private bool ResolveRoll()
        {
            if (_playerContext.Command.IsPressed(InputCommandFlag.Roll))
            {
                BehaviourNodeBase node = Graph.GetEntryNode(EntryNodeType.Roll);
                if (CheckTransitionAndCast(node, SkillInterruptReason.Dodge)) return true;
            }
            return false;
        }

        private bool ResolveCombat()
        {
            if (CheckTransitionAndCast(_currentNode, SkillInterruptReason.Replace)) return true;
            return false;
        }

        private bool ResolveSkill()
        {
            return false;
        }

        private bool ResolveJump()
        {
            if (_playerContext.Command.IsPressed(InputCommandFlag.Jump))
            {
                if (_playerContext.JumpCount >= Config.movementConfig.jumpCount) return false;
                
                BehaviourNodeBase node = Graph.GetEntryNode(EntryNodeType.Jump);
                if (CheckTransitionAndCast(node, SkillInterruptReason.Jump))
                {
                    _playerContext.JumpCount++;
                    return true;
                }
            }
            return false;
        }
        
        private bool CheckTransitionAndCast(BehaviourNodeBase node, SkillInterruptReason reason)
        {
            TransitionCheckResult transition = node.CheckTransition();
            if (transition.IsSuccess)
            {
                BehaviourAbilityNode nodeAbility = transition.Target as BehaviourAbilityNode;
                uint skillId = nodeAbility.SkillId;
                
                SkillExecutionCheckResult execution = _ability.CheckCast(skillId, reason);
                if (execution.IsSuccess)
                {
                    _ability.CastSkill(skillId, reason);
                    _currentNode = nodeAbility;
                    return true;
                }
            }

            return false;
        }

        #region 事件节点

        private void OnLandEvent()
        {
            BehaviourNodeBase node = Graph.GetEntryNode(EntryNodeType.Land);
            CheckTransitionAndCast(node, SkillInterruptReason.Bridge);
        }

        #endregion

        #region 初始化

        private void InitCombatGraph()
        {
            // 初始化连招图节点信息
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
        /// 初始化条件执行器
        /// </summary>
        private void InitConditionInterpreters()
        {
            _conditionInterpreters = new Dictionary<Type, ITransitionConditionInterpreter>
            {
                [typeof(ControlCommandTransitionCondition)] = new ControlCommandConditionInterpreter(Context),
                [typeof(StateTransitionCondition)] = new EntityStateTransitionConditionInterpreter(_stateMachine),
                [typeof(JumpCountTransitionCondition)] = new JumpCountTransitionConditionInterpreter(Context)
            };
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
            if (result.Code != SkillEndCode.Replaced) Reset();
        }

        #endregion

        #region 生命周期
        
        protected override void OnBound(EntityCharacter target)
        {
            _playerContext = (PlayerContext)Context;
            _config = ((PlayerEntityConfig)Config).behaviourConfig;
            
            _stateMachine = Context.Get<EntityStateMachineModule>();
            _ability = Context.Get<AbilityModule>();

            _stateMachine.OnLand += OnLandEvent;
            _ability.OnSkillEnded += OnSkillEnded;
            
            InitCombatGraph();
            InitConditionInterpreters();

            Reset();
        }

        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            DisposeGraph();
            
            _ability.OnSkillEnded -= OnSkillEnded;
        }

        public override void Tick(float deltaTime)
        {
            ResolveGraph();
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
