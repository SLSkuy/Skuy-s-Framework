namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 敌人实体目标获取/锁定组件
    /// </summary>
    public class EnemyLockModule : SearchTargetModule, IEnemyModule
    {
        private bool _isFocus;

        #region 属性
        public new EnemyCharacter Character => (EnemyCharacter)base.Character;
        public new EnemyContext Context => (EnemyContext)base.Context;
        public new EnemyEntityConfig Config => (EnemyEntityConfig)base.Config;

        /// <summary>是否启用聚焦移动</summary>
        public override bool IsFocus => _isFocus;
        #endregion

        public override void ClearTarget()
        {
            SetFocus(false);
            SetLockTarget(null);
        }

        /// <summary>
        /// 设置聚焦移动模式
        /// </summary>
        public void SetFocus(bool focus)
        {
            _isFocus = focus;
        }

        /// <summary>
        /// 搜索最近的有效目标并设为当前锁定目标
        /// </summary>
        public bool FindAndLockTarget()
        {
            EnemyAttackConfig config = Config.attackConfig;
            EntityCharacter target = SearchNearestTarget(config.targetLayerMask, config.searchRange, config.searchHalfAngle);
            
            SetLockTarget(target);
            return target != null;
        }

        private void SetLockTarget(EntityCharacter target)
        {
            if (LockTarget != target) StopAttackAdsorption();
            if (LockTarget) LockTarget.Context.Events.HealthDepleted -= OnLockTargetDeath;
            
            LockTarget = target;
            if (LockTarget) LockTarget.Context.Events.HealthDepleted += OnLockTargetDeath;
        }
    }
}
