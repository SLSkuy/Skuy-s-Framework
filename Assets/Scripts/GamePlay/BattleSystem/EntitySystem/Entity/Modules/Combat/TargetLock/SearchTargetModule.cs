using System.Collections.Generic;
using UnityEngine;
using Utils;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体基础搜索附近实体组件，提供目标查询、锁定与攻击吸附功能
    /// </summary>
    public class SearchTargetModule : EntityModuleBase
    {
        private Collider[] _overlapResults = new Collider[16];

        /// <summary>单次查询到的实体集合缓存</summary>
        private readonly HashSet<EntityCharacter> _targetSet = new();
        private readonly List<EntityCharacter> _targets = new();
        
        /// <summary>启动移动吸附</summary>
        private bool _enableDistance;
        /// <summary>启动旋转修正</summary>
        private bool _enableRotation;
        private bool _rotateOnlyOnStart;

        #region 属性
        /// <summary>当前锁定的目标</summary>
        public virtual EntityCharacter LockTarget { get; protected set; }

        /// <summary>是否处于锁定聚焦移动模式</summary>
        public virtual bool IsFocus => false;

        protected EntityCharacter AdsorptionTarget { get; private set; }

        public bool HasLockTarget => LockTarget;
        #endregion

        /// <summary>
        /// 清理当前选中的目标
        /// </summary>
        public virtual void ClearTarget()
        {
            StopAttackAdsorption();
            LockTarget = null;
        }

        #region 目标搜索方法

        /// <summary>
        /// 搜索当前实体指定范围内的所有目标
        /// </summary>
        public EntityCharacter[] SearchAllTargets(LayerMask targetLayer, float range, float halfAngle)
        {
            CollectTargets(targetLayer, range, halfAngle);
            return _targets.ToArray();
        }

        /// <summary>
        /// 搜索水平方向上最贴近当前朝向的目标，方向相近时优先选近处目标
        /// </summary>
        public EntityCharacter SearchMostAlignedTarget(LayerMask targetLayer, float range, float halfAngle)
        {
            CollectTargets(targetLayer, range, halfAngle);
            Vector3 origin = Character.transform.position;
            Vector3 forward = Vector3.ProjectOnPlane(Character.OrientationForward, Vector3.up).normalized;
            EntityCharacter bestTarget = null;
            float bestAlignment = float.NegativeInfinity;
            float bestDistanceSquared = float.PositiveInfinity;
            foreach (EntityCharacter target in _targets)
            {
                Vector3 direction = target.transform.position - origin;
                direction.y = 0f;
                float alignment = direction.sqrMagnitude > Mathf.Epsilon ? Vector3.Dot(forward, direction.normalized) : 1f;
                float distanceSquared = direction.sqrMagnitude;
                if (alignment < bestAlignment && !Mathf.Approximately(alignment, bestAlignment)) continue;
                if (Mathf.Approximately(alignment, bestAlignment) && distanceSquared >= bestDistanceSquared) continue;

                bestTarget = target;
                bestAlignment = alignment;
                bestDistanceSquared = distanceSquared;
            }

            return bestTarget;
        }

        /// <summary>
        /// 搜索指定范围内距离最近的有效目标
        /// </summary>
        public EntityCharacter SearchNearestTarget(LayerMask targetLayer, float range, float halfAngle)
        {
            CollectTargets(targetLayer, range, halfAngle);
            Vector3 origin = Character.transform.position;
            EntityCharacter nearestTarget = null;
            float nearestDistanceSquared = float.PositiveInfinity;
            foreach (EntityCharacter target in _targets)
            {
                Vector3 direction = target.transform.position - origin;
                direction.y = 0f;
                float distanceSquared = direction.sqrMagnitude;
                if (distanceSquared >= nearestDistanceSquared) continue;

                nearestTarget = target;
                nearestDistanceSquared = distanceSquared;
            }

            return nearestTarget;
        }

        /// <summary>
        /// 收集指定范围内的所有玩家实体
        /// </summary>
        private void CollectTargets(LayerMask targetLayer, float range, float halfAngle)
        {
            Vector3 origin = Character.transform.position;
            int hitCount;
            while (true)
            {
                hitCount = Physics.OverlapSphereNonAlloc(origin, range, _overlapResults,
                    targetLayer, QueryTriggerInteraction.Collide);
                if (hitCount < _overlapResults.Length) break;

                _overlapResults = new Collider[_overlapResults.Length * 2];
            }

            _targetSet.Clear();
            _targets.Clear();
            Vector3 forward = Vector3.ProjectOnPlane(Character.OrientationForward, Vector3.up).normalized;
            float cosHalfAngle = Mathf.Cos(halfAngle * Mathf.Deg2Rad);
            bool checkHalfAngle = halfAngle < 360f;
            for (int i = 0; i < hitCount; i++)
            {
                Collider collider = _overlapResults[i];
                _overlapResults[i] = null;
                if (!collider.TryGetComponent(out DamagedBox hurtBox)) continue;
                EntityCharacter target = hurtBox.Owner;

                if (_targetSet.Contains(target)) continue;   // 已经添加过对应实体
                if (!BattleSystemUtils.IsTargetValid(Character, target)) continue;
                _targetSet.Add(target);

                if (checkHalfAngle)
                {
                    Vector3 direction = target.transform.position - origin;
                    direction.y = 0f;
                    float alignment = direction.sqrMagnitude > Mathf.Epsilon ? Vector3.Dot(forward, direction.normalized) : 1f;
                    if (alignment < cosHalfAngle) continue;
                }

                _targets.Add(target);
            }
        }

        #endregion

        #region 攻击吸附

        /// <summary>
        /// 仅吸附到动作效果开始时已锁定的目标
        /// </summary>
        public virtual void StartAttackAdsorption(bool enableDistance, bool enableRotation, bool rotateOnlyOnStart)
        {
            AdsorptionTarget = LockTarget;
            _enableDistance = enableDistance;
            _enableRotation = enableRotation;
            _rotateOnlyOnStart = rotateOnlyOnStart;
        }

        public virtual void StopAttackAdsorption()
        {
            AdsorptionTarget = null;
            _enableDistance = false;
            _enableRotation = false;
            _rotateOnlyOnStart = false;
        }

        /// <summary>
        /// 在吸附窗口内裁决水平位移和模型朝向，保留原有的垂直位移与控制策略
        /// </summary>
        public AdsorptionMotionResult TickAttackAdsorption(in MotionResult motion, float deltaTime)
        {
            if (!AdsorptionTarget) return default;

            // 首帧被高优先级移动覆盖时，不在后续帧补转
            bool rotate = _enableRotation;
            if (_rotateOnlyOnStart) _enableRotation = false;
            if (motion.HorizontalPriority > MotionPriority.Ability) return default;
            if (!BattleSystemUtils.IsTargetValid(Character, AdsorptionTarget))
            {
                StopAttackAdsorption();
                return default;
            }

            AdsorptionMotionResult result = new();
            // 计算水平位置差距
            Vector3 offset = AdsorptionTarget.transform.position - Character.transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (rotate && distance > Mathf.Epsilon) result.TargetYaw = offset.ToPlane().ToYaw();
            if (!_enableDistance) return result;

            AttackConfig config = Config.Attack;
            float remainingGap = Mathf.Max(0f, distance - Mathf.Max(0f, config.desiredDistance));

            result.HasDistanceOverride = true;
            result.AdsorptionDeltaPos = motion.DeltaPos;
            if (motion.DeltaPos.z < remainingGap)
            {
                // 当前间距大于期望间距，且移动距离小于吸附期望距离
                result.AdsorptionDeltaPos.x = 0f;
                result.AdsorptionDeltaPos.z = Mathf.Min(Mathf.Max(0f, config.stepSpeed) * deltaTime, remainingGap);
            }
            else
            {
                // 移动距离大于期望间距，进行移动裁切
                result.AdsorptionDeltaPos.z = Mathf.Min(motion.DeltaPos.z, remainingGap);
            }

            return result;
        }

        #endregion

        #region 事件回调

        /// <summary>
        /// 锁定目标实体死亡
        /// </summary>
        protected virtual void OnLockTargetDeath()
        {
            // 清空锁定目标，无论该目标来自硬锁定还是软锁定
            ClearTarget();
        }

        #endregion
        
        #region 生命周期
        
        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            Reset();
        }

        public override void Reset()
        {
            OnLockTargetDeath();
        }
        
        #endregion
    }
}
