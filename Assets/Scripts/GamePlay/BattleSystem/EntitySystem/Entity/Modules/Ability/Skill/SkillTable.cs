using System;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 单个实体的技能配置表
    /// </summary>
    [CreateAssetMenu(menuName = "GamePlay/SkillTable")]
    public class SkillTable : ScriptableObject
    {
#if UNITY_EDITOR
        [HideInInspector]
        public GameObject previewPrefab;
#endif

        public SkillConfig[] skills = Array.Empty<SkillConfig>();
    }
}
