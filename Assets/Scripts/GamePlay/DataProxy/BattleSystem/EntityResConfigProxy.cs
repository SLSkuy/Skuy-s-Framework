using System;
using System.Collections.Generic;
using System.Text;
using Framework;
using GamePlay.BattleSystem;
using UnityEngine;
using YooAsset;

namespace GamePlay.DataProxy
{
    /// <summary>
    /// 实体资源配置代理，提供所有实体预制体/资源的资源路径获取
    /// </summary>
    public class EntityResConfigProxy : BaseDataProxy
    {
        private const string ENTITY_LOCATION_PREFIX = "CombatEntity_";
        
        public override string DataPath => "CombatConfig_EntityTable";
        public override bool IsNeedSaveToLocal => false;

        private readonly StringBuilder _builder = new();
        private AssetHandle _handle;

        private readonly Dictionary<uint, string> _playerLocations = new();
        private readonly Dictionary<uint, string> _enemyLocations = new();

        #region 属性
        public IReadOnlyList<EntityResConfig> Resources => ((EntityTable)_handle.AssetObject).entityResConfigs;
        #endregion

        public string GetEntityLocation(EntityType type, uint id)
        {
            _builder.Clear();
            _builder.Append(ENTITY_LOCATION_PREFIX);
            
            switch (type)
            {
                case EntityType.Player:
                    if(_playerLocations.TryGetValue(id, out var playerLocation)) _builder.Append(playerLocation);
                    else throw new Exception($"[{GetType().Name}] Unknown entity res id {id}");
                    break;
                case EntityType.Enemy:
                    if(_enemyLocations.TryGetValue(id, out var enemyLocation)) _builder.Append(enemyLocation);
                    else throw new Exception($"[{GetType().Name}] Unknown entity res id {id}");
                    break;
                default:
                    throw new Exception($"[{GetType().Name}] Unknown entity type {type}");
            }
            
            return _builder.ToString();
        }
        
        #region 数据管理方法

        public override void Load()
        {
            _handle = Global.Load<EntityTable>(DataPath);
            foreach (EntityResConfig config in Resources)
            {
                switch (config.type)
                {
                    case EntityType.Player:
                        _playerLocations.Add(config.id, config.resName);
                        break;
                    case EntityType.Enemy:
                        _enemyLocations.Add(config.id, config.resName);
                        break;
                    default:
                        Debug.Log($"[{GetType().Name}] Unknown entity type {config.type}");
                        break;
                }
            }
        }

        public override void Destroy()
        {
            _playerLocations.Clear();
            _enemyLocations.Clear();
            _builder.Clear();
            _handle.Dispose();
        }

        #endregion
    }
}
