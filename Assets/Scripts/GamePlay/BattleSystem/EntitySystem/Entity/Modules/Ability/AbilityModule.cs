using System;
using System.Collections.Generic;
using System.Linq;
using Framework;
using GamePlay.DataProxy;
using UnityEngine;
using Utils;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 角色能力组件，管理施法实例和效果派发
    /// 外部通过传入技能ID进行能力释放
    /// </summary>
    public class AbilityModule : EntitySnapshotModuleBase<AbilitySnapshot>
    {
        private readonly SimulationDataProxy _simulation = Global.GetDataProxy<SimulationDataProxy>();

        private ViewModule _view;
        private MotionModule _motion;
        
        /// <summary> 条件解释器，按条件配置的实际类型注册 </summary>
        private Dictionary<Type, ICastConditionInterpreter> _conditionInterpreters;
        
        /// <summary> 所有技能效果执行器，按配置实际类型注册 </summary>
        private Dictionary<Type, ISkillEffectExecutor> _executors;
        
        /// <summary> 从实体技能表注册的运行时实例 </summary>
        private readonly Dictionary<uint, SkillInstance> _skillInstances = new();
        private SkillInstance _currentSkill;

        #region 属性
        /// <summary> 是否正在释放技能 </summary>
        public bool IsCasting => _currentSkill is { IsCasting : true };
        #endregion

        #region 技能管理

        /// <summary>
        /// 检测单技能是否能够进行释放
        /// </summary>
        public SkillExecutionCheckResult CheckCast(uint skillId, SkillInterruptReason reason)
        {
            // 不存在技能配置
            if (!_skillInstances.TryGetValue(skillId, out SkillInstance instance))
            {
                // TODO: 添加日志处理类，自定义DEBUG信息
                return new SkillExecutionCheckResult(skillId, SkillExecutionCheckCode.SkillNotFound);
            }
            
            // 检测目标技能状态
            SkillStateCheckResult code = instance.CheckCast();
            if (code != SkillStateCheckResult.Ready)
            {
                return new SkillExecutionCheckResult(skillId, code);
            }
            
            // 目标技能状态通过，检测当前技能打断状态
            if (IsCasting)
            {
                if (!_currentSkill.CheckInterrupt(reason))
                {
                    // 不能进行转换打断，返回判断结果
                    return new SkillExecutionCheckResult(skillId, SkillExecutionCheckCode.ReplaceNotAllowed);
                }
                
                // 技能运行派生
                return new SkillExecutionCheckResult(skillId, SkillExecutionCheckCode.ReplaceAllowed);
            }

            // 技能运行释放（之前没有释放过任何技能）
            return new SkillExecutionCheckResult(skillId, SkillExecutionCheckCode.Success);
        }

        /// <summary>
        /// 强制执行技能
        /// </summary>
        public void CastSkill(uint skillId, SkillInterruptReason reason)
        {
            if (IsCasting)
            {
                _currentSkill.Interrupt(reason);
            }

            _currentSkill = _skillInstances[skillId];   // TODO: 实现有点丑陋，考虑也配置成技能效果？，只存在 1 Tick
            Vector2 moveInput = Context.MoveInput;  // 瞬间转向释放方向
            if (_currentSkill.CastDirectionSource == CastDirectionSource.MoveInput && moveInput != Vector2.zero)
            {
                float yaw = _view.Yaw + moveInput.ToYaw();
                _motion.SubmitRotate(new RotateMotionRequest(yaw), MotionPriority.Ability);
            }
            _currentSkill.StartCast();
        }

        /// <summary>
        /// 检测打断条件是否能够进行打断
        /// </summary>
        public bool CheckInterrupt(SkillInterruptReason reason)
        {
            if (reason == SkillInterruptReason.Replace) 
                throw new ArgumentException("技能派生必须通过 TryReplaceSkill 提交目标技能", nameof(reason));
            
            return IsCasting && _currentSkill.CheckInterrupt(reason);
        }

        /// <summary>
        /// 强制打断当前技能
        /// </summary>
        public void InterruptSkill(SkillInterruptReason reason)
        {
            if (reason == SkillInterruptReason.Replace) 
                throw new ArgumentException("技能派生必须通过 TryReplaceSkill 提交目标技能", nameof(reason));
            
            _currentSkill.Interrupt(reason);
        }

        /// <summary>
        /// 尝试打断当前技能
        /// </summary>
        public bool TryInterruptSkill(SkillInterruptReason reason)
        {
            if (reason == SkillInterruptReason.Replace) 
                throw new ArgumentException("技能派生必须通过 TryReplaceSkill 提交目标技能", nameof(reason));
            
            return _currentSkill.TryInterrupt(reason);
        }

        #endregion
        
        /// <summary>
        /// 获取实体技能表中已注册的实例
        /// </summary>
        public SkillInstance GetSkillInstance(uint skillId)
        {
            if (_skillInstances.TryGetValue(skillId, out SkillInstance instance))
            {
                return instance;
            }

            throw new InvalidOperationException($"实体配置 {Config.name} 的技能表 {Config.skillTable.name} 不包含技能 {skillId}。");
        }

        /// <summary>
        /// 为当前实体注册技能表中的所有技能，每个技能 ID 对应一个运行时实例
        /// </summary>
        private void RegisterSkills()
        {
            SkillTable table = Config.skillTable;
            if (!table)
            {
                throw new InvalidOperationException($"实体配置 {Config.name} 未设置技能表。");
            }

            int tickRate = _simulation.TickRate;
            foreach (SkillConfig skillConfig in table.skills)
            {
                // 同一 ID 恰有一个实例，沿用技能表中首个有效配置。
                if (!skillConfig || _skillInstances.ContainsKey(skillConfig.skillId)) continue;

                // 只记录当前技能所需的效果执行器。
                ISkillEffectExecutor[] executors = skillConfig.effects.Select(effect => _executors[effect.GetType()]).Distinct().ToArray();
                SkillInstance instance = new SkillInstance(skillConfig, executors, tickRate);
                instance.OnCastCheck += OnCastCheck;
                instance.OnSkillEffectStart += OnExecuteSkillEffect;
                instance.OnSkillEffectEnd += OnStopSkillEffect;
                instance.OnSkillEnded += OnSkillInstanceEnded;

                _skillInstances.Add(skillConfig.skillId, instance);
            }
        }
        
        /// <summary>
        /// 初始化所有技能效果执行器
        /// </summary>
        private void InitEffectExecutors()
        {
            _executors = new Dictionary<Type, ISkillEffectExecutor>
            {
                { typeof(AnimationSkillEffect), new AnimationEffectExecutor(Character, _simulation.TickRate) },
                { typeof(MoveSkillEffect), new MoveEffectExecutor(Character) },
                { typeof(VerticalVelocitySkillEffect), new VerticalVelocityEffectExecutor(Character) },
                { typeof(AttackAdsorptionSkillEffect), new AttackAdsorptionEffectExecutor(Character) },
                { typeof(HitBoxSkillEffect), new HitBoxEffectExecutor(Character) },
                { typeof(SectorAttackSkillEffect), new SectorAttackEffectExecutor(Character) },
                { typeof(WeaponCapsuleSkillEffect), new WeaponCapsuleEffectExecutor(Character) },
                { typeof(WeaponAnchorSweepSkillEffect), new WeaponAnchorSweepEffectExecutor(Character) },
            };
        }
        
        private void InitConditionInterpreters()
        {
            _conditionInterpreters = new Dictionary<Type, ICastConditionInterpreter>
            {
                { typeof(StateCastCondition), new EntityStateCastConditionInterpreter(Context) }
            };
        }
        
        #region 事件回调
        
        /// <summary>
        /// 检测执行条件
        /// </summary>
        private bool OnCastCheck(CastConditionBase castCondition)
        {
            return _conditionInterpreters[castCondition.GetType()].Evaluate(castCondition);
        }
        
        private void OnExecuteSkillEffect(SkillEffect effect)
        {
            ISkillEffectExecutor executor = _executors[effect.GetType()];
            if (executor.CheckSkillEffectActive(effect))
            {
                executor.ExecuteSkillEffect(effect);
            }
        }

        private void OnStopSkillEffect(SkillEffect effect)
        {
            _executors[effect.GetType()].StopExecution();
        }
        
        private void OnSkillInstanceEnded(SkillEndResult result)
        {
            _currentSkill = null;
            Context.Events.RaiseSkillEnded(result);
        }

        #endregion

        #region 快照逻辑

        public override AbilitySnapshot CaptureSnapshot()
        {
            // TODO: 完善网络回滚逻辑
            return default;
        }

        public override void RestoreSnapshot(in AbilitySnapshot state)
        {
            // TODO: 完善网络回滚逻辑
        }

        #endregion

        #region 生命周期

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (_executors == null) return;

            ((HitBoxEffectExecutor)_executors[typeof(HitBoxSkillEffect)]).DrawGizmos();
            ((SectorAttackEffectExecutor)_executors[typeof(SectorAttackSkillEffect)]).DrawGizmos();
            ((WeaponCapsuleEffectExecutor)_executors[typeof(WeaponCapsuleSkillEffect)]).DrawGizmos();
            ((WeaponAnchorSweepEffectExecutor)_executors[typeof(WeaponAnchorSweepSkillEffect)]).DrawGizmos();
        }
#endif

        public override void Tick(float deltaTime)
        {
            if (_currentSkill != null)
            {
                // 提交控制策略
                ControlPolicy policy = _currentSkill.ControlPolicy;
                _motion.SubmitControlPolicy(new ControlPolicyRequest(policy), MotionPriority.Ability);
                
                // 技能效果
                _currentSkill?.Tick(deltaTime);
            }
        }
        
        protected override void OnBound(EntityCharacter target)
        {
            _view = Context.Get<ViewModule>();
            _motion = Context.Get<MotionModule>();
            
            DisposeSkills();
            InitEffectExecutors();
            InitConditionInterpreters();
            RegisterSkills();
        }

        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            // 释放正在施放的技能时仍会发出结束通知，此时 Character 已解绑。
            DisposeSkills();
        }
        
        public override void Reset()
        {
            if (_skillInstances != null)
            {
                foreach (SkillInstance instance in _skillInstances.Values) instance.Reset();
            }
            
            _currentSkill = null;
        }
        
        private void DisposeSkills()
        {
            if (_skillInstances == null) return;
            
            foreach (SkillInstance instance in _skillInstances.Values) instance.Dispose();
            
            _skillInstances.Clear();
            _currentSkill = null;
        }
        
        #endregion
    }
}
