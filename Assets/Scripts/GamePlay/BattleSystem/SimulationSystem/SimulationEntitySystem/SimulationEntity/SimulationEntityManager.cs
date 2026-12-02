using System;
using System.Collections.Generic;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 模拟核中模拟实体对象管理
    /// </summary>
    public class SimulationEntityManager : IDisposable
    {
        private readonly Dictionary<uint, SimulationEntity> _entities = new();
        private readonly Dictionary<uint, SimulationPlayer> _players = new();

        #region 属性
        public int Count => _players.Count;
        public IReadOnlyDictionary<uint, SimulationPlayer> Players => _players;
        #endregion
        
        /// <summary>
        /// 托管注册实体
        /// </summary>
        public bool Register(PlayerIdentity identity, PlayerCharacter character)
        {
            if (!identity || !character) return false;

            uint entityId = identity.EntityId;
            if (entityId == 0) return false;
            if (_players.ContainsKey(entityId)) return false;

            _players.Add(entityId, new SimulationPlayer(identity, character));
            return true;
        }

        /// <summary>
        /// 注销实体
        /// </summary>
        public bool Unregister(uint entityId)
        {
            return entityId != 0 && _players.Remove(entityId);
        }

        public bool TryGet(uint entityId, out SimulationPlayer player)
        {
            return _players.TryGetValue(entityId, out player);
        }

        public bool Contains(uint entityId)
        {
            return entityId != 0 && _players.ContainsKey(entityId);
        }
        
        public void Dispose()
        {
            _players.Clear();
        }
    }
}
