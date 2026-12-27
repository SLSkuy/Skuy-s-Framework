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
        
        #region 属性
        public new PlayerCharacter Character => (PlayerCharacter)base.Character;
        public new PlayerContext Context => (PlayerContext)base.Context;
        public new PlayerEntityConfig Config => (PlayerEntityConfig)base.Config;

        public override EntityCharacter LockTarget
        {
            get
            {
                if (_hardLockTarget) return _hardLockTarget;
                return _softLockTarget ? _softLockTarget : null;
            }
        }
        
        public bool HasSoftLockTarget => _softLockTarget;
        public bool HasHardLockTarget => _hardLockTarget;
        #endregion

        public override void ClearTarget()
        {
            // 清空锁定目标，无论该目标来自硬锁定还是软锁定
            _softLockTarget = null;
            _hardLockTarget = null; 
            StopAttackAdsorption();
        }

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

        public override void StartAttackAdsorption(bool enableDistance, bool enableRotation, bool rotateOnlyOnStart)
        {
            if (!BattleSystemUtils.IsTargetValid(Character, LockTarget))
            {
                _softLockTarget = SelectTarget();   // 当前没有目标，尝试找到一个软锁定目标;
            }

            StopAttackAdsorption();
            base.StartAttackAdsorption(enableDistance, enableRotation, rotateOnlyOnStart);
            if (AdsorptionTarget) AdsorptionTarget.Context.Events.HealthDepleted += OnLockTargetDeath;
        }

        public override void StopAttackAdsorption()
        {
            if (AdsorptionTarget) AdsorptionTarget.Context.Events.HealthDepleted -= OnLockTargetDeath;
            base.StopAttackAdsorption();
        }

        #region 事件回调

        /// <summary>
        /// 连招重置，清空软锁定目标，保持硬锁定目标
        /// </summary>
        private void OnAttackReset()
        {
            _softLockTarget = null;
            StopAttackAdsorption();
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

        #endregion
    }
}
