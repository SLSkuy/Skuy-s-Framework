using UnityEngine;

namespace GamePlay.BattleSystem
{
    [CreateAssetMenu(fileName = "EnemyEntityConfig", menuName = "GamePlay/EntityConfig/EnemyEntityConfig")]
    public class EnemyEntityConfig : EntityConfig
    {
        public CombatGraphConfig combatGraphConfig;
    }
}