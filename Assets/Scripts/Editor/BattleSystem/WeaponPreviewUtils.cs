using System.Collections.Generic;
using System.IO;
using GamePlay.BattleSystem;
using UnityEditor;
using UnityEngine;
using YooAsset.Editor;

namespace Editor
{
    /// <summary>按武器收集器的实际地址解析预制体，预览不依赖运行时资源管理器。</summary>
    internal static class WeaponPreviewUtils
    {
        private const string WEAPON_FOLDER = "Assets/Prefabs/Weapon";
        private static readonly List<CollectAssetInfo> Weapons = new();
        private static bool _loaded;

        static WeaponPreviewUtils()
        {
            EditorApplication.projectChanged += () => _loaded = false;
        }

        internal static string GetLocation(GameObject prefab)
        {
            LoadWeapons();
            string path = AssetDatabase.GetAssetPath(prefab);
            foreach (CollectAssetInfo weapon in Weapons)
            {
                if (weapon.AssetInfo.AssetPath == path)
                    return string.IsNullOrEmpty(weapon.Address) ? path : weapon.Address;
            }
            return null;
        }

        internal static GameObject Resolve(string location, out string warning)
        {
            warning = null;
            if (string.IsNullOrWhiteSpace(location))
            {
                warning = "请在武器配置中指定资源地址。";
                return null;
            }

            LoadWeapons();
            foreach (CollectAssetInfo weapon in Weapons)
            {
                string path = weapon.AssetInfo.AssetPath;
                if (location != weapon.Address && location != path && location != Path.ChangeExtension(path, null))
                    continue;

                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab && prefab.TryGetComponent(out WeaponAnchor _)) return prefab;
                warning = $"请检查 {path} 的根节点是否挂有 WeaponAnchor。";
                return null;
            }

            warning = $"武器收集器中找不到资源「{location}」。";
            return null;
        }

        internal static Transform Mount(GameObject instance, WeaponConfig weapon, out string warning)
        {
            warning = null;
            if (!weapon || weapon.weaponType == WeaponType.Unarmed) return null;

            GameObject prefab = Resolve(weapon.resLocation, out warning);
            if (!prefab) return null;
            if (!instance.TryGetComponent(out EquipmentModule equipment) || !equipment.weaponSocket)
            {
                warning = "请在预览实体的 EquipmentModule 上指定武器挂载点。";
                return null;
            }

            GameObject model = Object.Instantiate(prefab, equipment.weaponSocket, false);
            model.SetActive(true);
            return model.transform;
        }

        private static void LoadWeapons()
        {
            if (_loaded) return;
            Weapons.Clear();
            BundleCollectorPackage package = BundleCollectorSettingData.Setting.GetPackage("AssetsPackage");
            CollectCommand command = new CollectCommand(package.PackageName,
                BundleCollectorSettingData.GetAssetIgnoreRuleInstance(package.IgnoreRuleName))
            {
                EnableAddressable = package.EnableAddressable
            };
            command.SetFlag(ECollectFlags.IgnoreGetDependencies, true);
            foreach (BundleCollectorGroup group in package.Groups)
            {
                foreach (BundleCollector collector in group.Collectors)
                {
                    if (collector.CollectPath == WEAPON_FOLDER)
                        Weapons.AddRange(collector.GetAllCollectAssets(command, group));
                }
            }
            _loaded = true;
        }
    }
}