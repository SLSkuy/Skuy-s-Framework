using Unity.Mathematics;
using UnityEngine;

namespace Utils
{
    /// <summary>
    /// 全局数学工具类，提供各种数学计算函数
    /// </summary>
    public static class MathUtils
    {
        public static bool IsFinite(Vector3 value) => float.IsFinite(value.x) && float.IsFinite(value.y) && float.IsFinite(value.z);
        
        public static bool IsFinite(Quaternion value) => float.IsFinite(value.x) && float.IsFinite(value.y) 
            && float.IsFinite(value.z) && float.IsFinite(value.w) && value.x * value.x + value.y * value.y + value.z * value.z + value.w * value.w > 0.000001f;

        public static uint Max(uint a, uint b)
        {
            return a > b ? a : b;   // 神了 Mathf.Max 不支持 uint
        }

        public static uint Min(uint a, uint b)
        {
            return a < b ? a : b;
        }

        public static uint Max(params uint[] values)
        {
            uint best = uint.MinValue;
            foreach (uint value in values) if (value > best) best = value;
            return best;
        }

        public static uint Min(params uint[] values)
        {
            uint best = uint.MaxValue;
            foreach (uint value in values) if (value < best) best = value;
            return best;
        }

        // 封装一手，免得使用 uint MAX/MIN 的时候又要换个类
        public static int Max(int a, int b) => Mathf.Max(a, b);
        public static int Min(int a, int b) => Mathf.Min(a, b);
        public static float Max(float a, float b) => Mathf.Max(a, b);
        public static float Min(float a, float b) => Mathf.Min(a, b);
        public static int Max(params int[] values) => Mathf.Max(values);
        public static int Min(params int[] values) => Mathf.Min(values);
        public static float Max(params float[] values) => Mathf.Max(values);
        public static float Min(params float[] values) => Mathf.Min(values);
        
        /// <summary>
        /// 转换三维向量倒平面上，忽略Y轴
        /// </summary>
        public static Vector2 ToPlane(this Vector3 vec)
        {
            return new Vector2(vec.x, vec.z);
        }
        
        /// <summary>
        /// 转换三维向量到平面上，忽略Y轴
        /// </summary>
        public static float2 ToPlane(this float3 vec)
        {
            return new float2(vec.x, vec.z);
        }

        /// <summary>
        /// 将二维向量转换倒空间中
        /// </summary>
        public static Vector3 ToWorld(this Vector2 vec, float y = 0)
        {
            return new Vector3(vec.x, y, vec.y);
        }

        /// <summary>
        /// 将二维向量转换到空间中，Y轴置空
        /// </summary>
        public static float3 ToWorld(this float2 vec, float y = 0)
        {
            return new float3(vec.x, y, vec.y);
        }

        /// <summary>
        /// 将 XZ 平面的方向转换为偏航角（度），Vector2.up 对应 0°。
        /// </summary>
        public static float ToYaw(this Vector2 direction)
        {
            return Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// 将偏航角（度）转换为 XZ 平面的单位方向，0° 对应 Vector2.up。
        /// </summary>
        public static Vector2 ToVector2(float yaw)
        {
            return Vector2.up.RotateVectorY(yaw);
        }
        
        /// <summary>
        /// 在 XZ 平面绕世界 Y 轴旋转，正角方向与 Unity 的 yaw 一致。
        /// </summary>
        public static Vector2 RotateVectorY(this Vector2 v, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2(v.x * cos + v.y * sin, -v.x * sin + v.y * cos);
        }

        /// <summary>
        /// 安全的归一化，如果向量长度为0则返回零向量
        /// </summary>
        public static Vector2 SafeNormalize(this Vector2 vector)
        {
            if (vector.sqrMagnitude < Mathf.Epsilon) return Vector2.zero;
            return vector.normalized;
        }
        
        /// <summary>
        /// 安全的归一化，如果向量长度为0则返回零向量
        /// </summary>
        public static float2 SafeNormalize(this float2 value)
        {
            float lengthSq = math.lengthsq(value);
            return lengthSq > math.EPSILON ? value * math.rsqrt(lengthSq) : float2.zero;
        }

        /// <summary>
        /// 安全的归一化，如果向量长度为0则返回零向量
        /// </summary>
        public static Vector3 SafeNormalize(this Vector3 vector)
        {
            if (vector.sqrMagnitude < Mathf.Epsilon) return Vector3.zero;
            return vector.normalized;
        }

        /// <summary>
        /// 安全的归一化，如果向量长度为0则返回零向量
        /// </summary>
        public static float3 SafeNormalize(this float3 vector)
        {
            float lengthSq = math.lengthsq(vector);
            return lengthSq > math.EPSILON ? vector * math.rsqrt(lengthSq) : float3.zero;
        }
        
        public static Quaternion SafeNormalize(this Quaternion rotation)
        {
            float length = Mathf.Sqrt(rotation.x * rotation.x + rotation.y * rotation.y + rotation.z * rotation.z + rotation.w * rotation.w);
            if (length <= Mathf.Epsilon) return Quaternion.identity;

            float inverse = 1f / length;
            return new Quaternion(rotation.x * inverse, rotation.y * inverse, rotation.z * inverse, rotation.w * inverse);
        }
        
        /// <summary>
        /// 叉乘
        /// </summary>
        public static float Cross(float2 left, float2 right)
        {
            return left.x * right.y - left.y * right.x;
        }

        /// <summary>
        /// 标准化角度
        /// </summary>
        public static float NormalizeAngle(this float angle)
        {
            angle %= 360f;
            if (angle > 180f) angle -= 360f;
            else if (angle < -180f) angle += 360f;
            return angle;
        }
        
        public static float NormalizePitch(this float eulerX)
        {
            if (eulerX > 180f) eulerX -= 360f;
            return eulerX;
        }
        
        /// <summary>
        /// 计算距离的平方
        /// </summary>
        public static float DistanceSquared(Vector3 origin, Vector3 target)
        {
            Vector3 offset = target - origin;
            return offset.sqrMagnitude;
        }

        /// <summary>
        /// 计算 XZ 平面距离的平方
        /// </summary>
        public static float PlanarDistanceSquared(Vector3 origin, Vector3 target)
        {
            Vector3 offset = target - origin;
            offset.y = 0f;
            return offset.sqrMagnitude;
        }
    }
}
