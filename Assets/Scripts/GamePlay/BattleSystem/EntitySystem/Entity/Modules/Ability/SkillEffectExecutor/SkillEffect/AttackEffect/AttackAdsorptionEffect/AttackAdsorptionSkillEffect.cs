using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 攻击吸附技能效果
    /// </summary>
    [System.Serializable]
    public class AttackAdsorptionSkillEffect : SkillEffect
    {
        [Tooltip("候选目标的受击盒层级")]
        public LayerMask targetLayers;

        [Tooltip("吸附检测半径范围")]
        public float range;
        [Tooltip("水平搜索半角（度）")]
        public float halfAngle;

        [Tooltip("角色根节点的水平停距")]public float desiredDistance = 0.8f;
        [Tooltip("吸附移动速度")]public float stepSpeed = 5f;
    }
}