using Framework;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 控制命令条件解释类，判断当前输入命令条件是否匹配
    /// </summary>
    public class ControlCommandConditionInterpreter : ITransitionConditionInterpreter
    {
        private readonly PlayerContext _playerContext;
        
        public ControlCommandConditionInterpreter(EntityCharacter character)
        {
            _playerContext = (PlayerContext)character.Context;
        }
        
        public bool Evaluate(TransitionConditionBase transitionCondition)
        {
            // 当前角色不为玩家
            if (_playerContext == null) return false;
            
            ControlCommandTransitionCondition condition = (ControlCommandTransitionCondition)transitionCondition;
            if (condition.inputFlag == InputCommandFlag.None) return true;

            switch (condition.inputState)
            {
                case InputCommandState.None:
                    return _playerContext.Command.IsActive(condition.inputFlag);
                case InputCommandState.Pressed:
                    return _playerContext.Command.IsPressed(condition.inputFlag);
                case InputCommandState.Held:
                    return _playerContext.Command.IsHeld(condition.inputFlag);
                case InputCommandState.Released:
                    return _playerContext.Command.IsReleased(condition.inputFlag);
                default:
                    return false;
            }
        }
    }
}