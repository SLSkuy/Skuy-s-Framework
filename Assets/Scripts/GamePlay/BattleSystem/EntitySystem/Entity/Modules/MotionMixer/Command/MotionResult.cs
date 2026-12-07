using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 裁决后的移动结果
    /// </summary>
    public struct MotionResult
    {
        /// <summary>
        /// 控制策略
        /// </summary>
        public ControlPolicy Policy;
        
        /// <summary>
        /// 输入程度
        /// </summary>
        public float InputThreshold;
        
        /// <summary>
        /// 目标位移变化
        /// </summary>
        public Vector3 DeltaPos;

        /// <summary>本 Tick 指定的模型世界偏航角</summary>
        public float? TargetYaw;
    }
}