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
            if (effect is AttackAdsorptionEffect)
            {
                _targetLock.StartAttackAdsorption();
            }
        }

        public override void StopEffect()
        {
            _targetLock.StopAttackAdsorption();
        }
    }
}
