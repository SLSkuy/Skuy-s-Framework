using System.Text;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体造成伤害结果
    /// </summary>
    public struct DamageResult
    {
        public AttributeModule Attacker;
        public AttributeModule Defender;

        /// <summary>受击者受击方向</summary>
        public DamageDir dir;

        /// <summary>是否为致命伤害</summary>
        public bool fatalDamage;
        /// <summary>期望伤害</summary>
        public float desiredDamage;
        /// <summary>实际可结算伤害</summary>
        public float appliedDamage;
        
#if UNITY_EDITOR
        public override string ToString()
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("===== 伤害结算结果 =====");
            builder.AppendLine($"攻击者: {Attacker.name}");
            builder.AppendLine($"受击者: {Defender.name}");
            builder.AppendLine($"致命一击: {fatalDamage}");
            builder.AppendLine($"期望伤害: {desiredDamage}");
            builder.AppendLine($"可结算伤害: {appliedDamage}");
            builder.AppendLine($"受击者期望剩余血量: {Mathf.Clamp(Defender.CurrentHp - appliedDamage, 0, Defender.CurrentHp)}");
            builder.AppendLine("===== 伤害结算结果 =====");
            return builder.ToString();
        }
#endif
    }
}