using Framework;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 管理连招图和当前 Tick 的输入裁决，将合法派生交给技能系统执行
    /// </summary>
    public class CombatBehaviourModule : BehaviourModule
    {
        private LockOnModule _lockOn;
        
        #region 属性
        private new PlayerContext Context => (PlayerContext)base.Context;
        #endregion

        #region 行为图解析

        private void ResolveCommand()
        {
            if (ResolveDodge()) return;
            if (ResolveRoll()) return;
            if (ResolveCombat()) return;
            if (ResolveSkill()) return;
            if (ResolveJump()) return;
            ResolveLock();
            
            // 处理移动输入的打断操作
            InputCommandState locomotionState = Context.Command.GetCommandState(InputCommandFlag.Locomotion);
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
            if (Context.Command.IsPressed(InputCommandFlag.Run))
            {
                BehaviourNodeBase node = Graph.GetEntryNode(EntryNodeType.Dodge);
                if (CheckTransitionAndCast(node, SkillInterruptReason.Dodge)) return true;
            }
            return false;
        }

        private bool ResolveRoll()
        {
            if (Context.Command.IsPressed(InputCommandFlag.Roll))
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
            if (Context.Command.IsPressed(InputCommandFlag.Jump))
            {
                if (Context.JumpCount >= Config.movementConfig.jumpCount) return false;
                
                BehaviourNodeBase node = Graph.GetEntryNode(EntryNodeType.Jump);
                if (CheckTransitionAndCast(node, SkillInterruptReason.Jump))
                {
                    Context.JumpCount++;
                    return true;
                }
            }
            return false;
        }

        private void ResolveLock()
        {
            if (Context.Command.IsPressed(InputCommandFlag.Lock))
            {
                _lockOn.Lock();
            }
        }

        #endregion
        
        #region 初始化

        protected override void InitConditionInterpreters()
        {
            _conditionInterpreters[typeof(ControlCommandTransitionCondition)] = new ControlCommandConditionInterpreter(Context);
            _conditionInterpreters[typeof(JumpCountTransitionCondition)] = new JumpCountTransitionConditionInterpreter(Context);
        }

        #endregion
        
        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            _lockOn = Context.Get<LockOnModule>();
            base.OnBound(target);
        }

        public override void Tick(float deltaTime)
        {
            ResolveCommand();
        }
        
        #endregion
    }
}
