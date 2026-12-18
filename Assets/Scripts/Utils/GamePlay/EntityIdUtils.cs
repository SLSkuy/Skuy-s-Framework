using System;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 十进制资源 ID 为一位类型和四位序号，技能 ID 在五位资源 ID 后拼接五位技能序号
    /// </summary>
    public static class EntityIdUtils
    {
        private const int INDEX_BASE = 10_000;
        private const uint SKILL_BASE = 100_000u;
        public const int MAX_INDEX = INDEX_BASE - 1;
        public const int MAX_SKILL_INDEX = 99_999;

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
        /// 转换得到技能ID
        /// </summary>
        public static uint ComposeSkillId(ushort resourceId, int index)
        {
            if (resourceId < INDEX_BASE || (uint)GetEntityType(resourceId) > (uint)EntityType.NPC)
                throw new ArgumentOutOfRangeException(nameof(resourceId));
            if (index < 1 || index > MAX_SKILL_INDEX)
                throw new ArgumentOutOfRangeException(nameof(index));
            return resourceId * SKILL_BASE + (uint)index;
        }

        /// <summary>
        /// 获取技能ID
        /// </summary>
        public static ushort GetSkillResourceId(uint skillId) => (ushort)(skillId / SKILL_BASE);

        /// <summary>
        /// 获取技能索引
        /// </summary>
        public static int GetSkillIndex(uint skillId) => (int)(skillId % SKILL_BASE);
    }
}