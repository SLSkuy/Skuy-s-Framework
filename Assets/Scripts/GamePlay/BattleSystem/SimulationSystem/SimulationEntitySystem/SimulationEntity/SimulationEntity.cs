using System;
using Framework;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 模拟实体记录，持有角色并负责释放其场景实例。
    /// </summary>
    public class SimulationEntity : IDisposable
    {
        private readonly Action<EntityDestroyRequest> _destroyAction;

        #region 属性
#if UNITY_EDITOR
        /// <summary>模拟角色资源ID，仅在编辑器下有效</summary>
        public uint ResourceId { get; }
#endif
        
        public EntityIdentity Identity { get; }
        public EntityCharacter Character { get; }
        #endregion

        public SimulationEntity(EntityIdentity identity, EntityCharacter character, 
            Action<EntityDestroyRequest> destroyAction = null)
        {
            Identity = identity;
            Character = character;
            _destroyAction = destroyAction;
            if (_destroyAction != null) Character.Death += OnDeath;
        }
        
#if UNITY_EDITOR
        public SimulationEntity(EntityIdentity identity, EntityCharacter character, 
            Action<EntityDestroyRequest> destroyAction, uint resourceId) : this(identity, character, destroyAction)
        {
            ResourceId = resourceId;
        }
#endif

        public virtual void Tick(uint tick, float deltaTime)
        {
            Character.Tick(tick, deltaTime);
        }

        private void OnDeath()
        {
            _destroyAction?.Invoke(new EntityDestroyRequest(Identity.EntityId));
        }

        #region 生命周期

        public void Dispose()
        {
            Character.Death -= OnDeath;
            Global.Release(Character.gameObject);
        }

        #endregion
    }
}
