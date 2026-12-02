using UnityEngine;

namespace GamePlay.BattleSystem
{
    public struct HorizontalMotionRequest
    {
        /// <summary>输入程度预制，主要为了适配手柄的轻推</summary>
        public readonly float InputThreshold;
        
        /// <summary>期望的水平位移数据</summary>
        public readonly Vector2 Value;

        public HorizontalMotionRequest(Vector2 value, float inputThreshold = 1f)
        {
            InputThreshold = inputThreshold;
            Value = value;
        }

        public HorizontalMotionRequest(float speed, float deltaTime, float inputThreshold = 1f)
        {
            InputThreshold = inputThreshold;
            Value = new Vector2(0, speed * deltaTime);
        }
    }
}