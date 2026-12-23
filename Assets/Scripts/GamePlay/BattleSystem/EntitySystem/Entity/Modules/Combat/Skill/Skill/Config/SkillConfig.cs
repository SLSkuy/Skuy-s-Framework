using GamePlay.BattleSystem.Skills;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 通用技能配置
    /// </summary>
    public class SkillConfig
    {
        /// <summary>技能ID</summary>
        public uint skillId;
        
        /// <summary>技能名称</summary>
        public string skillName;
        
        /// <summary> 技能冷却时间 </summary>
        public float cooldown;
        
        /// <summary>当前技能释放条件</summary>
        public ConditionBase[] conditions;
    }
}