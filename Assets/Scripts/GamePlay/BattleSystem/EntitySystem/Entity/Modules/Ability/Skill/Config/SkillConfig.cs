using System;
using GamePlay.BattleSystem.Abilities;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 通用技能配置，静态存在，加载后只读
    /// </summary>
    public class SkillConfig : ScriptableObject
    {
        /// <summary> 技能ID </summary>
        [HideInInspector] public uint skillId;
        
        /// <summary> 技能名称 </summary>
        [HideInInspector] public string skillName;
        
        /// <summary> 技能冷却时间 </summary>
        public float cooldown;
        
        //// <summary> 技能花费 </summary>
        // public float cost;
        
        /// <summary> 持续时间 </summary>
        public uint durationTicks;

        /// <summary> 施法方向来源 </summary>
        public CastDirectionSource castDirectionSource;
        
        /// <summary> 控制命令响应策略 </summary>
        public ControlPolicy controlPolicy;
        
        /// <summary> 技能中断规则 </summary>
        public SkillInterruptRule[] interruptRules = Array.Empty<SkillInterruptRule>();
        
        /// <summary> 释放条件，必须全部满足；空数组表示无额外条件 </summary>
        [SerializeReference] public ConditionBase[] castConditions = Array.Empty<ConditionBase>();

        /// <summary> 技能效果 </summary>
        [SerializeReference] public SkillEffect[] effects = Array.Empty<SkillEffect>();
    }
}
