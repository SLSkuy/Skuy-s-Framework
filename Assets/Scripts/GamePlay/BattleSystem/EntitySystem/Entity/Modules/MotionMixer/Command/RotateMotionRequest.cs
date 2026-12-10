namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 将模型立即转到指定世界偏航角的请求。
    /// </summary>
    public struct RotateMotionRequest
    {
        public float Yaw;

        public RotateMotionRequest(float yaw)
        {
            Yaw = yaw;
        }
    }
}
