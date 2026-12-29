using System;
using System.Collections.Generic;
using BehaviorDesigner.Runtime;
using BehaviorDesigner.Runtime.Tasks;
using GamePlay.BattleSystem.Skills;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 按技能 ID 装载行为树，并汇总本次技能的动作和执行结果
    /// </summary>
    public class SkillModule : EntityModuleBase
    {
        private readonly Dictionary<uint, SkillInstance> _skillTable = new();
        
        /// <summary>技能释放条件解释器</summary>
        private readonly Dictionary<Type, ICastInterpreter> _interpreters = new();
        
        private ActionModule _action;
        private BehaviorTree _skillTree;
        private SkillInstance _currentSkill;
        
        /// <summary>当前执行的动作ID</summary>
        private uint _actionExecutionId;

        #region 属性
        public bool IsCasting => _currentSkill != null;
        
        /// <summary>上一个技能结束原因，考虑留给后续进行决策</summary>
        public SkillEndResult LastSkillEndResult { get; private set; }
        #endregion

        #region 事件
        public event Action<SkillEndResult> SkillEnded;
        #endregion

        /// <summary>
        /// 检测技能是否可以释放
        /// </summary>
        public SkillCastCheckResult CheckCastSkill(in SkillCastRequest request)
        {
            uint skillId = request.SkillId;
            
            // 技能不存在
            if (!_skillTable.TryGetValue(skillId, out SkillInstance instance))
                return new SkillCastCheckResult(skillId, SkillCastCheckCode.SkillNotFound);

            // 检测技能当前状态是否能够释放
            SkillStateCheckResult state = instance.CheckCast();
            if (!state.IsSuccess) return new SkillCastCheckResult(skillId, state.skillState);

            // 当前技能正在释放，不允许替换
            if (IsCasting) return new SkillCastCheckResult(skillId, SkillCastCheckCode.ReplaceNotAllowed);

            // 检测是否所有技能释放条件都满足
            foreach (ConditionBase condition in instance.Config.conditions)
                if(condition.isActive && !_interpreters[condition.GetType()].Evaluate(condition))
                    return new SkillCastCheckResult(skillId, SkillStateCheckCode.ConditionFailed);
            
            // 条件都满足，允许释放技能
            return new SkillCastCheckResult(skillId, SkillCastCheckCode.Success);
        }

        /// <summary>
        /// 装载并启动指定技能树，成功后由模拟 Tick 推进
        /// </summary>
        public SkillCastCheckResult TryCastSkill(in SkillCastRequest request)
        {
            SkillCastCheckResult check = CheckCastSkill(request);
            if (!check.IsSuccess) return check;

            // 获取对应技能实例，切换对应技能树执行 
            SkillInstance skill = _skillTable[request.SkillId];
            _skillTree.DisableBehavior(false);
            _skillTree.ExternalBehavior = skill.Config.behaviorTree;
            _skillTree.EnableBehavior();
            
            _currentSkill = skill;
            _currentSkill.StartCast();
            return check;
        }

        /// <summary>
        /// 中断当前技能的释放，当技能中间的Action被替换或者实体死亡时触发
        /// </summary>
        public void InterruptSkill()
        {
            // TODO: 处理中断技能流程
            FinishSkill(SkillEndCode.Interrupted);
        }

        public override void Tick(float deltaTime)
        {
            if (!IsCasting) return;

            BehaviorManager.instance.Tick(_skillTree);
            
            if(_skillTree.ExecutionStatus == TaskStatus.Success)
                FinishSkill(SkillEndCode.Completed);
            
            // Action释放失败时进入该情况
            else if(_skillTree.ExecutionStatus == TaskStatus.Failure)
                FinishSkill(SkillEndCode.Failed);
        }

        private void FinishSkill(SkillEndCode code)
        {
            if (!IsCasting) return;
            
            LastSkillEndResult = new SkillEndResult(_currentSkill.SkillId, code);
            _currentSkill.EndCast();
            _currentSkill = null;
            
            // 清空技能树
            if (_skillTree)
            {
                _skillTree.DisableBehavior(false);
                _skillTree.ExternalBehavior = null;
            }

            // 清理残留的技能动作，防止外部调用中断技能导致动作技能未清空
            if (_action && _actionExecutionId != 0 && _action.ExecutionId == _actionExecutionId)
            {
                _actionExecutionId = 0;
                _action.Interrupt();
            }
            
            SkillEnded?.Invoke(LastSkillEndResult);
        }
        
        #region 事件回调

        private void OnActionStarted(ActionContext action)
        {
            if (action.Type != ActionType.Skill) return;
            _actionExecutionId = action.ExecutionId;
        }

        private void OnActionEnded(ActionEndResult result)
        {
            if (_actionExecutionId == 0 || result.ExecutionId != _actionExecutionId) return;
            _actionExecutionId = 0;

            if (result.Code == ActionEndCode.Interrupted && result.Reason != ActionInterruptReason.Skill)
            {
                // 动作被中断，且中断原因不为技能间中断，则技能被中断，处理技能中断行为
                // 技能中断直接忽视技能树内部的调度进度，强制关闭
                InterruptSkill();
            }
        }

        #endregion

        #region 初始化

        /// <summary>
        /// 为当前实体注册技能表中的所有技能，每个技能 ID 对应一个运行时实例
        /// </summary>
        private void RegisterSkills()
        {
            SkillTable table = ((EnemyEntityConfig)Config).skillTable;
            if (!table) return;

            foreach (SkillConfig skill in table.skills)
            {
                if (!skill.behaviorTree) throw new InvalidOperationException($"技能 {skill.skillId} 缺少行为树资源");
                _skillTable.Add(skill.skillId, new SkillInstance(skill));
            }
        }

        private void InitInterpreters()
        {
            // TODO: 注册技能释放条件解释器
        }

        #endregion

        #region 生命周期
        
        protected override void OnBound(EntityCharacter target)
        {
            // TODO: 使用特定组件基类
            if (target is not EnemyCharacter enemy || !enemy.SkillBehaviorTree) return;

            _action = target.Get<ActionModule>();
            _skillTree = enemy.SkillBehaviorTree;
            
            RegisterSkills();
            InitInterpreters();

            _action.ActionStarted += OnActionStarted;
            _action.ActionEnded += OnActionEnded;
        }

        protected override void OnEnabledChanged(bool isEnabled)
        {
            if (!isEnabled) Reset();
        }

        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            if (_action)
            {
                _action.ActionStarted -= OnActionStarted;
                _action.ActionEnded -= OnActionEnded;
            }
            
            Reset();
            _skillTable.Clear();
        }

        public override void Reset()
        {
            if (IsCasting) InterruptSkill();
            foreach (SkillInstance instance in _skillTable.Values) instance.Reset();
        }
        
        #endregion
    }
}
