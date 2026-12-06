using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 敌怪角色，装配敌怪角色特有能力与模块，并托管固定Tick模拟
    /// </summary>
    public class EnemyCharacter : EntityCharacter<EnemySnapshot>
    {
        [SerializeField] 
        private Transform lockPoint;
        
        #region 属性
        private new EnemyContext Context => (EnemyContext)base.Context;
        #endregion

        protected override EntityContext InitContext()
        {
            return new EnemyContext(this, config);
        }

        protected override BehaviourModule InitBehaviour()
        {
            return Context.AddAbility<BehaviourTreeModule>();
        }

        #region 锁定

        public Transform Lock()
        {
            // TODO: 显示被锁定标志
            return lockPoint;
        }

        public void Unlock()
        {
            // TODO: 解除被锁定标志
        }

        #endregion

        #region 敌怪模拟入口

        public override void Tick(uint tick, float deltaTime)
        {
            Context.CurrentTick = tick;
            
            _behaviour.Tick(deltaTime);
            _ability.Tick(deltaTime);
            _stateMachine.Tick(deltaTime);
            
            // 获取最终移动目标
            MotionResult result = _motion.ResolveMotion(deltaTime);
            
            // 视角旋转
            if ((result.Policy & ControlPolicy.LockViewRotate) == ControlPolicy.None)
                _view.Look(Context.AimInput, deltaTime);        
            
            // 模型旋转
            if ((result.Policy & ControlPolicy.LockMeshRotate) == ControlPolicy.None)
                _movement.Rotate(Context.MoveInput, _view.Yaw, deltaTime);                
            
            // 角色移动
            // TODO: 加入Focus锁定模式时，添加不需要旋转的八向移动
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
    }
}