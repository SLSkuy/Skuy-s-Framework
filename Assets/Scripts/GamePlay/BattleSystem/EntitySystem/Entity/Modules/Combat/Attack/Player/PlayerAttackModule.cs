using System;
using System.Collections.Generic;
using Framework;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 解析玩家输入，通过行为图选择主动技能。
    /// </summary>
    public class PlayerAttackModule : EntityModuleBase, IPlayerModule
    {
        private AbilityModule _ability;
        
        // 连招处理
        private Dictionary<Type, ITransitionConditionInterpreter> _conditionInterpreters = new();
        private BehaviourGraph _graph;
        private BehaviourNodeBase _attackNode;
        
        // 输入缓存
        private readonly InputBuffer _attackBuffer = new();
        private readonly InputBuffer _dodgeBuffer = new();
        private readonly InputBuffer _jumpBuffer = new();

        #region 属性
        public new PlayerCharacter Character => (PlayerCharacter)base.Character;
        public new PlayerContext Context => (PlayerContext)base.Context;
        public new PlayerEntityConfig Config => Context.Config;
        
        /// <summary>当前主动行为状态</summary>
        public ActionState ActionState { get; private set; }
        #endregion

        /// <summary>
        /// 解析输入中的主动行为
        /// </summary>
        private void ResolveCombatAction()
        {
            if (SkillAction()) return;
            if (DodgeAction()) return;
            if (AttackAction()) return;
            if (JumpAction()) return;
            if (LocomotionAction()) return;
        }

        private void BufferCombatInput()
        {
            EntityControlCommand command = Context.Command;
            uint tick = Context.CurrentTick;
            if (command.IsPressed(InputCommandFlag.Run))
                _dodgeBuffer.Record(InputCommandFlag.Run, tick);
            if (command.IsPressed(InputCommandFlag.PrimaryAttack))
                _attackBuffer.Record(InputCommandFlag.PrimaryAttack, tick);
            if (command.IsPressed(InputCommandFlag.Jump))
                _jumpBuffer.Record(InputCommandFlag.Jump, tick);
        }

        private bool SkillAction()
        {
            // _dodgeBuffer.Clear();
            // _attackBuffer.Clear();
            // _jumpBuffer.Clear();   
            return false;
        }

        private bool DodgeAction()
        {
            if (Context.Command.IsPressed(InputCommandFlag.Run))
            {
                BehaviourNodeBase node = _graph.GetEntryNode(EntryNodeType.Dodge);
                if (CheckTransitionAndCast(node, SkillInterruptReason.Dodge))
                {
                    _dodgeBuffer.Clear();
                    _attackBuffer.Clear();
                    _jumpBuffer.Clear();
                    ActionState = ActionState.Dodge;
                    return true;
                }
            }
            return false;
        }

        private bool AttackAction()
        {
            if (CheckTransitionAndCast(_attackNode, SkillInterruptReason.Replace, out BehaviourNodeBase nextNode))
            {
                _attackBuffer.Clear();
                _jumpBuffer.Clear();
                ActionState = ActionState.Attack;
                _attackNode = nextNode; // 更新连招节点
                return true;
            }
            return false;
        }

        private bool JumpAction()
        {
            if (Context.Command.IsPressed(InputCommandFlag.Jump))
            {
                BehaviourNodeBase node = _graph.GetEntryNode(EntryNodeType.Jump);
                if (CheckTransitionAndCast(node, SkillInterruptReason.Jump))
                {
                    _jumpBuffer.Clear();
                    ActionState = ActionState.None;
                    return true;
                }
            }
            return false;
        }

        private bool LocomotionAction()
        {
            InputCommandState locomotionState = Context.Command.GetCommandState(InputCommandFlag.Locomotion);
            if (locomotionState is InputCommandState.Pressed or InputCommandState.Held)
            {
                if (_ability.CheckInterrupt(SkillInterruptReason.Locomotion))
                {
                    _ability.InterruptSkill(SkillInterruptReason.Locomotion);
                    ActionState = ActionState.None;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 检测转换条件和释放条件是否都满足并执行对应节点行为
        /// </summary>
        private bool CheckTransitionAndCast(BehaviourNodeBase node, SkillInterruptReason reason)
        {
            return CheckTransitionAndCast(node, reason, out _);
        }

        /// <summary>
        /// 检测转换条件和释放条件是否都满足并执行对应节点行为
        /// </summary>
        private bool CheckTransitionAndCast(BehaviourNodeBase node, SkillInterruptReason reason, out BehaviourNodeBase nextNode)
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

        private bool OnTransitionCheck(TransitionConditionBase[] conditions)
        {
            foreach (TransitionConditionBase condition in conditions)
            {
                if (!condition.isActive) continue;
                if (!_conditionInterpreters[condition.GetType()].Evaluate(condition))
                {
                    // 某一个条件不满足，节点不能进行该转换
                    return false;
                }
            }

            // 所有条件满足。可以进行转换
            return true;
        }

        #region 初始化

        private void InitBehaviourGraph()
        {
            _graph = Config.behaviourConfig.CreateRuntimeGraph();
            foreach (BehaviourAbilityNode node in _graph.nodes)
            {
                node.BindSkillInstance(_ability.GetSkillInstance(node.SkillId));
                node.OnTransitionCheck += OnTransitionCheck;
            }

            foreach (BehaviourEntryNode node in _graph.entryNodes.Values)
            {
                node.OnTransitionCheck += OnTransitionCheck;
            }
        }

        private void InitConditionInterpreters()
        {
            _conditionInterpreters = new()
            {
                [typeof(StateTransitionCondition)] = new StateTransitionConditionInterpreter(Character),
                [typeof(ControlCommandTransitionCondition)] = new ControlCommandConditionInterpreter(Character),
            };
        }

        #endregion

        #region 事件回调

        private void OnSkillEnded(SkillEndResult result)
        {
            if (result.Code != SkillEndCode.Replaced)
            {
                // 非派生，连招重头开始
                ActionState = ActionState.None;
                ResetAttackNode();
            }
        }
        
        /// <summary>
        /// 重置连招节点
        /// </summary>
        private void ResetAttackNode()
        {
            _attackNode = _graph.GetEntryNode(EntryNodeType.Combat);
            Context.Events.RaiseAttackReset();
        }

        #endregion

        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            _ability = Context.Get<AbilityModule>();
            
            Context.Events.SkillEnded += OnSkillEnded;
           
            InitConditionInterpreters();
            InitBehaviourGraph();
            ResetAttackNode();
        }

        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            oldTarget.Context.Events.SkillEnded -= OnSkillEnded;
            
            _attackNode = null;
            
            _graph.Dispose();
            _conditionInterpreters.Clear();
        }

        public override void Tick(float deltaTime)
        {
            BufferCombatInput();

            // 查询缓冲命令
            uint tick = Context.CurrentTick;
            InputCommandFlag pressed = Context.Command.flagPressed;
            Context.Command.flagPressed = pressed | _attackBuffer.Peek(tick) | _dodgeBuffer.Peek(tick) | _jumpBuffer.Peek(tick);
            ResolveCombatAction();
            
            // 恢复原指令
            Context.Command.flagPressed = pressed;
        }

        public override void Reset()
        {
            ActionState = ActionState.None;
            _attackNode = _graph.GetEntryNode(EntryNodeType.Combat);
            
            _attackBuffer.Clear();
            _dodgeBuffer.Clear();
            _jumpBuffer.Clear();
        }

        #endregion
    }
}
