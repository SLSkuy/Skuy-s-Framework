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
    }
}