using System;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体资源 ID 与独立的全局动作 ID
    /// </summary>
    public static class EntityIdUtils
    {
        private const int INDEX_BASE = 1_000;
        public const int MAX_INDEX = INDEX_BASE - 1;
        public const uint MIN_ACTION_ID = 1_000;
        public const uint MAX_ACTION_ID = 9_999;

        /// <summary>
        /// 转换得到实体资源ID
        /// </summary>
        public static ushort Compose(EntityType type, int index)
        {
            if (type == EntityType.None || (uint)type > (uint)EntityType.NPC)
                throw new ArgumentOutOfRangeException(nameof(type));
            if (index < 0 || index > MAX_INDEX)
                throw new ArgumentOutOfRangeException(nameof(index));
            return (ushort)((int)type * INDEX_BASE + index);
        }

        /// <summary>
        /// 实体资源ID转换的到实体类型
        /// </summary>
        public static EntityType GetEntityType(ushort resourceId) => (EntityType)(resourceId / INDEX_BASE);

        /// <summary>
        /// 获取资源索引
        /// </summary>
        public static int GetIndex(ushort resourceId) => resourceId % INDEX_BASE;

        /// <summary>
        /// 检查全局动作 ID 是否在有效范围内
        /// </summary>
        public static bool IsValidActionId(uint id) => id >= MIN_ACTION_ID && id <= MAX_ACTION_ID;
    }
}
