using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>敌人各步态共享同一套地面转换规则。</summary>
    public sealed class EnemyLocomotionState : EntityBaseState
    {
        private readonly EnemyContext _enemy;

        public override LocomotionState StateKey { get; }

        public EnemyLocomotionState(EnemyContext enemy, LocomotionState state) : base(enemy)
        {
            _enemy = enemy;
            StateKey = state;
        }

        public override void Enter()
        {
            DesiredSpeed = StateKey switch
            {
                LocomotionState.IDLE => 0f,
                LocomotionState.WALK => Config.walkSpeed,
                LocomotionState.RUN => Config.runSpeed,
                _ => throw new System.ArgumentOutOfRangeException(nameof(StateKey))
            };
        }

        protected override void CheckStateChange()
        {
            if (!StateMachine.IsGrounded) return;

            LocomotionState next = LastMoveInput == Vector2.zero
                ? LocomotionState.IDLE
                : _enemy.DesiredGait == EnemyGait.Run ? LocomotionState.RUN : LocomotionState.WALK;
            if (next != StateKey) StateMachine.ChangeState(next);
        }
    }
}
