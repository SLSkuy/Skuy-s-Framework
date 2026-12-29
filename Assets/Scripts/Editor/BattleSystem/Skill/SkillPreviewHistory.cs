using System;
using System.Collections.Generic;
using GamePlay.BattleSystem;

namespace Editor
{
    /// <summary>
    /// 每次请求记录真实索敌结果，技能结束时更新对应条目
    /// </summary>
    internal sealed class SkillPreviewHistory : IDisposable
    {
        internal sealed class Attempt
        {
            internal string title;
            internal string result;
        }

        private readonly List<Attempt> _attempts = new();
        private SkillPreviewKernel _preview;
        private SkillModule _skills;
        private Attempt _current;
        private int _count;

        #region 属性
        internal IReadOnlyList<Attempt> Attempts => _attempts;
        internal bool CanClear => _attempts.Count > (_current == null ? 0 : 1);
        #endregion

        #region 事件
        internal event Action Changed;
        #endregion

        internal void Bind(SkillPreviewKernel preview)
        {
            _preview = preview;
            _skills = preview.Enemy.Get<SkillModule>();
            _skills.SkillEnded += OnSkillEnded;
        }

        internal void Cast(SkillConfig skill)
        {
            Attempt attempt = new() { title = $"#{++_count}    {skill.skillName}  ·  {skill.skillId}" };
            _attempts.Insert(0, attempt);
            EnemyCharacter enemy = _preview.Enemy;
            SkillCastRequest request = new(skill.skillId);
            if (_skills.IsCasting)
            {
                attempt.result = "拒绝 · 正在释放技能";
            }
            else if (_preview.Targets.Count == 0)
            {
                attempt.result = "请先添加靶子";
            }
            else if (!enemy.SearchAndLockTarget())
            {
                EnemyAttackConfig config = ((EnemyEntityConfig)enemy.config).attackConfig;
                attempt.result = $"未搜到目标 · 范围 {config.searchRange:g} m，半角 {config.searchHalfAngle:g}°";
            }
            else
            {
                attempt.title += $"    /    {_preview.LockedTargetText}";
                _current = attempt;
                attempt.result = "执行中";
                SkillCastCheckResult check = _skills.TryCastSkill(request);
                if (!check.IsSuccess)
                {
                    attempt.result = check.Code == SkillCastCheckCode.Cooldown ? "拒绝 · 冷却中" : $"拒绝 · {check.Code}";
                    _current = null;
                }
            }
            Changed?.Invoke();
        }

        internal void ClearFinished()
        {
            _attempts.RemoveAll(item => item != _current);
            if (_current == null) _count = 0;
            Changed?.Invoke();
        }

        public void Dispose()
        {
            if (_skills) _skills.SkillEnded -= OnSkillEnded;
            _current = null;
        }

        private void OnSkillEnded(SkillEndResult result)
        {
            if (_current == null) return;
            _current.result = result.code switch
            {
                SkillEndCode.Completed => "完成",
                SkillEndCode.Interrupted => "已中断",
                _ => "技能树失败"
            };
            _current = null;
            Changed?.Invoke();
        }
    }
}