namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 敌人实体目标获取/锁定组件
    /// </summary>
    public class EnemyLockModule : SearchTargetModule, IEnemyModule
    {
        #region 属性
        public new EnemyCharacter Character => (EnemyCharacter)base.Character;
        public new EnemyContext Context => (EnemyContext)base.Context;
        public new EnemyEntityConfig Config => (EnemyEntityConfig)base.Config;
        #endregion
    }
}