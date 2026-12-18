using Framework;
using UnityEngine;
using YooAsset;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 管理实体手持武器/技能判定锚点
    /// </summary>
    [DisallowMultipleComponent]
    public class EquipmentModule : EntityModuleBase
    {
        [Header("角色武器挂载点")]
        public Transform weaponSocket;

        private GameObject _weapon;

        #region 属性
        public WeaponType WeaponType => WeaponConfig ? WeaponConfig.weaponType : WeaponType.Unarmed;
        public WeaponConfig WeaponConfig { get; private set; }
        public WeaponAnchor WeaponAnchor { get; private set; }
        
        public bool HasWeapon => _weapon;
        #endregion

        /// <summary>
        /// 挂载武器，空配置表示卸下。无效配置不会替换当前武器
        /// </summary>
        public void Equip(WeaponConfig config)
        {
            if (!config || config.weaponType == WeaponType.Unarmed)
            {
                Unequip();
                return;
            }

            if (WeaponConfig == config && HasWeapon) return;
            if (!weaponSocket || string.IsNullOrWhiteSpace(config.resLocation))
            {
                Debug.LogError($"实体 {name} 装备 {config.name} 失败，请检查武器挂载点和武器预制体资源路径", this);
                return;
            }

            GameObject weapon = Global.InstantiateUnpooled(config.resLocation, new InstantiateOptions(true, weaponSocket, false));
            if (!weapon) return;
            if (!weapon.TryGetComponent(out WeaponAnchor anchor))
            {
                Debug.LogError($"武器 {config.resLocation} 根节点缺少 WeaponAnchor。", config);
                Global.Release(weapon);
                return;
            }

            Unequip();
            _weapon = weapon;
            WeaponConfig = config;
            WeaponAnchor = anchor;
        }

        /// <summary>
        /// 卸下武器并立即使旧判定锚点失效
        /// </summary>
        public void Unequip()
        {
            if (_weapon) Global.Release(_weapon);
            
            WeaponAnchor = null;
            WeaponConfig = null;
            _weapon = null;
        }
        
        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            Equip(Config.equipmentConfig.weaponConfig);
        }

        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            Unequip();
        }

        /// <summary>
        /// 默认武器随实体入池，临时装备在还池时卸下
        /// </summary>
        public override void Reset()
        {
            if (HasTarget && WeaponConfig != Config.equipmentConfig.weaponConfig) Unequip();
        }

        #endregion
    }
}