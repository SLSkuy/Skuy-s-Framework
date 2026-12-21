using System;
using System.Collections.Generic;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 单个实体的行为配置表
    /// </summary>
    [CreateAssetMenu(menuName = "GamePlay/ActionTable")]
    public class ActionTable : ScriptableObject
    {
#if UNITY_EDITOR
        [HideInInspector]
        public GameObject previewPrefab;
#endif

        [Header("技能表")]
        public SkillConfig[] skills = Array.Empty<SkillConfig>();
        [Header("动作表")]
        public ActionConfig[] actions = Array.Empty<ActionConfig>();

        /// <summary>
        /// 获取所有实体行为
        /// </summary>
        public IEnumerable<ActionConfig> GetActions()
        {
            foreach (ActionConfig action in actions)
            {
                if (action) yield return action;
            }

            foreach (SkillConfig skill in skills)
            {
                if (skill) yield return skill;
            }
        }
    }
}
