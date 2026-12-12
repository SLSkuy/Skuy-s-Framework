using System.Text;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体造成伤害结果
    /// </summary>
    public struct AttackResult
    {
        public AttributeModule Attacker;
        public AttributeModule Defender;

        /// <summary>伤害方位</summary>
        public DamageOrientation damageOrientation;

        /// <summary>伤害结果</summary>
        public DamageResult damageResult;

        #region 属性
        /// <summary>是否为致命伤害</summary>
        public bool FatalDamage => damageResult.fatalDamage;
        /// <summary>期望造成伤害</summary>
        public float DesiredDamage => damageResult.desiredDamage;
        /// <summary>实际应造成伤害</summary>
        public float AppliedDamage => damageResult.appliedDamage;
        #endregion
        
#if UNITY_EDITOR
        public override string ToString()
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("===== 伤害结算结果 =====");
            builder.AppendLine($"攻击者: {Attacker.name}");
            builder.AppendLine($"受击者: {Defender.name}");
            builder.AppendLine($"受击方位: {damageOrientation.dir} ({damageOrientation.angle:F1}°)");
            builder.AppendLine($"致命一击: {damageResult.fatalDamage}");
            builder.AppendLine($"期望伤害: {damageResult.desiredDamage}");
            builder.AppendLine($"可结算伤害: {damageResult.appliedDamage}");
            builder.AppendLine($"受击者期望剩余血量: {Mathf.Clamp(Defender.CurrentHp - damageResult.appliedDamage, 0, Defender.CurrentHp)}");
            builder.AppendLine("===== 伤害结算结果 =====");
            return builder.ToString();
        }
#endif
    }
}