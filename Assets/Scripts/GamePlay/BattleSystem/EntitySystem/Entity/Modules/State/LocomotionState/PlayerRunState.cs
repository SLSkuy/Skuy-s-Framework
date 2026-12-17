using UnityEngine;

namespace GamePlay.BattleSystem
{
    public sealed class PlayerRunState : EntityRunState
    {
        public PlayerRunState(PlayerContext context) : base(context) { }

        protected override void CheckStateChange()
        {
            // 停止移动才转换回 IDLE，浮空状态保持之前的移动速度，不再空中进行切换
            if (LastMoveInput == Vector2.zero && StateMachine.IsGrounded) _stateMachine.ChangeState(LocomotionState.IDLE);
        }
    }
}
