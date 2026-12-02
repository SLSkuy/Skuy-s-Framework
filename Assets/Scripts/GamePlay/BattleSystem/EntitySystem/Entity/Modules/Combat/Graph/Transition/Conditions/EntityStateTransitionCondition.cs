using System;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    [Serializable]
    public sealed class EntityStateTransitionCondition : ITransitionCondition
    {
        [Tooltip("要求匹配的移动状态。None 表示不限制移动状态。")]
        public EntityLocomotionState allowedStates;
        [Tooltip("要求匹配的移动模式。None 表示不限制移动模式。")]
        public EntityMovementMode allowedMode;
    }
}
