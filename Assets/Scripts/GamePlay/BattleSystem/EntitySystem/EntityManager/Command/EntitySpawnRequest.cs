using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 生成实体命令。只描述生成数据，不引用预制体或已注册实体。
    /// </summary>
    public struct EntitySpawnRequest
    {
        /// <summary>实体资源ID</summary>
        public ushort resId;
        public Vector3 position;
        public Quaternion rotation;

        #region 属性
        public readonly EntityType Type => EntityIdUtils.GetEntityType(resId);
        #endregion

        public EntitySpawnRequest(ushort id) : this(id, Vector3.zero, Quaternion.identity)
        {
        }

        public EntitySpawnRequest(ushort id, Vector3 pos, Quaternion rot)
        {
            resId = id;
            position = pos;
            rotation = rot;
        }
    }
}
