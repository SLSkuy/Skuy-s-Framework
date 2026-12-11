using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 执行技能动画播放和可选的根运动位移
    /// </summary>
    public class AnimationEffectExecutor : BaseSkillEffectExecutor
    {
        private readonly AnimationModule _animation;
        private readonly MotionModule _motion;
        
        private AnimationSkillEffect _rootMotionEffect;
        private readonly int _tickRate;
        private uint _rootMotionTick;

        public AnimationEffectExecutor(EntityCharacter character, int tickRate) : base(character)
        {
            _animation = character.Context.Get<AnimationModule>();
            _motion = character.Context.Get<MotionModule>();
            _tickRate = tickRate;
        }

        public override void ExecuteSkillEffect(SkillEffect effect)
        {
            if (effect is AnimationSkillEffect animationEffect)
            {
                _rootMotionEffect = animationEffect.enableRootMotion && animationEffect.motionData ? animationEffect : null;
                _rootMotionTick = animationEffect.sampleOffset;

                // 动画时间转换，动画的播放不采用Tick
                float duration = effect.durationTicks.TicksToSeconds(_tickRate);
                
                _animation.PlayActionAnimation(new EntityAnimationRequest
                {
                    clip = animationEffect.clip,
                    sampleOffset = animationEffect.sampleOffset.TicksToSeconds(_tickRate),
                    duration = duration,
                    blendIn = animationEffect.blendIn,
                    blendOut = animationEffect.blendOut,
                });
            }
        }

        public override void Tick(float deltaTime)
        {
            if (_rootMotionEffect == null) return;

            BakedAnimMotionData data = _rootMotionEffect.motionData;
            uint tick = _rootMotionTick++;
            
            Vector2 deltaPosXZ = data.EvaluateTickDeltaPosXZ(tick);
            _motion.SubmitHorizontal(new HorizontalMotionRequest(deltaPosXZ), MotionPriority.Ability);

            if (!_rootMotionEffect.ignoreY)
            {
                float deltaPosY = data.EvaluateTickDeltaPosY(tick);
                _motion.SubmitVertical(new VerticalMotionRequest(VerticalMotionRequestType.Displacement, deltaPosY), MotionPriority.Ability);
            }
        }

        public override void StopExecution()
        {
            _rootMotionEffect = null;
            _animation.InterruptActionAnimation();
        }
    }
}

