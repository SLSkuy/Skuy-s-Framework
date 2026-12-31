using System;
using System.Collections.Generic;
using Framework;
using GamePlay.BattleSystem.ActionEffects;
using Utils.DataStruct;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 主动行为控制器，执行某一段主动行为
    /// </summary>
    public class ActionModule : EntityModuleBase
    {
        private MotionModule _motion;

        /// <summary>效果执行器</summary>
        private Dictionary<Type, Func<IActionEffectExecutor>> _executorFactories;
        /// <summary>执行条件解释器</summary>
        private Dictionary<Type, ICastInterpreter> _conditionInterpreters = new();
        
        private readonly Dictionary<uint, ActionConfig> _actions = new();
        private readonly Dictionary<uint, ActionExecution> _executions = new();
        private ActionExecution _current;
        
        private uint _executionId;
        
        #region 属性
        public ActionType Type => _current?.Context.Type ?? ActionType.None;

        public uint ActionId => _current?.Config.actionId ?? 0;
        public uint ExecutionId => _current?.ExecutionId ?? 0;

        public uint ElapsedTicks => _current?.ElapsedTicks ?? 0;
        public uint RemainingTicks => _current?.RemainingTicks ?? 0;

        public bool IsRunning => _current is { IsRunning: true };
        #endregion

        #region 事件
        public event Action<ActionContext> ActionStarted;
        public event Action<ActionEndResult> ActionEnded;
        #endregion
        
        // ReSharper disable Unity.PerformanceAnalysis
        /// <summary>
        /// 检测是否能够执行主动行为
        /// </summary>
        public ActionCheckResult CheckCastAction(in ActionRequest request)
        {
            // 检测是否存在对应行为
            if (!_actions.TryGetValue(request.ActionId, out ActionConfig action))
                return new ActionCheckResult(request.ActionId, ActionCheckCode.ActionNotFound);
            
            // 当前正在释放技能，不能进行普通攻击
            if (request.Type == ActionType.Attack && Type == ActionType.Skill)
                return new ActionCheckResult(request.ActionId, ActionCheckCode.InterruptNotAllowed);

            // 检测是否所有条件都满足
            foreach (ConditionBase condition in action.castConditions)
            {
                if (condition.isActive && !_conditionInterpreters[condition.GetType()].Evaluate(condition))
                    return new ActionCheckResult(request.ActionId, ActionCheckCode.ConditionFailed, condition);
            }

            // 检测打断原因
            ActionInterruptCheckResult result = CheckInterrupt(request.Reason);
            if (!result.IsSuccess)  return new ActionCheckResult(request.ActionId, ActionCheckCode.InterruptNotAllowed);
            
            return new ActionCheckResult(request.ActionId, ActionCheckCode.Ready);
        }
        
        /// <summary>
        /// 释放主动行为
        /// </summary>
        public void CastAction(in ActionRequest request)
        {
            uint actionId = request.ActionId;
            ActionConfig config = _actions[actionId];
            if (!_executions.TryGetValue(actionId, out ActionExecution next))
            {
                next = new ActionExecution(config, _executorFactories);
                next.Completed += OnActionCompleted;
                _executions.Add(actionId, next);
            }

            // 中断当前执行行为
            if (IsRunning)
            {
                EndAction(ActionEndCode.Interrupted, request.Reason);
            }
            
            // 构造施法上下文
            ActionContext context = new(++_executionId, request);
            
            _current = next;
            _current.Start(context);
            ActionStarted?.Invoke(context);
        }

        public ActionCheckResult TryCastAction(in ActionRequest request)
        {
            ActionCheckResult result = CheckCastAction(request);
            if (result.IsSuccess) CastAction(request);
            return result;
        }

        /// <summary>
        /// 检测当前执行的行为是否能够打断
        /// </summary>
        public ActionInterruptCheckResult CheckInterrupt(ActionInterruptReason reason)
        {
            if (!IsRunning) return new ActionInterruptCheckResult(ActionInterruptCheckCode.NoCasting, reason);
            
            foreach (ActionInterruptRule rule in _current.Config.interruptRules)
            {
                if (rule.reason != reason) continue;
                foreach (IntervalUInt interval in rule.intervals)
                {
                    if (interval.Contains(ElapsedTicks)) 
                        return new ActionInterruptCheckResult(ActionInterruptCheckCode.Success, reason);
                }
            }
            
            return new ActionInterruptCheckResult(ActionInterruptCheckCode.Failed, reason);
        }

        /// <summary>
        /// 打断当前主动行为
        /// </summary>
        /// <param name="reason">打断原因</param>
        public void Interrupt(ActionInterruptReason reason = ActionInterruptReason.None)
        {
            if (!IsRunning) return;
            
            EndAction(ActionEndCode.Interrupted, reason);
        }

        public ActionInterruptCheckResult TryInterrupt(ActionInterruptReason reason)
        {
            ActionInterruptCheckResult result = CheckInterrupt(reason);
            if (result.IsSuccess) Interrupt(reason);
            return result;
        }

        /// <summary>
        /// 种植当前执行技能
        /// </summary>
        private void EndAction(ActionEndCode code, ActionInterruptReason reason)
        {
            ActionEndResult result = new(_current.Context, code, reason);
            _current.Stop(code);
            _current = null;
            ActionEnded?.Invoke(result);
        }

        #region 特殊主动行为

        public void RequireBorn(uint actionId)
        {
            Interrupt(ActionInterruptReason.None);
            CastAction(new ActionRequest(actionId, ActionType.None, ActionInterruptReason.None));
        }
        // TODO: 感觉这里可以优化一下
        public void RequireDeath(uint actionId)
        {
            Interrupt(ActionInterruptReason.None);
            CastAction(new ActionRequest(actionId, ActionType.None, ActionInterruptReason.None));
        }

        #endregion

        #region 事件回调

        /// <summary>
        /// 动作正常执行完毕逻辑
        /// </summary>
        private void OnActionCompleted()
        {
            EndAction(ActionEndCode.Completed, ActionInterruptReason.None);
        }

        #endregion

        #region 初始化

        private void InitConditionInterpreters()
        {
            _conditionInterpreters = new Dictionary<Type, ICastInterpreter>
            {
                { typeof(StateCondition), new EntityStateInterpreter(Context) },
            };
        }

        private void InitEffectExecutors()
        {
            _executorFactories = new Dictionary<Type, Func<IActionEffectExecutor>>
            {
                { typeof(AnimationEffect), () => new AnimationExecutor(Character, Global.Get<BattleManager>().TickRate) },
                { typeof(MoveEffect), () => new MoveExecutor(Character) },
                { typeof(VerticalVelocityEffect), () => new VerticalVelocityExecutor(Character) },
                { typeof(PlayVfxEffect), () => new PlayVfxExecutor(Character) },
                { typeof(CircleWarningEffect), () => new CircleWarningExecutor(Character) },
                { typeof(RectangleWarningEffect), () => new RectangleWarningExecutor(Character) },
                { typeof(AttackAdsorptionEffect), () => new AttackAdsorptionExecutor(Character) },
                { typeof(HitBoxEffect), () => new HitBoxExecutor(Character) },
                { typeof(SectorAttackEffect), () => new SectorAttackExecutor(Character) },
                { typeof(WeaponCapsuleEffect), () => new WeaponCapsuleExecutor(Character) },
                { typeof(WeaponAnchorSweepEffect), () => new WeaponAnchorSweepExecutor(Character) },
            };
        }
        
        private void RegisterActions()
        {
            if (!Config.actionTable) throw new InvalidOperationException($"{Config.name} 缺少动作表");
            foreach (ActionConfig config in Config.actionTable.GetActions())
            {
                if (config.actionId == 0 || !_actions.TryAdd(config.actionId, config))
                    throw new InvalidOperationException($"行为 ID 为零或重复：{config.actionId}");
            }
        }

        #endregion

        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            _motion = Context.Get<MotionModule>();

            InitConditionInterpreters();
            InitEffectExecutors();
            RegisterActions();
        }
        
        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            _current?.Stop(ActionEndCode.Interrupted);
            _current = null;
            
            _executions.Clear();
            _actions.Clear();

            _conditionInterpreters = null;
            _executorFactories = null;
        }
        
        public override void Tick(float deltaTime)
        {
            if (!IsRunning) return;
            
            ControlPolicy policy = _current.Config.controlPolicy;
            _motion.SubmitControlPolicy(new ControlPolicyRequest(policy), MotionPriority.Ability);
            _current.Tick(deltaTime);
        }
        
        #endregion

        #region DEBUG

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            foreach (ActionExecution execution in _executions.Values) execution.DrawGizmos();
        }
#endif

        #endregion
    }
}
