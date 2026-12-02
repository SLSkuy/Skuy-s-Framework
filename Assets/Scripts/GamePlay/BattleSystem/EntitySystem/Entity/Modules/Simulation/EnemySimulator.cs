namespace GamePlay.BattleSystem
{
    public class EnemySimulator : EntitySimulator
    {
        private readonly EnemyContext _enemyContext;
        
        public EnemySimulator(EnemyContext context) : base(context)
        {
            _enemyContext = context;
        }

        public void Tick(uint tick, float deltaTime)
        {
            _enemyContext.CurrentTick = tick;
            
            _ability.Tick(deltaTime);
            _stateMachine.Tick(deltaTime);
            
            // 获取最终移动目标
            MotionResult result = _motion.ResolveMotion(deltaTime);
            
            // 视角旋转
            if ((result.Policy & ControlPolicy.LockViewRotate) == ControlPolicy.None)
                _view.Look(_enemyContext.AimInput, deltaTime);        
            
            // 模型旋转
            if ((result.Policy & ControlPolicy.LockMeshRotate) == ControlPolicy.None)
                _movement.Rotate(_enemyContext.MoveInput, _view.Yaw, deltaTime);                
            
            // 角色移动
            // TODO: 加入Focus锁定模式时，添加不需要旋转的八向移动
            _movement.Move(result.InputThreshold, result.DeltaPos);
            
            // 移动完成之后更新移动模式状态
            _stateMachine.UpdateMovementMode();
            
            // 动画更新
            _animation.Tick(deltaTime);
        }
        
        /// <summary>
        /// 捕获完整回滚状态
        /// </summary>
        public EnemySnapshot CaptureSnapshot()
        {
            StateSnapshot state = _stateMachine.CaptureSnapshot();
            MovementSnapshot movement = _movement.CaptureSnapshot();
            ViewSnapshot view = _view.CaptureSnapshot();

            return new EnemySnapshot();
        }

        /// <summary>
        /// 一次性恢复完整回滚状态
        /// </summary>
        public void RestoreSnapshot(in EnemySnapshot state)
        {
            // TODO: 应用敌怪快照
        }
    }
}