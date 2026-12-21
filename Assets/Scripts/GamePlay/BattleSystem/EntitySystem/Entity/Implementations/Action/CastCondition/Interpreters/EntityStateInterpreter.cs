namespace GamePlay.BattleSystem.ActionEffects
{
    /// <summary>
    /// 根据当前移动状态与移动模式检查技能释放限制
    /// </summary>
    public sealed class EntityStateInterpreter : ICastInterpreter
    {
        private readonly LocomotionStateMachineModule _stateMachine;

        public EntityStateInterpreter(EntityContext context)
        {
            _stateMachine = context.Get<LocomotionStateMachineModule>();
        }

        public bool Evaluate(ConditionBase castCondition)
        {
            StateCondition stateCastCondition = (StateCondition)castCondition;
            foreach (LocomotionState state in stateCastCondition.exclusiveStates)
            {
                if (_stateMachine.LocomotionState == state) return false;
            }

            foreach (MovementMode mode in stateCastCondition.exclusiveModes)
            {
                if (_stateMachine.MovementMode == mode) return false;
            }

            return true;
        }
    }
}
