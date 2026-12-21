using System;
using System.Collections.Generic;
using UnityEngine;
using Utils;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 技能管理器，管理角色持有的技能、释放条件和冷却结算
    /// </summary>
    public class SkillModule : EntityModuleBase
    {
        private ActionModule _action;
        private TargetLockModule _targetLock;
        
        /// <summary>从实体技能表注册的运行时实例</summary>
        private readonly Dictionary<uint, SkillInstance> _skillInstances = new();

        private SkillInstance _casting;
        private uint _executionId;

        /// <summary>
        /// 检测技能释放条件
        /// </summary>
        public SkillExecutionCheckResult CheckCastSkill(in SkillCastRequest request)
        {
            return CheckCastSkill(request, out _);
        }

        /// <summary>
        /// 检测技能释放条件，转换主动行为请求
        /// </summary>
        private SkillExecutionCheckResult CheckCastSkill(in SkillCastRequest request, out ActionRequest action)
        {
            action = default;
            uint skillId = request.SkillId;
            if (!_skillInstances.TryGetValue(skillId, out SkillInstance instance))  // 技能不存在
                return new SkillExecutionCheckResult(skillId, SkillExecutionCheckCode.SkillNotFound);

            SkillStateCheckResult state = instance.CheckCast(); // 技能未准备就绪
            if (state != SkillStateCheckResult.Ready) return new SkillExecutionCheckResult(skillId, state);

            SkillConfig config = instance.Config;   // 检测技能释放条件是否满足
            ActionCheckResult actionResult = _action.CheckCastAction(skillId, ActionType.Skill, request.Reason);
            if (!actionResult.IsSuccess) return new SkillExecutionCheckResult(skillId, actionResult.Code == ActionCheckCode.ConditionFailed
                    ? SkillExecutionCheckCode.ConditionFailed : SkillExecutionCheckCode.ReplaceNotAllowed);

            // 解析释放目标
            if (!ResolveTarget(config, request, out EntityCharacter target))
                return new SkillExecutionCheckResult(skillId, SkillExecutionCheckCode.InvalidTarget);

            // 解析施法目标朝向和位置
            Vector3? position = config.targetType == SkillTargetType.Position ? request.Position : null;
            Vector3? direction = config.targetType == SkillTargetType.Direction ? request.Direction : null;
            
            // 构造主动行为请求，委托ActionModule组件进行行为播放
            action = new ActionRequest(skillId, ActionType.Skill, request.Reason, target, position, direction);
            return new SkillExecutionCheckResult(skillId, _action.IsRunning ? 
                SkillExecutionCheckCode.ReplaceAllowed : SkillExecutionCheckCode.Success);
        }
        
        /// <summary>
        /// 正式释放与预检查共用目标解析，检查失败不消耗技能
        /// </summary>
        public bool TryCastSkill(in SkillCastRequest request)
        {
            SkillExecutionCheckResult result = CheckCastSkill(request, out ActionRequest action);
            return result.IsSuccess && _action.TryCastAction(action);
        }

        /// <summary>
        /// 解析目标方向
        /// </summary>
        private bool ResolveTarget(SkillConfig config, in SkillCastRequest request, out EntityCharacter target)
        {
            target = null;
            switch (config.targetType)
            {
                case SkillTargetType.Self:  // 对自己释放
                    target = Character;
                    return true;
                
                case SkillTargetType.Direction: // 对指定方向释放
                    return request.Direction is { } direction && direction.ToPlane() != Vector2.zero;
                
                case SkillTargetType.Position:  // 对指定位置释放
                    return request.Position.HasValue;
                
                case SkillTargetType.Enemy: // 对指定敌人目标释放
                    target = request.Target;
                    if (!target && _targetLock) target = _targetLock.SelectTarget();
                    return BattleSystemUtils.IsTargetValid(Character, target);
                
                default:
                    return true;
            }
        }
        
        #region 初始化

        /// <summary>
        /// 为当前实体注册技能表中的所有技能，每个技能 ID 对应一个运行时实例
        /// </summary>
        private void RegisterSkills()
        {
            ActionTable table = Config.actionTable;
            if (!table) throw new InvalidOperationException($"实体配置 {Config.name} 未设置技能表");

            foreach (SkillConfig skillConfig in table.skills)
            {
                if (!skillConfig) continue;
                if (skillConfig.SkillId == 0 || _skillInstances.ContainsKey(skillConfig.SkillId))
                    throw new InvalidOperationException($"技能 ID 为零或重复：{skillConfig.SkillId}");
                
                _skillInstances.Add(skillConfig.SkillId, new SkillInstance(skillConfig));
            }
        }

        #endregion

        #region 事件回调

        private void OnActionStarted(ActionContext context)
        {
            if (context.Type != ActionType.Skill) return;   // 非技能行为

            _casting = _skillInstances[context.ActionId];
            _executionId = context.ExecutionId;
            _casting.StartCast();
        }

        private void OnActionEnded(ActionEndResult result)
        {
            if(result.Type != ActionType.Skill) return; // 非技能行为
            if (_casting == null || result.ExecutionId != _executionId) return;

            SkillInstance skill = _casting;
            _casting = null;
            if (result.Code == ActionEndCode.Reset)
            {
                skill.Reset();
                return;
            }

            skill.EndCast();
        }

        #endregion
        
        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            _action = Context.Get<ActionModule>();
            
            // TODO: 很怪，目标锁定怎么还开始分玩家了
            if (target is PlayerCharacter) _targetLock = Context.Get<TargetLockModule>();
            
            _action.ActionStarted += OnActionStarted;
            _action.ActionEnded += OnActionEnded;

            RegisterSkills();
        }
        
        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            _skillInstances.Clear();
            
            _casting?.Reset();
            _casting = null;
            
            _action.ActionStarted -= OnActionStarted;
            _action.ActionEnded -= OnActionEnded;
            _action = null;
            
            _targetLock = null;
        }

        public override void Reset()
        {
            _casting = null;
            foreach (SkillInstance instance in _skillInstances.Values) instance.Reset();
        }
        
        #endregion
    }
}