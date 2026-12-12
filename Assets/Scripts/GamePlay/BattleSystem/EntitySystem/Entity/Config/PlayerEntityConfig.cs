using UnityEngine;

namespace GamePlay.BattleSystem
{
    [CreateAssetMenu(fileName = "PlayerEntityConfig", menuName = "GamePlay/EntityConfig/PlayerEntityConfig")]
    public class PlayerEntityConfig : EntityConfigBase<PlayerReactionConfig>
    {
        [Header("行为图属性")]
        public BehaviourConfig behaviourConfig;
    }
}
