using System;
using UnityEngine;

namespace GamePlay.BattleSystem.ActionEffects
{
    /// <summary>
    /// 技能动画效果
    /// </summary>
    [Serializable]
    public class AnimationEffect : ActionEffect
    {
        //// <summary> 动画播放层级 </summary>
        // public int layer;    // TODO: 暂不考虑动画播放层级
        
        /// <summary> 动画与根运动的起始采样 Tick </summary>
        public uint sampleOffset;
        
        /// <summary> 切入此动作的混合时长（秒） </summary>
        [Min(0f)]
        public float blendIn = GlobalConst.DEFAULT_BLEND_IN;

        /// <summary> 从此动作回到移动动画的混合时长（秒） </summary>
        [Min(0f)]
        public float blendOut = GlobalConst.DEFAULT_BLEND_OUT;
        
        /// <summary> 动画片段源文件 </summary>
        public AnimationClip clip;

        [Tooltip("启用后使用烘焙数据驱动角色位移")]
        public bool enableRootMotion;

        public BakedAnimMotionData motionData;

        [Tooltip("只应用 XZ 位移，Y 轴由重力驱动")]
        public bool ignoreY = true;

        public SkillLocomotionCollisionPolicy collisionPolicy;
    }
}
