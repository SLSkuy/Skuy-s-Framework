namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 单 Tick 运动请求槽，仅保留优先级最高的请求
    /// </summary>
    public class MotionSlot<T> where T : IMotionRequest
    {
        #region 属性
        public bool HasValue { get; private set; }
        public T MotionData { get; private set; }
        public MotionPriority Priority { get; private set; }
        #endregion

        /// <summary>
        /// 提交运动请求，仅在优先级更高时替换当前请求
        /// </summary>
        public bool Submit(in T value, MotionPriority priority)
        {
            if (HasValue && priority <= Priority) return false;

            HasValue = true;
            MotionData = value;
            Priority = priority;
            return true;
        }

        /// <summary>
        /// 清除当前 Tick 的运动请求
        /// </summary>
        public void Reset()
        {
            HasValue = false;
            MotionData = default;
            Priority = MotionPriority.Default;
        }
    }
}