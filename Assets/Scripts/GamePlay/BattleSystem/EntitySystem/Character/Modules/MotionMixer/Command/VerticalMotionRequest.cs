namespace GamePlay.BattleSystem
{
    public struct VerticalMotionRequest
    {
        public readonly float DeltaY;
        
        public VerticalMotionRequest(float deltaY)
        {
            DeltaY = deltaY;
        }
    }
}