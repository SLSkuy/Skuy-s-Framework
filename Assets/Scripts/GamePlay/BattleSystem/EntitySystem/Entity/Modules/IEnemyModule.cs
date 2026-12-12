namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 敌人组件接口
    /// </summary>
    public interface IEnemyModule
    {
        EnemyCharacter Character { get; }
        EnemyContext Context { get; }
        EnemyEntityConfig Config { get; }
    }
}