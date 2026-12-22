using System;

namespace GamePlay.BattleSystem.ActionEffects
{
    /// <summary>
    /// 垂直瞬时速度技能效果
    /// </summary>
    [Serializable]
    public class VerticalVelocityEffect : ActionEffect
    {
        public override bool IsInstant => true;

        public float Speed;
    }
}