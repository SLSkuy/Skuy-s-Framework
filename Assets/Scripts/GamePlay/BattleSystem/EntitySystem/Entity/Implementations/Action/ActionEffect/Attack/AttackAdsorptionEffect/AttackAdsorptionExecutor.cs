namespace GamePlay.BattleSystem.ActionEffects
{
    public class AttackAdsorptionExecutor : BaseActionEffectExecutor
    {
        private readonly TargetLockModule _targetLock;

        public AttackAdsorptionExecutor(EntityCharacter character) : base(character)
        {
            // TODO: 只有玩家实体能够使用攻击吸附效果
            if (character is PlayerCharacter)
            {
                _targetLock = character.Context.Get<TargetLockModule>();    
            }
        }

        public override void StartEffect(ActionEffect effect, in ActionContext context)
        {
            if (effect is AttackAdsorptionEffect)
            {
                // TODO: 优化目标获取形式
                // _targetLock?.StartAttackAdsorption(context.Target);
            }
        }

        public override void StopEffect()
        {
            _targetLock?.StopAttackAdsorption();
        }
    }
}
