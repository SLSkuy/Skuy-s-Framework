using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 已选定动作和目标的执行请求
    /// </summary>
    public readonly struct ActionRequest
    {
        #region 属性
        public uint ActionId { get; }
        public ActionType Type { get; }
        public ActionInterruptReason Reason { get; }
        
        /// <summary>施法目标</summary>
        public EntityCharacter Target { get; }
        /// <summary>施法目标位置</summary>
        public Vector3? Position { get; }
        /// <summary>释放朝向</summary>
        public Vector3? Direction { get; }
        #endregion

        public ActionRequest(uint actionId, ActionType type, ActionInterruptReason reason,
            EntityCharacter target = null, Vector3? position = null, Vector3? direction = null)
        {
            ActionId = actionId;
            Type = type;
            Reason = reason;
            Target = target;
            Position = position ?? (target ? target.transform.position : null);
            Direction = direction;
        }
    }
}
