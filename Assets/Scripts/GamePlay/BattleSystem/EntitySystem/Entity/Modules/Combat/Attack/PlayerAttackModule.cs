using Framework;
using UnityEngine;
using Utils;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 玩家战斗命令的统一入口，每个 Tick 最多提交一个主动动作
    /// </summary>
    public sealed class PlayerAttackModule : PlayerModuleBase
    {
        private ActionModule _action;
        private SkillModule _skill;
        private PlayerComboModule _combo;
        
        private readonly InputBuffer _attackBuffer = new();
        private readonly InputBuffer _dodgeBuffer = new();
        private readonly InputBuffer _jumpBuffer = new();

        #region 主动输入控制

        private void ResolveCommand(in EntityControlCommand command, uint tick)
        {
            if (command.IsPressed(InputCommandFlag.SkillQ) && TryCast(Config.skillQ)) return;
            if (command.IsPressed(InputCommandFlag.SkillE) && TryCast(Config.skillE)) return;
            if (command.IsPressed(InputCommandFlag.SkillX) && TryCast(Config.skillX)) return;

            if (_dodgeBuffer.Peek(tick) != InputCommandFlag.None && TryDodge()) return;

            InputCommandFlag attack = _attackBuffer.Peek(tick);
            if (TryAttack(attack)) return;  // 判断当前能否攻击

            if (_jumpBuffer.Peek(tick) != InputCommandFlag.None && TryJump()) return;
            
            // 判断是否有移动输入，且能打断当前的主动行为
            if (command.GetCommandState(InputCommandFlag.Locomotion) is InputCommandState.Pressed or InputCommandState.Held)
                _action.TryInterrupt(ActionInterruptReason.Locomotion);
        }

        private bool TryAttack(InputCommandFlag command)
        {
            if (command == InputCommandFlag.None) return false; // 没有控制输入，不应用缓存
            
            ComboAttackResult result = _combo.TryAttack(command);
            if (result.IsSuccess) return false;
            if (!result.WaitForWindow) // 连招派生失败，清空缓冲
            {
                _attackBuffer.Clear();
                return false;
            }
            
            return true;
        }

        private bool TryCast(uint skillId)
        {
            if (skillId == 0) return false;

            return _skill.TryCastSkill(new SkillCastRequest(skillId, direction: Character.Forward));
        }

        private bool TryJump()
        {
            if (Config.jumpAction == 0) return false;
            
            return _action.TryCastAction(new ActionRequest(Config.jumpAction,
                ActionType.Jump, ActionInterruptReason.Jump));
        }

        private bool TryDodge()
        {
            if (Config.dodgeAction == 0) return false;

            // 根据输入方向进行闪避
            Vector3? dir = null;
            if (Context.MoveInput != Vector2.zero)
            {
                dir = Context.MoveInput.RotateVectorY(Character.Yaw).ToWorld();
            }

            // TODO: 闪避改为技能释放
            return _action.TryCastAction(new ActionRequest(Config.dodgeAction,
                ActionType.Dodge, ActionInterruptReason.Dodge, direction: dir));
        }

        #endregion
        
        private void RecordInput(in EntityControlCommand command, uint tick)
        {
            if (command.IsPressed(InputCommandFlag.Run)) _dodgeBuffer.Record(InputCommandFlag.Run, tick);
            if (command.IsPressed(InputCommandFlag.Jump)) _jumpBuffer.Record(InputCommandFlag.Jump, tick);
            
            if (command.IsPressed(InputCommandFlag.PrimaryAttack))
                _attackBuffer.Record(InputCommandFlag.PrimaryAttack, tick);
            else if (command.IsPressed(InputCommandFlag.SpecialAttack))
                _attackBuffer.Record(InputCommandFlag.SpecialAttack, tick);
        }
        
        private void ClearInput()
        {
            _attackBuffer.Clear();
            _dodgeBuffer.Clear();
            _jumpBuffer.Clear();
        }

        #region 事件回调

        private void OnActionStarted(ActionContext action)
        {
            if (action.Type == ActionType.Attack)   // 连招释放成功，不清空闪避缓冲
            {
                _attackBuffer.Clear();
                _jumpBuffer.Clear();
                return;
            }

            ClearInput();
        }

        #endregion

        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            _action = Context.Get<ActionModule>();
            _skill = Context.Get<SkillModule>();
            _combo = Context.Get<PlayerComboModule>();
            
            _action.ActionStarted += OnActionStarted;
            
            Context.Events.HealthDepleted += ClearInput;
            Context.Events.AttackReset += _attackBuffer.Clear;
        }
        
        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            oldTarget.Context.Events.HealthDepleted -= ClearInput;
            oldTarget.Context.Events.AttackReset -= _attackBuffer.Clear;
            
            _action.ActionStarted -= OnActionStarted;
        }

        public override void Tick(float deltaTime)
        {
            if (!IsEnabled || !Context.Alive) return;

            RecordInput(Context.Command, Context.CurrentTick);
            ResolveCommand(Context.Command, Context.CurrentTick);
        }

        public override void Reset()
        {
            ClearInput();
        }

        #endregion
    }
}
