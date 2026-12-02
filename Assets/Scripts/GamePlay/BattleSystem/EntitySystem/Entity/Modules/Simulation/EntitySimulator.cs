namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 单机、预测与权威模式共用的实体模拟实现。
    /// </summary>
    public class EntitySimulator
    {
        protected readonly EntityContext _context;
        protected readonly EntityStateMachineModule _stateMachine;
        protected readonly MovementModule _movement;
        protected readonly ViewModule _view;
        protected readonly AnimationModule _animation;
        protected readonly AbilityModule _ability;
        protected readonly MotionModule _motion;

        /// <summary>
        /// 创建实体模拟并绑定运行上下文。
        /// </summary>
        public EntitySimulator(EntityContext context)
        {
            _context = context;
            _stateMachine = context.Get<EntityStateMachineModule>();
            _movement = context.Get<MovementModule>();
            _view = context.Get<ViewModule>();
            _animation = context.Get<AnimationModule>();
            _ability = context.Get<AbilityModule>();
            _motion = context.Get<MotionModule>();
        }
    }
}
