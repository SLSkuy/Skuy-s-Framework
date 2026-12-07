using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 根运动技能效果执行器
    /// </summary>
    public class RootMotionEffectExecutor : BaseSkillEffectExecutor
    {
        private readonly MotionModule _motion;
        private BakedAnimMotionData _motionData;

        private uint _elapsedTick;
        private bool _isMoving;
        private bool _ignoreY;
        
        public RootMotionEffectExecutor(EntityCharacter character) : base(character)
        {
            _motion = character.Context.Get<MotionModule>();
        }

        public override void ExecuteSkillEffect(SkillEffect effect)
        {
            if (effect is RootMotionSkillEffect motionEffect)
            {
                _motionData = motionEffect.motionData;
                _ignoreY = motionEffect.ignoreY;
                _elapsedTick = motionEffect.sampleOffset;
                _isMoving = true;
            }
        }

        public override void Tick(float deltaTime)
        {
            if (_isMoving)
            {
                if (_ignoreY)
                {
                    // 提交水平位移请求
                    Vector2 deltaPosXZ = _motionData.EvaluateTickDeltaPosXZ(_elapsedTick++);
                    _motion.SubmitHorizontal(new HorizontalMotionRequest(deltaPosXZ), MotionPriority.Ability);
                }
                else
                {
                    uint tick = _elapsedTick++;
                    
                    // 提交水平位移请求
                    Vector2 deltaPosXZ = _motionData.EvaluateTickDeltaPosXZ(tick);
                    _motion.SubmitHorizontal(new HorizontalMotionRequest(deltaPosXZ), MotionPriority.Ability);
                    
                    // 提交垂直位移请求
                    float deltaPosY = _motionData.EvaluateTickDeltaPosY(tick);
                    _motion.SubmitVertical(new VerticalMotionRequest(VerticalMotionRequestType.Displacement, deltaPosY), MotionPriority.Ability);
                }
            }
        }

        public override void StopExecution()
        {
            _isMoving = false;
            _elapsedTick = 0;
        }
    }
}