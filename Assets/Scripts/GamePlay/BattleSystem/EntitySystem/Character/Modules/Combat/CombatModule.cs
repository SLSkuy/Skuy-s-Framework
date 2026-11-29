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
        private EntityStateMachineModule _stateMachine;
        private AbilityModule _ability;
        private CombatConfig _config;
        
        /// <summary> 条件解释器，按条件配置的实际类型注册 </summary>
        private Dictionary<Type, ITransitionConditionInterpreter> _conditionInterpreters;

        #region 连招图管理
        /// <summary>连招图实例</summary>
        public CombatGraph Graph { get; private set; }
        /// <summary>当前连招节点</summary>
        public ICombatGraphNode CurrentNode { get; private set; }
        
        /// <summary>当前是否处于根节点，即没有进行任何连招</summary>
        public bool IsRootNode => CurrentNode == Graph.rootNode;
        #endregion

        #region 属性
        public override ModuleType Type => ModuleType.Combat;
        #endregion

        /// <summary>
        /// 仅尝试本 Tick 按下的最高优先级命令，不保留或重试输入
        /// </summary>
        public void ResolveCommand(in EntityControlCommand command)
        {
            // 闪避处理
            if (command.IsPressed(InputCommandFlags.Run))
            {
                CombatGraphDodgeNode node = Graph.dodgeNode;
                if (CheckTransitionAndSkill(node, InputCommandFlags.Run, 
                        InputCommandState.Pressed, SkillInterruptReason.Dodge))
                    return;
            }
            
            // 翻滚处理
            if (command.IsPressed(InputCommandFlags.Roll))
            {
                CombatGraphRollNode node = Graph.rollNode;
                if (CheckTransitionAndSkill(node, InputCommandFlags.Roll,
                        InputCommandState.Pressed, SkillInterruptReason.Dodge))
                    return;
            }
            
            // 按照优先级处理技能按键
            // 处理技能间的派生
            foreach (InputCommandFlags input in _config.commandPriorities)
            {
                InputCommandState state = command.GetCommandState(input);
                if(state == InputCommandState.None) continue;   // 没有对应输入命令

                if (CheckTransitionAndSkill(CurrentNode, input, state, SkillInterruptReason.Replace))
                {
                    // 技能释放成功
                    return;
                }
            }

            // 跳跃处理
            if (command.IsPressed(InputCommandFlags.Jump))
            {
                CombatGraphJumpNode node = Graph.jumpNode;
                if (Context.JumpCount < Config.movementConfig.jumpCount)
                {
                    // 计算跳跃次数
                    if (CheckTransitionAndSkill(node, InputCommandFlags.Jump, InputCommandState.Pressed,
                            SkillInterruptReason.Jump))
                    {
                        Context.JumpCount++;
                        return;
                    }
                }
            }
            
            // 处理移动输入的打断操作
            InputCommandState locomotionState = command.GetCommandState(InputCommandFlags.Locomotion);
            if (locomotionState is InputCommandState.Pressed or InputCommandState.Held)
            {
                if (_ability.CheckInterrupt(SkillInterruptReason.Locomotion))
                {
                    _ability.InterruptSkill(SkillInterruptReason.Locomotion);
                    return;
                }
            }
        }

        /// <summary>
        /// 同步检测转换和技能释放是否满足并执行释放
        /// </summary>
        private bool CheckTransitionAndSkill(ICombatGraphNode node, InputCommandFlags input, 
            InputCommandState state, SkillInterruptReason reason)
        {
            TransitionCheckResult transitionCheck = node.CheckTransition(input, state);
            if (transitionCheck.IsSuccess)
            {
                CombatGraphNode targetNode = (CombatGraphNode)transitionCheck.TargetNode; 
                uint skillId = targetNode.SkillId;
                
                SkillExecutionCheckResult skillCheck = _ability.CheckCast(skillId, reason);
                if (skillCheck.IsSuccess)
                {
                    _ability.CastSkill(skillId, reason);
                    CurrentNode = targetNode;
                    return true;
                }
            }

            return false;
        }

        private void InitCombatGraph()
        {
            // 初始化连招图节点信息
            Graph = _config.CreateRuntimeCombatGraph();
            foreach (CombatGraphNode node in Graph.nodes)
            {
                SkillInstance instance = _ability.RegisterSkill(node.SkillId);
                node.BindSkillInstance(instance);     
                node.OnTransitionCheck += OnTransitionCheck;
            }   
            
            Graph.rootNode.OnTransitionCheck += OnTransitionCheck;
            Graph.dodgeNode.OnTransitionCheck += OnTransitionCheck;
            Graph.rollNode.OnTransitionCheck += OnTransitionCheck;
            Graph.jumpNode.OnTransitionCheck += OnTransitionCheck;
        }

        /// <summary>
        /// 初始化条件执行器
        /// </summary>
        private void InitConditionInterpreters()
        {
            _conditionInterpreters = new Dictionary<Type, ITransitionConditionInterpreter>
            {
                [typeof(EntityStateTransitionCondition)] = new EntityStateTransitionConditionInterpreter(_stateMachine),
                [typeof(JumpCountTransitionCondition)] = new JumpCountTransitionConditionInterpreter(Context)
            };
        }
        
        #region 事件回调

        private bool OnTransitionCheck(ITransitionCondition[] conditions)
        {
            foreach (ITransitionCondition condition in conditions)
            {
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
            _stateMachine = Context.Get<EntityStateMachineModule>();
            _ability = Context.Get<AbilityModule>();
            
            _config = Config.combatConfig;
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
        
        public override void Reset()
        {
            CurrentNode = Graph.rootNode;
        }

        private void DisposeGraph()
        {
            CurrentNode = null;
            Graph?.Dispose();
        }
        
        #endregion
    }
}
