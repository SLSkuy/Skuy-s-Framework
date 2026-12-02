using System;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 当前移动状态或移动模式命中任一排除项时禁止释放
    /// </summary>
    [Serializable]
    public sealed class EntityStateCastCondition : ICastCondition
    {
        [Tooltip("命中任一移动状态时禁止释放。空列表表示不限制移动状态。")]
        public EntityLocomotionState[] exclusiveStates = Array.Empty<EntityLocomotionState>();
        [Tooltip("命中任一移动模式时禁止释放。空列表表示不限制移动模式。")]
        public EntityMovementMode[] exclusiveModes = Array.Empty<EntityMovementMode>();
    }
}
