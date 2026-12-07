using System;
using Framework;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 托管角色状态注册、固定 Tick 更新与状态回滚。
    /// </summary>
    public class LocomotionStateMachineModule : EntitySnapshotModuleBase<StateSnapshot>
    {
        private CharacterController _controller;

        #region 移动状态
        /// <summary>移动状态有限状态机</summary>
        public StateMachine<LocomotionState> LocomotionFSM { get; } = new();
        /// <summary>速度状态</summary>
        public LocomotionState LocomotionState => LocomotionFSM.CurrentState;
        #endregion
        
        #region 移动模式
        /// <summary>移动模式（地面/浮空）</summary>
        public MovementMode MovementMode { get; private set; }
        public bool IsGrounded => MovementMode == MovementMode.Grounded;
        #endregion

        #region 事件
        public event Action OnLand;
        public event Action<MovementMode, MovementMode> OnMovementModeChanged;
        #endregion
        
        /// <summary>
        /// 切换到已注册的角色状态。
        /// </summary>
        public void ChangeState(LocomotionState state)
        {
            LocomotionFSM.ChangeState(state);
        }
        
        /// <summary>
        /// 注册默认状态，派生模块可追加或替换角色专属状态。
        /// </summary>
        protected virtual void RegisterStates()
        {
            LocomotionFSM.RegisterState(new EntityIdleState(Context));
            LocomotionFSM.RegisterState(new EntityWalkState(Context));
            LocomotionFSM.RegisterState(new EntityRunState(Context));
        }

        /// <summary>在位移结束后更新地面或浮空模式</summary>
        public void UpdateMovementMode()
        {
            if (!_controller.isGrounded)
            {
                if (MovementMode != MovementMode.Airborne)
                {
                    MovementMode oldMode = MovementMode;
                    MovementMode = MovementMode.Airborne;
                    OnMovementModeChanged?.Invoke(oldMode, MovementMode);
                }
            }
            else
            {
                if (MovementMode != MovementMode.Grounded)
                {
                    MovementMode oldMode = MovementMode;
                    MovementMode = MovementMode.Grounded;
                    OnLand?.Invoke();
                    OnMovementModeChanged?.Invoke(oldMode, MovementMode);
                }
            }
        }

        #region 快照逻辑

        public override StateSnapshot CaptureSnapshot()
        {
            return new StateSnapshot
            {
                state = LocomotionState,
                lastMoveInput = Context.MoveInput,
                lastAimInput = Context.AimInput,
                locomotionSpeed = Context.DesiredSpeed,
            };
        }

        public override void RestoreSnapshot(in StateSnapshot state)
        {
            // TODO: 提供单独的回滚入口而不是直接切换状态
            ChangeState(state.state);
            
            // Enter 仅初始化新动作；回滚后覆盖为权威进度，同状态恢复也必须写回
            Context.MoveInput = state.lastMoveInput;
            Context.AimInput = state.lastAimInput;
            Context.DesiredSpeed = state.locomotionSpeed;
        }

        #endregion

        #region 生命周期
        
        /// <summary>
        /// 绑定时注册角色状态，等待所有能力就绪后进入初始状态
        /// </summary>
        protected override void OnBound(EntityCharacter target)
        {
            _controller = target.GetComponent<CharacterController>();
            
            RegisterStates();
        }

        protected override void OnUnbound(EntityCharacter target)
        {
            OnLand = null;
            OnMovementModeChanged = null;
        }

        /// <summary>
        /// 由实体模拟推进一次状态更新
        /// </summary>
        public override void Tick(float deltaTime)
        {
            LocomotionFSM.Update(deltaTime);
        }
                
        public override void Reset()
        {
            LocomotionFSM.Stop();
        }

        #endregion
    }
}