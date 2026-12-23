using System;
using Framework;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 单个技能实例，记录技能的冷却/状态等信息
    /// 技能由多个Action组合而来，Instance中调度对应的Action释放
    /// </summary>
    public class SkillInstance : IPoolable
    {
        /// <summary>下一次技能冷却完毕时的时间</summary>
        private float _nextExecutableTime;

        #region 属性
        /// <summary>技能配置</summary>
        public SkillConfig Config { get; }
        /// <summary>技能ID</summary>
        public uint SkillId => Config.skillId;
        /// <summary>技能当前状态</summary>
        public SkillState State { get; private set; }

        /// <summary>技能冷却剩余时间</summary>
        public float CooldownRemainTime => Math.Max(0f, _nextExecutableTime - Global.CurrentTime);
        /// <summary>技能冷却进度</summary>
        public float CooldownPercent => Config.cooldown > 0 ? 1 - CooldownRemainTime / Config.cooldown : 1;
        #endregion

        #region 事件
        /// <summary>技能开始释放</summary>
        public event Action SkillStart;
        /// <summary>当前技能释放被打断</summary>
        public event Action SkillInterrupt;
        /// <summary>技能结束释放</summary>
        public event Action SkillEnd;
        #endregion

        public SkillInstance(SkillConfig config)
        {
            Config = config;
        }

        /// <summary>
        /// 检测技能释放状态
        /// </summary>
        public SkillStateCheckResult CheckCast()
        {
            if (State == SkillState.Casting) return new SkillStateCheckResult(SkillId, SkillStateCheckCode.Casting);

            if (Global.CurrentTime < _nextExecutableTime) return new SkillStateCheckResult(SkillId, SkillStateCheckCode.Cooldown);
            return new SkillStateCheckResult(SkillId, SkillStateCheckCode.Ready);
        }
        
        /// <summary>
        /// 开始释放技能
        /// </summary>
        internal void StartCast()
        {
            State = SkillState.Casting;
        }

        /// <summary>
        /// 技能释放结束
        /// </summary>
        internal void EndCast()
        {
            State = SkillState.Idle;
            _nextExecutableTime = Global.CurrentTime + Config.cooldown;
        }

        #region 生命周期

        public void Reset()
        {
            _nextExecutableTime = 0;
            State = SkillState.Idle;
        }

        #endregion
    }
}