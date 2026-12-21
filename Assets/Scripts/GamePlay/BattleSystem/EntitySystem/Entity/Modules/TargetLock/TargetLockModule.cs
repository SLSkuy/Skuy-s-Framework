using UnityEngine;
using Utils;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 管理连招的软锁定目标与攻击吸附
    /// </summary>
    public class TargetLockModule : PlayerModuleBase
    {
        private ViewModule _view;
        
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
        /// 启动前查询候选，查询本身不改变软锁定
        /// </summary>
        public EntityCharacter SelectTarget()
        {
            if (BattleSystemUtils.IsTargetValid(Character, _hardLockTarget)) return _hardLockTarget;
            if (BattleSystemUtils.IsTargetValid(Character, _softLockTarget)) return _softLockTarget;

            return SearchBestTarget(Config.attackConfig.targetLayerMask, Config.attackConfig.searchRange,
                Config.attackConfig.searchHalfAngle);
        }

        public void StartAttackAdsorption(EntityCharacter target)
        {
            if (!BattleSystemUtils.IsTargetValid(Character, target)) return;

            SetAdsorptionTarget(target);
            _isAttackAdsorption = true;
        }

        public void StopAttackAdsorption()
        {
            _isAttackAdsorption = false;
            SetAdsorptionTarget(null);
        }
        
        /// <summary>
        /// 在吸附窗口内裁决水平位移和模型朝向，保留原有的垂直位移与控制策略
        /// </summary>
        public AdsorptionMotionResult TickAttackAdsorption(in MotionResult motion, float deltaTime)
        {
            AdsorptionMotionResult result = new AdsorptionMotionResult();
            
            if (!_isAttackAdsorption || !HasLockTarget || motion.HorizontalPriority > MotionPriority.Ability) return result;
            
            // 计算水平位置差距
            Vector3 offset = _adsorptionTarget.transform.position - Character.transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            float remainingGap = Mathf.Max(0f, distance - Mathf.Max(0f, Config.attackConfig.desiredDistance));

            result.IsAdsorption = true;
            result.AdsorptionDeltaPos = motion.DeltaPos;
            if (motion.DeltaPos.z < remainingGap)
            {
                // 当前间距大于期望间距，且移动距离小于吸附期望距离
                result.AdsorptionDeltaPos.x = 0f;
                result.AdsorptionDeltaPos.z = Mathf.Min(Mathf.Max(0f, Config.attackConfig.stepSpeed) * deltaTime, remainingGap);
            }
            else
            {
                // 移动距离大于期望间距，进行移动裁切
                result.AdsorptionDeltaPos.z = Mathf.Min(motion.DeltaPos.z, remainingGap);
            }

            // 使玩家立刻朝向吸附目标
            if (distance > Mathf.Epsilon) result.TargetYaw = offset.ToPlane().ToYaw();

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
        
        /// <summary>
        /// 设置吸附对象
        /// </summary>
        private void SetAdsorptionTarget(EntityCharacter target)
        {
            if (_adsorptionTarget) // 解除旧的对象事件
                _adsorptionTarget.Context.Events.HealthDepleted -= OnLockTargetDeath;

            _adsorptionTarget = target;
            if (_adsorptionTarget)  // 订阅新的对象事件
                _adsorptionTarget.Context.Events.HealthDepleted += OnLockTargetDeath;
        }

        #region 事件回调

        /// <summary>
        /// 锁定目标实体死亡
        /// </summary>
        private void OnLockTargetDeath()
        {
            // 清空锁定目标，无论该目标来自硬锁定还是软锁定
            _softLockTarget = null;
            _hardLockTarget = null; 
            SetAdsorptionTarget(null);
        }

        /// <summary>
        /// 连招开始时锁定本段已经确认的目标
        /// </summary>
        private void OnActionStarted(ActionContext action)
        {
            if (action.Type == ActionType.Attack) _softLockTarget = action.Target;
        }

        /// <summary>
        /// 连招重置，清空软锁定目标，保持硬锁定目标
        /// </summary>
        private void OnAttackReset()
        {
            _softLockTarget = null;
            SetAdsorptionTarget(null);
        }

        #endregion

        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            _view = Context.Get<ViewModule>();
            
            Context.Get<ActionModule>().ActionStarted += OnActionStarted;
            Context.Events.AttackReset += OnAttackReset;
        }

        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            oldTarget.Context.Get<ActionModule>().ActionStarted -= OnActionStarted;
            oldTarget.Context.Events.AttackReset -= OnAttackReset;
            
            Reset();
        }

        public override void Reset()
        {
            OnLockTargetDeath();
            StopAttackAdsorption();
        }

        #endregion
    }
}
