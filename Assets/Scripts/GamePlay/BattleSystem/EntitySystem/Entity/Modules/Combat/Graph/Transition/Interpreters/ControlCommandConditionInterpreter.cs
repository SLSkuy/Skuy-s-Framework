using Framework;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 控制命令条件解释类，判断当前输入命令条件是否匹配
    /// </summary>
    public class ControlCommandConditionInterpreter : ITransitionConditionInterpreter
    {
        private readonly EntityContext _entityContext;
        
        public ControlCommandConditionInterpreter(EntityContext context)
        {
            _entityContext = context;
        }
        
        public bool Evaluate(ITransitionCondition transitionCondition)
        {
            ControlCommandCondition condition = (ControlCommandCondition)transitionCondition;
            if (condition.inputFlag == InputCommandFlag.None) return true;

            switch (condition.inputState)
            {
                case InputCommandState.None:
                    return _entityContext.Command.IsActive(condition.inputFlag);
                case InputCommandState.Pressed:
                    return _entityContext.Command.IsPressed(condition.inputFlag);
                case InputCommandState.Held:
                    return _entityContext.Command.IsHeld(condition.inputFlag);
                case InputCommandState.Released:
                    return _entityContext.Command.IsReleased(condition.inputFlag);
                default:
                    return false;
            }
        }
    }
}