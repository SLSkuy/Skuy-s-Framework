using System;
using System.Collections.Generic;
using GamePlay.BattleSystem.ActionEffects;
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
                if (!effect.isActive) continue;
                
                IntervalUInt interval = effect.effectInterval;  // 对于瞬发型效果，只标记触发位置
                AddEvent(interval.Start, i, effect.IsInstant ? ActionEffectEventType.Trigger : ActionEffectEventType.Start);
                if (!effect.IsInstant) AddEvent(interval.End, i, ActionEffectEventType.Stop);
            }
        }

        /// <summary>
        /// 添加技能效果事件
        /// </summary>
        private void AddEvent(uint tick, int effectIndex, ActionEffectEventType eventType)
        {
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
                
                // 让Stop事件优先于其他事件，同时保持原本的顺序
                int index = oldLen;
                while (eventType == ActionEffectEventType.Stop && 
                       index > 0 && existing[index - 1].Type != ActionEffectEventType.Stop)
                {
                    existing[index] = existing[index - 1];
                    index--;
                }
                existing[index] = newEvent;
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
