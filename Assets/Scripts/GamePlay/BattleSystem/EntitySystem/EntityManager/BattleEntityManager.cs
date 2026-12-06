using System;
using System.Collections.Generic;
using System.Linq;
using Framework;
using NetSync;
using Utils;
using GamePlay.DataProxy;
using UnityEngine;
using YooAsset;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 战局内实体管理器，负责实体的生成/销毁
    /// </summary>
    public class BattleEntityManager : IDisposable
    {
        private readonly EntityResConfigProxy _spawnConfigData = Global.GetDataProxy<EntityResConfigProxy>();
        private readonly PlayerInfoDataProxy _playerData = Global.GetDataProxy<PlayerInfoDataProxy>();
        private readonly GameSaveDataProxy _saveData = Global.GetDataProxy<GameSaveDataProxy>();
        
        private readonly BattleServerHandler _serverHandler;
        private readonly BattleClientHandler _clientHandler;
        
        private readonly ISimulationKernel _simulator;
        
        private readonly Queue<EntityDestroyRequest> _pendingDestroyRequests = new();

        #region 属性
        private SimulationEntityManager EntityManager => _simulator.Kernel.EntityManager;
        #endregion

        public BattleEntityManager(ISimulationKernel kernel)
        {
            _simulator = kernel;
            if (_simulator is HostSimulationKernel)
            {
                _serverHandler = Global.GetHandler<BattleServerHandler>();
                _serverHandler.SpawnSyncRequested += HandleSpawnSyncRequested;
            }
            else
            {
                _clientHandler = Global.GetHandler<BattleClientHandler>();
                _clientHandler.PlayerSpawnReceived += HandlePlayerSpawnReceived;
                _clientHandler.EntityDestroyReceived += HandleEntityDestroyReceived;
            }
        }

        /// <summary>
        /// 请求获取所有实体数据
        /// </summary>
        public void RequestAllEntities()
        {
            _clientHandler.SendSpawnSyncRequest();
        }

        #region 实体生成管理

        /// <summary>
        /// 同步生成本地实体对象
        /// </summary>
        public GameObject SpawnLocalEntity(in EntitySpawnRequest request)
        {
            GameObject instance = InstantiateEntity(request);
            if (instance.TryGetComponent<EntityIdentity>(out _))
            {
                string instanceName = instance.name;
                Global.Release(instance);
                throw new InvalidOperationException($"实例 {instanceName} 存在 {nameof(EntityIdentity)}，需使用 {nameof(SpawnEntity)} 注册到模拟核。");
            }
            return instance;
        }

        /// <summary>
        /// 同步生成网络同步实体对象
        /// </summary>
        public SimulationEntity SpawnEntity(in EntitySpawnRequest request)
        {
            if (request.entityType == EntityType.Player)
            {
                throw new InvalidOperationException("玩家实体使用玩家生成流程，不能使用实体生成流程");
            }

            GameObject instance = InstantiateEntity(request);
            if (!instance)
            {
                throw new InvalidOperationException($"无法实例化 {request.entityType} 资源 {request.resId}。");
            }

            SimulationEntity entity = null;
            try
            {
                if (!instance.TryGetComponent(out EntityCharacter character) || character is PlayerCharacter ||
                    !instance.TryGetComponent(out EntityIdentity identity) || identity is PlayerIdentity)
                {
                    throw new InvalidOperationException($"配置预制体 {instance.name} 的根节点需要普通实体的 EntityIdentity 和 EntityCharacter 组件。");
                }

                // 信息身份数据绑定
                identity.BindInfo(EntityManager.AllocateId(true), request.entityType, EntityRole.AI);
                character.Init();

#if UNITY_EDITOR
                entity = new SimulationEntity(identity, character, RequestDestroyEntity, request.resId);
#else
                entity = new SimulationEntity(identity, character, RequestDestroyEntity);
#endif
                if (!EntityManager.Register(entity))
                {
                    throw new InvalidOperationException($"实体 ID {identity.EntityId} 注册失败。");
                }

                return entity;
            }
            catch
            {
                if (entity != null) entity.Dispose();
                else Global.Release(instance);
                throw;
            }
        }

        /// <summary>
        /// 请求销毁实体，实体销毁将在模拟Tick完成后执行，避免出现循环错误
        /// </summary>
        public void RequestDestroyEntity(EntityDestroyRequest request)
        {
            _pendingDestroyRequests.Enqueue(request);
        }
        
        /// <summary>
        /// 执行销毁实体
        /// </summary>
        private void DestroyEntity(in EntityDestroyRequest request)
        {
            if (!EntityManager.TryGetEntity(request.entityId, out SimulationEntity entity)) return;

            if (entity is SimulationPlayer player && _simulator is HostSimulationKernel host)
            {
                // 玩家实体同步销毁远程输入端
                host.UnregisterRemoteInput(player.Identity.PlayerID);
            }
            EntityManager.Unregister(request.entityId); // 从模拟核中注销实体
        }

        /// <summary>
        /// 刷新实体管理请求
        /// </summary>
        public void FlushPendingRequest()
        {
            // 处理销毁请求
            if (_pendingDestroyRequests.Count != 0)
            {
                EntityDestroyRequest[] requests = _pendingDestroyRequests.ToArray();
                _pendingDestroyRequests.Clear();
                foreach (EntityDestroyRequest request in requests)
                {
                    DestroyEntity(request);
                }
            }
        }

        /// <summary>
        /// 销毁所有实体
        /// </summary>
        public void DestroyAll()
        {
            EntityManager.DestroyAll();
        }

        private GameObject InstantiateEntity(in EntitySpawnRequest request)
        {
            string location = _spawnConfigData.GetEntityLocation(request.entityType, request.resId);
            InstantiateOptions options = new(true, request.position, request.rotation);
            return Global.Instantiate(location, options);
        }

        #endregion

        #region 玩家管理

        public void OnPlayerJoin(Guid playerId)
        {
            PlayerSnapshot snapshot = _saveData.GetPlayerSnapshot(playerId);
            EntitySpawnRequest request = new EntitySpawnRequest
            {
                entityType = EntityType.Player,
                position = snapshot.movement.rootPosition,
                rotation = Quaternion.identity,
            };
            
            // 主机装配本地或远端玩家
            bool isLocal = playerId == _playerData.UUID;
            SimulationPlayer player = SpawnPlayer(request, EntityManager.AllocateId(), playerId, snapshot, EntityRole.Authority, isLocal);
            _serverHandler.BroadcastPlayerSpawnNotify(player.Identity.EntityId, playerId, request, snapshot);
        }

        /// <summary>
        /// 服务端处理玩家退出
        /// </summary>
        public void OnPlayerLeave(Guid playerId)
        {
            PlayerIdentity playerIdentity = EntityManager.GetPlayer(playerId).Identity;
            RestorePlayer(playerId);    // 保存玩家数据

            EntityDestroyRequest request = new EntityDestroyRequest { entityId = playerIdentity.EntityId };
            DestroyEntity(request);
            _serverHandler.BroadcastEntityDestroyNotify(request);
        }
        
        private void BindPlayerInput(PlayerIdentity identity, PlayerCharacter character, bool isLocal)
        {
            // 本地操控玩家，设置摄像机跟随
            if (isLocal)
            {
                Transform orientation = character.Context.Get<ViewModule>().Orientation;
                Global.Get<CameraManager>().SetFollow(orientation);
                _simulator.Kernel.SetInputSource(identity.PlayerID, Global.Get<LocalInputManager>().Provider);
            }
            else
            {
                // 主机端装配远程输入
                if (_simulator is HostSimulationKernel kernel) kernel.RegisterRemoteInput(identity.PlayerID, identity.EntityId);
            }
        }

        private SimulationPlayer SpawnPlayer(in EntitySpawnRequest request, uint entityId, Guid playerId, in PlayerSnapshot snapshot, EntityRole role, bool isLocal)
        {
            GameObject instance = InstantiateEntity(request);
            try
            {
                if (!instance.TryGetComponent(out PlayerIdentity identity) || 
                    !instance.TryGetComponent(out PlayerCharacter character))
                {
                    throw new InvalidOperationException($"实例 {instance.name} 缺少玩家身份或角色组件。");
                }

                // 信息身份数据绑定
                identity.BindInfo(entityId, request.entityType, role);
                identity.BindPlayerID(playerId);
                character.Init(identity.IsReplica);
                character.ApplySnapshotAndVisual(snapshot);
                
                SimulationPlayer player = new SimulationPlayer(identity, character); 
                EntityManager.Register(player);  // 模拟核中注册实体
                BindPlayerInput(identity, character, isLocal);  // 注册完毕之后设置输入来源
                return player;
            }
            catch
            {
                Global.Release(instance);
                throw;
            }
        }

        #endregion

        #region 查询

        public bool TryGetEntity(uint entityId, out SimulationEntity entity) => EntityManager.TryGetEntity(entityId, out entity);
        public bool TryGetPlayer(Guid playerId, out SimulationPlayer player) => EntityManager.TryGetPlayer(playerId, out player);
        public SimulationEntity[] GetActiveEntities() => EntityManager.Entities.Values.ToArray();

        #endregion

        #region 存档管理

        public void RestoreEntity(uint entityId)
        {
            _ = EntityManager.GetEntity(entityId);
            // TODO: 存档实体数据
        }

        /// <summary>
        /// 存档单个玩家实体数据
        /// </summary>
        public void RestorePlayer(Guid playerId)
        {
            PlayerCharacter character = EntityManager.GetPlayer(playerId).Character;
            _saveData.RestorePlayerSnapshot(playerId, character.CaptureSnapshot());
        }

        /// <summary>
        /// 存储当前所有玩家实体的快照到存档中
        /// </summary>
        public void RestoreAllEntity()
        {
            // 存储玩家实体
            foreach (SimulationPlayer player in EntityManager.Players.Values)
            {
                _saveData.RestorePlayerSnapshot(player.Identity.PlayerID, player.Character.CaptureSnapshot());
            }
        }

        #endregion

        #region 生命周期

        public void Dispose()
        {   
            DestroyAll();
            
            if (_clientHandler != null)
            {
                _clientHandler.PlayerSpawnReceived -= HandlePlayerSpawnReceived;
                _clientHandler.EntityDestroyReceived -= HandleEntityDestroyReceived;
            }
            if (_serverHandler != null)
            {
                _serverHandler.SpawnSyncRequested -= HandleSpawnSyncRequested;
            }
            
        }

        #endregion

        #region 客户端消息处理

        private void HandlePlayerSpawnReceived(Player_Spawn_Notify notify)
        {
            uint entityId = notify.EntityId;
            Guid playerId = Guid.Parse(notify.PlayerId);
            EntitySpawnRequest request = notify.ToCommand();
            PlayerSnapshot snapshot = notify.Snapshot.ToSnapshot();
            if (EntityManager.Contains(entityId)) return;

            bool isLocal = playerId == _playerData.UUID;    // 判断是否为本地玩家
            EntityRole role = isLocal ? EntityRole.Predict : EntityRole.Replica;
            SpawnPlayer(request, entityId, playerId, snapshot, role, isLocal);
        }
        
        private void HandleEntityDestroyReceived(Entity_Destroy_Notify notify)
        {
            EntityDestroyRequest request = notify.ToCommand();
            DestroyEntity(request);
        }

        #endregion
        
        #region 服务端消息处理

        /// <summary>
        /// 处理实体全量同步请求
        /// </summary>
        private void HandleSpawnSyncRequested(Guid playerId)
        {
            // 遍历所有玩家
            foreach (SimulationPlayer player in EntityManager.Players.Values)
            {
                PlayerIdentity playerIdentity = player.Identity;
                PlayerCharacter character = player.Character;
                PlayerSnapshot snapshot = character.CaptureSnapshot();
                EntitySpawnRequest request = new EntitySpawnRequest
                {
                    entityType = EntityType.Player,
                    position = snapshot.movement.rootPosition,
                    rotation = Quaternion.identity,
                };
                    
                _serverHandler.SendPlayerSpawnNotify(playerId, playerIdentity.EntityId, playerIdentity.PlayerID, request, snapshot);
            }
            
            // TODO: 其他实体信息传输
        }

        #endregion
    }
}
