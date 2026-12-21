namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 技能释放目标类型
    /// </summary>
    public enum SkillTargetType
    {
        None,
        Self,
        OptionalEnemy,
        Enemy,
        Position,
        Direction
    }
}