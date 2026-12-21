namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 连招攻击结果码
    /// </summary>
    public enum ComboAttackCode
    {
        None,
        Success,
        TransitionFailed,
        ActionCheckFailed,
        StartFailed,
    }
}