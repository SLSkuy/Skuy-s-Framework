using System;
using System.Collections.Generic;
using Framework;
using GamePlay.BattleSystem.ActionEffects;
using UnityEngine;
using Utils;
using Utils.DataStruct;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 管理角色独占动作，统一裁决中断、替换与结束
    /// </summary>
    public class ActionModule : EntityModuleBase
    {
        private MotionModule _motion;

        /// <summary>效果执行器</summary>
        private Dictionary<Type, IActionEffectExecutor> _executors;
        /// <summary>执行条件解释器</summary>
        private Dictionary<Type, ICastInterpreter> _conditionInterpreters = new();
        
        private readonly Dictionary<uint, ActionConfig> _actions = new();
        private readonly Dictionary<uint, ActionExecution> _executions = new();
        private ActionExecution _current;

        // 死亡处理
        private uint _deathActionId;
        private bool _deathPending;
        private bool _dispatching;  // 技能效果派发中，用于延迟处理死亡效果
        
        private uint _executionId;
        
        #region 属性
        public ActionType Type => _current?.Context.Type ?? ActionType.None;

        public uint ActionId => _current?.Config.actionId ?? 0;
        public uint ExecutionId => _current?.ExecutionId ?? 0;

        public uint ElapsedTicks => _current?.ElapsedTicks ?? 0;
        public uint RemainingTicks => _current?.RemainingTicks ?? 0;

        public bool IsRunning => _current != null;
        #endregion

        #region 事件
        public event Action<ActionContext> ActionStarted;
        public event Action<ActionEndResult> ActionEnded;
        #endregion

        /// <summary>
        /// 检测是否能够执行主动行为
        /// </summary>
        public ActionCheckResult CheckCastAction(uint actionId, ActionType type, ActionInterruptReason reason)
        {
            if (_dispatching || !IsEnabled || !Context.Alive)
                return new ActionCheckResult(actionId, ActionCheckCode.Unavailable);
            if (!_actions.TryGetValue(actionId, out ActionConfig action))
                return new ActionCheckResult(actionId, ActionCheckCode.ActionNotFound);
            
            // 未知请求
            // 死亡效果单独处理
            if (type == ActionType.Death || reason == ActionInterruptReason.Death || type == ActionType.None)
                return new ActionCheckResult(actionId, ActionCheckCode.InvalidRequest);
            
            // 当前正在释放技能，不能进行普通攻击
            if (type == ActionType.Attack && Type == ActionType.Skill)
                return new ActionCheckResult(actionId, ActionCheckCode.ReplaceNotAllowed);

            // 检测是否所有条件都满足
            foreach (ConditionBase condition in action.castConditions)
            {
                if (condition.isActive && !_conditionInterpreters[condition.GetType()].Evaluate(condition))
                    return new ActionCheckResult(actionId, ActionCheckCode.ConditionFailed, condition);
            }

            return new ActionCheckResult(actionId, !IsRunning || CheckInterrupt(reason)
                ? ActionCheckCode.Ready : ActionCheckCode.ReplaceNotAllowed);
        }

        /// <summary>
        /// 仅在请求和当前中断窗口均有效时切换动作
        /// </summary>
        public bool TryCastAction(in ActionRequest request)
        {
            if (!CheckCastAction(request.ActionId, request.Type, request.Reason).IsSuccess) return false;

            _dispatching = true;
            try
            {
                CastAction(request);
                return true;
            }
            finally
            {
                FinishDispatch();
            }
        }

        private void CastAction(in ActionRequest request)
        {
            uint actionId = request.ActionId;
            ActionConfig config = _actions[actionId];
            if (!_executions.TryGetValue(actionId, out ActionExecution next))
            {
                next = new ActionExecution(config, _executors);
                _executions.Add(actionId, next);
            }

            // 中断当前执行行为
            if (IsRunning)
            {
                bool replace = request.Reason == ActionInterruptReason.Combo;
                EndAction(replace ? ActionEndCode.Replaced : ActionEndCode.Interrupted, request.Reason);
            }

            Vector3 direction = ResolveDirection(request);
            ActionContext context = new(actionId, ++_executionId, Character, request, direction);
            
            _current = next;
            _current.Start(context);
            ActionStarted?.Invoke(context);
            _current.DispatchEffects();
        }

        /// <summary>
        /// 查询当前动作是否允许中断，死亡不受窗口限制
        /// </summary>
        public bool CheckInterrupt(ActionInterruptReason reason)
        {
            if (!IsRunning) return false;
            if (reason == ActionInterruptReason.Death) return true;

            foreach (ActionInterruptRule rule in _current.Config.interruptRules)
            {
                if (rule.reason != reason) continue;
                foreach (IntervalUInt interval in rule.intervals)
                {
                    if (interval.Contains(ElapsedTicks)) return true;
                }
            }

            return false;
        }

        public bool TryInterrupt(ActionInterruptReason reason)
        {
            if (_dispatching || !Context.Alive || !CheckInterrupt(reason)) return false;
            _dispatching = true;

            try
            {
                EndAction(ActionEndCode.Interrupted, reason);
                return true;
            }
            finally
            {
                FinishDispatch();
            }
        }
        
        /// <summary>
        /// 判断是否有明确指定的施法朝向，若没有则以当前模型朝向进行释放
        /// </summary>
        private Vector3 ResolveDirection(in ActionRequest request)
        {
            if (request.Direction is not { } direction || direction.ToPlane() == Vector2.zero)
                return Character.transform.forward;

            float yaw = direction.ToPlane().ToYaw();
            _motion.SubmitRotate(new RotateMotionRequest(yaw), MotionPriority.Ability);
            return Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        }

        /// <summary>
        /// 专门处理死亡逻辑
        /// </summary>
        private void FinishDispatch()
        {
            try
            {
                if (!_deathPending) return;

                _dispatching = true;    // 终止当前技能
                if (IsRunning) EndAction(ActionEndCode.Interrupted, ActionInterruptReason.Death);
                
                if (_actions.ContainsKey(_deathActionId))
                {
                    // 播放死亡动画
                    CastAction(new ActionRequest(_deathActionId, ActionType.Death, ActionInterruptReason.Death));
                }
                else
                {
                    if (_deathActionId != 0) Debug.LogError($"死亡动作 {_deathActionId} 未注册", Character);
                    Context.Events.RaiseDeathAnimationFinished();
                }
            }
            finally
            {
                _deathPending = false;
                _dispatching = false;
            }
        }

        /// <summary>
        /// 种植当前执行技能
        /// </summary>
        private void EndAction(ActionEndCode code, ActionInterruptReason reason)
        {
            ActionEndResult result = new(_current.Context, code, reason);
            _current.Stop();
            _current = null;
            ActionEnded?.Invoke(result);
        }

        #region 死亡处理
        
        /// <summary>
        /// 归零发生在效果回调内时，等本次派发退出再清理轨道
        /// </summary>
        public void RequestDeath(uint actionId)
        {
            if (_deathPending || Type == ActionType.Death) return;
            _deathPending = true;
            _deathActionId = actionId;

            if (!_dispatching) FinishDispatch();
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
            _executors = new Dictionary<Type, IActionEffectExecutor>
            {
                { typeof(AnimationEffect), new AnimationExecutor(Character, Global.Get<BattleManager>().TickRate) },
                { typeof(MoveEffect), new MoveExecutor(Character) },
                { typeof(VerticalVelocityEffect), new VerticalVelocityExecutor(Character) },
                { typeof(AttackAdsorptionEffect), new AttackAdsorptionExecutor(Character) },
                { typeof(HitBoxEffect), new HitBoxExecutor(Character) },
                { typeof(SectorAttackEffect), new SectorAttackExecutor(Character) },
                { typeof(WeaponCapsuleEffect), new WeaponCapsuleExecutor(Character) },
                { typeof(WeaponAnchorSweepEffect), new WeaponAnchorSweepExecutor(Character) },
            };
        }
        
        private void RegisterActions()
        {
            foreach (ActionConfig config in Config.actionTable.GetActions())
            {
                if (config.actionId == 0 || !_actions.TryAdd(config.actionId, config))
                    throw new InvalidOperationException($"行为 ID 为零或重复：{config.actionId}");
            }
        }

        #endregion

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (_executors == null) return;

            ((HitBoxExecutor)_executors[typeof(HitBoxEffect)]).DrawGizmos();
            ((SectorAttackExecutor)_executors[typeof(SectorAttackEffect)]).DrawGizmos();
            ((WeaponCapsuleExecutor)_executors[typeof(WeaponCapsuleEffect)]).DrawGizmos();
            ((WeaponAnchorSweepExecutor)_executors[typeof(WeaponAnchorSweepEffect)]).DrawGizmos();
        }
#endif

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
            _deathPending = false;
            _dispatching = false;
            
            _current?.Stop();
            _current = null;
            
            _executions.Clear();
            _actions.Clear();

            _conditionInterpreters = null;
            _executors = null;
        }
        
        public override void Tick(float deltaTime)
        {
            if (!IsRunning) return;

            _dispatching = true;
            try
            {
                ControlPolicy policy = _current.Config.controlPolicy;
                _motion.SubmitControlPolicy(new ControlPolicyRequest(policy), MotionPriority.Ability);
                _current.Tick(deltaTime);
                if (!_deathPending && _current.IsComplete) EndAction(ActionEndCode.Completed, ActionInterruptReason.None);
            }
            finally
            {
                FinishDispatch();
            }
        }


        public override void Reset()
        {
            _deathPending = false;
            _deathActionId = 0;
            
            if (!IsRunning) return;

            _dispatching = true;
            try
            {
                EndAction(ActionEndCode.Reset, ActionInterruptReason.None);
            }
            finally
            {
                _deathPending = false;
                _dispatching = false;
            }
        }
        
        #endregion
    }
}