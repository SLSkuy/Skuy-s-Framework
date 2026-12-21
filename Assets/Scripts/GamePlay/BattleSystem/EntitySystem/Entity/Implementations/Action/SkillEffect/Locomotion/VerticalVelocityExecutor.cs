namespace GamePlay.BattleSystem.ActionEffects
{
    public class VerticalVelocityExecutor : BaseActionEffectExecutor
    {
        private readonly MotionModule _motion;
        
        public VerticalVelocityExecutor(EntityCharacter character) : base(character)
        {
            _motion = character.Context.Get<MotionModule>();
        }

        public override void StartEffect(ActionEffect effect, in ActionContext context)
        {
            if (effect is VerticalVelocityEffect velocityEffect)
            {
                _motion.SubmitVertical(new VerticalMotionRequest(VerticalMotionRequestType.Velocity, velocityEffect.Speed), MotionPriority.Ability);
            }
        }

        public override void StopEffect()
        {
            // 瞬时速度，后续交给重力处理
        }
    }
}