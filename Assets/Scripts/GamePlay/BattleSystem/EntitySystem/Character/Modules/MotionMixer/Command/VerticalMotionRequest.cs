namespace GamePlay.BattleSystem
{
    public struct VerticalMotionRequest : IVerticalRequest
    {
        public readonly float DeltaY;
        
        public VerticalMotionRequest(float deltaY)
        {
            DeltaY = deltaY;
        }
    }
}