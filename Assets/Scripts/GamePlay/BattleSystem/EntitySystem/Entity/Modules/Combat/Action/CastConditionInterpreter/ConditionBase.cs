using System;

namespace GamePlay.BattleSystem.ActionEffects
{
    /// <summary>
    /// 只描述判断规则的通用条件配置
    /// </summary>
    [Serializable]
    public abstract class ConditionBase
    {
        public bool isActive = true;
    }
}