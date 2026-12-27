namespace GamePlay.BattleSystem.ActionEffects
{
    public class AttackAdsorptionExecutor : BaseActionEffectExecutor
    {
        private readonly SearchTargetModule _targetLock;

        public AttackAdsorptionExecutor(EntityCharacter character) : base(character)
        {
            _targetLock = character.Context.Get<SearchTargetModule>();
        }

        public override void StartEffect(ActionEffect effect, in ActionContext context)
        {
            if (effect is AttackAdsorptionEffect adsorption && (adsorption.enableDistance || adsorption.enableRotation))
            {
                _targetLock.StartAttackAdsorption(adsorption.enableDistance, adsorption.enableRotation,
                    adsorption.rotateOnlyOnStart);
            }
        }

        public override void StopEffect()
        {
            _targetLock.StopAttackAdsorption();
        }
    }
}
