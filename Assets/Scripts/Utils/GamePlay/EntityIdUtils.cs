using System;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 行为 ID 由五位实体资源 ID、一位类型（1 动作、2 技能）和四位独立序号组成
    /// </summary>
    public static class EntityIdUtils
    {
        private const int INDEX_BASE = 10_000;
        private const uint SKILL_BASE = 100_000u;
        public const int MAX_INDEX = INDEX_BASE - 1;
        public const int MAX_SKILL_INDEX = INDEX_BASE - 1;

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
        /// 根据动作类型生成行为 ID
        /// </summary>
        public static uint ComposeActionId(ushort resourceId, int index, bool isSkill)
        {
            if (resourceId < INDEX_BASE || (uint)GetEntityType(resourceId) > (uint)EntityType.NPC)
                throw new ArgumentOutOfRangeException(nameof(resourceId));
            if (index < 1 || index > MAX_SKILL_INDEX)
                throw new ArgumentOutOfRangeException(nameof(index));
            return resourceId * SKILL_BASE + (isSkill ? 2u : 1u) * INDEX_BASE + (uint)index;
        }

        public static uint ComposeSkillId(ushort resourceId, int index) => ComposeActionId(resourceId, index, true);

        public static bool MatchesActionType(uint id, bool isSkill) => id % SKILL_BASE / INDEX_BASE == (isSkill ? 2u : 1u);

        /// <summary>
        /// 获取行为所属的实体资源 ID
        /// </summary>
        public static ushort GetSkillResourceId(uint skillId) => (ushort)(skillId / SKILL_BASE);

        /// <summary>
        /// 获取技能索引
        /// </summary>
        public static int GetSkillIndex(uint skillId) => (int)(skillId % INDEX_BASE);
    }
}
