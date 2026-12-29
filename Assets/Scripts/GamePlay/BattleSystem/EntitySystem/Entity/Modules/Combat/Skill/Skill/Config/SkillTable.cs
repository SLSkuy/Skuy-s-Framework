using System;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 存储实体可以释放的技能配置
    /// </summary>
    [CreateAssetMenu(fileName = "SkillTable", menuName = "GamePlay/SkillTable")]
    public class SkillTable : ScriptableObject
    {
        public SkillConfig[] skills = Array.Empty<SkillConfig>();
    }
}
