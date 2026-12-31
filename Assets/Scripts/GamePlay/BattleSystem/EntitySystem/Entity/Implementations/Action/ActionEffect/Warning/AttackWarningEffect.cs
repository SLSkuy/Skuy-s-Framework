using System;
using UnityEngine;

namespace GamePlay.BattleSystem.ActionEffects
{
    /// <summary>
    /// 地面预警共用的定位规则
    /// </summary>
    [Serializable]
    public abstract class AttackWarningEffect : ActionEffect
    {
        public enum Tracking
        {
            [InspectorName("开始即固定")] Fixed,
            [InspectorName("持续跟随")] Follow,
            [InspectorName("跟随后固定")] FollowThenLock
        }

        /// <summary>预警是否以目标为中心</summary>
        public bool atTarget;
        /// <summary>预警位置偏移</summary>
        public Vector3 localOffset;
        /// <summary>预警旋转偏移</summary>
        public float yawOffset;
        /// <summary>预警跟随类型</summary>
        public Tracking tracking;
        /// <summary>固定开始Tick</summary>
        public uint lockTick = 12;

        #region 属性
        public abstract Vector2 Size { get; }
        /// <summary>预警范围特效资源路径</summary>
        public abstract string VFXResLocation { get; }
        
        /// <summary>预警的显示是否需要目标</summary>
        public bool NeedsTarget => atTarget;
        
        /// <summary>获取当前范围跟随持续Tick时长</summary>
        public uint FollowTick => tracking switch
        {
            Tracking.Fixed => 0,
            Tracking.FollowThenLock => lockTick,
            _ => uint.MaxValue
        };
        #endregion

        /// <summary>
        /// 获取预警生成位置信息
        /// </summary>
        /// <param name="caster">施法位置</param>
        /// <param name="facing">施法朝向</param>
        /// <param name="target">施法目标位置</param>
        public Pose GetPose(Vector3 caster, Quaternion facing, Vector3 target)
        {
            Vector3 direction = target - caster;
            direction.y = 0f;   // 方向信息获取失败时直接使用当前朝向
            float yaw = direction.sqrMagnitude > float.Epsilon ? Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg : facing.eulerAngles.y;
            Quaternion rotation = Quaternion.Euler(0f, yaw + yawOffset, 0f);
            return new Pose((atTarget ? target : caster) + rotation * localOffset, rotation);
        }
    }
}
