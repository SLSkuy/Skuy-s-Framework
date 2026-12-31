using System;
using UnityEngine;

namespace GamePlay.BattleSystem.ActionEffects
{
    [Serializable]
    public sealed class CircleWarningEffect : AttackWarningEffect
    {
        [Min(0)] public float radius = 2f;

        #region 属性
        public override Vector2 Size => Vector2.one * (radius * 2f);
        public override string VFXResLocation => "CircleWarning";
        #endregion
    }
}
