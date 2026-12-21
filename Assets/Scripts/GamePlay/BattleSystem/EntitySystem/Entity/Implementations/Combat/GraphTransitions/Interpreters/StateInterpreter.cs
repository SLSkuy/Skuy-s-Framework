namespace GamePlay.BattleSystem.GraphTransitions
{
    /// <summary>
    /// 实体状态转换条件解释器
    /// </summary>
    public class StateInterpreter : ITransitionInterpreter
    {
        private readonly LocomotionStateMachineModule _stateMachine;

        public StateInterpreter(EntityCharacter character)
        {
            _stateMachine = character.Context.Get<LocomotionStateMachineModule>();
        }

        public bool Evaluate(ConditionBase condition, in EntityControlCommand command)
        {
            StateCondition stateTransitionCondition = (StateCondition)condition;
            return (stateTransitionCondition.allowedStates == LocomotionState.None ||
                    stateTransitionCondition.allowedStates == _stateMachine.LocomotionState) &&
                   (stateTransitionCondition.allowedMode == MovementMode.None ||
                    stateTransitionCondition.allowedMode == _stateMachine.MovementMode);
        }
    }
}
