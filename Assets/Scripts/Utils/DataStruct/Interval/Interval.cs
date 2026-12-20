using System;
using UnityEngine;

namespace Utils.DataStruct
{
    /// <summary>
    /// 浮点数闭区间 [start, end]
    /// </summary>
    [Serializable]
    public struct Interval : IEquatable<Interval>
    {
        [SerializeField] private float start;
        [SerializeField] private float end;

        #region 属性
        public float Start => start;
        public float End => end;
        public float Min => start;
        public float Max => end;
        public bool IsValid => start <= end;
        public float Center => (float)(((double)start + end) * 0.5);
        public bool IsPoint => Mathf.Approximately(start, end);

        /// <summary>两端点的距离，单点区间长度为零</summary>
        public float Length => IsPoint ? 0f : end - start;

        public float this[int index] => index switch
        {
            0 => start,
            1 => end,
            _ => throw new IndexOutOfRangeException()
        };
        #endregion

        public Interval(float start, float end)
        {
            if (!(start <= end))
                throw new ArgumentException("区间起点必须小于或等于终点");

            this.start = start;
            this.end = end;
        }

        /// <summary>
        /// 是否包含指定数值
        /// </summary>
        public bool Contains(float value) => start <= value && value <= end;

        /// <summary>
        /// 是否完整包含指定区间
        /// </summary>
        public bool Contains(in Interval other) => start <= other.start && end >= other.end;

        /// <summary>
        /// 是否与指定区间存在交集，包含端点
        /// </summary>
        public bool Intersects(in Interval other) => start <= other.end && end >= other.start;

        public bool Overlaps(in Interval other) => Intersects(other);

        /// <summary>
        /// 是否与指定区间完全分离
        /// </summary>
        public bool Disjoint(in Interval other) => !Intersects(other);

        /// <summary>
        /// 是否与指定区间端点相接
        /// </summary>
        public bool Touches(in Interval other) => end == other.start || start == other.end;

        /// <summary>
        /// 是否完全位于指定区间之前
        /// </summary>
        public bool IsBefore(in Interval other) => end < other.start;

        /// <summary>
        /// 是否完全位于指定区间之后
        /// </summary>
        public bool IsAfter(in Interval other) => start > other.end;

        /// <summary>
        /// 获取交集，无交集时抛出异常
        /// </summary>
        public Interval Intersection(in Interval other)
        {
            if (!TryIntersect(other, out Interval result))
                throw new InvalidOperationException("两个区间没有交集");

            return result;
        }

        /// <summary>
        /// 获取并集，分离的区间无法合并为一个闭区间
        /// </summary>
        public Interval Union(in Interval other)
        {
            if (!TryUnion(other, out Interval result))
                throw new InvalidOperationException("两个区间无法合并");

            return result;
        }

        /// <summary>
        /// 尝试获取两个区间的交集
        /// </summary>
        public bool TryIntersect(in Interval other, out Interval result)
        {
            if (!Intersects(other))
            {
                result = default;
                return false;
            }

            result = new Interval(Math.Max(start, other.start), Math.Min(end, other.end));
            return true;
        }

        /// <summary>
        /// 尝试合并两个存在交集的区间
        /// </summary>
        public bool TryUnion(in Interval other, out Interval result)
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
        public Interval Encapsulate(in Interval other) =>
            new Interval(Math.Min(start, other.start), Math.Max(end, other.end));

        /// <summary>
        /// 扩展区间，使其包含指定数值
        /// </summary>
        public Interval Encapsulate(float value) => new Interval(Math.Min(start, value), Math.Max(end, value));

        /// <summary>
        /// 返回两端各向外扩张 amount 的新区间
        /// </summary>
        public Interval Expand(float amount)
        {
            if (!(amount >= 0f))
                throw new ArgumentOutOfRangeException(nameof(amount));

            return new Interval(start - amount, end + amount);
        }

        /// <summary>
        /// 将数值限制在当前区间内
        /// </summary>
        public float Clamp(float value) => Math.Clamp(value, start, end);

        public static implicit operator Interval(IntervalInt value) => new Interval(value.Start, value.End);

        public static implicit operator Interval(IntervalUInt value) => new Interval(value.Start, value.End);

        public bool Equals(Interval other) => start.Equals(other.start) && end.Equals(other.end);

        public override bool Equals(object obj) => obj is Interval other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(start, end);

        public static bool operator ==(Interval left, Interval right) => left.Equals(right);

        public static bool operator !=(Interval left, Interval right) => !left.Equals(right);

        public override string ToString() => $"[{start}, {end}]";
    }
}