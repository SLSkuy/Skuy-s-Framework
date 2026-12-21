using System;
using System.Collections.Generic;
using GamePlay.BattleSystem.ActionEffects;
using Utils;
using Utils.DataStruct;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 按 Tick 记录技能效果边界和当前进度
    /// </summary>
    public class ActionTrack
    {
        private readonly Dictionary<uint, ActionEffectEvent[]> _events = new();

        /// <summary> 技能轨道长度 </summary>
        private readonly uint _trackLength;

        #region 属性
        public ActionTrackState State { get; private set; }
        public bool IsRunning => State == ActionTrackState.Running;
        
        /// <summary> Tick执行进度 </summary>
        public uint ElapsedTicks { get; private set; }
        /// <summary>技能剩余Tick</summary>
        public uint RemainingTicks => _trackLength - ElapsedTicks;

        /// <summary>当前边界的效果事件，按执行顺序排列</summary>
        public ReadOnlySpan<ActionEffectEvent> CurrentEvents =>
            _events.TryGetValue(ElapsedTicks, out ActionEffectEvent[] events) ? events : ReadOnlySpan<ActionEffectEvent>.Empty;
        #endregion

        public ActionTrack(ActionConfig config)
        {
            State = ActionTrackState.Ready;
            _trackLength = config.durationTicks;

            // 在轨道上添加技能效果事件
            for (int i = 0; i < config.effects.Length; i++)
            {
                ActionEffect effect = config.effects[i];
                if (!effect.isActive) return;
                
                IntervalUInt interval = effect.effectInterval;
                uint startTick = MathUtils.Min(interval.Start, _trackLength - 1); // 开始Tick强制最大为 length - 1 
                uint endTick = MathUtils.Min(interval.End, _trackLength);  // 结尾Tick最大为 length
                
                AddEvent(startTick, i, ActionEffectEventType.Start);
                AddEvent(endTick, i, ActionEffectEventType.Stop);
            }
        }

        /// <summary>
        /// 添加技能效果事件
        /// </summary>
        private void AddEvent(uint tick, int effectIndex, ActionEffectEventType eventType)
        {
            if (tick > _trackLength) tick = _trackLength; 
            
            ActionEffectEvent newEvent = new ActionEffectEvent
            {
                Tick = tick,
                EffectIndex = effectIndex,
                Type = eventType
            };
            
            // 添加技能效果
            if (_events.TryGetValue(tick, out ActionEffectEvent[] existing))
            {
                int oldLen = existing.Length;
                Array.Resize(ref existing, oldLen + 1);
                existing[oldLen] = newEvent;
                _events[tick] = existing;
            }
            else
            {
                _events[tick] = new[] { newEvent };
            }
        }

        #region 技能轨道控制方法

        public void Start()
        {
            if (IsRunning) return;
            
            State = ActionTrackState.Running;
            ElapsedTicks = 0;
        }

        /// <summary>
        /// 暂停技能释放
        /// </summary>
        public void Pause()
        {
            if (!IsRunning) return;
            
            State = ActionTrackState.Paused;
        }

        #endregion

        #region 生命周期
        
        public void Tick()
        {
            if (!IsRunning) return;
            
            // 技能窗口 [0, _trackLength)
            ElapsedTicks++;
            
            if (ElapsedTicks >= _trackLength)
            {
                State = ActionTrackState.Complete;
            }
        }

        /// <summary>
        /// 清除运行进度，不派发技能结束结算
        /// </summary>
        public void Reset()
        {
            State = ActionTrackState.Ready;
            ElapsedTicks = 0;
        }

        #endregion
    }
}
