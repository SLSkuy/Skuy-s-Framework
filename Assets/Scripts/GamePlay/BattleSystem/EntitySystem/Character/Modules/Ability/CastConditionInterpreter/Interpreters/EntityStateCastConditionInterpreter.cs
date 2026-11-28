namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 根据当前移动状态与移动模式检查技能释放限制
    /// </summary>
    public sealed class EntityStateCastConditionInterpreter : ICastConditionInterpreter
    {
        private readonly EntityStateMachineModule _stateMachine;

        public EntityStateCastConditionInterpreter(EntityContext context)
        {
            _stateMachine = context.Get<EntityStateMachineModule>();
        }

        public bool Evaluate(ICastCondition castCondition)
        {
            EntityStateCastCondition stateCastCondition = (EntityStateCastCondition)castCondition;
            foreach (EntityLocomotionState state in stateCastCondition.exclusiveStates)
            {
                if (_stateMachine.LocomotionState == state) return false;
            }

            foreach (EntityMovementMode mode in stateCastCondition.exclusiveModes)
            {
                if (_stateMachine.MovementMode == mode) return false;
            }

            return true;
        }
    }
}
