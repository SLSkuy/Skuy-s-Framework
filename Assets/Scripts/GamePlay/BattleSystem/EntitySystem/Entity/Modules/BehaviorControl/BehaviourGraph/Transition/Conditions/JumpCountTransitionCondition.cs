using System;

namespace GamePlay.BattleSystem
{
    /// <summary>要求角色已用的跳跃次数与配置值一致。</summary>
    [Serializable]
    public class JumpCountTransitionCondition : TransitionConditionBase
    {
        public int jumpCount;
    }
}
