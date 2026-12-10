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
        /// 是否立即将模型转向施法时确定的方向
        /// </summary>
        public bool RotateToMoveInput;

        /// <summary>
        /// 目标世界偏航角
        /// </summary>
        public float Yaw;
        
        /// <summary>
        /// 输入程度
        /// </summary>
        public float InputThreshold;
        
        /// <summary>
        /// 目标位移变化
        /// </summary>
        public Vector3 DeltaPos;

        /// <summary>水平位移请求优先级</summary>
        public MotionPriority HorizontalPriority;
        
        /// <summary>垂直位移请求优先级</summary>
        public MotionPriority VerticalPriority;
    }
}
