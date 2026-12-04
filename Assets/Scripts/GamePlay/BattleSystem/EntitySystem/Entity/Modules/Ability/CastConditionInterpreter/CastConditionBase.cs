using System;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 只描述判断规则的通用条件配置
    /// </summary>
    [Serializable]
    public abstract class CastConditionBase
    {
        public bool isActive = true;
    }
}