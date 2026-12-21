using UnityEngine;
using GamePlay.BattleSystem.Combo;

namespace GamePlay.BattleSystem
{
    [CreateAssetMenu(fileName = "PlayerEntityConfig", menuName = "GamePlay/EntityConfig/PlayerEntityConfig")]
    public class PlayerEntityConfig : EntityConfigBase<PlayerReactionConfig, PlayerAttackConfig>
    {
        [Header("连招图")]
        public ComboConfig comboConfig;

        [Header("地面动作")]
        public uint jumpAction;
        public uint dodgeAction;

        [Header("主动技能槽")]
        public uint skillQ;
        public uint skillE;
        public uint skillX;
    }
}
