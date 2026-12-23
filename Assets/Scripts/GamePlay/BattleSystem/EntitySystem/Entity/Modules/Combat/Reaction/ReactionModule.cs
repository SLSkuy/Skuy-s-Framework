using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 玩家和敌人共用的受击与死亡反应。
    /// </summary>
    public class ReactionModule : EntityModuleBase
    {
        private ReactionConfig _config;

        private ActionModule _action;

        #region 属性
        /// <summary>当前被动行为状态</summary>
        public ReactionState ReactionState { get; private set; }
        #endregion

        /// <summary>
        /// 实体出生
        /// </summary>
        public void OnBorn()
        {
            if (_config.born == 0)
            {
                Context.Events.RaiseBornAnimationFinished();
                return;
            }
            
            _action.RequireBorn(_config.born);
        }
        
        /// <summary>
        /// 实体生命清空
        /// </summary>
        private void OnHealthDepleted()
        {
            if (_config.death == 0)
            {
                Context.Events.RaiseDeathAnimationFinished();
                return;
            }
            
            _action.RequireDeath(_config.death);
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

            _action.TryCastAction(new ActionRequest(actionId, ActionType.Hurt, ActionInterruptReason.Hurt));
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
            if (result.ActionId == _config.death)
            {
                Context.Events.RaiseDeathAnimationFinished();
                return;
            }else if (result.ActionId == _config.born)
            {
                Context.Events.RaiseBornAnimationFinished();
                return;
            }
        }

        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            _action = Context.Get<ActionModule>();
            
            _config = Config.Reaction;
            
            Context.Events.Hurt += OnHurt;
            Context.Events.HealthDepleted += OnHealthDepleted;
            _action.ActionStarted += OnActionStarted;
            _action.ActionEnded += OnActionEnded;
        }

        public override void Reset()
        {
            ReactionState = ReactionState.None;
        }

        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            oldTarget.Context.Events.Hurt -= OnHurt;
            oldTarget.Context.Events.HealthDepleted -= OnHealthDepleted;
            _action.ActionStarted -= OnActionStarted;
            _action.ActionEnded -= OnActionEnded;
            
            Reset();
        }

        #endregion
    }
}
