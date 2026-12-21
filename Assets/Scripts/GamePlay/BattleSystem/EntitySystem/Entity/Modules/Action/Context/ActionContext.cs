using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 角色动作启动时的目标及起始快照
    /// </summary>
    public readonly struct ActionContext
    {
        #region 属性
        public uint ActionId { get; }
        public uint ExecutionId { get; }
        
        public ActionType Type { get; }
        
        public EntityCharacter Owner { get; }
        /// <summary>施法位置</summary>
        public Vector3 Origin { get; }
        /// <summary>释放朝向</summary>
        public Vector3 Direction { get; }
        
        public EntityCharacter Target { get; }
        public Vector3? TargetPosition { get; }
        #endregion

        public ActionContext(uint actionId, uint executionId, EntityCharacter owner, in ActionRequest request, Vector3 direction)
        {
            ActionId = actionId;
            ExecutionId = executionId;
            Type = request.Type;
            Owner = owner;
            Origin = owner.transform.position;
            Direction = direction;
            Target = request.Target;
            TargetPosition = request.Position;
        }
    }
}
