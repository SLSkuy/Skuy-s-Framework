using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 通用技能配置，静态存在，加载后只读
    /// 派生自ActionConfig，添加技能特有属性
    /// </summary>
    public class SkillConfig : ActionConfig
    {
        /// <summary> 技能冷却时间 </summary>
        public float cooldown;
        
        [Header("施法目标")]
        public SkillTargetType targetType;

        #region 属性
        /// <summary>技能ID（复用行为ID）</summary>
        public uint SkillId => actionId;
        /// <summary>技能名称（复用行为名称）</summary>
        public string SkillName => actionName;
        #endregion
    }
}