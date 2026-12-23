namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 技能释放请求
    /// </summary>
    public readonly struct SkillCastRequest
    {
        #region 属性
        public uint SkillId { get; }
        #endregion

        public SkillCastRequest(uint skillId)
        {
            SkillId = skillId;
        }
    }
}