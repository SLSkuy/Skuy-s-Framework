namespace GamePlay.BattleSystem
{
    public class AttackAdsorptionEffectExecutor : BaseSkillEffectExecutor
    {
        private readonly TargetLockModule _targetLock;

        public AttackAdsorptionEffectExecutor(EntityCharacter character) : base(character)
        {
            // TODO: 只有玩家实体能够使用攻击吸附效果
            if (character is PlayerCharacter)
            {
                _targetLock = character.Context.Get<TargetLockModule>();    
            }
        }

        public override void ExecuteSkillEffect(SkillEffect effect)
        {
            if (effect is AttackAdsorptionSkillEffect)
            {
                _targetLock?.StartAttackAdsorption();
            }
        }

        public override void StopExecution()
        {
            _targetLock?.StopAttackAdsorption();
        }
    }
}
