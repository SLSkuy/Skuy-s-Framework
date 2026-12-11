using System;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 沿角色前方展开的扇形柱体攻击，以受击碰撞体中心判定命中
    /// </summary>
    [Serializable]
    public class SectorAttackSkillEffect : SkillEffect
    {
        [Min(0.01f)] public float radius = 2f;
        [Range(1f, 360f)] public float angle = 90f;
        [Min(0.01f)] public float height = 2f;
        public Vector3 originOffset;
    }
}