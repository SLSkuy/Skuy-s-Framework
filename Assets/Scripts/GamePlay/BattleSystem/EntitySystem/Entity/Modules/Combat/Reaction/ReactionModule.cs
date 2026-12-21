namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 玩家和敌人共用的受击与死亡反应。
    /// </summary>
    public class ReactionModule : EntityModuleBase
    {
        private ReactionConfig _config;
        
        protected ActionModule Action;

        #region 属性
        /// <summary>当前被动行为状态</summary>
        public ReactionState ReactionState { get; private set; }
        #endregion

        public void OnBorn()
        {
            if (_config.birth == 0)
            {
                Context.Events.RaiseBornAnimationFinished();
                return;
            }

            ActionRequest request = new(_config.birth, ActionType.Birth, ActionInterruptReason.None);
            if (!Action.TryCastAction(request)) Context.Events.RaiseBornAnimationFinished();
        }

        /// <summary>
        /// 受击事件
        /// </summary>
        private void OnHurt(AttackResult result)
        {
            // 致命伤害交由死亡事件处理。
            if (result.FatalDamage) return;

            uint actionId = result.damageOrientation.dir switch
            {
                DamageDir.Front => _config.hurtFront,
                DamageDir.Back => _config.hurtBack,
                DamageDir.Left => _config.hurtLeft,
                DamageDir.Right => _config.hurtRight,
                _ => throw new System.ArgumentOutOfRangeException(nameof(result.damageOrientation.dir))
            };

            if (actionId == 0) return;

            Action.TryCastAction(new ActionRequest(actionId, ActionType.Hurt, ActionInterruptReason.Hurt));
        }

        private void OnHealthDepleted()
        {
            Action.RequestDeath(_config.death);
        }

        private void OnActionStarted(ActionContext action)
        {
            if (action.Type == ActionType.Hurt) ReactionState = ReactionState.Stay;
        }

        /// <summary>
        /// 主动行为结束
        /// </summary>
        private void OnActionEnded(ActionEndResult result)
        {
            if (result.Code == ActionEndCode.Reset) return;

            switch (result.Type)
            {
                case ActionType.Hurt:
                    ReactionState = ReactionState.None;
                    break;
                case ActionType.Birth:
                    if (Context.Alive) Context.Events.RaiseBornAnimationFinished();
                    break;
                case ActionType.Death:
                    Context.Events.RaiseDeathAnimationFinished();
                    break;
            }
        }

        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            Action = Context.Get<ActionModule>();
            
            _config = Config.Reaction;
            
            Context.Events.Hurt += OnHurt;
            Context.Events.HealthDepleted += OnHealthDepleted;
            Action.ActionStarted += OnActionStarted;
            Action.ActionEnded += OnActionEnded;
        }

        public override void Reset()
        {
            ReactionState = ReactionState.None;
        }

        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            oldTarget.Context.Events.Hurt -= OnHurt;
            oldTarget.Context.Events.HealthDepleted -= OnHealthDepleted;
            Action.ActionStarted -= OnActionStarted;
            Action.ActionEnded -= OnActionEnded;
            
            Reset();
        }

        #endregion
    }
}
