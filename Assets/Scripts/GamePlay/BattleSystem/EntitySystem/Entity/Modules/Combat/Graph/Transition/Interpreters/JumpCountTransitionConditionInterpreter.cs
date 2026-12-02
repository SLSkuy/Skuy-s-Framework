namespace GamePlay.BattleSystem
{
    public class JumpCountTransitionConditionInterpreter : ITransitionConditionInterpreter
    {
        private readonly EntityContext _entityContext;

        public JumpCountTransitionConditionInterpreter(EntityContext context)
        {
            _entityContext = context;
        }
        
        public bool Evaluate(ITransitionCondition transitionCondition)
        {
            JumpCountTransitionCondition condition = (JumpCountTransitionCondition)transitionCondition;
            return condition.jumpCount == _entityContext.JumpCount;
        }
    }
}