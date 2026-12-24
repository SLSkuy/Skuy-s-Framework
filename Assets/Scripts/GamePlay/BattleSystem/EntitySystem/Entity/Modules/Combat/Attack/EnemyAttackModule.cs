using Opsive.BehaviorDesigner.Runtime;
using UnityEngine;
using Utils;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 敌人行为树控制组件，产出行为意图，交由能力组件播放对应能力
    /// </summary>
    public class EnemyAttackModule : EnemyModuleBase
    {
        private EnemyAttackConfig _config;
        
        private BehaviorTree _behaviorTree;
        
        /// <summary>当前是否开启行为树</summary>
        private bool _started;
        
        #region 行为树方法

        /// <summary>
        /// 判断当前锁定目标是否仍在追踪范围内
        /// </summary>
        public bool IsTargetInTrackingRange()
        {
            if (!BattleSystemUtils.IsTargetValid(Character, Context.LockTarget)) return false;
            
            float trackingRange = Mathf.Max(_config.searchRange, _config.loseTargetRange);
            return GetTargetPlanarDistanceSquared() <= trackingRange * trackingRange;
        }

        public bool IsTargetBeyondWalkRange()
        {
            if (!BattleSystemUtils.IsTargetValid(Character, Context.LockTarget)) return false;

            float walkRange = _config.walkRange;
            return GetTargetPlanarDistanceSquared() > walkRange * walkRange;
        }

        /// <summary>
        /// 判断当前锁定目标是否位于水平朝向的允许夹角内
        /// </summary>
        public bool IsFacingTarget(float facingTolerance = 5f)
        {
            EntityCharacter target = Context.LockTarget;
            if (!BattleSystemUtils.IsTargetValid(Character, target)) return false;

            Vector3 offset = target.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= Mathf.Epsilon) return true;

            Vector3 forward = Vector3.ProjectOnPlane(Character.OrientationForward, Vector3.up);
            if (forward.sqrMagnitude <= Mathf.Epsilon) return false;

            float alignment = Vector3.Dot(forward.normalized, offset.normalized);
            return alignment >= Mathf.Cos(facingTolerance * Mathf.Deg2Rad);
        }

        private float GetTargetPlanarDistanceSquared()
        {
            return MathUtils.PlanarDistanceSquared(Character.transform.position, Context.LockTarget.transform.position);
        }

        #endregion
        
        #region 行为树调度

        private void InitBehaviourTree()
        {
            _behaviorTree = Character.GetOrAddComponent<BehaviorTree>();
        }

        public void StartBehaviourTree()
        {
            if (_started || !Context.Alive) return;
            
            _behaviorTree.StartBehavior();
            _started = true;
        }

        public void StopBehaviourTree()
        {
            if (!_started) return;
            
            _behaviorTree.StopBehavior();
            _started = false;
        }

        private void ResolveBehaviourTree(float deltaTime)
        {
            if(!_started || !_behaviorTree.IsActive()) return;
            
            _behaviorTree.Tick();
        }

        #endregion

        #region 事件回调

        /// <summary>
        /// 角色生命值清空
        /// </summary>
        private void OnHealthDepleted()
        {
            StopBehaviourTree();
        }

        #endregion

        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            InitBehaviourTree();
            
            Context.Events.HealthDepleted += OnHealthDepleted;
        }

        public override void Tick(float deltaTime)
        {
            if (!IsEnabled) return;
            
            ResolveBehaviourTree(deltaTime);
        }

        protected override void OnEnabledChanged(bool isEnabled)
        {
            if (!isEnabled) Reset();
        }

        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            oldTarget.Context.Events.HealthDepleted -= OnHealthDepleted;
            
            StopBehaviourTree();
        }
        
        public override void Reset()
        {
            StopBehaviourTree();
        }

        #endregion
    }
}
