using System;
using UnityEngine;

namespace Utils.DataStruct
{
    /// <summary>
    /// 浮点数区间，默认包含两个端点
    /// </summary>
    [Serializable]
    public struct Interval : IEquatable<Interval>
    {
        [SerializeField] private float start;
        [SerializeField] private float end;
        [SerializeField] private bool excludeStart;
        [SerializeField] private bool excludeEnd;

        #region 属性
        public float Start => start;
        public float End => end;
        public float Min => start;
        public float Max => end;
        
        public float Center => (float)(((double)start + end) * 0.5);
        private float First => excludeStart ? Next(start) : start;
        private float Last => excludeEnd ? -Next(-end) : end;
        
        public bool IncludeStart => !excludeStart;
        public bool IncludeEnd => !excludeEnd;
        
        public bool IsEmpty => !IsValid || (Mathf.Approximately(start, end) && (excludeStart || excludeEnd)) || First > Last;
        public bool IsValid => start <= end;
        public bool IsPoint => !IsEmpty && (Mathf.Approximately(First, Last) || Mathf.Approximately(First, Last));

        /// <summary>两端点的距离，单点区间长度为零</summary>
        public float Length => Mathf.Approximately(start, end) ? 0f : end - start;

        public float this[int index] => index switch
        {
            0 => start,
            1 => end,
            _ => throw new IndexOutOfRangeException()
        };
        #endregion

        public Interval(float start, float end, bool excludeStart = true, bool excludeEnd = true)
        {
            if (!(start <= end))
                throw new ArgumentException("区间起点必须小于或等于终点");

            this.start = start;
            this.end = end;
            this.excludeStart = false;
            this.excludeEnd = false;
        }

        /// <summary>
        /// 分别设置是否包含起点和终点，true 表示闭端点，false 表示开端点
        /// </summary>
        public void SetBounds(bool includeStart, bool includeEnd)
        {
            excludeStart = !includeStart;
            excludeEnd = !includeEnd;
        }

        // 用相邻可表示值处理开端点，保证 Clamp 的结果仍在区间内
        private static float Next(float value)
        {
            if (float.IsPositiveInfinity(value)) return value;
            if (value == 0f) return float.Epsilon;
            int bits = BitConverter.SingleToInt32Bits(value);
            return BitConverter.Int32BitsToSingle(bits + (value > 0f ? 1 : -1));
        }

        /// <summary>
        /// 是否包含指定数值
        /// </summary>
        public readonly bool Contains(float value) => (excludeStart ? start < value : start <= value) &&
                                                      (excludeEnd ? value < end : value <= end);

        /// <summary>
        /// 是否完整包含指定区间
        /// </summary>
        public bool Contains(in Interval other) =>
            other.IsEmpty || (!IsEmpty && First <= other.First && Last >= other.Last);

        /// <summary>
        /// 是否与指定区间存在交集
        /// </summary>
        public bool Intersects(in Interval other) =>
            !IsEmpty && !other.IsEmpty && First <= other.Last && Last >= other.First;

        public bool Overlaps(in Interval other) => Intersects(other);

        /// <summary>
        /// 是否与指定区间完全分离
        /// </summary>
        public bool Disjoint(in Interval other) => !Intersects(other);

        /// <summary>
        /// 是否与指定区间端点相接
        /// </summary>
        public bool Touches(in Interval other) => Mathf.Approximately(end, other.start) || Mathf.Approximately(start, other.end);

        /// <summary>
        /// 是否完全位于指定区间之前
        /// </summary>
        public bool IsBefore(in Interval other) => !IsEmpty && !other.IsEmpty && Last < other.First;

        /// <summary>
        /// 是否完全位于指定区间之后
        /// </summary>
        public bool IsAfter(in Interval other) => other.IsBefore(this);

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
        /// 获取并集，分离的区间无法合并为一个区间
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
            result.SetBounds(Contains(result.start) && other.Contains(result.start),
                Contains(result.end) && other.Contains(result.end));
            return true;
        }

        /// <summary>
        /// 尝试合并相交或在端点处连续的区间
        /// </summary>
        public bool TryUnion(in Interval other, out Interval result)
        {
            bool connected = (Mathf.Approximately(end, other.start) && (IncludeEnd || other.IncludeStart)) ||
                (Mathf.Approximately(start, other.end) && (IncludeStart || other.IncludeEnd));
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
        public Interval Encapsulate(in Interval other)
        {
            if (IsEmpty) return other;
            if (other.IsEmpty) return this;

            Interval result = new(Math.Min(start, other.start), Math.Max(end, other.end));
            result.SetBounds(Contains(result.start) || other.Contains(result.start),
                Contains(result.end) || other.Contains(result.end));
            return result;
        }

        /// <summary>
        /// 扩展区间，使其包含指定数值
        /// </summary>
        public Interval Encapsulate(float value) => Encapsulate(new Interval(value, value));

        /// <summary>
        /// 返回两端各向外扩张 amount 的新区间
        /// </summary>
        public Interval Expand(float amount)
        {
            if (!(amount >= 0f))
                throw new ArgumentOutOfRangeException(nameof(amount));

            Interval result = new(start - amount, end + amount);
            result.SetBounds(IncludeStart, IncludeEnd);
            return result;
        }

        /// <summary>
        /// 将数值限制在当前区间内
        /// </summary>
        public float Clamp(float value)
        {
            if (IsEmpty) throw new InvalidOperationException("空区间不包含任何值");
            return Math.Clamp(value, First, Last);
        }

        public static implicit operator Interval(IntervalInt value)
        {
            Interval result = new(value.Start, value.End);
            result.SetBounds(value.IncludeStart, value.IncludeEnd);
            return result;
        }

        public static implicit operator Interval(IntervalUInt value)
        {
            Interval result = new(value.Start, value.End);
            result.SetBounds(value.IncludeStart, value.IncludeEnd);
            return result;
        }

        public bool Equals(Interval other) => start.Equals(other.start) && end.Equals(other.end) &&
            excludeStart == other.excludeStart && excludeEnd == other.excludeEnd;

        public override bool Equals(object obj) => obj is Interval other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(start, end, excludeStart, excludeEnd);

        public static bool operator ==(Interval left, Interval right) => left.Equals(right);

        public static bool operator !=(Interval left, Interval right) => !left.Equals(right);

        public override string ToString() => $"{(excludeStart ? '(' : '[')}{start}, {end}{(excludeEnd ? ')' : ']')}";
    }
}