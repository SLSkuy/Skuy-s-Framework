using System.Text;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 伤害结果
    /// </summary>
    public struct DamageResult
    {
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
            builder.AppendLine($"致命一击: {fatalDamage}");
            builder.AppendLine($"期望伤害: {desiredDamage}");
            builder.AppendLine($"可结算伤害: {appliedDamage}");
            return builder.ToString();
        }
#endif
    }
}