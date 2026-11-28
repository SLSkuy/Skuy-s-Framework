namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 单机、预测与权威模式共用的实体模拟实现。
    /// </summary>
    public sealed class EntitySimulator
    {
        private readonly EntityContext _context;
        private readonly EntityStateMachineModule _stateMachine;
        private readonly MovementModule _movement;
        private readonly ViewModule _view;
        private readonly AbilityModule _ability;
        private readonly CombatModule _combat;
        private readonly MotionModule _motion;
        private readonly AnimationModule _animation;

        /// <summary>
        /// 创建实体模拟并绑定运行上下文。
        /// </summary>
        public EntitySimulator(EntityContext context)
        {
            _context = context;
            _stateMachine = context.Get<EntityStateMachineModule>();
            _movement = context.Get<MovementModule>();
            _view = context.Get<ViewModule>();
            _ability = context.Get<AbilityModule>();
            _combat = context.Get<CombatModule>();
            _motion = context.Get<MotionModule>();
            _animation = context.Get<AnimationModule>();
        }

        /// <summary>
        /// 应用完整命令并推进一个固定 Tick。
        /// </summary>
        public void Step(uint tick, float deltaTime, in EntityControlCommand command)
        {
            _context.CurrentTick = tick;
            _context.UpdateContext(command);
            
            // 处理提交本Tick移动意图
            // 顺序不能变，先处理连招请求，技能组件接收到释放的请求，处理对应的技能效果
            // 提交移动请求，然后再处理默认的移动请求，最后处理物理移动更新
            _combat.ResolveCommand(command);
            _ability.Tick(deltaTime);
            _stateMachine.Tick(deltaTime);
            _motion.Tick(deltaTime);    // 更新重力
            
            // 按照优先级解析目标移动信息
            MotionResult result = _motion.ResolveMotion();
            
            // 视角旋转
            if ((result.Policy & ControlPolicy.LockViewRotate) == ControlPolicy.None)
                _view.Look(_context.LastAimInput, deltaTime);        
                
            // 模型旋转
            if ((result.Policy & ControlPolicy.LockMeshRotate) == ControlPolicy.None)
                _movement.Rotate(_context.LastMoveInput, _view.Yaw, deltaTime);                
            
            // 角色移动
            // TODO: 加入Focus锁定模式时，添加不需要旋转的八向移动
            _movement.Move(result.InputThreshold, result.DeltaPos);
            
            // 动画更新
            _animation.Tick(deltaTime);
        }

        /// <summary>
        /// 捕获完整回滚状态。
        /// </summary>
        public EntitySnapshot CaptureSnapshot()
        {
            StateSnapshot state = _stateMachine.CaptureSnapshot();
            MovementSnapshot movement = _movement.CaptureSnapshot();
            ViewSnapshot view = _view.CaptureSnapshot();
            AbilitySnapshot ability = _ability.CaptureSnapshot();

            return new EntitySnapshot
            {
                state = state,
                movement = movement,
                view = view,
                ability = ability,
            };
        }

        /// <summary>
        /// 一次性恢复完整回滚状态。
        /// </summary>
        public void RestoreSnapshot(in EntitySnapshot state)
        {
            _stateMachine.RestoreSnapshot(state.state);
            _movement.RestoreSnapshot(state.movement);
            _view.RestoreSnapshot(state.view);
            _ability.RestoreSnapshot(state.ability);
        }
    }
}
