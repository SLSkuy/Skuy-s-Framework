namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 敌怪角色，装配敌怪角色特有能力与模块，并托管固定Tick模拟
    /// </summary>
    public class EnemyCharacter : EntityCharacter
    {
        #region 属性
        private EnemySimulator EnemySimulator => (EnemySimulator)_simulator;
        private EnemyContext EnemyContext => (EnemyContext)_context;
        #endregion

        protected override EntityContext InitContext()
        {
            return new EnemyContext(this, config);
        }

        protected override void InitAbility()
        {
            // TODO: 初始化行为树控制组件
        }

        protected override EntitySimulator InitSimulator() => new EnemySimulator(EnemyContext);

        #region 敌怪模拟入口

        public void Tick(uint tick, float deltaTime)
        {
            EnemySimulator.Tick(tick, deltaTime);
        }

        public EnemySnapshot CaptureSnapshot()
        {
            return EnemySimulator.CaptureSnapshot();
        }

        public void RestoreSimulator(in EnemySnapshot state)
        {
            EnemySimulator.RestoreSnapshot(state);
        }
        
        #endregion
    }
}