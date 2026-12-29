using System;
using BehaviorDesigner.Runtime.Tasks;
using GamePlay.BattleSystem.ActionEffects;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 范围攻击数据配置
    /// </summary>
    [Serializable]
    public class AttackEffect : ActionEffect
    {
        [Tooltip("单段攻击伤害数据")]
        public AttackData data;
    }
}