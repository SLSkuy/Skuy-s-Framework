using UnityEngine;

namespace GamePlay.BattleSystem
{
    public class EntityRunState : EntityLocomotionState
    {
        public override EntityState StateKey => EntityState.RUN;

        public EntityRunState(EntityContext context) : base(context) { }

        #region 状态控制

        public override void Enter()
        {
            Context.DesiredSpeed = Config.runSpeed;
        }

        protected override void CheckStateChange()
        {
            if (CheckGroundTransitions()) return;

            // 停止移动才转换回 IDLE
            if (LastMoveInput == Vector2.zero) _stateMachine.ChangeState(EntityState.IDLE);
            
            // 奔跑状态下直接消耗奔跑请求
            if(RunRequest) Context.RunRequest = false;
            
            // 奔跑界面释放Sprint不再切换回 Walk 状态
            // else if(!IsRunning) _stateMachine.ChangeState(EntityState.WALK);
        }

        #endregion
    }
}
