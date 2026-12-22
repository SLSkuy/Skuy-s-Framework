using System;
using Utils.DataStruct;

namespace GamePlay.BattleSystem.ActionEffects
{
    /// <summary>
    /// 行为效果数据配置
    /// </summary>
    [Serializable]
    public abstract class ActionEffect
    {
        /// <summary>行为效果是否启用</summary>
        public bool isActive = true;
        
        /// <summary>瞬时效果只在起点触发一次，不占用活动区间</summary>
        public virtual bool IsInstant => false;

        /// <summary> 技能效果ID </summary>
        public uint effectId;
        
        // TODO: 在想有没有可能一个效果会在多个区级存在，例如中断窗口，但是每次效果具体参数应该不一样，暂不改为Interval[]
        public IntervalUInt effectInterval;
        
        /// <summary> 技能效果结束策略 </summary>
        public ActionEffectEndPolicy endPolicy;
    }
}