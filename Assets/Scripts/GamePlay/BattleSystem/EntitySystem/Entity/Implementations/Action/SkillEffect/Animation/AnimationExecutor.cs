using UnityEngine;

namespace GamePlay.BattleSystem.ActionEffects
{
    /// <summary>
    /// 执行技能动画播放和可选的根运动位移
    /// </summary>
    public class AnimationExecutor : BaseActionEffectExecutor
    {
        private readonly AnimationModule _animation;
        private readonly MotionModule _motion;
        
        private AnimationEffect _rootMotionEffect;
        private readonly int _tickRate;
        private uint _rootMotionTick;

        public AnimationExecutor(EntityCharacter character, int tickRate) : base(character)
        {
            _animation = character.Context.Get<AnimationModule>();
            _motion = character.Context.Get<MotionModule>();
            _tickRate = tickRate;
        }

        public override void StartEffect(ActionEffect effect, in ActionContext context)
        {
            if (effect is AnimationEffect animationEffect)
            {
                _rootMotionEffect = animationEffect.enableRootMotion && animationEffect.motionData ? animationEffect : null;
                _rootMotionTick = animationEffect.sampleOffset;

                // 动画时间转换，动画的播放不采用Tick
                float duration = effect.effectInterval.Length.TicksToSeconds(_tickRate);
                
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

        public override void StopEffect()
        {
            _rootMotionEffect = null;
            _animation.InterruptActionAnimation();
        }
    }
}

