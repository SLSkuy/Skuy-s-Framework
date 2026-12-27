using System;

namespace GamePlay.BattleSystem.ActionEffects
{
    /// <summary>
    /// 攻击吸附技能效果
    /// </summary>
    [Serializable]
    public class AttackAdsorptionEffect : ActionEffect
    {
        public bool enableDistance = true;
        public bool enableRotation = true;
        public bool rotateOnlyOnStart;
    }
}
