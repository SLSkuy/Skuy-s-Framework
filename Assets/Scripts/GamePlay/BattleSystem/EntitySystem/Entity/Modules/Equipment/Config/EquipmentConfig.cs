using System;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体装备配置
    /// </summary>
    [Serializable]
    public class EquipmentConfig
    {
        [Tooltip("留空表示无手持武器")]
        public WeaponConfig weaponConfig;
    }
}