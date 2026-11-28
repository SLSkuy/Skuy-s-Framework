namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 垂直速度请求
    /// </summary>
    public struct VerticalVelocityRequest : IVerticalRequest
    {
        /// <summary>跳跃速度</summary>
        public readonly float Velocity;

        public VerticalVelocityRequest(float velocity)
        {
            Velocity = velocity;
        }
    }
}