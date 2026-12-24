using UnityEngine;
using Utils;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 敌怪角色，装配敌怪角色特有能力与模块，并托管固定Tick模拟
    /// </summary>
    public class EnemyCharacter : EntityCharacter<EnemySnapshot>
    {
        // ========== 敌人能力组件 ==========
        private EnemyAttackModule _attack;
        private EnemyLockModule _lock;
        // ========== 敌人能力组件 ==========

        #region 属性
        private new EnemyContext Context => (EnemyContext)base.Context;
        private EnemyEntityConfig Config => (EnemyEntityConfig)config;
        #endregion

        #region 行为树接口
        
        // ========== 条件接口 ==========
        // ========== 条件接口 ==========
        // ========== 条件接口 ==========

        /// <summary>
        /// 当前锁定目标是否有效
        /// </summary>
        public bool IsTargetValid()
        {
            return BattleSystemUtils.IsTargetValid(this, Context.LockTarget);
        }

        /// <summary>
        /// 判断当前锁定目标是否仍在追踪范围内
        /// </summary>
        public bool IsTargetInTrackingRange()
        {
            if (!BattleSystemUtils.IsTargetValid(this, Context.LockTarget)) return false;

            EnemyAttackConfig attackConfig = Config.attackConfig;
            float trackingRange = Mathf.Max(attackConfig.searchRange, attackConfig.loseTargetRange);
            return GetTargetPlanarDistanceSquared() <= trackingRange * trackingRange;
        }

        public bool IsTargetBeyondWalkRange()
        {
            if (!BattleSystemUtils.IsTargetValid(this, Context.LockTarget)) return false;

            EnemyAttackConfig attackConfig = Context.Config.attackConfig;
            float walkRange = attackConfig.walkRange;
            return GetTargetPlanarDistanceSquared() > walkRange * walkRange;
        }

        /// <summary>
        /// 判断当前锁定目标是否位于水平朝向的允许夹角内
        /// </summary>
        public bool IsFacingTarget(float facingTolerance = 5f)
        {
            EntityCharacter target = Context.LockTarget;
            if (!BattleSystemUtils.IsTargetValid(this, target)) return false;

            Vector3 offset = target.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= Mathf.Epsilon) return true;

            Vector3 forward = Vector3.ProjectOnPlane(MeshForward, Vector3.up);
            if (forward.sqrMagnitude <= Mathf.Epsilon) return false;

            float alignment = Vector3.Dot(forward.normalized, offset.normalized);
            return alignment >= Mathf.Cos(facingTolerance * Mathf.Deg2Rad);
        }
        
        // ========== 条件接口 ==========
        // ========== 条件接口 ==========
        // ========== 条件接口 ==========

        // ========== 行为任务接口 ==========
        // ========== 行为任务接口 ==========
        // ========== 行为任务接口 ==========
        
        public bool SearchAndLockTarget()
        {
            return _lock.FindAndLockTarget();
        }
        
        /// <summary>
        /// 提交模型转向当前锁定目标的运动请求
        /// </summary>
        public void FaceTarget()
        {
            EntityCharacter target = Context.LockTarget;
            if (!BattleSystemUtils.IsTargetValid(this, target)) return;

            Vector2 direction = (target.transform.position - transform.position).ToPlane();
            if (direction.sqrMagnitude <= Mathf.Epsilon) return;

            _motion.SubmitRotate(new RotateMotionRequest(direction.ToYaw()), MotionPriority.Locomotion);
        }
        
        // ========== 行为任务接口 ==========
        // ========== 行为任务接口 ==========
        // ========== 行为任务接口 ==========

        private float GetTargetPlanarDistanceSquared()
        {
            return MathUtils.PlanarDistanceSquared(transform.position, Context.LockTarget.transform.position);
        }

        #endregion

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
        
        #region 初始化
        protected override EntityContext InitContext() => new EnemyContext(this, config);
        protected override LocomotionStateMachineModule InitLocomotion() => Context.AddAbility<LocomotionStateMachineModule, EnemyLocomotionStateMachineModule>();
        protected override ReactionModule InitReaction() => Context.AddAbility<ReactionModule>();

        protected override SearchTargetModule InitTargetLock()
        {
            _lock = (EnemyLockModule)Context.AddAbility<SearchTargetModule, EnemyLockModule>();
            return _lock;
        }
        
        protected override void InitCharacterCapacity() => _attack = Context.AddAbility<EnemyAttackModule>();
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
