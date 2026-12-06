using System;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>在攻击辅助窗口开始时为本次出招选定目标。</summary>
    [Serializable]
    public sealed class AttackAssistSkillEffect : SkillEffect
    {
        [Tooltip("候选目标的受击盒所在层。")]
        public LayerMask targetLayers;
        [Min(0f)] public float targetRange = 2f;
        [Range(0f, 180f)] public float targetHalfAngle = 45f;

        [Min(0f)] public float desiredDistance = 0.8f;
        [Min(0f)] public float maxStepDistance = 1f;
        [Range(0f, 180f)] public float maxTurnAngle = 45f;
    }
}
