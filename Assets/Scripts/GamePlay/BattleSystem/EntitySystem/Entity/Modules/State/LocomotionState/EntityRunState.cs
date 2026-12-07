using UnityEngine;

namespace GamePlay.BattleSystem
{
    public class EntityRunState : EntityBaseState
    {
        public override LocomotionState StateKey => LocomotionState.RUN;

        public EntityRunState(EntityContext context) : base(context) { }

        #region 状态控制

        public override void Enter()
        {
            DesiredSpeed = Config.runSpeed;
        }

        protected override void CheckStateChange()
        {
            // 停止移动才转换回 IDLE，浮空状态保持之前的移动速度，不再空中进行切换
            if (LastMoveInput == Vector2.zero && StateMachine.IsGrounded) _stateMachine.ChangeState(LocomotionState.IDLE);
        }

        #endregion
    }
}
