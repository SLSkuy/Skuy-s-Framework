using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 生成实体命令。只描述生成数据，不引用预制体或已注册实体。
    /// </summary>
    public struct EntitySpawnRequest
    {
        /// <summary>实体资源ID</summary>
        public uint resId;
        /// <summary>实体类型</summary>
        public EntityType entityType;
        
        public Vector3 position;
        public Quaternion rotation;

        public EntitySpawnRequest(EntityType type, uint id = 0)
        {
            entityType = type;
            resId = id;
            position = Vector3.zero;
            rotation = Quaternion.identity;
        }

        public EntitySpawnRequest(EntityType type, uint id, Vector3 pos, Quaternion rot)
        {
            entityType = type;
            resId = id;
            position = pos; 
            rotation = rot;
        }
    }
}
