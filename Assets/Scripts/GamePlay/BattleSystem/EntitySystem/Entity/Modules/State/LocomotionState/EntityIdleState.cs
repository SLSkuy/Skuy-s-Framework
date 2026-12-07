using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体待机状态
    /// </summary>
    public class EntityIdleState : EntityBaseState
    {
        public override LocomotionState StateKey => LocomotionState.IDLE;

        public EntityIdleState(EntityContext context) : base(context) { }

        #region 状态控制

        public override void Enter()
        {
            DesiredSpeed = 0;
        }

        protected override void CheckStateChange()
        {
            if (LastMoveInput == Vector2.zero) return;
            
            if(CheckRunRequest()) return;

            _stateMachine.ChangeState(LocomotionState.WALK);
        }

        #endregion
    }
}
