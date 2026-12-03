using System;
using System.Collections.Generic;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 模拟核中模拟实体对象管理
    /// </summary>
    public class SimulationEntityManager : IDisposable
    {
        private const uint FIRST_LOCAL_ENTITY_ID = 1u << 31;

        private readonly Dictionary<uint, SimulationEntity> _entities = new();
        private readonly Dictionary<Guid, SimulationPlayer> _players = new();
        private uint _nextEntityId = 1; // 网络实体ID从1开始分配
        private uint _nextLocalEntityId = uint.MaxValue; // 本地实体ID从高位向下分配

        #region 属性
        /// <summary>所有实体数量（包括玩家实体）</summary>
        public int Count => _entities.Count;
        /// <summary>玩家实体数量</summary>
        public int PlayerCount => _players.Count;
        
        public IReadOnlyDictionary<Guid, SimulationPlayer> Players => _players;
        public IReadOnlyDictionary<uint, SimulationEntity> Entities => _entities;
        #endregion

        public bool Register(SimulationEntity entity)
        {
            uint entityId = entity.Identity.EntityId;
            if (entityId == 0 || !_entities.TryAdd(entityId, entity)) return false;

            // 玩家实体，同步记录Guid关联
            if (entity is SimulationPlayer player) _players.Add(player.Identity.PlayerID, player);
            return true;
        }
        
        public bool Unregister(uint entityId)
        {
            if (!_entities.Remove(entityId, out SimulationEntity entity)) return false;
            if(entity is SimulationPlayer player) _players.Remove(player.Identity.PlayerID);
            entity.Dispose();
            return true;
        }

        /// <summary>
        /// 分配实体ID
        /// </summary>
        public uint AllocateId(bool isLocal = false)
        {
            if (isLocal ? _nextLocalEntityId < FIRST_LOCAL_ENTITY_ID : _nextEntityId >= FIRST_LOCAL_ENTITY_ID)
            {
                throw new InvalidOperationException("实体ID已耗尽");
            }

            return isLocal ? _nextLocalEntityId-- : _nextEntityId++;
        }

        #region 实体查询

        public bool Contains(uint entityId)
        {
            return _entities.ContainsKey(entityId);
        }

        public SimulationEntity GetEntity(uint entityId)
        {
            return _entities[entityId];
        }

        public bool TryGetEntity(uint entityId, out SimulationEntity entity)
        {
            return _entities.TryGetValue(entityId, out entity);
        }

        public SimulationPlayer GetPlayer(Guid playerId)
        {
            return _players[playerId];
        }

        public bool TryGetPlayer(Guid playerId, out SimulationPlayer player)
        {
            return _players.TryGetValue(playerId, out player);
        }
        
        #endregion

        public void DestroyAll()
        {
            List<uint> entityIds = new List<uint>(_entities.Keys);
            foreach (uint entityId in entityIds)
            {
                Unregister(entityId);
            }
        }

        #region 生命周期

        public void Dispose()
        {
            DestroyAll();
            _nextEntityId = 1;
            _nextLocalEntityId = uint.MaxValue;
        }

        #endregion
    }
}
