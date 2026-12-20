using System;
using UnityEngine;

namespace Utils.DataStruct
{
    /// <summary>
    /// 有符号整数闭区间 [start, end]
    /// </summary>
    [Serializable]
    public struct IntervalInt : IEquatable<IntervalInt>
    {
        [SerializeField] private int start;
        [SerializeField] private int end;

        #region 属性
        public int Start => start;
        public int End => end;
        public int Min => start;
        public int Max => end;
        public bool IsValid => start <= end;
        public double Center => ((double)start + end) * 0.5;
        public bool IsPoint => start == end;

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
        }

        /// <summary>
        /// 是否包含指定数值
        /// </summary>
        public bool Contains(int value) => start <= value && value <= end;

        /// <summary>
        /// 是否完整包含指定区间
        /// </summary>
        public bool Contains(in IntervalInt other) => start <= other.start && end >= other.end;

        /// <summary>
        /// 是否与指定区间存在交集，包含端点
        /// </summary>
        public bool Intersects(in IntervalInt other) => start <= other.end && end >= other.start;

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
        public bool IsBefore(in IntervalInt other) => end < other.start;

        /// <summary>
        /// 是否完全位于指定区间之后
        /// </summary>
        public bool IsAfter(in IntervalInt other) => start > other.end;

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
        /// 获取并集，分离的区间无法合并为一个闭区间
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
            return true;
        }

        /// <summary>
        /// 尝试合并两个存在交集的区间
        /// </summary>
        public bool TryUnion(in IntervalInt other, out IntervalInt result)
        {
            if (!Intersects(other))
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
        public IntervalInt Encapsulate(in IntervalInt other) =>
            new IntervalInt(Math.Min(start, other.start), Math.Max(end, other.end));

        /// <summary>
        /// 扩展区间，使其包含指定数值
        /// </summary>
        public IntervalInt Encapsulate(int value) => new IntervalInt(Math.Min(start, value), Math.Max(end, value));

        /// <summary>
        /// 返回两端各向外扩张 amount 的新区间，超出数值范围时抛出溢出异常
        /// </summary>
        public IntervalInt Expand(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount));

            return new IntervalInt(checked(start - amount), checked(end + amount));
        }

        /// <summary>
        /// 将数值限制在当前区间内
        /// </summary>
        public int Clamp(int value) => Math.Clamp(value, start, end);

        /// <summary>
        /// 将两个端点分别向下取整，超出范围时抛出溢出异常
        /// </summary>
        public static IntervalInt FloorToInt(Interval value)
        {
            return new IntervalInt(checked((int)Math.Floor(value.Start)),
                checked((int)Math.Floor(value.End)));
        }

        /// <summary>
        /// 将两个端点分别向上取整，超出范围时抛出溢出异常
        /// </summary>
        public static IntervalInt CeilToInt(Interval value)
        {
            return new IntervalInt(checked((int)Math.Ceiling(value.Start)),
                checked((int)Math.Ceiling(value.End)));
        }

        /// <summary>
        /// 将两个端点分别舍入到最近整数，中点取偶数，超出范围时抛出溢出异常
        /// </summary>
        public static IntervalInt RoundToInt(Interval value)
        {
            return new IntervalInt(checked((int)Math.Round(value.Start)),
                checked((int)Math.Round(value.End)));
        }

        public bool Equals(IntervalInt other) => start.Equals(other.start) && end.Equals(other.end);

        public override bool Equals(object obj) => obj is IntervalInt other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(start, end);

        public static bool operator ==(IntervalInt left, IntervalInt right) => left.Equals(right);

        public static bool operator !=(IntervalInt left, IntervalInt right) => !left.Equals(right);

        public override string ToString() => $"[{start}, {end}]";
    }
}