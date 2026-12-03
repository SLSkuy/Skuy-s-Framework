using System;
using Framework;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 模拟实体记录，持有角色并负责释放其场景实例。
    /// </summary>
    public class SimulationEntity : IDisposable
    {
        #region 属性
        public EntityIdentity Identity { get; }
        public EntityCharacter Character { get; }
        #endregion

        public SimulationEntity(EntityIdentity identity, EntityCharacter character)
        {
            Identity = identity;
            Character = character;
        }

        public virtual void Tick(uint tick, float deltaTime)
        {
            Character.Tick(tick, deltaTime);
        }

        #region 生命周期

        public void Dispose()
        {
            Global.Release(Character.gameObject);
        }

        #endregion
    }
}
