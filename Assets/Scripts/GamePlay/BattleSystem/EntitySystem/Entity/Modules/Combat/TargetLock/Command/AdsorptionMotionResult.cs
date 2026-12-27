using UnityEngine;

namespace GamePlay.BattleSystem
{
    public struct AdsorptionMotionResult
    {
        /// <summary>是否使用吸附位移替代原始移动</summary>
        public bool HasDistanceOverride;
        
        /// <summary>攻击吸附位移</summary>
        public Vector3 AdsorptionDeltaPos;
        
        /// <summary>吸附朝向，为空时沿用原始旋转逻辑</summary>
        public float? TargetYaw;
    }
}
