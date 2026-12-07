using Framework;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体最基础状态，持有 EntityContext，提供所有状态共有属性
    /// </summary>
    public abstract class EntityBaseState : StateBase<LocomotionState>
    {
        protected readonly EntityContext Context;
        protected readonly LocomotionStateMachineModule StateMachine;
        protected readonly MotionModule Motion;

        #region 基础状态属性
        protected MovementConfig Config => Context.Config.movementConfig;
        
        protected Vector2 LastMoveInput => Context.MoveInput;
        
        protected float DesiredSpeed { get => Context.DesiredSpeed; set => Context.DesiredSpeed = value; }
        protected bool RunRequest => Context.RunRequest;
        #endregion

        protected EntityBaseState(EntityContext context) : base(context.Get<LocomotionStateMachineModule>().LocomotionFSM)   // 通用基类只看到状态机
        {
            Context = context;
            StateMachine = context.Get<LocomotionStateMachineModule>();
            Motion = context.Get<MotionModule>();
        }
        
        protected override void Tick(float deltaTime)
        {
            // 提交移动请求
            Motion.SubmitHorizontal(new HorizontalMotionRequest(DesiredSpeed, deltaTime, LastMoveInput.magnitude), MotionPriority.Locomotion);
            Motion.SubmitControlPolicy(new ControlPolicyRequest(ControlPolicy.None), MotionPriority.Locomotion);
        }
        
        protected bool CheckRunRequest()
        {
            // 处于地面状态才能进行RUN状态切换
            if (RunRequest && StateMachine.IsGrounded)
            {
                StateMachine.ChangeState(LocomotionState.RUN);
                return true;
            }

            return false;
        }
    }
}
