namespace GamePlay.BattleSystem
{
    public sealed class EntityStateTransitionConditionInterpreter : ITransitionConditionInterpreter
    {
        private readonly EntityStateMachineModule _stateMachine;

        public EntityStateTransitionConditionInterpreter(EntityStateMachineModule stateMachine)
        {
            _stateMachine = stateMachine;
        }

        public bool Evaluate(ITransitionCondition condition)
        {
            EntityStateTransitionCondition stateTransitionCondition = (EntityStateTransitionCondition)condition;
            return (stateTransitionCondition.allowedStates == EntityLocomotionState.None ||
                    stateTransitionCondition.allowedStates == _stateMachine.LocomotionState) &&
                   (stateTransitionCondition.allowedMode == EntityMovementMode.None ||
                    stateTransitionCondition.allowedMode == _stateMachine.MovementMode);
        }
    }
}
