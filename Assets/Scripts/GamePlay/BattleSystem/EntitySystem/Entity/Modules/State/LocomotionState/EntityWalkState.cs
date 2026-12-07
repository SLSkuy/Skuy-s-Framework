using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体行走状态
    /// </summary>
    public class EntityWalkState : EntityBaseState
    {
        public override LocomotionState StateKey => LocomotionState.WALK;

        public EntityWalkState(EntityContext context) : base(context) { }

        #region 状态控制

        public override void Enter()
        {
            DesiredSpeed = Config.walkSpeed;
        }

        protected override void CheckStateChange()
        {
            // 停止移动 → IDLE；按住 Sprint → SPRINT；toggle 开启 → RUN；否则留 WALK
            if (LastMoveInput == Vector2.zero) _stateMachine.ChangeState(LocomotionState.IDLE);

            if (CheckRunRequest()) return;
        }

        #endregion
    }
}
