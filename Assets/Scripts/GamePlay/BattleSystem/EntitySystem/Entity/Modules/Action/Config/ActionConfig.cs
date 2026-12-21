using System;
using GamePlay.BattleSystem.ActionEffects;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体动作定义，释放进度和目标由每次执行独立保存
    /// </summary>
    [CreateAssetMenu(menuName = "GamePlay/ActionConfig")]
    public class ActionConfig : ScriptableObject
    {
        /// <summary>行为ID</summary>
        public uint actionId;

        /// <summary>行为名称</summary>
        public string actionName;

        /// <summary> 持续时间 </summary>
        public uint durationTicks;

        /// <summary> 施法方向来源 </summary>
        public CastDirectionSource castDirectionSource;

        /// <summary> 控制命令响应策略 </summary>
        public ControlPolicy controlPolicy;

        /// <summary> 动作中断规则 </summary>
        public ActionInterruptRule[] interruptRules = Array.Empty<ActionInterruptRule>();

        /// <summary> 动作效果 </summary>
        [SerializeReference] public ActionEffect[] effects = Array.Empty<ActionEffect>();
        
        /// <summary>释放条件，必须全部满足；空数组表示无额外条件 </summary>
        [SerializeReference] public ConditionBase[] castConditions = Array.Empty<ConditionBase>();
    }
}