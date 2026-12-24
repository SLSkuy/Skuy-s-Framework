namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 玩家角色，装配玩家角色特有能力与模块，并托管固定Tick模拟
    /// </summary>
    public class PlayerCharacter : EntityCharacter<PlayerSnapshot>
    {
        // ========== 玩家能力组件 ==========
        private PlayerComboModule _combo;
        private PlayerAttackModule _attack;
        private PlayerLockModule _lock;
        // ========== 玩家能力组件 ==========
        
        #region 属性
        private new PlayerContext Context => (PlayerContext)base.Context;
        #endregion

        protected override EntityContext InitContext()
        {
            // EntityConfig config = Global.GetDataProxy<EntityConfigProxy>().Config;
            return new PlayerContext(this, config);
        }

        protected override LocomotionStateMachineModule InitLocomotion()
        {
            return Context.AddAbility<LocomotionStateMachineModule, PlayerLocomotionStateMachineModule>();
        }

        protected override ReactionModule InitReaction()
        {
            return Context.AddAbility<PlayerReactionModule>();
        }

        protected override SearchTargetModule InitTargetLock()
        {
            _lock = Context.AddAbility<PlayerLockModule>();
            return _lock;
        }

        protected override void InitCharacterCapacity()
        {
            _combo = Context.AddAbility<PlayerComboModule>();
            _attack = Context.AddAbility<PlayerAttackModule>();
        }

        #region 玩家模拟入口

        /// <summary>
        /// 更新玩家控制命令
        /// </summary>
        public void UpdateCommand(in EntityControlCommand command)
        {
            Context.Command = command;
        }

        public override void Tick(uint tick, float deltaTime)
        {
            Context.CurrentTick = tick;
            
            // 先处理连招与技能效果，再由状态机提交基础移动意图
            _attack.Tick(deltaTime);
            _action.Tick(deltaTime);
            _stateMachine.Tick(deltaTime);
            
            // 获取最终移动目标
            MotionResult motion = _motion.ResolveMotion(deltaTime);
            AdsorptionMotionResult adsorptionMotion = _lock.TickAttackAdsorption(motion, deltaTime);
            
            // 视角旋转
            if ((motion.Policy & ControlPolicy.LockViewRotate) == ControlPolicy.None)
                _view.Look(Context.AimInput, deltaTime);

            // 当前需要进行攻击吸附
            if (adsorptionMotion.IsAdsorption)
            {
                _movement.RotateTo(adsorptionMotion.TargetYaw);
                _movement.Move(1f, adsorptionMotion.AdsorptionDeltaPos);    // 攻击吸附默认输入预制为 1
            }
            else
            {
                if (motion.RotateToMoveInput)
                    _movement.RotateTo(motion.Yaw);
                else if ((motion.Policy & ControlPolicy.LockMeshRotate) == ControlPolicy.None)
                    _movement.Rotate(Context.MoveInput, Yaw, deltaTime);
                _movement.Move(motion.InputThreshold, motion.DeltaPos);
            }
            
            // 移动完成之后更新移动模式状态
            _stateMachine.UpdateMovementMode();
            
            // 动画更新
            _animation.Tick(deltaTime);
        }

        /// <summary>
        /// 获取快照状态
        /// </summary>
        public override PlayerSnapshot CaptureSnapshot()
        {
            StateSnapshot state = _stateMachine.CaptureSnapshot();
            MovementSnapshot movement = _movement.CaptureSnapshot();
            ViewSnapshot view = _view.CaptureSnapshot();

            return new PlayerSnapshot
            {
                state = state,
                movement = movement,
                view = view,
            };
        }

        /// <summary>
        /// 写回模拟状态，不改画面采样
        /// </summary>
        public override void RestoreSnapshot(in PlayerSnapshot state)
        {
            _stateMachine.RestoreSnapshot(state.state);
            _movement.RestoreSnapshot(state.movement);
            _view.RestoreSnapshot(state.view);
        }

        #endregion

        #region 画面插值

        /// <summary>
        /// 写回模拟状态并让画面立刻对齐快照，玩家特有方法，用于处理预测/回滚情况
        /// </summary>
        public void ApplySnapshotAndVisual(in PlayerSnapshot state)
        {
            RestoreSnapshot(state);
            _visualPresentation.SnapToAuthority();
        }

        #endregion
    }
}
