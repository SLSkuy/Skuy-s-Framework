using System;
using System.Collections.Generic;
using GamePlay.BattleSystem.Skills;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体技能管理器，管理实体的技能冷却/释放等状态
    /// </summary>
    public class SkillModule : EntityModuleBase
    {
        private ActionModule _action;

        /// <summary>技能释放条件解释器</summary>
        private readonly Dictionary<Type, ICastInterpreter> _interpreters = new();
        
        /// <summary>当前实体所拥有的技能</summary>
        private readonly Dictionary<uint, SkillInstance> _skillTable = new();
        private SkillInstance _currentSkill;
        
        /// <summary>
        /// 检测技能释放状态
        /// </summary>
        /// <param name="request">技能释放请求</param>
        /// <returns>技能释放检测结果</returns>
        public SkillCastCheckResult CheckCastSkill(in SkillCastRequest request)
        {
            uint skillId = request.SkillId;
            
            // 技能不存在
            if(!_skillTable.TryGetValue(skillId, out SkillInstance instance))
                return new SkillCastCheckResult(skillId, SkillCastCheckCode.SkillNotFound);
            
            // 检测技能当前状态是否能够释放
            SkillStateCheckResult state = instance.CheckCast();
            if (!state.IsSuccess) return new SkillCastCheckResult(skillId, state.skillState);
            
            // 当前已经有释放中的技能，不允许打断技能的释放
            if(_currentSkill != null) return new SkillCastCheckResult(skillId, SkillStateCheckCode.ReplaceNotAllowed);

            // 检测是否所有技能释放条件都满足
            foreach (ConditionBase condition in instance.Config.conditions)
                if(condition.isActive && !_interpreters[condition.GetType()].Evaluate(condition))
                    return new SkillCastCheckResult(skillId, SkillStateCheckCode.ConditionFailed);
            
            // 条件都满足，允许释放技能
            return new SkillCastCheckResult(skillId, SkillCastCheckCode.Success);
        }

        public void CastSkill(in SkillCastRequest request)
        {
            // TODO: 执行技能释放逻辑
            // 敌人AI使用行为树编排Action实现技能
            // 玩家暂定
        }

        private void ResolveSkill()
        {
            // TODO: 解析技能，调度技能（组合Action）释放
        }
        
        #region 初始化

        /// <summary>
        /// 为当前实体注册技能表中的所有技能，每个技能 ID 对应一个运行时实例
        /// </summary>
        private void RegisterSkills()
        {
            // TODO: 注册技能
        }

        private void InitInterpreters()
        {
            // TODO: 注册技能释放条件解释器
        }

        #endregion
        
        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            RegisterSkills();
        }
        
        protected override void OnUnbound(EntityCharacter oldTarget)
        {
        }

        public override void Reset()
        {
            foreach (SkillInstance instance in _skillTable.Values) instance.Reset();
        }
        
        #endregion
    }
}