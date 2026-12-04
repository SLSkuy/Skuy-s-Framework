using System;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    [Serializable]
    public class WeaponAnchorSweepSkillEffect : SkillEffect
    {
        /// <summary>武器根节点局部坐标，沿武器依次排列</summary>
        public Vector3[] samplePoints = Array.Empty<Vector3>();
    }
}