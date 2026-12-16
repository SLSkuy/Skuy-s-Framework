using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 玩家特有攻击属性
    /// </summary>
    [System.Serializable]
    public class PlayerAttackConfig : AttackConfig
    {
        [Tooltip("攻击吸附期望间隔距离")] public float desiredDistance = 0.8f;
        [Tooltip("攻击吸附移动速度")] public float stepSpeed = 10f;
    }
}
