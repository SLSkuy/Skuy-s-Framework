namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 敌怪角色，装配敌怪角色特有能力与模块，并托管固定Tick模拟
    /// </summary>
    public class EnemyCharacter : EntityCharacter<EnemySnapshot>
    {
        private EnemyAttackModule _attack;

        #region 属性
        private new EnemyContext Context => (EnemyContext)base.Context;
        #endregion

        protected override EntityContext InitContext()
        {
            return new EnemyContext(this, config);
        }

        protected override LocomotionStateMachineModule InitLocomotion()
        {
            return Context.AddAbility<LocomotionStateMachineModule, EnemyLocomotionStateMachineModule>();
        }

        protected override ReactionModule InitReaction()
        {
            return Context.AddAbility<ReactionModule>();
        }

        protected override SearchTargetModule InitTargetLock()
        {
            return Context.AddAbility<SearchTargetModule, EnemyLockModule>();
        }

        protected override void InitCharacterCapacity()
        {
            _attack = Context.AddAbility<EnemyAttackModule>();
        }

        #region 敌怪模拟入口

        public override void Tick(uint tick, float deltaTime)
        {
            Context.CurrentTick = tick;
            
            _attack.Tick(deltaTime);
            _action.Tick(deltaTime);
            _stateMachine.Tick(deltaTime);
            
            // 获取最终移动目标
            MotionResult result = _motion.ResolveMotion(deltaTime);
            
            // 视角旋转
            if ((result.Policy & ControlPolicy.LockViewRotate) == ControlPolicy.None)
                _view.Look(Context.AimInput, deltaTime);
            
            // 模型旋转
            if (result.RotateToMoveInput)
                _movement.RotateTo(result.Yaw);
            else if ((result.Policy & ControlPolicy.LockMeshRotate) == ControlPolicy.None)
                _movement.Rotate(Context.MoveInput, Yaw, deltaTime);
            
            // 角色移动
            _movement.Move(result.InputThreshold, result.DeltaPos);
            
            // 移动完成之后更新移动模式状态
            _stateMachine.UpdateMovementMode();
            
            // 动画更新
            _animation.Tick(deltaTime);
        }

        public override EnemySnapshot CaptureSnapshot()
        {
            return default;
        }

        public override void RestoreSnapshot(in EnemySnapshot snapshot)
        {
            
        }
        
        #endregion

        #region 事件回调

        protected override void OnBorn()
        {
            // 出生动画播放完毕之后再开始行为树逻辑
            _attack.StartBehaviourTree();
        }

        #endregion
    }
}
