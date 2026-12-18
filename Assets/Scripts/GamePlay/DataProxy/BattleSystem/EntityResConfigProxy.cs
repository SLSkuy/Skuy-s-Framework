using System;
using System.Collections.Generic;
using System.Linq;
using Framework;
using GamePlay.BattleSystem;
using YooAsset;

namespace GamePlay.DataProxy
{
    /// <summary>
    /// 实体资源配置代理，提供所有实体预制体/资源的资源路径获取
    /// </summary>
    public class EntityResConfigProxy : BaseDataProxy
    {
        private const string ENTITY_LOCATION_PREFIX = "Combat_";
        
        public override string DataPath => "CombatConfig_EntityTable";
        public override bool IsNeedSaveToLocal => false;

        private readonly Dictionary<ushort, string> _locations = new();
        private AssetHandle _handle;

        #region 属性
        public IReadOnlyList<EntityResConfig> Resources => ((EntityTable)_handle.AssetObject).entityResConfigs;
        
        /// <summary>使用表中首个玩家资源作为默认角色</summary>
        public ushort DefaultPlayerResourceId => Resources.FirstOrDefault(config => config.Type == EntityType.Player)?.id
            ?? throw new InvalidOperationException("实体资源表中没有玩家资源。");
        #endregion

        public string GetEntityLocation(ushort id)
        {
            return _locations[id];
        }
        
        #region 数据管理方法

        public override void Load()
        {
            _handle = Global.Load<EntityTable>(DataPath);
            foreach (EntityResConfig config in Resources)
            {
                _locations.Add(config.id, ENTITY_LOCATION_PREFIX + config.resName);
            }
        }

        public override void Destroy()
        {
            _locations.Clear();
            _handle.Dispose();
        }

        #endregion
    }
}
