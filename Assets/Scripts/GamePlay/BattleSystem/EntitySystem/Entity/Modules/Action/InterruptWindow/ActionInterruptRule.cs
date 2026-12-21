using System;
using Utils.DataStruct;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体动作中断窗口，开始 Tick 包含在内，结束 Tick 不包含在内
    /// </summary>
    [Serializable]
    public class ActionInterruptRule
    {
        /// <summary>中断区间，x表示开始Tick，y表示结束Tick, 可同时存在多个区间</summary>
        public IntervalUInt[] intervals = Array.Empty<IntervalUInt>();
        
        /// <summary> 中断条件 </summary>
        public ActionInterruptReason reason;
    }
}