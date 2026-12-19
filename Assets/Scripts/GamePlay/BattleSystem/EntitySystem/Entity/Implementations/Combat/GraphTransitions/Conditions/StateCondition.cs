using System;
using UnityEngine;

namespace GamePlay.BattleSystem.GraphTransitions
{
    [Serializable]
    public class StateCondition : ConditionBase
    {
        [Tooltip("要求匹配的移动状态。None 表示不限制移动状态。")]
        public LocomotionState allowedStates;
        [Tooltip("要求匹配的移动模式。None 表示不限制移动模式。")]
        public MovementMode allowedMode;
    }
}
