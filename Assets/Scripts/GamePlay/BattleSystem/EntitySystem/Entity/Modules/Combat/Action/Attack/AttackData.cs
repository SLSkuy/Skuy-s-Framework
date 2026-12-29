using System;
using BehaviorDesigner.Runtime.Tasks;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 单次攻击配置数据结构，记录某一次攻击的伤害倍率/集中效果等数据
    /// </summary>
    [Serializable]
    public struct AttackData
    {
        [Tooltip("基础倍率")]
        public float rate;
        
        // TODO: 考虑如何结算击退/击飞效果
    }
}