using System;
using UnityEngine;

namespace GamePlay.BattleSystem.ActionEffects
{
    [Serializable]
    public sealed class RectangleWarningEffect : AttackWarningEffect
    {
        [Min(0)] public float width = 2f;
        [Min(0)] public float length = 5f;

        #region 属性
        public override Vector2 Size => new(width, length);
        public override string VFXResLocation => "RectangleWarning";
        #endregion
    }
}
