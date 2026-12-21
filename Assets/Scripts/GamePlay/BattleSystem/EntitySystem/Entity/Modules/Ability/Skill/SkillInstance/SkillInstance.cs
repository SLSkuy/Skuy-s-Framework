using System;
using Framework;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 单个技能实例，记录技能的冷却/状态等信息
    /// </summary>
    public class SkillInstance : IPoolable
    {
        /// <summary>下一次技能冷却完毕时的时间</summary>
        private float _nextExecutableTime;

        #region 属性
        /// <summary>技能配置</summary>
        public SkillConfig Config { get; }
        /// <summary>技能ID</summary>
        public uint SkillId => Config.SkillId;
        /// <summary>技能当前状态</summary>
        public SkillState State { get; private set; }

        /// <summary>技能冷却剩余时间</summary>
        public float CooldownRemainTime => Math.Max(0f, _nextExecutableTime - Global.CurrentTime);
        /// <summary>技能冷却进度</summary>
        public float CooldownPercent => Config.cooldown > 0 ? 1 - CooldownRemainTime / Config.cooldown : 1;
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
            if (State == SkillState.Casting) return SkillStateCheckResult.Casting;

            if (Global.CurrentTime < _nextExecutableTime) return SkillStateCheckResult.Cooldown;
            return SkillStateCheckResult.Ready;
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