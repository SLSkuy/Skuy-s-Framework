using UnityEngine;

namespace GamePlay.BattleSystem
{
    [CreateAssetMenu(fileName = "EnemyEntityConfig", menuName = "GamePlay/EntityConfig/EnemyEntityConfig")]
    public class EnemyEntityConfig : EntityConfigBase<ReactionConfig, AttackConfig>
    {
        [Header("目标搜索")]
        [Min(0f), Tooltip("脱战距离，不小于攻击配置中的搜索范围")] public float loseTargetRange = 12f;
    }
}
