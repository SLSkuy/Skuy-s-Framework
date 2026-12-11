using System;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 单个行为图转换条件
    /// </summary>
    [Serializable]
    public abstract class TransitionConditionBase
    {
        /// <summary>当前转换条件是否激活</summary>
        public bool isActive = true;
    }
}