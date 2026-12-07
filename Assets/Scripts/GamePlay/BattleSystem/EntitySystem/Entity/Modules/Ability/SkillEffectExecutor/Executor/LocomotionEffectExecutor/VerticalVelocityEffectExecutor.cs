namespace GamePlay.BattleSystem
{
    public class VerticalVelocityEffectExecutor : BaseSkillEffectExecutor
    {
        private readonly MotionModule _motion;
        
        public VerticalVelocityEffectExecutor(EntityCharacter character) : base(character)
        {
            _motion = character.Context.Get<MotionModule>();
        }

        public override void ExecuteSkillEffect(SkillEffect effect)
        {
            if (effect is VerticalVelocitySkillEffect velocityEffect)
            {
                _motion.SubmitVertical(new VerticalMotionRequest(VerticalMotionRequestType.Velocity, velocityEffect.Speed), MotionPriority.Ability);
            }
        }

        public override void StopExecution()
        {
            // 瞬时速度，后续交给重力处理
        }
    }
}