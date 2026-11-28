namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 控制策略请求
    /// </summary>
    public struct ControlPolicyRequest : IMotionRequest
    {
        public readonly ControlPolicy Policy;

        public ControlPolicyRequest(ControlPolicy policy)
        {
            Policy = policy;
        }
    }
}