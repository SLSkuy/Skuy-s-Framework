using UnityEngine;

namespace GamePlay.BattleSystem
{
    public struct HorizontalMotionRequest : IMotionRequest
    {
        /// <summary>输入程度预制，主要为了适配手柄的轻推</summary>
        public readonly float InputThreshold;
        
        /// <summary>期望的水平位移数据</summary>
        public readonly Vector2 DeltaXZ;

        public HorizontalMotionRequest(Vector2 deltaXZ, float inputThreshold = 1f)
        {
            InputThreshold = inputThreshold;
            DeltaXZ = deltaXZ;
        }

        public HorizontalMotionRequest(float speed, float deltaTime, float inputThreshold = 1f)
        {
            InputThreshold = inputThreshold;
            DeltaXZ = new Vector2(0, speed * deltaTime);
        }
    }
}