namespace GamePlay.BattleSystem
{
    public enum VerticalMotionRequestType
    {
        Displacement,
        Velocity
    }
    
    public struct VerticalMotionRequest
    {
        public readonly VerticalMotionRequestType Type;
        public readonly float Value;
        
        public VerticalMotionRequest(VerticalMotionRequestType type, float value)
        {
            Type = type;
            Value = value;
        }
    }
}