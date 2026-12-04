using System;
using Framework;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 控制命令条件
    /// </summary>
    [Serializable]
    public class ControlCommandTransitionCondition : TransitionConditionBase
    {
        [Tooltip("匹配的输入标志，None表示不需要匹配输入标志（状态匹配跳过匹配）")]
        public InputCommandFlag inputFlag;
        [Tooltip("匹配的输入标志状态，None表示不需要匹配输入状态")]
        public InputCommandState inputState;
    }
}