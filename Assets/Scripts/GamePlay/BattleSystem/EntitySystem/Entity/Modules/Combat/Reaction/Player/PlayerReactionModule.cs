namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 在公共受击与死亡反应之外处理玩家落地衔接。
    /// </summary>
    public class PlayerReactionModule : ReactionModule, IPlayerModule
    {
        #region 属性
        public new PlayerCharacter Character => (PlayerCharacter)base.Character;
        public new PlayerContext Context => (PlayerContext)base.Context;
        public new PlayerEntityConfig Config => Context.Config;
        #endregion

        #region 被动事件

        private void OnLanded()
        {
            // TODO: 落地传入落地时信息，判断落地动画分支
            uint actionId = Config.reactionConfig.lightLand;
            if (actionId == 0) return;

            // TODO: 后面再处理落地等衔接动画
            // Action.TryCastAction(new ActionRequest(actionId, ActionType.Landing, ActionInterruptReason.Bridge));
        }

        #endregion

        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            base.OnBound(target);
            
            Context.Events.Landed += OnLanded;
        }

        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            oldTarget.Context.Events.Landed -= OnLanded;
            
            base.OnUnbound(oldTarget);
        }

        #endregion
    }
}