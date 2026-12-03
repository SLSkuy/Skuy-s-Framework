using Framework;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体能力模块基础类，统一处理实体绑定与启用状态。
    /// </summary>
    public abstract class EntityModuleBase : MonoBehaviour, IPoolable
    {
        #region 属性
        /// <summary>组件所属实体</summary>
        public EntityCharacter Character { get; private set; }
        public abstract ModuleType Type { get; }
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
        public void Bind(EntityCharacter target)
        {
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
}
