using UnityEngine;

namespace GamePlay.BattleSystem
{
    [CreateAssetMenu(fileName = "PlayerEntityConfig", menuName = "GamePlay/EntityConfig/PlayerEntityConfig")]
    public class PlayerEntityConfig : EntityConfig
    {
        [Header("玩家输入行为图")]
        public BehaviourConfig behaviourConfig;
    }
}