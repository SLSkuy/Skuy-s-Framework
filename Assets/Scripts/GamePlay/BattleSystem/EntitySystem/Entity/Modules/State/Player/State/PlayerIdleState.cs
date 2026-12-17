using UnityEngine;

namespace GamePlay.BattleSystem
{
    public sealed class PlayerIdleState : EntityIdleState
    {
        public PlayerIdleState(PlayerContext context) : base(context) { }

        protected override void CheckStateChange()
        {
            if (LastMoveInput == Vector2.zero) return;

            if (StateMachine.IsGrounded && ((PlayerContext)Context).RunRequest)
            {
                StateMachine.ChangeState(LocomotionState.RUN);
                return;
            }

            _stateMachine.ChangeState(LocomotionState.WALK);
        }
    }
}
