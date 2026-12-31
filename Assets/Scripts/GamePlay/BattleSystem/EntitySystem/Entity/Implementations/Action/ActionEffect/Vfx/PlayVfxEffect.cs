using System;
using UnityEngine;

namespace GamePlay.BattleSystem.ActionEffects
{
    /// <summary>
    /// 刀光预制体及其相对角色的初始变换
    /// </summary>
    [Serializable]
    public sealed class PlayVfxEffect : ActionEffect
    {
        /// <summary>特效资源路径</summary>
        public string VFXResLocation;
        public Vector3 localOffset;
        public Vector3 localEuler;
        [Min(0.001f)] public float scale = 1f;

        public Pose GetPose(Vector3 position, Quaternion rotation) =>
            new(position + rotation * localOffset, rotation * Quaternion.Euler(localEuler));
    }
}