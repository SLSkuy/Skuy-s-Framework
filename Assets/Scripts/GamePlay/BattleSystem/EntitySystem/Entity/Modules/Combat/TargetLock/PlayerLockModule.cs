using UnityEngine;
using Utils;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 管理连招的软锁定目标与攻击吸附
    /// </summary>
    public class PlayerLockModule : SearchTargetModule, IPlayerModule
    {
        /// <summary>硬锁定目标</summary>
        private EntityCharacter _hardLockTarget;
        /// <summary>软锁定目标</summary>
        private EntityCharacter _softLockTarget;
        
        /// <summary>攻击吸附目标</summary> TODO: 感觉可以优化掉这个字段
        private EntityCharacter _adsorptionTarget;

        /// <summary>
        /// 当前是否需要进行攻击吸附
        /// </summary>
        private bool _isAttackAdsorption;

        #region 属性
        public new PlayerCharacter Character => (PlayerCharacter)base.Character;
        public new PlayerContext Context => (PlayerContext)base.Context;
        public new PlayerEntityConfig Config => (PlayerEntityConfig)base.Config;

        public override EntityCharacter LockTarget
        {
            get
            {
                if(_hardLockTarget) return _hardLockTarget;
                return _softLockTarget ? _softLockTarget : null;
            }
        }
        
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

            PlayerAttackConfig config = Config.attackConfig;
            return SearchMostAlignedTarget(config.targetLayerMask, config.searchRange, config.searchHalfAngle);
        }

        public void StartAttackAdsorption()
        {
            if (!BattleSystemUtils.IsTargetValid(Character, LockTarget))
            {
                _softLockTarget = SelectTarget();   // 当前没有目标，尝试找到一个软锁定目标;
            }

            SetAdsorptionTarget(LockTarget);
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
        protected override void OnLockTargetDeath()
        {
            // 清空锁定目标，无论该目标来自硬锁定还是软锁定
            _softLockTarget = null;
            _hardLockTarget = null; 
            SetAdsorptionTarget(null);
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
            Context.Events.AttackReset += OnAttackReset;
        }

        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            oldTarget.Context.Events.AttackReset -= OnAttackReset;
            
            base.OnUnbound(oldTarget);
        }

        public override void Reset()
        {
            base.Reset();
            StopAttackAdsorption();
        }

        #endregion
    }
}
