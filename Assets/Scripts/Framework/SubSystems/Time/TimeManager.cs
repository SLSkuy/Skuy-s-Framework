namespace Framework
{
    /// <summary>
    /// 管理程序运行时间。
    /// </summary>
    public class TimeManager : SubSystemBase
    {
        #region 属性
        public override int Priority => (int)SubSystemPriority.TimeManager;

        /// <summary>
        /// 程序运行时间（秒），按帧更新
        /// </summary>
        public float AppTime { get; private set; }
        #endregion

        /// <summary>
        /// 重置程序运行时间
        /// </summary>
        public void ResetAppTime()
        {
            AppTime = 0f;
        }

        #region 子系统生命周期

        public override void Update(float deltaTime)
        {
            AppTime += deltaTime;
        }

        #endregion
    }
}
