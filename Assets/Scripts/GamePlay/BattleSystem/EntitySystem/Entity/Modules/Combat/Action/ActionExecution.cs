using System;
using System.Collections.Generic;
using GamePlay.BattleSystem.ActionEffects;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 单次动作的轨道与活动片段，同一角色重复执行相同配置时复用
    /// </summary>
    internal sealed class ActionExecution
    {
        private readonly ActionTrack _track;
        private readonly IActionEffectExecutor[] _executors;
        private readonly bool[] _activeEffects;

        #region 属性
        public ActionConfig Config { get; }
        public ActionContext Context { get; private set; }
        
        public uint ExecutionId => Context.ExecutionId;
        
        /// <summary>行为已执行Tick</summary>
        public uint ElapsedTicks => _track.ElapsedTicks;
        /// <summary>行为剩余Tick</summary>
        public uint RemainingTicks => _track.RemainingTicks;
        
        public bool IsRunning => _track.IsRunning;
        #endregion

        #region 事件
        /// <summary>当前行为结束</summary>
        public event Action Completed;
        #endregion

        public ActionExecution(ActionConfig config, Dictionary<Type, Func<IActionEffectExecutor>> factories)
        {
            Config = config;
            _track = new ActionTrack(config);
            
            _activeEffects = new bool[config.effects.Length];
            _executors = new IActionEffectExecutor[config.effects.Length];
            for (int i = 0; i < config.effects.Length; i++) 
                if (config.effects[i].isActive) _executors[i] = factories[config.effects[i].GetType()]();
        }

        /// <summary>
        /// 开始执行单次行为
        /// </summary>
        public void Start(in ActionContext context)
        {
            Context = context;
            _track.Start();
            DispatchEffects();
        }

        public void Stop(ActionEndCode code)
        {
            for (int i = 0; i < _activeEffects.Length; i++)
                if (_activeEffects[i]) StopEffect(i, code);
            _track.Reset();
            Context = default;
        }
        
        #region 技能效果处理

        private void StartEffect(int index)
        {
            ActionEffect effect = Config.effects[index];
            IActionEffectExecutor executor = _executors[index];
            if (!executor.CheckEffectActive(effect)) return;

            // 标记技能效果激活
            _activeEffects[index] = !effect.IsInstant;  // 瞬发技能不参与Tick
            executor.StartEffect(effect, Context);
        }

        private void StopEffect(int index, ActionEndCode code)
        {
            _activeEffects[index] = false;
            if (code == ActionEndCode.Interrupted)
                _executors[index].InterruptEffect();
            else
                _executors[index].StopEffect();
        }
        
        private void DispatchEffects()
        {
            foreach (ActionEffectEvent evt in _track.CurrentEvents)
            {
                int index = evt.EffectIndex;
                if (evt.Type != ActionEffectEventType.Stop) StartEffect(index);
                else if (_activeEffects[index]) StopEffect(index, ActionEndCode.Completed);
            }
        }

        #endregion

        #region 生命周期

        public void Tick(float deltaTime)
        {
            if (!IsRunning) return;
            
            // 先执行当前区间 [ElapsedTicks, ElapsedTicks + 1) 行为效果，再派发下一边界事件
            for (int i = 0; i < _activeEffects.Length; i++)
            {
                if (!_activeEffects[i]) continue;
                _executors[i].Tick(deltaTime);
            }

            _track.Tick();
            DispatchEffects();

            // 末帧边界事件派发完毕后，再由行为模块结算并重置执行状态
            if (_track.State == ActionTrackState.Complete) Completed?.Invoke();
        }

        #endregion

        #region DEBUG

#if UNITY_EDITOR
        internal void DrawGizmos()
        {
            foreach (IActionEffectExecutor executor in _executors)
            {
                switch (executor)
                {
                    case HitBoxExecutor hitBox: hitBox.DrawGizmos(); break;
                    case SectorAttackExecutor sector: sector.DrawGizmos(); break;
                    case WeaponCapsuleExecutor capsule: capsule.DrawGizmos(); break;
                    case WeaponAnchorSweepExecutor sweep: sweep.DrawGizmos(); break;
                }
            }
        }
#endif

        #endregion
    }
}
