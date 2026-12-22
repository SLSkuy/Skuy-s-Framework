namespace GamePlay.BattleSystem.ActionEffects
{
    /// <summary>
    /// 移动技能效果处理器，处理技能释放期间的角色位移效果
    /// </summary>
    public class MoveExecutor : BaseActionEffectExecutor
    {
        private readonly MotionModule _motion;

        /// <summary> 程序控制移动状态 </summary>
        private float _speed;
        private bool _isMoving;

        public MoveExecutor(EntityCharacter character) : base(character)
        {
            _motion = character.Context.Get<MotionModule>();
        }

        public override void StartEffect(ActionEffect effect, in ActionContext context)
        {
            if (effect is MoveEffect moveEffect)
            {
                _speed = moveEffect.speed;
                _isMoving = true;
            }
        }
        
        public override void Tick(float deltaTime)
        {
            if (_isMoving)
            {
                _motion.SubmitHorizontal(new HorizontalMotionRequest(_speed, deltaTime), MotionPriority.Ability);
            }
        }

        public override void StopEffect()
        {
            _isMoving = false;
            _speed = 0;
        }
    }
}
