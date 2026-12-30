using BehaviorDesigner.Runtime;
using UnityEngine;
using Utils;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 敌怪角色，装配敌怪角色特有能力与模块，并托管固定Tick模拟
    /// </summary>
    public class EnemyCharacter : EntityCharacter<EnemySnapshot>
    {
        [SerializeField] private BehaviorTree mainBehaviorTree;
        [SerializeField] private BehaviorTree skillBehaviorTree;

        // ========== 敌人能力组件 ==========
        private EnemyAttackModule _attack;
        private EnemyLockModule _lock;
        // ========== 敌人能力组件 ==========

        #region 属性
        private new EnemyContext Context => (EnemyContext)base.Context;
        private EnemyEntityConfig Config => (EnemyEntityConfig)config;
        
        /// <summary>实体主行为树</summary>
        internal BehaviorTree MainBehaviorTree => mainBehaviorTree;
        /// <summary>技能流程行为树</summary>
        internal BehaviorTree SkillBehaviorTree => skillBehaviorTree;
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
        /// 是否处于聚焦移动模式
        /// </summary>
        public bool IsFocus()
        {
            return Context.IsFocus;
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

        /// <summary>
        /// 清理当前锁定的目标
        /// </summary>
        /// <returns>是否有目标被成功清理</returns>
        public bool ClearTarget()
        {
            if (Context.LockTarget == null) return false;
            
            _lock.ClearTarget();
            return true;
        }
        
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

        /// <summary>
        /// 设置聚焦移动模式
        /// </summary>
        public void SetFocus(bool focus)
        {
            _lock.SetFocus(focus);
        }

        /// <summary>
        /// 朝上下文中的路径点移动，抵达停止距离时 arrived 为 true
        /// </summary>
        /// <returns>存在路径点且已提交移动意图时为 true</returns>
        public bool TryMoveToPathPoint(float stoppingDistance, out bool arrived)
        {
            arrived = false;
            if (!Context.PathPoint.HasValue)
            {
                StopMove();
                return false;
            }

            Vector2 direction = (Context.PathPoint.Value - transform.position).ToPlane();
            arrived = direction.sqrMagnitude <= stoppingDistance * stoppingDistance;
            if (arrived)
            {
                StopMove();
                return true;
            }

            Context.MoveInput = direction.RotateVectorY(-Yaw).normalized;
            return true;
        }

        /// <summary>
        /// 将当前锁定目标的位置写入路径点
        /// </summary>
        /// <returns>锁定目标有效时为 true</returns>
        public bool UpdateTargetPathPoint()
        {
            if (!IsTargetValid()) return false;

            Context.PathPoint = Context.LockTarget.transform.position;
            return true;
        }

        /// <summary>
        /// 将当前锁定目标的位置写入路径点并朝其移动，抵达停止距离时 arrived 为 true
        /// </summary>
        /// <returns>锁定目标有效且已提交移动意图时为 true</returns>
        public bool TryMoveToTarget(float stoppingDistance, out bool arrived)
        {
            arrived = false;
            if (!UpdateTargetPathPoint())
            {
                StopMove();
                return false;
            }

            return TryMoveToPathPoint(stoppingDistance, out arrived);
        }

        /// <summary>
        /// 切换移动步态
        /// </summary>
        /// <returns>步态有效时为 true</returns>
        public bool SetLocomotionState(LocomotionState locomotionState)
        {
            if (locomotionState != LocomotionState.IDLE && locomotionState != LocomotionState.WALK &&
                locomotionState != LocomotionState.RUN) return false;

            if (_stateMachine.LocomotionState != locomotionState)
                _stateMachine.ChangeState(locomotionState);

            return true;
        }

        /// <summary>
        /// 按模型局部方向行走，停顿回到待机后重新恢复步行。
        /// </summary>
        public void MoveInFocus(Vector2 direction)
        {
            SetLocomotionState(LocomotionState.WALK);
            Context.MoveInput = direction;
        }

        /// <summary>
        /// 清除移动意图
        /// </summary>
        public void StopMove()
        {
            Context.MoveInput = Vector2.zero;
        }
        
        // ========== 行为任务接口 ==========
        // ========== 行为任务接口 ==========
        // ========== 行为任务接口 ==========

        public float GetTargetPlanarDistanceSquared()
        {
            return MathUtils.PlanarDistanceSquared(transform.position, Context.LockTarget.transform.position);
        }

        #endregion

        #region 敌怪模拟入口

        public override void Tick(uint tick, float deltaTime)
        {
            Context.CurrentTick = tick;
            
            _attack.Tick(deltaTime);
            _skill.Tick(deltaTime);
            _action.Tick(deltaTime);
            _stateMachine.Tick(deltaTime);
            
            TickMovement(deltaTime);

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
