using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体待机状态
    /// </summary>
    public class EntityIdleState : EntityLocomotionState
    {
        public override EntityState StateKey => EntityState.IDLE;

        public EntityIdleState(EntityContext context) : base(context) { }

        #region 状态控制

        public override void Enter()
        {
            Context.DesiredSpeed = 0;
            
            // 进入IDLE状态，清除残留操作请求
            Context.ResetRequest();
            Context.IsRunning = false;
        }

        protected override void CheckStateChange()
        {
            if (CheckGroundTransitions()) return;
            
            if (LastMoveInput == Vector2.zero) return;
            
            if(CheckRunRequest()) return;

            _stateMachine.ChangeState(EntityState.WALK);
        }

        #endregion
    }
}
