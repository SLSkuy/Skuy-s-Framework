using System;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 玩家实体战斗配置
    /// </summary>
    [Serializable]
    public class AttackConfig
    {
        [Tooltip("攻击目标层级")] public LayerMask targetLayerMask;
        [Tooltip("目标搜索范围")] public float searchRange = 5f;
        [Tooltip("目标搜索半角")] public float searchHalfAngle = 90f;
        
        // TODO: 敌人实体目标应该没有吸附相关属性
        [Tooltip("攻击吸附期望间隔距离")] public float desiredDistance = 0.8f;
        [Tooltip("攻击吸附移动速度")] public float stepSpeed = 10f;
    }
}