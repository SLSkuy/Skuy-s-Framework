namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体状态转换条件解释器
    /// </summary>
    public class StateTransitionConditionInterpreter : ITransitionConditionInterpreter
    {
        private readonly LocomotionStateMachineModule _stateMachine;

        public StateTransitionConditionInterpreter(EntityCharacter character)
        {
            _stateMachine = character.Context.Get<LocomotionStateMachineModule>();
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
