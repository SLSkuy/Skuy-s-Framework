namespace GamePlay.BattleSystem
{
    public struct JumpMotionRequest
    {
        /// <summary>跳跃速度</summary>
        public readonly float JumpSpeed;

        /// <summary>最大跳跃次数</summary>
        public readonly int MaxJumpCount;

        public JumpMotionRequest(float jumpSpeed, int maxJumpCount)
        {
            JumpSpeed = jumpSpeed;
            MaxJumpCount = maxJumpCount;
        }
    }
}