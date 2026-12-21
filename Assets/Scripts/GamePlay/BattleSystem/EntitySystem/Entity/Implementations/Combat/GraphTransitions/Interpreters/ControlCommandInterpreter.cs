using Framework;

namespace GamePlay.BattleSystem.GraphTransitions
{
    /// <summary>
    /// 控制命令条件解释类，判断当前输入命令条件是否匹配
    /// </summary>
    public class ControlCommandInterpreter : ITransitionInterpreter
    {
        public bool Evaluate(ConditionBase transitionCondition, in EntityControlCommand command)
        {
            ControlCommandCondition condition = (ControlCommandCondition)transitionCondition;
            if (condition.inputFlag == InputCommandFlag.None) return true;

            switch (condition.inputState)
            {
                case InputCommandState.None:
                    return command.IsActive(condition.inputFlag);
                case InputCommandState.Pressed:
                    return command.IsPressed(condition.inputFlag);
                case InputCommandState.Held:
                    return command.IsHeld(condition.inputFlag);
                case InputCommandState.Released:
                    return command.IsReleased(condition.inputFlag);
                default:
                    return false;
            }
        }
    }
}