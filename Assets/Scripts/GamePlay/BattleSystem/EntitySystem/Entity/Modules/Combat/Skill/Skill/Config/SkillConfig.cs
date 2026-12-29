using System;
using BehaviorDesigner.Runtime;
using GamePlay.BattleSystem.Skills;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 通用技能配置
    /// </summary>
    [Serializable]
    public class SkillConfig
    {
        /// <summary>技能ID</summary>
        public uint skillId;
        
        /// <summary>技能名称</summary>
        public string skillName;
        
        /// <summary> 技能冷却时间 </summary>
        public float cooldown;
        
        /// <summary>当前技能释放条件</summary>
        [SerializeReference] public ConditionBase[] conditions = Array.Empty<ConditionBase>();

        /// <summary>释放该技能时加载的行为树资源</summary>
        public ExternalBehavior behaviorTree;
    }
}
