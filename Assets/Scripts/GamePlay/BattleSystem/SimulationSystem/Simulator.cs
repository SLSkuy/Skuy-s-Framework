using System;
using System.Collections.Generic;
using Framework;
using GamePlay.DataProxy;

namespace GamePlay.BattleSystem
{
    public class Simulator : IDisposable
    {
        private readonly SimulationDataProxy _simulationData = Global.GetDataProxy<SimulationDataProxy>();

        private readonly Dictionary<Guid, EntityControlCommand> _playerCommands = new();    // 玩家输入
        private readonly SimulationEntityManager _entityManager = new();    // 模拟实体管理
        private TickSystem _simulationTickSystem;   // 模拟Tick
        private TickSystem _snapshotTickSystem;     // 快照Tick

        #region 属性
        public bool IsRunning => _simulationTickSystem is { IsRunning: true };

        /// <summary>
        /// 世界模拟 Tick；独立于各玩家的客户端输入确认序号和快照发送序号。
        /// </summary>
        public uint WorldTick => _simulationTickSystem?.CurrentTick ?? 0;
        
        public int TickRate => _simulationTickSystem.TickRate;
        public float TickDeltaTime => _simulationTickSystem?.TickDeltaTime ?? 0;
        public float InterpolationAlpha => _simulationTickSystem?.InterpolationAlpha ?? 0f;
        
        public SimulationEntityManager EntityManager => _entityManager;
        public IReadOnlyDictionary<uint, SimulationEntity> Entities => _entityManager.Entities;
        public IReadOnlyDictionary<Guid, SimulationPlayer> Players => _entityManager.Players;
        #endregion
        
        #region 事件
        /// <summary>
        /// 实行步长模拟前的Tick，用于逻辑位置插值准备
        /// </summary>
        public event Action PrepareSimulation;

        /// <summary>
        /// 收集本地输入
        /// </summary>
        public event Action<uint> CollectPlayerInput;
        
        /// <summary>
        /// 所有逻辑处理完之后，用于获取最新快照状态
        /// </summary>
        public event Action CaptureSnapshot;
        
        /// <summary>
        /// 捕获完快照之后，进行预测
        /// </summary>
        public event Action<uint, float> LocalPredict;

        /// <summary>
        /// 插值视觉表现
        /// </summary>
        public event Action PresentVisual;
        
        public event Action<uint, float> SnapshotTick;
        #endregion

        #region Tick管理

        public void StartServerTick()
        {
            StartSimulationTick();
            StartSnapshotTick();
        }

        public void StartClientTick()
        {
            StartSimulationTick();
        }

        public void StopTick()
        {
            _simulationTickSystem?.Stop();
            _snapshotTickSystem?.Stop();
        }

        private void StartSimulationTick()
        {
            _simulationTickSystem = new TickSystem(_simulationData.TickRate, _simulationData.MaxTickPerFrame);
            _simulationTickSystem.Tick += OnSimulationTick;
            _simulationTickSystem.Start();
        }

        private void StartSnapshotTick()
        {
            _snapshotTickSystem = new TickSystem(_simulationData.SnapshotSyncRate, _simulationData.MaxTickPerFrame);
            _snapshotTickSystem.Tick += OnSnapshotTick;
            _snapshotTickSystem.Start();
        }

        private void OnSimulationTick(uint tick, float deltaTime)
        {
            PrepareSimulation?.Invoke();
            CollectPlayerInput?.Invoke(tick);

            CollectCommand();
            StepEntities(tick, deltaTime);

            CaptureSnapshot?.Invoke();
            LocalPredict?.Invoke(tick, deltaTime);
        }

        private void OnSnapshotTick(uint tick, float deltaTime)
        {
            SnapshotTick?.Invoke(tick, deltaTime);
        }

        #endregion

        #region 模拟管理

        /// <summary>
        /// 收集模拟运行命令
        /// </summary>
        private void CollectCommand()
        {
            _playerCommands.Clear();
            foreach (KeyValuePair<Guid, SimulationPlayer> pair in _entityManager.Players)
            {
                SimulationPlayer player = pair.Value;
                if (player.Identity.IsReplica) continue; // 复制实体不进行步长模拟，只消耗权威快照
                _playerCommands.Add(pair.Key, player.CollectCommand());
            }
        }

        /// <summary>
        /// 每个世界 Tick 先推进玩家，再推进其他非复制实体；玩家输入缺失时使用收集阶段生成的回退命令
        /// </summary>
        private void StepEntities(uint tick, float deltaTime)
        {
            // 推进玩家实体
            foreach (SimulationPlayer player in Players.Values)
            {
                if (player.Identity.IsReplica) continue;
                player.Character.UpdateCommand(_playerCommands[player.Identity.PlayerID]);
                player.Tick(tick, deltaTime);
            }

            // 推进非玩家实体
            foreach (SimulationEntity entity in Entities.Values)
            {
                // 排除玩家实体
                if (entity is SimulationPlayer || entity.Identity.IsReplica) continue;
                entity.Tick(tick, deltaTime);
            }
        }

        #endregion

        #region 模拟实体管理

        public bool Register(SimulationEntity entity) => _entityManager.Register(entity);
        public bool Unregister(uint entityId) => _entityManager.Unregister(entityId);
        public SimulationEntity GetEntity(uint entityId) => _entityManager.GetEntity(entityId);
        public bool TryGetEntity(uint entityId, out SimulationEntity entity) => _entityManager.TryGetEntity(entityId, out entity);
        public SimulationPlayer GetPlayer(Guid playerId) => _entityManager.GetPlayer(playerId);
        public bool TryGetPlayer(Guid playerId, out SimulationPlayer player) => _entityManager.TryGetPlayer(playerId, out player);
        
        /// <summary>
        /// 设置模拟实体的控制命令来源
        /// </summary>
        public bool SetInputSource(Guid playerId, IInputProvider inputSource)
        {
            if (!TryGetPlayer(playerId, out SimulationPlayer entity)) return false;
            entity.SetInputSource(inputSource);
            return true;
        }

        #endregion

        #region 生命周期

        public void Update(float deltaTime)
        {
            if (!IsRunning) return;
            
            _simulationTickSystem?.Update(deltaTime);
            _snapshotTickSystem?.Update(deltaTime);
            PresentVisual?.Invoke();
        }

        public void Dispose()
        {
            StopTick();
            
            if (_simulationTickSystem != null)
            {
                _simulationTickSystem.Tick -= OnSimulationTick;
                _simulationTickSystem = null;
            }

            if (_snapshotTickSystem != null)
            {
                _snapshotTickSystem.Tick -= OnSnapshotTick;
                _snapshotTickSystem = null;
            }
            
            _entityManager.Dispose();
            _playerCommands.Clear();
            
            PrepareSimulation = null;
            CollectPlayerInput = null;
            CaptureSnapshot = null;
            SnapshotTick = null;
        }

        #endregion
    }
}
