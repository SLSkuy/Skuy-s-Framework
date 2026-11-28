using System;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 移动回滚状态定义
    /// </summary>
    [Serializable]
    public struct MovementSnapshot
    {
        // 根节点位置
        public Vector3 rootPosition;
        // 暂不外插，停用快照线速度和角速度。
        // public Vector3 rootLinearVelocity;
        
        // 模型旋转
        public Quaternion meshRotation;
        // public Vector3 meshAngularVelocity;
        
        public Vector3 lastMoveDirection;
    }
}
