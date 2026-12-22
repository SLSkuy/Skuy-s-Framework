using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 玩家或敌人提供的施法意图，地点和方向允许由外部指定
    /// </summary>
    public readonly struct SkillCastRequest
    {
        #region 属性
        public uint SkillId { get; }
        public ActionInterruptReason Reason { get; }
        
        /// <summary>施法目标</summary>
        public EntityCharacter Target { get; }
        /// <summary>施法目标位置</summary>
        public Vector3? Position { get; }
        /// <summary>释放朝向</summary>
        public Vector3? Direction { get; }
        #endregion

        public SkillCastRequest(uint skillId, EntityCharacter target = null, Vector3? position = null,
            Vector3? direction = null, ActionInterruptReason reason = ActionInterruptReason.Skill)
        {
            SkillId = skillId;
            Target = target;
            Position = position;
            Direction = direction;
            Reason = reason;
        }
    }
}