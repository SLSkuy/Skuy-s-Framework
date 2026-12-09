using Framework;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 玩家实体战斗主动行为
    /// </summary>
    public class CombatActionModule : BehaviourModule
    {
        #region 属性
        private new PlayerContext Context => (PlayerContext)base.Context;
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

        private bool SkillAction()
        {
            return false;
        }

        private bool DodgeAction()
        {
            if (Context.Command.IsPressed(InputCommandFlag.Run))
            {
                BehaviourNodeBase node = Graph.GetEntryNode(EntryNodeType.Dodge);
                if (CheckTransitionAndCast(node, SkillInterruptReason.Dodge))
                {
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
                BehaviourNodeBase node = Graph.GetEntryNode(EntryNodeType.Jump);
                if (CheckTransitionAndCast(node, SkillInterruptReason.Jump))
                {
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
        
        #region 初始化
        
        protected override void InitConditionInterpreters()
        {
            _conditionInterpreters[typeof(ControlCommandTransitionCondition)] = new ControlCommandConditionInterpreter(Character);
        }
        
        #endregion

        #region 生命周期

        public override void Tick(float deltaTime)
        {
            ResolveCombatAction();
        }

        #endregion
    }
}
