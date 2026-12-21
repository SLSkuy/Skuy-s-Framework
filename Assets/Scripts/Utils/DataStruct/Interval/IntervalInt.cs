using System;
using UnityEngine;

namespace Utils.DataStruct
{
    /// <summary>
    /// 有符号整数区间，默认包含两个端点
    /// </summary>
    [Serializable]
    public struct IntervalInt : IEquatable<IntervalInt>
    {
        [SerializeField] private int start;
        [SerializeField] private int end;
        [SerializeField] private bool excludeStart;
        [SerializeField] private bool excludeEnd;

        #region 属性
        public int Start => start;
        public int End => end;
        public int Min => start;
        public int Max => end;
        public bool IncludeStart => !excludeStart;
        public bool IncludeEnd => !excludeEnd;
        public bool IsEmpty => !IsValid || First > Last;
        private long First => excludeStart ? (long)start + 1 : start;
        private long Last => excludeEnd ? (long)end - 1 : end;
        public bool IsValid => start <= end;
        public double Center => ((double)start + end) * 0.5;
        public bool IsPoint => First == Last;

        /// <summary>两端点的距离，单点区间长度为零</summary>
        public long Length => (long)end - start;

        public int this[int index] => index switch
        {
            0 => start,
            1 => end,
            _ => throw new IndexOutOfRangeException()
        };
        #endregion

        public IntervalInt(int start, int end)
        {
            if (start > end)
                throw new ArgumentException("区间起点必须小于或等于终点");

            this.start = start;
            this.end = end;
            excludeStart = false;
            excludeEnd = false;
        }

        /// <summary>
        /// 分别设置是否包含起点和终点，true 表示闭端点，false 表示开端点
        /// </summary>
        public void SetBounds(bool includeStart, bool includeEnd)
        {
            excludeStart = !includeStart;
            excludeEnd = !includeEnd;
        }

        /// <summary>
        /// 是否包含指定数值
        /// </summary>
        public readonly bool Contains(int value) => (excludeStart ? start < value : start <= value) &&
                                                    (excludeEnd ? value < end : value <= end);

        /// <summary>
        /// 是否完整包含指定区间
        /// </summary>
        public bool Contains(in IntervalInt other) =>
            other.IsEmpty || (First <= other.First && Last >= other.Last);

        /// <summary>
        /// 是否与指定区间存在交集
        /// </summary>
        public bool Intersects(in IntervalInt other) =>
            !IsEmpty && !other.IsEmpty && First <= other.Last && Last >= other.First;

        public bool Overlaps(in IntervalInt other) => Intersects(other);

        /// <summary>
        /// 是否与指定区间完全分离
        /// </summary>
        public bool Disjoint(in IntervalInt other) => !Intersects(other);

        /// <summary>
        /// 是否与指定区间端点相接
        /// </summary>
        public bool Touches(in IntervalInt other) => end == other.start || start == other.end;

        /// <summary>
        /// 是否完全位于指定区间之前
        /// </summary>
        public bool IsBefore(in IntervalInt other) => !IsEmpty && !other.IsEmpty && Last < other.First;

        /// <summary>
        /// 是否完全位于指定区间之后
        /// </summary>
        public bool IsAfter(in IntervalInt other) => other.IsBefore(this);

        /// <summary>
        /// 获取交集，无交集时抛出异常
        /// </summary>
        public IntervalInt Intersection(in IntervalInt other)
        {
            if (!TryIntersect(other, out IntervalInt result))
                throw new InvalidOperationException("两个区间没有交集");

            return result;
        }

        /// <summary>
        /// 获取并集，分离的区间无法合并为一个区间
        /// </summary>
        public IntervalInt Union(in IntervalInt other)
        {
            if (!TryUnion(other, out IntervalInt result))
                throw new InvalidOperationException("两个区间无法合并");

            return result;
        }

