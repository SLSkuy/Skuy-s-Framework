using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 管理连招的软锁定目标与攻击吸附
    /// </summary>
    public class TargetLockModule : EntityModuleBase
    {
        private ViewModule _view;
        private BehaviourModule _behaviour;
        
        private Collider[] _overlapResults = new Collider[16];
        
        /// <summary>硬锁定目标</summary>
        private EntityCharacter _hardLockTarget;
        /// <summary>软锁定目标</summary>
        private EntityCharacter _softLockTarget;
        private EntityCharacter _adsorptionTarget;

        /// <summary>
        /// 当前是否需要进行攻击吸附
        /// </summary>
        private bool _isAttackAdsorption;

        #region 属性
        public bool HasLockTarget => _adsorptionTarget;
        public bool HasSoftLockTarget => _softLockTarget;
        public bool HasHardLockTarget => _hardLockTarget;
        #endregion

        #region 攻击吸附管理

        /// <summary>
        /// 开启攻击吸附
        /// </summary>
        public void StartAttackAdsorption()
        {
            if (!_adsorptionTarget)
            {
                // 当前没有吸附目标
                if(_hardLockTarget)
                {
                    _adsorptionTarget = _hardLockTarget;
                }
                else
                {
                    if (!_softLockTarget)   // 判断是否有软锁定目标
                        _softLockTarget = SearchBestTarget(Config.targetLayerMask, Config.searchRange, Config.searchHalfAngle);
                    
                    _adsorptionTarget = _softLockTarget;
                }
            }
            
            // TODO: 考虑优化当前的生命值清空事件订阅方式
            if(_adsorptionTarget) _adsorptionTarget.Context.Get<AttributeModule>().OnHealthEmpty += OnLockTargetDeath;
            _isAttackAdsorption = true;   
        }

        public void StopAttackAdsorption()
        {
            _isAttackAdsorption = false;   
        }
        
        /// <summary>
        /// 在吸附窗口内裁决水平位移和模型朝向，保留原有的垂直位移与控制策略
        /// </summary>
        public AdsorptionMotionResult TickAttackAdsorption(in MotionResult motion, float deltaTime)
        {
            AdsorptionMotionResult result = new AdsorptionMotionResult();
            
            if (!_isAttackAdsorption || !HasLockTarget || motion.HorizontalPriority > MotionPriority.Ability) return result;
            
            // 计算水平位置差距
            Vector3 offset = _softLockTarget.transform.position - Character.transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            float remainingGap = Mathf.Max(0f, distance - Mathf.Max(0f, Config.desiredDistance));

            result.IsAdsorption = true;
            result.AdsorptionDeltaPos = motion.DeltaPos;
            if (motion.DeltaPos.z < remainingGap)
            {
                // 当前间距大于期望间距，且移动距离小于吸附期望距离
                result.AdsorptionDeltaPos.x = 0f;
                result.AdsorptionDeltaPos.z = Mathf.Min(Mathf.Max(0f, Config.stepSpeed) * deltaTime, remainingGap);
            }
            else
            {
                // 移动距离大于期望间距，进行移动裁切
                result.AdsorptionDeltaPos.z = Mathf.Min(motion.DeltaPos.z, remainingGap);
            }

            // 使玩家立刻朝向吸附目标
            if (distance > Mathf.Epsilon) result.TargetYaw = Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;

            return result;
        }

        #endregion

        /// <summary>
        /// 优先选取最接近水平参考方向的目标，方向相同时优先选近处目标
        /// </summary>
        private EntityCharacter SearchBestTarget(LayerMask targetLayers, float range, float halfAngle)
        {
            Vector3 origin = Character.transform.position;
            
            // 球形范围内搜索所有实体
            int hitCount;
            while (true)
            {
                hitCount = Physics.OverlapSphereNonAlloc(origin, range, _overlapResults,
                    targetLayers, QueryTriggerInteraction.Collide);
                if (hitCount < _overlapResults.Length) break;

                _overlapResults = new Collider[_overlapResults.Length * 2];
            }

            Vector3 forward = Vector3.ProjectOnPlane(_view.Orientation.forward, Vector3.up).normalized;
            EntityCharacter bestTarget = null;
            float bestAlignment = Mathf.Cos(Mathf.Clamp(halfAngle, 0f, 180f) * Mathf.Deg2Rad);
            float bestDistanceSquared = float.PositiveInfinity;
            for (int i = 0; i < hitCount; i++)
            {
                Collider collider = _overlapResults[i];
                _overlapResults[i] = null;
                if (!collider.TryGetComponent(out DamagedBox hurtBox)) continue;
                EntityCharacter target = hurtBox.Owner;
                if (!target || target == Character || !target.IsInitialized) continue;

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
        
        #region 事件回调

        /// <summary>
        /// 锁定目标实体死亡
        /// </summary>
        private void OnLockTargetDeath()
        {
            if (HasLockTarget) _adsorptionTarget.Context.Get<AttributeModule>().OnHealthEmpty -= OnLockTargetDeath;

            // 清空锁定目标，无论该目标来自硬锁定还是软锁定
            _softLockTarget = null;
            _hardLockTarget = null; 
            _adsorptionTarget = null;
        }

        /// <summary>
        /// 连招重置，清空软锁定目标，保持硬锁定目标
        /// </summary>
        private void OnAttackReset()
        {
            if(HasLockTarget) _adsorptionTarget.Context.Get<AttributeModule>().OnHealthEmpty -= OnLockTargetDeath;
            
            _softLockTarget = null;
            _adsorptionTarget = null;
        }

        #endregion

        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            _view = Context.Get<ViewModule>();
            _behaviour = Context.Get<CombatActionModule>();

            _behaviour.AttackReset += OnAttackReset;
        }

        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            _behaviour.AttackReset -= OnAttackReset;
            
            Reset();
        }

        public override void Reset()
        {
            OnLockTargetDeath();
            OnAttackReset();
            StopAttackAdsorption();
        }

        #endregion
    }
}
