namespace GamePlay.BattleSystem
{
    public sealed class EntityStateTransitionConditionInterpreter : ITransitionConditionInterpreter
    {
        private readonly LocomotionStateMachineModule _stateMachine;

        public EntityStateTransitionConditionInterpreter(LocomotionStateMachineModule stateMachine)
        {
            _stateMachine = stateMachine;
        }

        public bool Evaluate(TransitionConditionBase condition)
        {
            StateTransitionCondition stateTransitionCondition = (StateTransitionCondition)condition;
            return (stateTransitionCondition.allowedStates == LocomotionState.None ||
                    stateTransitionCondition.allowedStates == _stateMachine.LocomotionState) &&
                   (stateTransitionCondition.allowedMode == MovementMode.None ||
                    stateTransitionCondition.allowedMode == _stateMachine.MovementMode);
        }
    }
}
