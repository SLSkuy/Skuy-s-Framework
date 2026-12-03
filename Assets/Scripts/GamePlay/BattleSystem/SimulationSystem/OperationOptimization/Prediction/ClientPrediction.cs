using System;
using System.Collections.Generic;
using Framework;
using GamePlay.DataProxy;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 客户端预测历史。按输入 Tick 保存主控实体已执行的命令和执行后的快照。
    /// </summary>
    public sealed class ClientPrediction
    {
        private readonly SimulationDataProxy _simulationData = Global.GetDataProxy<SimulationDataProxy>();
        
        private readonly List<PlayerPredictionSnapshot> _frames;
        private readonly PredictionFrameBuffer _buffers;
        private readonly Simulator _simulator;
        
        private uint _lastAckTick;  // 处理过的输入Tick
        private uint _lastAuthoritySnapshotTick;    // 处理过的权威快照Tick

        public ClientPrediction(Simulator simulator)
        {
            _buffers = new PredictionFrameBuffer(_simulationData.MaxPredictionTicks);
            _frames = new List<PlayerPredictionSnapshot>();
            _simulator = simulator;
        }

        /// <summary>
        /// 本拍模拟完成后，记下主控实体执行过的命令和完整快照。
        /// </summary>
        public void Predict(uint inputTick)
        {
            foreach (SimulationPlayer player in _simulator.Players.Values)
            {
                if (player.Identity.IsPredict)
                {
                    // TODO: 考虑优化，不再采用循环，而是缓存对应需要预测的实体，暂时不弄
                    _buffers.AddFrame(new PlayerPredictionSnapshot
                    {
                        tick = inputTick,
                        command = player.CurrentTickInput,
                        snapshot = player.Character.CaptureSnapshot()
                    });                    
                }
            }
        }

        /// <summary>
        /// 按快照序号接收世界状态，按输入确认序号裁剪预测历史；确认点未推进时仍应用新世界状态。
        /// </summary>
        public void ReceiveAuthorityFrame(Guid playerId, uint lastProcessedTick, in PlayerAuthoritySnapshot snapshot)
        {
            if (snapshot.snapshotTick <= _lastAuthoritySnapshotTick || lastProcessedTick < _lastAckTick) return;
            
            _lastAuthoritySnapshotTick = snapshot.snapshotTick;
            bool inputAdvanced = lastProcessedTick > _lastAckTick;  // 输入确认没变，但权威世界可能改变，需要重新更新后面的世界
            
            _lastAckTick = lastProcessedTick;
            PlayerSnapshot authority = snapshot.state;
            // 这一拍不在历史里：写入权威状态，丢掉该确认点及之前的记录，再重放仍留着的后续命令。
            if (!inputAdvanced || !_buffers.TryGetFrame(lastProcessedTick, out PlayerPredictionSnapshot local))
            {
                RestorePlayer(playerId, authority);
                _buffers.GetFramesAfter(lastProcessedTick, _frames);
                _buffers.RemoveFramesUntil(lastProcessedTick);
                ReplayPlayer(playerId);
                return;
            }

            // 位置和朝向都在阈值内：预测仍然有效，只丢掉已确认的历史。
            if (CheckThreshold(local.snapshot, authority))
            {
                _buffers.RemoveFramesUntil(lastProcessedTick);
                return;
            }

            // 超出阈值：模拟回到权威状态，用已保存的命令重放确认点之后的输入。
            RestorePlayer(playerId, authority);
            _buffers.GetFramesAfter(lastProcessedTick, _frames);
            _buffers.RemoveFramesUntil(lastProcessedTick);
            ReplayPlayer(playerId);
        }
        
        /// <summary>
        /// 把给定状态写回模拟，不改画面采样（回滚）
        /// </summary>
        private void RestorePlayer(Guid playerId, in PlayerSnapshot state)
        {
            if (!_simulator.TryGetPlayer(playerId, out SimulationPlayer player) || !player.Character.IsInitialized) return;

            player.Character.RestoreSnapshot(state);
        }

        /// <summary>
        /// 按模拟 Tick 间隔重放 _frames 里的已存命令，并把新快照写回缓冲（重放）
        /// </summary>
        private void ReplayPlayer(Guid playerId)
        {
            if (!_simulator.TryGetPlayer(playerId, out SimulationPlayer player) || !player.Character.IsInitialized) return;

            PlayerCharacter character = player.Character;
            float stepDeltaTime = _simulator.TickDeltaTime;
            for (int i = 0; i < _frames.Count; i++)
            {
                PlayerPredictionSnapshot predicted = _frames[i];
                character.UpdateCommand(predicted.command); // TODO: 考虑优化调用形式
                character.Tick(predicted.tick, stepDeltaTime);
                predicted.snapshot = character.CaptureSnapshot();
                _buffers.AddFrame(predicted);
            }

            character.SyncPresentationRotation();
        }
        
        /// <summary>
        /// 位置、身体朝向和视角都在和解阈值内时返回 true
        /// </summary>
        private bool CheckThreshold(in PlayerSnapshot local, in PlayerSnapshot authority)
        {
            // 状态比较
            if (local.state.entityState != authority.state.entityState) return false;

            float positionThreshold = _simulationData.PositionReconcileThreshold;
            Vector3 delta = local.movement.rootPosition - authority.movement.rootPosition;
            if (delta.sqrMagnitude > positionThreshold * positionThreshold) return false;

            float rotationThreshold = _simulationData.RotationReconcileThreshold;
            if (Quaternion.Angle(local.movement.meshRotation, authority.movement.meshRotation) > rotationThreshold) return false;
            if (Quaternion.Angle(local.view.viewRotation, authority.view.viewRotation) > rotationThreshold) return false;
            return true;
        }
        
        /// <summary>
        /// 清空已记录的预测帧。
        /// </summary>
        public void Clear()
        {
            _buffers.Clear();
            _frames.Clear();
            _lastAckTick = 0;
            _lastAuthoritySnapshotTick = 0;
        }

    }
}