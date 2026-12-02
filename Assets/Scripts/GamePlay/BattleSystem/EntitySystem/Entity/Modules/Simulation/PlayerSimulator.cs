namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 玩家角色模拟器，迭代玩家特有的组件
    /// </summary>
    public class PlayerSimulator : EntitySimulator
    {
        private readonly PlayerContext _playerContext;
        private readonly CombatModule _combat;

        public PlayerSimulator(PlayerContext context) : base(context)
        {
            _playerContext = context;
            _combat = context.Get<CombatModule>();
        }

        public void Tick(uint tick, float deltaTime, in EntityControlCommand command)
        {
            _playerContext.CurrentTick = tick;
            _playerContext.Command = command;
            
            // 先处理连招与技能效果，再由状态机提交基础移动意图
            _combat.Tick(deltaTime);
            _ability.Tick(deltaTime);
            _stateMachine.Tick(deltaTime);
            
            // 获取最终移动目标
            MotionResult result = _motion.ResolveMotion(deltaTime);
            
            // 视角旋转
            if ((result.Policy & ControlPolicy.LockViewRotate) == ControlPolicy.None)
                _view.Look(_playerContext.AimInput, deltaTime);        
            
            // 模型旋转
            if ((result.Policy & ControlPolicy.LockMeshRotate) == ControlPolicy.None)
                _movement.Rotate(_playerContext.MoveInput, _view.Yaw, deltaTime);                
            
            // 角色移动
            // TODO: 加入Focus锁定模式时，添加不需要旋转的八向移动
            _movement.Move(result.InputThreshold, result.DeltaPos);
            
            // 移动完成之后更新移动模式状态
            _stateMachine.UpdateMovementMode();
            
            // 动画更新
            _animation.Tick(deltaTime);
        }
        
        /// <summary>
        /// 捕获完整回滚状态。
        /// </summary>
        public PlayerSnapshot CaptureSnapshot()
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
        /// 一次性恢复完整回滚状态。
        /// </summary>
        public void RestoreSnapshot(in PlayerSnapshot state)
        {
            _stateMachine.RestoreSnapshot(state.state);
            _movement.RestoreSnapshot(state.movement);
            _view.RestoreSnapshot(state.view);
        }
    }
}