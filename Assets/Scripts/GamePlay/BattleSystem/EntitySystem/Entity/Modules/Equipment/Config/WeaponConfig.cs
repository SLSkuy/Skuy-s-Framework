using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 武器模型及其相对角色挂点的局部姿态
    /// </summary>
    [CreateAssetMenu(menuName = "GamePlay/Equipment/WeaponConfig")]
    public class WeaponConfig : ScriptableObject
    {
        public WeaponType weaponType = WeaponType.Melee;
        public string resLocation;
    }
}