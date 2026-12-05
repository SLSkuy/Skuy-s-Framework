using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体属性能力工具
    /// </summary>
    public static class AttributeUtils
    {
        /// <summary>
        /// 计算伤害结果，只负责计算期望伤害，不负责血量扣除逻辑
        /// </summary>
        public static DamageResult CalculateDamageResult(AttributeModule attacker, AttributeModule defender)
        {
            // TODO: 更新伤害结算公式
            float desiredDamage = 0;
            if (attacker.CurrentAtk > defender.CurrentDef && attacker.CurrentAtk != 0f)
            {
                // 攻击力大于防御力
                float percent = (attacker.CurrentAtk - defender.CurrentDef) / attacker.CurrentAtk;
                percent = Mathf.Clamp(percent, 0f, 0.5f);
                desiredDamage = attacker.CurrentAtk * (0.5f + percent);
            }
            else if (defender.CurrentDef != 0f)
            {
                float percent = 1 - (defender.CurrentDef - attacker.CurrentAtk) / defender.CurrentDef;
                desiredDamage = attacker.CurrentAtk * 0.05f * percent;
            }
            
            bool fatalDamage = false;
            float appliedDamage = desiredDamage;
            if (desiredDamage >= defender.CurrentHp)
            {
                appliedDamage = defender.CurrentHp;
                fatalDamage = true;    
            }
            
            MovementModule defenderMovement = defender.Character.Context.Get<MovementModule>();
            Vector3 toAttacker = attacker.transform.position - defender.transform.position;
            Vector3 defenderForward = Vector3.ProjectOnPlane(defenderMovement.Rotation * Vector3.forward, Vector3.up);
            DamageDir dir = Vector3.Dot(defenderForward, toAttacker) < 0f ? DamageDir.Back : DamageDir.Front;

            return new DamageResult
            {
                Attacker = attacker,
                Defender = defender,
                dir = dir,
                fatalDamage = fatalDamage,
                desiredDamage = desiredDamage,
                appliedDamage = appliedDamage,
            };
        }
    }
}
