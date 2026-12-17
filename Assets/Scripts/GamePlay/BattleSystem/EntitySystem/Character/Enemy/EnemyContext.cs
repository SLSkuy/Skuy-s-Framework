namespace GamePlay.BattleSystem
{
    public class EnemyContext : EntityContext
    {
        public EnemyGait DesiredGait { get; set; }

        #region 配置
        public new EnemyEntityConfig Config => (EnemyEntityConfig)base.Config; 
        #endregion
        
        public EnemyContext(EnemyCharacter character, EntityConfig config) : base(character, config) { }
    }
}
