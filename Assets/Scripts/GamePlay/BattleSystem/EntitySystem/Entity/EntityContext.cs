using System;
using System.Collections.Generic;
using Framework;
using UnityEngine;
using Utils;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 管理实体能力模块，并保存配置、输入与共享模拟状态。
    /// </summary>
    public class EntityContext : IPoolable
    {
        private readonly Dictionary<Type, EntityModuleBase> _modules = new();
        private readonly EntityCharacter _character;
        
        public readonly EntityConfig Config;
        public uint CurrentTick;

        #region 控制命令
        /// <summary>移动意图控制命令</summary>
        public virtual Vector2 MoveInput { get; set; }  // TODO: 敌人追击状态产出控制命令
        /// <summary>视角朝向意图控制命令</summary>
        public virtual Vector2 AimInput { get; set; }   // TODO: 敌人追击状态产出控制命令
        #endregion

        #region 移动意图
        /// <summary>移动状态</summary>
        public LocomotionState LocomotionState => Get<LocomotionStateMachineModule>().LocomotionState;
        /// <summary>期望移动速度</summary>
        public float DesiredSpeed { get; set; }
        #endregion

        #region 移动模式
        /// <summary>移动模式</summary>
        public MovementMode MovementMode => Get<LocomotionStateMachineModule>().MovementMode;
        #endregion
        
        #region 生命状态
        /// <summary>实体生命状态</summary>
        public bool Alive => Get<AttributeModule>().IsAlive;
        #endregion
        
        // ========== 测试 ==========
        #region 战斗系统
        /// <summary>武器锚点</summary> TODO: 使用装备模块管理武器装备
        public WeaponAnchor Anchor => _character.anchor;
        #endregion
        // ========== 测试 ==========

        #region 属性
        public EntityEvents Events { get; } = new();
        #endregion

        protected EntityContext(EntityCharacter character, EntityConfig config)
        {
            _character = character;
            Config = config;
        }

        #region 实体能力管理

        /// <summary>
        /// 按具体类型获取必需模块；未装配时直接暴露注册错误。
        /// 高频调用方应在初始化时缓存结果。
        /// </summary>
        public T Get<T>() where T : EntityModuleBase
        {
            return (T)_modules[typeof(T)];
        }

        /// <summary>
        /// 查询可能未装配的可选能力，不创建或初始化组件。
        /// </summary>
        public bool TryGet<T>(out T module) where T : EntityModuleBase
        {
            if (_modules.TryGetValue(typeof(T), out EntityModuleBase value))
            {
                module = (T)value;
                return true;
            }

            module = null;
            return false;
        }

        /// <summary>
        /// 收集并登记实体能力组件，此阶段不绑定或初始化组件。
        /// </summary>
        public T AddAbility<T>() where T : EntityModuleBase => AddAbility<T, T>();

        /// <summary>以公共模块类型登记具体组件，生命周期只调度一次。</summary>
        public TBase AddAbility<TBase, TModule>() where TBase : EntityModuleBase where TModule : TBase
        {
            if (_modules.TryGetValue(typeof(TBase), out EntityModuleBase existing)) return (TBase)existing;

            TModule module = _character.GetOrAddComponent<TModule>();
            _modules.Add(typeof(TBase), module);
            return module;
        }

        // ReSharper disable Unity.PerformanceAnalysis
        /// <summary>
        /// 所有能力收集完成后统一绑定并初始化，模块不依赖绑定顺序。
        /// </summary>
        public void BindAbilities()
        {
            foreach (EntityModuleBase module in _modules.Values)
            {
                module.Bind(_character);
            }
        }
        
        // ReSharper disable Unity.PerformanceAnalysis
        public void SetReplicaMode(bool isReplica)
        {
            foreach (EntityModuleBase module in _modules.Values)
            {
                module.SetReplicaMode(isReplica);
            }
        }

        #endregion

        #region 生命周期

        public virtual void Reset()
        {
            CurrentTick = 0;
            
            foreach (EntityModuleBase module in _modules.Values) module.Reset();
        }

        #endregion

        /// <summary>
        /// 由实体模块发布的运行时通知，订阅由各自的绑定生命周期管理。
        /// </summary>
        public class EntityEvents
        {
            /// <summary>移动状态变化</summary>
            public event Action<MovementMode, MovementMode> MovementModeChanged;
            /// <summary>实体落地事件</summary>
            public event Action Landed;
            
            /// <summary>生命值清空事件</summary>
            public event Action HealthDepleted;
            /// <summary>实体受伤事件</summary>
            public event Action<AttackResult> Hurt;
            /// <summary>实体生成动画</summary>
            public event Action BornAnimationFinished;
            /// <summary>死亡表现已完成，或没有可播放的死亡表现</summary>
            public event Action DeathAnimationFinished;
            
            /// <summary>连招重置事件</summary>
            public event Action AttackReset;
            /// <summary>动作行为结束事件</summary>
            public event Action<SkillEndResult> SkillEnded;

            internal void RaiseMovementModeChanged(MovementMode oldMode, MovementMode newMode) => MovementModeChanged?.Invoke(oldMode, newMode);
            internal void RaiseLanded() => Landed?.Invoke();
            internal void RaiseHealthDepleted() => HealthDepleted?.Invoke();
            internal void RaiseHurt(AttackResult result) => Hurt?.Invoke(result);
            internal void RaiseBornAnimationFinished() => BornAnimationFinished?.Invoke();
            internal void RaiseDeathAnimationFinished() => DeathAnimationFinished?.Invoke();
            internal void RaiseAttackReset() => AttackReset?.Invoke();
            internal void RaiseSkillEnded(SkillEndResult result) => SkillEnded?.Invoke(result);
        }
    }
}
