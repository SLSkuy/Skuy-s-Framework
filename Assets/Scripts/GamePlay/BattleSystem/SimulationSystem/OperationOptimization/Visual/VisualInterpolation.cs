using System;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 本地推进的实体，插值画面表现
    /// 逻辑位置保持Tick驱动
    /// </summary>
    public class VisualInterpolation : IDisposable
    {
        private readonly Simulator _simulator;

        public VisualInterpolation(Simulator simulator)
        {
            _simulator = simulator;
            _simulator.PrepareSimulation += PrepareSimulationTick;
            _simulator.CaptureSnapshot += CaptureAuthorityTick;
            _simulator.PresentVisual += PresentVisualPoses;
        }

        private bool ShouldPresent(SimulationEntity entity)
        {
            if (!entity.Character.IsInitialized) return false;
            if (entity.Identity.IsReplica) return false;

            return true;
        }

        /// <summary>
        /// 获取模拟步进前的Tick状态
        /// </summary>
        private void PrepareSimulationTick()
        {
            foreach (SimulationEntity entity in _simulator.Entities.Values)
            {
                if (!ShouldPresent(entity)) continue;
                entity.Character.PrepareSimulationTick();
            }
        }

        /// <summary>
        /// 获取模拟步进后的Tick状态
        /// </summary>
        private void CaptureAuthorityTick()
        {
            foreach (SimulationEntity entity in _simulator.Entities.Values)
            {
                if (!ShouldPresent(entity)) continue;
                entity.Character.CaptureAuthorityAfterTick();
            }
        }

        /// <summary>
        /// 插值步进流程
        /// </summary>
        private void PresentVisualPoses()
        {
            float alpha = _simulator.InterpolationAlpha;
            foreach (SimulationEntity entity in _simulator.Entities.Values)
            {
                if (!ShouldPresent(entity)) continue;
                entity.Character.PresentVisualPose(alpha);
            }
        }

        #region 生命周期

        public void Dispose()
        {
            _simulator.PrepareSimulation -= PrepareSimulationTick;
            _simulator.CaptureSnapshot -= CaptureAuthorityTick;
            _simulator.PresentVisual -= PresentVisualPoses;
        }

        #endregion
    }
}
