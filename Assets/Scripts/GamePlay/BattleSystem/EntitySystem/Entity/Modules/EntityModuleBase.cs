using System;
using Framework;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 通用实体能力模块基础类，统一处理实体绑定与启用状态
    /// </summary>
    public abstract class EntityModuleBase : MonoBehaviour, IPoolable
    {
        #region 属性
        /// <summary>组件所属实体</summary>
        public EntityCharacter Character { get; private set; }
        public bool HasTarget => Character;
        public bool IsEnabled { get; private set; } = true;

        /// <summary>
        /// 实体控制数据上下文
        /// </summary>
        protected EntityContext Context => Character.Context;

        /// <summary>
        /// 实体配置
        /// </summary>
        protected EntityConfig Config => Context.Config;
        #endregion

        /// <summary>
        /// 绑定已创建上下文的实体，并初始化模块自身依赖
        /// </summary>
        public virtual void Bind(EntityCharacter target)
        {
            if (!target) throw new ArgumentNullException(nameof(target));
            
            Character = target;
            OnBound(target);
        }

        /// <summary>
        /// 设置Replica模式角色实体如何驱动
        /// </summary>
        public virtual void SetReplicaMode(bool isReplica) { }

        /// <summary>
        /// 清理还池运行状态，保留绑定与配置
        /// </summary>
        public virtual void Reset()
        {
            // TODO: 还原组件字段状态
        }

        public virtual void SetEnabled(bool isEnabled)
        {
            if (IsEnabled == isEnabled) return;
            IsEnabled = isEnabled;
            OnEnabledChanged(isEnabled);
        }

        public virtual void Unbind()
        {
            EntityCharacter oldTarget = Character;
            Character = null;
            OnUnbound(oldTarget);
        }

        /// <summary>
        /// Tick驱动组件更新入口
        /// </summary>
        public virtual void Tick(float deltaTime) { }

        /// <summary>
        /// 从上下文读取配置并初始化自身；此时其他模块可能尚未初始化，不启动模拟或状态切换
        /// </summary>
        protected virtual void OnBound(EntityCharacter target) { }
        protected virtual void OnEnabledChanged(bool isEnabled) { }
        protected virtual void OnUnbound(EntityCharacter oldTarget) { }
    }

    /// <summary>
    /// 玩家特有实体组件
    /// </summary>
    public abstract class PlayerModuleBase : EntityModuleBase, IPlayerModule
    {
        public new PlayerCharacter Character => (PlayerCharacter)base.Character;
        public new PlayerContext Context => (PlayerContext)base.Context;
        public new PlayerEntityConfig Config => Context.Config;

        public sealed override void Bind(EntityCharacter target)
        {
            if (target is not PlayerCharacter)
                throw new ArgumentException($"{GetType().Name} 只能绑定 {nameof(PlayerCharacter)}，实际为 {target.GetType().Name}", nameof(target));
            
            base.Bind(target);
        }
    }

    /// <summary>
    /// 敌人特有实体组件
    /// </summary>
    public abstract class EnemyModuleBase : EntityModuleBase, IEnemyModule
    {
        public new EnemyCharacter Character => (EnemyCharacter)base.Character;
        public new EnemyContext Context => (EnemyContext)base.Context;
        public new EnemyEntityConfig Config => Context.Config;

        public sealed override void Bind(EntityCharacter target)
        {
            if (target is not EnemyCharacter)
                throw new ArgumentException($"{GetType().Name} 只能绑定 {nameof(EnemyCharacter)}，实际为 {target.GetType().Name}", nameof(target));
            
            base.Bind(target);
        }
    }
}
