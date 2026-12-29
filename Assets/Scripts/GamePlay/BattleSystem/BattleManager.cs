using System;
using System.Collections.Generic;
using BehaviorDesigner.Runtime;
using Framework;
using GamePlay.DataProxy;
using GamePlay.Room;
using NetSync;

namespace GamePlay.BattleSystem
{
    public class BattleManager : SubSystemBase
    {
        private BattleClientHandler _clientHandler;
        private BattleServerHandler _serverHandler;
        
        private BattleEntityManager _entityManager;
        private ISimulationKernel _simulator;
        private RoomManager _room;
        
        #region 属性
        public override int Priority => (int)GamePlaySystemPriority.BattleManager;
        public bool IsRunning => _simulator?.IsSessionRunning ?? false;

        /// <summary>当前对局已注册的玩家</summary>
        public IReadOnlyDictionary<Guid, SimulationPlayer> Players => _simulator.Kernel.Players;

        /// <summary>当前对局Tick</summary>
        public uint CurrentTick => _simulator.Kernel.WorldTick;
        /// <summary>Tick率</summary>
        public int TickRate => _simulator.Kernel.TickRate;
        /// <summary>单Tick时长</summary>
        public float TickDeltaTime => _simulator.Kernel.TickDeltaTime;
        #endregion

        public void InitBattle()
        {
            // 初始化行为树系统
            if (BehaviorManager.instance == null)
                Behavior.CreateBehaviorManager();
            BehaviorManager.instance.UpdateInterval = UpdateIntervalType.Manual;
            
            InitSimulationKernel();
            InitWorldMap();
            InitEntitySystem();
        }

        public void StopBattle()
        {
            if (!IsRunning) return;
            
            _simulator.StopSession();
            DestroyEntitySystem();
            DestroySimulationKernel();
        }

        #region 模拟核管理

        /// <summary>
        /// 初始化网络同步模拟核
        /// </summary>
        private void InitSimulationKernel()
        {
            SessionRole role = _room.Role;
            if (role == SessionRole.Host)
            {
                _serverHandler = Global.RegisterHandler<BattleServerHandler>();
                _simulator = new HostSimulationKernel();
                _serverHandler.PlayerInputReceived += HandlePlayerInput;
            }
            else if (role == SessionRole.Client)
            {
                _clientHandler = Global.RegisterHandler<BattleClientHandler>();
                _simulator = new ClientSimulationKernel();
                _clientHandler.WorldSnapshotReceived += HandleWorldSnapshot;
            }
            
            _simulator.StartSession();
        }
        
        private void DestroySimulationKernel()
        {
            _simulator?.Dispose();
            _simulator = null;

            if (_clientHandler != null)
            {
                _clientHandler.WorldSnapshotReceived -= HandleWorldSnapshot;
                Global.UnregisterHandler<BattleClientHandler>();
                _clientHandler = null;
            }

            if (_serverHandler != null)
            {
                _serverHandler.PlayerInputReceived -= HandlePlayerInput;
                Global.UnregisterHandler<BattleServerHandler>();
                _serverHandler = null;
            }
        }

        #endregion

        #region 地图管理

        private void InitWorldMap()
        {
            // TODO: 加载生成地图
        }

        #endregion

        #region 实体管理

        /// <summary>生成普通实体并注册到本机模拟核</summary>
        public SimulationEntity SpawnEntity(in EntitySpawnRequest request)
        {
            return _entityManager.SpawnEntity(request);
        }

        public void DestroyEntity(in EntityDestroyRequest request)
        {
            _entityManager.RequestDestroyEntity(request);
        }

        /// <summary>获取当前模拟核中已注册的实体快照</summary>
        public SimulationEntity[] GetActiveEntities() => _entityManager.GetActiveEntities();

        /// <summary>
        /// 初始化实体系统，生成本机玩家，监听远端实体生成命令
        /// </summary>
        private void InitEntitySystem()
        {
            _entityManager = new BattleEntityManager(_simulator);
            if (!_room.IsHost)
            {
                // 非主机客户端向服务端请求玩家实体，本地不做生成
                _entityManager.RequestAllEntities();
                return;
            }
            
            // 主机端本地玩家加入房间
            _entityManager.OnPlayerJoin(Global.GetDataProxy<PlayerInfoDataProxy>().UUID);

            _room.PlayerJoined += _entityManager.OnPlayerJoin;
            _room.PlayerLeft += _entityManager.OnPlayerLeave;
        }
        
        private void DestroyEntitySystem()
        {
            if(_room.IsHost) _entityManager.RestoreAllEntity();
            _entityManager.Dispose();

            _room.PlayerJoined -= _entityManager.OnPlayerJoin;
            _room.PlayerLeft -= _entityManager.OnPlayerLeave;
        }

        #endregion

        #region 生命周期

        public override void Init()
        {
            _room = Global.Get<RoomManager>();
        }

        public override void Update(float deltaTime)
        {
            _simulator?.Update(deltaTime);
            _entityManager?.FlushPendingRequest();
        }

        public override void Destroy()
        {
            StopBattle();
        }

        #endregion
        
        #region 客户端消息处理

        private void HandleWorldSnapshot(World_Snapshot snapshot)
        {
            ((ClientSimulationKernel)_simulator).HandleWorldSnapshot(snapshot);
        }

        #endregion

        #region 服务端消息处理

        private void HandlePlayerInput(Guid playerId, Player_Inputs input)
        {
            ((HostSimulationKernel)_simulator).HandlePlayerInput(playerId, input);
        }
        
        #endregion

        #region DEBUG入口
#if UNITY_EDITOR
        /// <summary>查询当前战局中已注册的本地主控玩家。</summary>
        public bool TryGetLocalPlayer(out SimulationPlayer player)
        {
            player = null;
            return IsRunning && _entityManager.TryGetPlayer(Global.GetDataProxy<PlayerInfoDataProxy>().UUID, out player);
        }
#endif
        #endregion
    }
}
