namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 玩家组件接口
    /// </summary>
    public interface IPlayerModule
    {
        PlayerCharacter Character { get; }
        PlayerContext Context { get; }
        PlayerEntityConfig Config { get; }
    }
}