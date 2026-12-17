namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 玩家和敌人共用的受击与死亡反应。
    /// </summary>
    public class ReactionModule : EntityModuleBase
    {
        private ReactionConfig _config;
        
        protected AbilityModule _ability;
        
        private uint _reactionSkillId;
        private uint _bornSkillId;
        private uint _deathSkillId;

        #region 属性
        /// <summary>当前被动行为状态</summary>
        public ReactionState ReactionState { get; private set; }
        #endregion

        #region 被动事件

        // ReSharper disable Unity.PerformanceAnalysis
        public void OnBirth()
        {
            uint skillId = _config.birth;
            if (skillId == 0 || !_ability.CheckCast(skillId).IsSuccess)
            {
                // 没有出生动画，直接分发事件
                Context.Events.RaiseBornAnimationFinished();
                return;
            }
            
            _ability.CastSkill(skillId);
            _bornSkillId = skillId;
        }

        /// <summary>
        /// 受击事件
        /// </summary>
        private void OnHurt(AttackResult result)
        {
            // 致命伤害交由死亡事件处理。
            if (result.FatalDamage) return;

            uint skillId = result.damageOrientation.dir switch
            {
                DamageDir.Front => _config.hurtFront,
                DamageDir.Back => _config.hurtBack,
                DamageDir.Left => _config.hurtLeft,
                DamageDir.Right => _config.hurtRight,
                _ => throw new System.ArgumentOutOfRangeException(nameof(result.damageOrientation.dir))
            };

            if (skillId == 0 || !_ability.CheckCast(skillId, SkillInterruptReason.Injured).IsSuccess) return;

            _ability.CastSkill(skillId, SkillInterruptReason.Injured);
            _reactionSkillId = skillId;
            ReactionState = ReactionState.Stay;
        }

        /// <summary>
        /// 生命清空事件
        /// </summary>
        private void OnHealthDepleted()
        {
            uint skillId = _config.death;
            if (skillId == 0 || !_ability.CheckCast(skillId, SkillInterruptReason.Death).IsSuccess)
            {
                // 没有可播放的死亡技能，直接完成死亡表现。
                Context.Events.RaiseDeathAnimationFinished();
                return;
            }

            _ability.CastSkill(skillId, SkillInterruptReason.Death);
            _deathSkillId = skillId;
        }

        private void OnSkillEnded(SkillEndResult result)
        {
            if (result.SkillId == _reactionSkillId && ReactionState is ReactionState.Stay or ReactionState.Knockback)
            {
                _reactionSkillId = 0;
                ReactionState = ReactionState.None;
                return;
            }

            if (result.SkillId == _bornSkillId)
            {
                _bornSkillId = 0;
                Context.Events.RaiseBornAnimationFinished();
                return;
            }

            if (result.SkillId == _deathSkillId)
            {
                _deathSkillId = 0;
                Context.Events.RaiseDeathAnimationFinished();
                return;
            }
        }

        #endregion

        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            _ability = Context.Get<AbilityModule>();
            
            _config = Config.Reaction;
            
            Context.Events.Hurt += OnHurt;
            Context.Events.HealthDepleted += OnHealthDepleted;
            Context.Events.SkillEnded += OnSkillEnded;
        }

        public override void Reset()
        {
            ReactionState = ReactionState.None;
            _reactionSkillId = 0;
            _deathSkillId = 0;
        }

        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            oldTarget.Context.Events.Hurt -= OnHurt;
            oldTarget.Context.Events.HealthDepleted -= OnHealthDepleted;
            oldTarget.Context.Events.SkillEnded -= OnSkillEnded;
            
            Reset();
        }

        #endregion
    }
}
