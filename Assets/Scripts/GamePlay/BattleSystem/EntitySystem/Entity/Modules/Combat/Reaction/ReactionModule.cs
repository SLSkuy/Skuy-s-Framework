namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 被动反应组件，释放被动行为
    /// </summary>
    public class ReactionModule : EntityModuleBase
    {
        #region 属性
        public ReactionState ReactionState { get; set; }
        #endregion
    }
}