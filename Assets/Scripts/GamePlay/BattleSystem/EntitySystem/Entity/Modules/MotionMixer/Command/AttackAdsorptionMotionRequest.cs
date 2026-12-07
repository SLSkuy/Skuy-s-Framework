using UnityEngine;

namespace GamePlay.BattleSystem
{
    public struct AttackAdsorptionMotionRequest
    {
        public readonly float remainingGap;
        public readonly float stepDistance;
        public readonly float targetYaw;

        public AttackAdsorptionMotionRequest(float yaw, float remainingGap, float stepDistance)
        {
            this.remainingGap = remainingGap;
            this.stepDistance = stepDistance;
            targetYaw = yaw;
        }
    }
}