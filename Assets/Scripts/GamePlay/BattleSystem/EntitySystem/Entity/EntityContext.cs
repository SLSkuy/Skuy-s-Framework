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
        public EntityControlCommand Command;

        public Vector2 LastMoveInput
        {
            get => Command.move;
            set => Command.move = value;
        }

        public Vector2 LastAimInput
        {
            get => Command.aim;
            set => Command.aim = value;
        }
        #endregion
        
        #region 瞬时请求
        public bool RunRequest => Command.IsPressed(InputCommandFlag.Run);
        #endregion

        #region 持续状态
        /// <summary>期望速度</summary>
        public float DesiredSpeed;
        public int JumpCount;
        public bool IsFocus;
        #endregion

        #region 战斗系统
        /// <summary>武器锚点</summary> TODO: 使用装备模块管理武器装备
        public WeaponAnchor Anchor => _character.anchor;
        #endregion

        #region 属性
        /// <summary> 已登记的实体模块，仅提供遍历入口。 </summary>
        public IEnumerable<EntityModuleBase> Abilities => _modules.Values;
        #endregion

        public EntityContext(EntityCharacter character, EntityConfig config)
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
            _modules.Add(typeof(T), module);
            return module;
        }

        /// <summary>
        /// 所有能力收集完成后统一绑定并初始化，模块不依赖绑定顺序。
        /// </summary>
        public void BindAbilities(bool isReplica)
        {
            foreach (EntityModuleBase module in _modules.Values)
            {
                module.Bind(_character);
                module.SetReplicaMode(isReplica);
            }
        }

        #endregion

        #region 生命周期

        public void Reset()
        {
            CurrentTick = 0;
            
            Command = default;
            
            DesiredSpeed = 0f;
            JumpCount = 0;
            IsFocus = false;
        }

        #endregion
    }
}
