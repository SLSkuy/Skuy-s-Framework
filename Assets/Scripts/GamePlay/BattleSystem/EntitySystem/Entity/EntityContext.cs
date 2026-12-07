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
        /// <summary>奔跑状态请求</summary>
        public virtual bool RunRequest { get; set; }    // TODO: 感觉敌人不需要这个字段，考虑只让玩家拥有这个字段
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
        /// <summary> 已登记的实体模块，仅提供遍历入口。 </summary>
        public IEnumerable<EntityModuleBase> Abilities => _modules.Values;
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
        public T AddAbility<T>() where T : EntityModuleBase
        {
            T module = _character.GetOrAddComponent<T>();
            if (_modules.ContainsKey(typeof(T))) return module;
            _modules.Add(typeof(T), module);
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

        public void Reset()
        {
            ResetContext();
            
            CurrentTick = 0;
        }

        /// <summary>
        /// 重置上下文
        /// </summary>
        protected virtual void ResetContext() { }

        #endregion
    }
}
