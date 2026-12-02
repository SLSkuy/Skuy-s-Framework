namespace GamePlay.BattleSystem
{
    public class EnemyContext : EntityContext
    {
        #region 配置
        public EnemyEntityConfig EnemyConfig => (EnemyEntityConfig)Config; 
        #endregion
        
        public EnemyContext(EnemyCharacter character, EntityConfig config) : base(character, config) { }
    }
}