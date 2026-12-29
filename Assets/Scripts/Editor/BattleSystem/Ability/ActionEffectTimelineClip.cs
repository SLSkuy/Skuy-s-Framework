using System;
using GamePlay.BattleSystem;

namespace Editor
{
    /// <summary>
    /// 编辑器中的片段地址，指向一个效果或一条中断规则中的一个区间
    /// </summary>
    internal readonly struct ActionEffectTimelineClip : IEquatable<ActionEffectTimelineClip>
    {
        #region 属性
        public int EffectIndex { get; }
        public int RuleIndex { get; }
        public int IntervalIndex { get; }
        public bool IsEffect => EffectIndex >= 0;
        #endregion

        public ActionEffectTimelineClip(int effectIndex, int ruleIndex = -1, int intervalIndex = -1)
        {
            EffectIndex = effectIndex;
            RuleIndex = ruleIndex;
            IntervalIndex = intervalIndex;
        }

        public bool IsValid(ActionConfig action)
        {
            if (!action) return false;
            if (IsEffect) return EffectIndex < action.effects.Length && action.effects[EffectIndex] != null;
            return RuleIndex >= 0 && RuleIndex < action.interruptRules.Length && IntervalIndex >= 0 &&
                IntervalIndex < action.interruptRules[RuleIndex].intervals.Length;
        }

        public long Start(ActionConfig action) => IsEffect
            ? action.effects[EffectIndex].effectInterval.Start
            : action.interruptRules[RuleIndex].intervals[IntervalIndex].Start;

        public long End(ActionConfig action)
        {
            if (!IsEffect) return action.interruptRules[RuleIndex].intervals[IntervalIndex].End;
            if (action.effects[EffectIndex].IsInstant) return Start(action) + 1;
            return action.effects[EffectIndex].effectInterval.End;
        }

        public bool Equals(ActionEffectTimelineClip other) => EffectIndex == other.EffectIndex &&
            RuleIndex == other.RuleIndex && IntervalIndex == other.IntervalIndex;

        public override bool Equals(object obj) => obj is ActionEffectTimelineClip other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(EffectIndex, RuleIndex, IntervalIndex);
        public static bool operator ==(ActionEffectTimelineClip left, ActionEffectTimelineClip right) => left.Equals(right);
        public static bool operator !=(ActionEffectTimelineClip left, ActionEffectTimelineClip right) => !left.Equals(right);
    }
}