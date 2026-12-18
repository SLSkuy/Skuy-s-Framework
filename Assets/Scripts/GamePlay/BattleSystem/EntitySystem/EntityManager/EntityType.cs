namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体资源 ID 的十进制首位，已分配的类型编号不可重排
    /// </summary>
    public enum EntityType : uint
    {
        None = 0,
        Player = 1,
        Enemy = 2,
        NPC = 3,
    }
}