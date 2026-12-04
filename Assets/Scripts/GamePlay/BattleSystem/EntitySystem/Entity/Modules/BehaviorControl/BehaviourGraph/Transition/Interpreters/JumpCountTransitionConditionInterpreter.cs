namespace GamePlay.BattleSystem
{
    public class JumpCountTransitionConditionInterpreter : ITransitionConditionInterpreter
    {
        private readonly PlayerContext _playerContext;

        public JumpCountTransitionConditionInterpreter(EntityContext context)
        {
            _playerContext = (PlayerContext)context;
        }
        
        public bool Evaluate(TransitionConditionBase transitionCondition)
        {
            // 当前角色不为玩家
            if(_playerContext == null) return false;    // TODO: 应只有玩家有跳跃次数字段
            
            JumpCountTransitionCondition condition = (JumpCountTransitionCondition)transitionCondition;
            return condition.jumpCount == _playerContext.JumpCount;
        }
    }
}