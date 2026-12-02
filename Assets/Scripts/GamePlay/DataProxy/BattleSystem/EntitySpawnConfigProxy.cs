using System;
using System.Collections.Generic;
using Framework;
using GamePlay.BattleSystem;

namespace GamePlay.DataProxy
{
    public class EntitySpawnConfigProxy : BaseDataProxy
    {
        public override string DataPath => "EntityType";
        public override bool IsNeedSaveToLocal => false;

        private readonly Dictionary<EntityType, string> _locations = new()
        {
            { EntityType.Player , "Entity_NetPlayer" },
            { EntityType.Enemy, "Entity_Enemy_Goblin"}, // TODO: 通过实体资源ID索引路径查找对应预制体资源
        };

        public string GetEntityLocation(EntityType entityType)
        {
            if (_locations.TryGetValue(entityType, out var location))
            {
                return location;
            }
            
            throw new ArgumentException($"[{GetType().Name}] Unknown entity type {entityType}");
        }
        
        #region 数据管理方法

        public override void Load()
        {
            // TODO: 后续接入配表读取数据
        }
        
        #endregion
    }
}