using System;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 根运动移动技能效果
    /// </summary>
    [Serializable]
    public class RootMotionSkillEffect : SkillEffect
    {
        /// <summary>根运动烘焙数据</summary>
        public BakedAnimMotionData motionData;

        /// <summary>忽略动画的 Y 轴根运动，垂直方向由重力驱动</summary>
        public bool ignoreY = true;
        
        /// <summary>根运动起始采样位置（烘焙 Tick）</summary>
        public uint sampleOffset;

        /// <summary>技能碰撞策略</summary>
        public SkillLocomotionCollisionPolicy collisionPolicy;
    }
}
