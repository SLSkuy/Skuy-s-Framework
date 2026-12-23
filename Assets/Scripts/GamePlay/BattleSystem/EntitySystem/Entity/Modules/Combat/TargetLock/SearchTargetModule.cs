using System.Collections.Generic;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体基础搜索附近实体组件，提供查询/锁定目标功能
    /// </summary>
    public class SearchTargetModule : EntityModuleBase
    {
        private Collider[] _overlapResults = new Collider[16];

        /// <summary>单次查询到的实体集合缓存</summary>
        private readonly HashSet<EntityCharacter> _targetSet = new();
        private readonly List<EntityCharacter> _targets = new();

        #region 属性
        /// <summary>当前锁定的目标</summary>
        public virtual EntityCharacter LockTarget { get;  protected set; }

        public bool HasLockTarget => LockTarget;
        #endregion

        #region 目标搜索方法

        /// <summary>
        /// 搜索当前实体指定范围内的所有目标
        /// </summary>
        public EntityCharacter[] SearchAllTargets(LayerMask targetLayer, float range, float halfAngle)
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
            Vector3 forward = Vector3.ProjectOnPlane(Character.OrientationForward, Vector3.up).normalized;
            for (int i = 0; i < hitCount; i++)
            {
                Collider collider = _overlapResults[i];
                _overlapResults[i] = null;
                if (!collider.TryGetComponent(out DamagedBox hurtBox)) continue;
                EntityCharacter target = hurtBox.Owner;
                
                if(_targetSet.Contains(target)) continue;   // 已经添加过对应实体
                if (!BattleSystemUtils.IsTargetValid(Character, target)) continue;
                _targetSet.Add(target);

                float cosHalfAngle = Mathf.Cos(halfAngle * Mathf.Deg2Rad);
                if (halfAngle < 360f)   // 如果大于360度则范围就是一个圆，不做角度剔除
                {
                    Vector3 direction = target.transform.position - origin;
                    direction.y = 0f;

                    float alignment = direction.sqrMagnitude > Mathf.Epsilon ? Vector3.Dot(forward, direction.normalized) : 1f;
                    if (alignment < cosHalfAngle) continue;
                }

                // 添加到结果缓存
                _targets.Add(target);
            }
            
            return _targets.ToArray();
        }

        /// <summary>
        /// 优先选取最接近水平参考方向的目标，方向相同时优先选近处目标
        /// </summary>
        public EntityCharacter SearchBestTarget(LayerMask targetLayer, float range, float halfAngle)
        {
            Vector3 origin = Character.transform.position;
            
            // 球形范围内搜索所有实体
            int hitCount;
            while (true)
            {
                hitCount = Physics.OverlapSphereNonAlloc(origin, range, _overlapResults,
                    targetLayer, QueryTriggerInteraction.Collide);
                if (hitCount < _overlapResults.Length) break;

                _overlapResults = new Collider[_overlapResults.Length * 2];
            }

            _targetSet.Clear();
            Vector3 forward = Vector3.ProjectOnPlane(Character.OrientationForward, Vector3.up).normalized;
            EntityCharacter bestTarget = null;
            float bestAlignment = Mathf.Cos(Mathf.Clamp(halfAngle, 0f, 180f) * Mathf.Deg2Rad);
            float bestDistanceSquared = float.PositiveInfinity;
            for (int i = 0; i < hitCount; i++)
            {
                Collider collider = _overlapResults[i];
                _overlapResults[i] = null;
                if (!collider.TryGetComponent(out DamagedBox hurtBox)) continue;
                EntityCharacter target = hurtBox.Owner;
                
                if(_targetSet.Contains(target)) continue;   // 已经添加过对应实体
                if (!BattleSystemUtils.IsTargetValid(Character, target)) continue;
                _targetSet.Add(target);

                // 计算目标位置信息
                Vector3 targetPosition = target.transform.position;
                Vector3 direction = targetPosition - origin;
                direction.y = 0f;
                float alignment = direction.sqrMagnitude > Mathf.Epsilon ? Vector3.Dot(forward, direction.normalized) : 1f;
                float distanceSquared = (target.transform.position - origin).sqrMagnitude;
                
                // 更新最优目标选择
                if (distanceSquared > range * range || alignment < bestAlignment) continue;
                if (Mathf.Approximately(alignment, bestAlignment) && distanceSquared >= bestDistanceSquared) continue;
                if (target.Context.Get<AttributeModule>().IsDeath) continue;

                bestTarget = target;
                bestAlignment = alignment;
                bestDistanceSquared = distanceSquared;
            }
            
            return bestTarget;
        }

        #endregion

        #region 事件回调

        /// <summary>
        /// 锁定目标实体死亡
        /// </summary>
        protected virtual void OnLockTargetDeath()
        {
            // 清空锁定目标，无论该目标来自硬锁定还是软锁定
            LockTarget = null;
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