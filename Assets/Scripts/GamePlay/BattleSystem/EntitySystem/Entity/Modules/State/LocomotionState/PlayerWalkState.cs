using UnityEngine;

namespace GamePlay.BattleSystem
{
    public sealed class PlayerWalkState : EntityWalkState
    {
        public PlayerWalkState(PlayerContext context) : base(context) { }

        protected override void CheckStateChange()
        {
            if (LastMoveInput == Vector2.zero)
            {
                StateMachine.ChangeState(LocomotionState.IDLE);
                return;
            }

            if (StateMachine.IsGrounded && ((PlayerContext)Context).RunRequest)
            {
                StateMachine.ChangeState(LocomotionState.RUN);
                return;
            }
        }
    }
}
