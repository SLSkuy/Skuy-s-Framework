using System;

namespace GamePlay.BattleSystem.ActionEffects
{
    /// <summary>
    /// 固定速度位移技能效果
    /// </summary>
    [Serializable]
    public sealed class MoveEffect : ActionEffect
    {
        /// <summary>位移速度</summary>
        public float speed;
        
        /// <summary>技能碰撞策略</summary>
        public SkillLocomotionCollisionPolicy collisionPolicy;
    }
}