        /// <summary>
        /// 尝试获取两个区间的交集
        /// </summary>
        public bool TryIntersect(in IntervalInt other, out IntervalInt result)
        {
            if (!Intersects(other))
            {
                result = default;
                return false;
            }

            result = new IntervalInt(Math.Max(start, other.start), Math.Min(end, other.end));
            result.SetBounds(Contains(result.start) && other.Contains(result.start),
                Contains(result.end) && other.Contains(result.end));
            return true;
        }

        /// <summary>
        /// 尝试合并相交或在端点处连续的区间
        /// </summary>
        public bool TryUnion(in IntervalInt other, out IntervalInt result)
        {
            bool connected = (end == other.start && (IncludeEnd || other.IncludeStart)) ||
                (start == other.end && (IncludeStart || other.IncludeEnd));
            if (!IsEmpty && !other.IsEmpty && !connected && !Intersects(other))
            {
                result = default;
                return false;
            }

            result = Encapsulate(other);
            return true;
        }

        /// <summary>
        /// 获取能够完整包含两个区间的最小区间
        /// </summary>
        public IntervalInt Encapsulate(in IntervalInt other)
        {
            if (IsEmpty) return other;
            if (other.IsEmpty) return this;

            IntervalInt result = new(Math.Min(start, other.start), Math.Max(end, other.end));
            result.SetBounds(Contains(result.start) || other.Contains(result.start),
                Contains(result.end) || other.Contains(result.end));
            return result;
        }

        /// <summary>
        /// 扩展区间，使其包含指定数值
        /// </summary>
        public IntervalInt Encapsulate(int value) => Encapsulate(new IntervalInt(value, value));

        /// <summary>
        /// 返回两端各向外扩张 amount 的新区间，超出数值范围时抛出溢出异常
        /// </summary>
        public IntervalInt Expand(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount));

            IntervalInt result = new(checked(start - amount), checked(end + amount));
            result.SetBounds(IncludeStart, IncludeEnd);
            return result;
        }

        /// <summary>
        /// 将数值限制在当前区间内
        /// </summary>
        public int Clamp(int value)
        {
            if (IsEmpty) throw new InvalidOperationException("空区间不包含任何值");
            return Math.Clamp(value, (int)First, (int)Last);
        }

        /// <summary>
        /// 将两个端点分别向下取整，超出范围时抛出溢出异常
        /// </summary>
        public static IntervalInt FloorToInt(Interval value)
        {
            IntervalInt result = new(checked((int)Math.Floor(value.Start)),
                checked((int)Math.Floor(value.End)));
            result.SetBounds(value.IncludeStart, value.IncludeEnd);
            return result;
        }

        /// <summary>
        /// 将两个端点分别向上取整，超出范围时抛出溢出异常
        /// </summary>
        public static IntervalInt CeilToInt(Interval value)
        {
            IntervalInt result = new(checked((int)Math.Ceiling(value.Start)),
                checked((int)Math.Ceiling(value.End)));
            result.SetBounds(value.IncludeStart, value.IncludeEnd);
            return result;
        }

        /// <summary>
        /// 将两个端点分别舍入到最近整数，中点取偶数，超出范围时抛出溢出异常
        /// </summary>
        public static IntervalInt RoundToInt(Interval value)
        {
            IntervalInt result = new(checked((int)Math.Round(value.Start)),
                checked((int)Math.Round(value.End)));
            result.SetBounds(value.IncludeStart, value.IncludeEnd);
            return result;
        }

        public bool Equals(IntervalInt other) => start.Equals(other.start) && end.Equals(other.end) &&
            excludeStart == other.excludeStart && excludeEnd == other.excludeEnd;

        public override bool Equals(object obj) => obj is IntervalInt other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(start, end, excludeStart, excludeEnd);

        public static bool operator ==(IntervalInt left, IntervalInt right) => left.Equals(right);

        public static bool operator !=(IntervalInt left, IntervalInt right) => !left.Equals(right);

        public override string ToString() => $"{(excludeStart ? '(' : '[')}{start}, {end}{(excludeEnd ? ')' : ']')}";
    }
}