using Framework;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体最基础状态，持有 EntityContext，提供所有状态共有属性
    /// </summary>
    public abstract class EntityBaseState : StateBase<EntityState>
    {
        protected readonly EntityContext Context;
        protected readonly MovementModule Movement;
        protected readonly ViewModule View;
        protected readonly AnimationModule Animation;
        protected readonly AbilityModule Ability;

        #region 基础状态属性
        protected MovementConfig Config => Context.Config.movementConfig;
        
        protected Vector2 LastMoveInput => Context.LastMoveInput;
        protected Vector2 LastAimInput => Context.LastAimInput;
        
        protected float DesiredSpeed => Context.DesiredSpeed;
        protected bool JumpRequest => Context.JumpRequest;
        protected bool RunRequest => Context.RunRequest;
        
        protected bool IsRunning => Context.IsRunning;
        protected bool IsGrounded => Movement.IsGrounded;
        #endregion

        protected EntityBaseState(EntityContext context) : base(context.Get<EntityStateMachineModule>().StateMachine)   // 通用基类只看到状态机
        {
            Context = context;
            
            Movement = context.Get<MovementModule>();
            View = context.Get<ViewModule>();
            Animation = context.Get<AnimationModule>();
            Ability = context.Get<AbilityModule>();
        }
        
        protected bool CheckRunRequest()
        {
            if (RunRequest)
            {
                Context.RunRequest = false;
                Context.IsRunning = true;
                _stateMachine.ChangeState(EntityState.RUN);
                return true;
            }

            return false;
        }

        protected void CheckJumpRequest()
        {
            if (JumpRequest)
            {
                Movement.Jump(Config.jumpSpeed, Config.jumpCount);
            }
        }
    }
}
