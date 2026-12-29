using System;
using UnityEngine;

namespace GamePlay.BattleSystem.ActionEffects
{
    [Serializable]
    public class WeaponAnchorSweepEffect : AttackEffect
    {
        /// <summary>以武器挂点为原点和朝向的米制偏移，沿武器依次排列</summary>
        public Vector3[] samplePoints = Array.Empty<Vector3>();
    }
}
