namespace GamePlay.BattleSystem.ActionEffects
{
    public class AttackAdsorptionExecutor : BaseActionEffectExecutor
    {
        private readonly PlayerLockModule _targetLock;

        public AttackAdsorptionExecutor(EntityCharacter character) : base(character)
        {
            // TODO: 只有玩家实体能够使用攻击吸附效果
            if (character is PlayerCharacter)
            {
                _targetLock = (PlayerLockModule)character.Context.Get<SearchTargetModule>();
            }
        }

        public override void StartEffect(ActionEffect effect, in ActionContext context)
        {
            if (effect is AttackAdsorptionEffect)
            {
                _targetLock?.StartAttackAdsorption();
            }
        }

        public override void StopEffect()
        {
            _targetLock?.StopAttackAdsorption();
        }
    }
}
