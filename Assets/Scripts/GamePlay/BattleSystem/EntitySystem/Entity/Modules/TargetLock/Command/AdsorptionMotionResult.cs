using UnityEngine;

namespace GamePlay.BattleSystem
{
    public struct AdsorptionMotionResult
    {
        /// <summary>
        /// 是否需要进行吸附
        /// </summary>
        public bool IsAdsorption;
        
        /// <summary>攻击吸附位移</summary>
        public Vector3 AdsorptionDeltaPos;
        
        /// <summary>攻击吸附旋转</summary>
        public float TargetYaw;
    }
}