using UnityEngine;

namespace GamePlay.BattleSystem
{
    [CreateAssetMenu(fileName = "EnemyEntityConfig", menuName = "GamePlay/EntityConfig/EnemyEntityConfig")]
    public class EnemyEntityConfig : EntityConfigBase<ReactionConfig, EnemyAttackConfig>
    {
        public SkillTable skillTable;
    }
}
