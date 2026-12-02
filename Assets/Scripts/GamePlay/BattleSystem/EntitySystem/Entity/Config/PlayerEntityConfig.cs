using UnityEngine;

namespace GamePlay.BattleSystem
{
    [CreateAssetMenu(fileName = "PlayerEntityConfig", menuName = "GamePlay/EntityConfig/PlayerEntityConfig")]
    public class PlayerEntityConfig : EntityConfig
    {
        [Header("战斗输入映射")]
        public CombatConfig combatConfig = new CombatConfig();
    }
}