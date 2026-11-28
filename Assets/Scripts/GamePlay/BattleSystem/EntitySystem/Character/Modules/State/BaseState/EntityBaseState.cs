using Framework;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体最基础状态，持有 EntityContext，提供所有状态共有属性
    /// </summary>
    public abstract class EntityBaseState : StateBase<EntityLocomotionState>
    {
        protected readonly EntityContext Context;
        protected readonly EntityStateMachineModule StateMachine;
        protected readonly MotionModule Motion;

        #region 基础状态属性
        protected MovementConfig Config => Context.Config.movementConfig;
        
        protected Vector2 LastMoveInput => Context.LastMoveInput;
        
        protected float DesiredSpeed => Context.DesiredSpeed;
        protected bool JumpRequest => Context.JumpRequest;
        protected bool RunRequest => Context.RunRequest;
        #endregion

        protected EntityBaseState(EntityContext context) : base(context.Get<EntityStateMachineModule>().StateMachine)   // 通用基类只看到状态机
        {
            Context = context;
            StateMachine = context.Get<EntityStateMachineModule>();
            Motion = context.Get<MotionModule>();
        }
        
        protected override void Tick(float deltaTime)
        {
            // 悬空时自动减少一次跳跃次数
            Context.JumpCount = StateMachine.IsGrounded ? 0 : Mathf.Max(Context.JumpCount, 1);
            
            // 提交移动请求
            Motion.SubmitHorizontal(new HorizontalMotionRequest(DesiredSpeed, deltaTime, LastMoveInput.magnitude), MotionPriority.Locomotion);
            Motion.SubmitControlPolicy(new ControlPolicyRequest(ControlPolicy.None), MotionPriority.Locomotion);
        }
        
        protected bool CheckRunRequest()
        {
            // 处于地面状态才能进行RUN状态切换
            if (RunRequest && StateMachine.IsGrounded)
            {
                StateMachine.ChangeState(EntityLocomotionState.RUN);
                return true;
            }

            return false;
        }

        protected void CheckJumpRequest()
        {
            // 释放期间不能跳跃
            if (StateMachine.IsCasting) return;
            if (!JumpRequest || Context.JumpCount >= Config.jumpCount) return;
                
            // 提交跳跃请求
            if (Motion.SubmitVertical(new VerticalMotionRequest(VerticalMotionRequestType.Velocity, Config.jumpSpeed), MotionPriority.Locomotion))
            {
                Context.JumpCount++;
            }
        }
    }
}
