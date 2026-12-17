using System;
using System.Collections.Generic;
using UnityEngine;
using Utils;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 战斗系统工具函数
    /// </summary>
    public static class BattleSystemUtils
    {
        // ========== Tick轨道 ==========
        // ========== Tick轨道 ==========
        // ========== Tick轨道 ==========

        /// <summary>
        /// 时间转换为Tick
        /// </summary>
        public static uint SecondsToTicks(this double seconds, int tickRate)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0 || tickRate <= 0) 
                throw new ArgumentOutOfRangeException(nameof(seconds), "时间须有限且非负，频率须为正。");
            return checked((uint)Math.Round(seconds * tickRate, MidpointRounding.AwayFromZero));
        }

        /// <summary>
        /// Tick转换为时间
        /// </summary>
        public static float TicksToSeconds(this uint ticks, int tickRate)
        {
            if (tickRate <= 0) throw new ArgumentOutOfRangeException(nameof(ticks), "Tick时间需有限且非负，需为正");
            return (float)ticks / tickRate;
        }

        /// <summary>
        /// 范围时间转换为Tick
        /// </summary>
        public static uint DurationToTicks(double start, double end, int tickRate)
        {
            if(double.IsNaN(start) || double.IsNaN(end) || double.IsInfinity(start) 
               || double.IsInfinity(end) || end < start) throw new ArgumentOutOfRangeException();
            uint ticks = checked(end.SecondsToTicks(tickRate) - start.SecondsToTicks(tickRate));
            if(end -  start > 0 && ticks == 0) throw new ArgumentException("正时长量化后不足一个 Tick");
            return ticks;
        }
        
        // ========== Tick轨道 ==========
        // ========== Tick轨道 ==========
        // ========== Tick轨道 ==========
        
        // ========== 伤害结算 ==========
        // ========== 伤害结算 ==========
        // ========== 伤害结算 ==========
        
        /// <summary>
        /// 计算伤害结果，只负责计算期望伤害，不负责血量扣除逻辑
        /// </summary>
        public static AttackResult CalculateAttackResult(AttributeModule attacker, AttributeModule defender)
        {
            return new AttackResult
            {
                Attacker = attacker,
                Defender = defender,
                damageResult = CalculateDamageResult(attacker, defender),
                damageOrientation = CalculateDamageOrientation(attacker, defender),
            };
        }

        /// <summary>
        /// 计算单次伤害结果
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

            return new DamageResult
            {
                fatalDamage = fatalDamage,
                appliedDamage = appliedDamage,
                desiredDamage = desiredDamage,
            };
        }
        
        /// <summary>
        /// 计算攻击者相对受击者朝向的水平角度，按每 90 度划分受击方向
        /// </summary>
        public static DamageOrientation CalculateDamageOrientation(AttributeModule attacker, AttributeModule defender)
        {
            MovementModule defenderMovement = defender.Character.Context.Get<MovementModule>();
            Vector3 toAttacker = attacker.transform.position - defender.transform.position;
            Vector3 defenderForward = Vector3.ProjectOnPlane(defenderMovement.Rotation * Vector3.forward, Vector3.up);
            Vector3 horizontal = Vector3.ProjectOnPlane(toAttacker, Vector3.up);
            float angle = Vector3.SignedAngle(defenderForward, horizontal, Vector3.up);
            float absAngle = Mathf.Abs(angle);
            DamageDir dir;
            if (absAngle <= 45f)
                dir = DamageDir.Front;
            else if (absAngle >= 135f)
                dir = DamageDir.Back;
            else
                dir = angle < 0f ? DamageDir.Left : DamageDir.Right;

            return new DamageOrientation { dir = dir, angle = angle };
        }
        
        // ========== 伤害结算 ==========
        // ========== 伤害结算 ==========
        // ========== 伤害结算 ==========
        
        // ========== 目标搜索 ==========
        // ========== 目标搜索 ==========
        // ========== 目标搜索 ==========
        
        /// <summary>
        /// 排除自身、已回收及死亡的角色
        /// </summary>
        public static bool IsTargetValid(EntityCharacter self, EntityCharacter target)
        {
            return target && target != self && target.IsInitialized && !target.Context.Get<AttributeModule>().IsDeath;
        }
        
        /// <summary>
        /// 在搜索半径内选择最近的有效玩家，等距时优先实体 ID 较小的玩家
        /// </summary>
        public static PlayerCharacter FindNearestPlayer(EntityCharacter self, IEnumerable<SimulationPlayer> players, float range)
        {
            Vector3 origin = self.transform.position;
            float bestDistanceSquared = range * range;
            PlayerCharacter nearest = null;
            foreach (SimulationPlayer player in players)
            {
                if (!IsTargetValid(self, player.Character)) continue;

                float distanceSquared = MathUtils.PlanarDistanceSquared(origin, player.Character.transform.position);
                if (distanceSquared > bestDistanceSquared) continue;    // 距离更大，跳过
                
                if (Mathf.Approximately(distanceSquared, bestDistanceSquared) && nearest != null) continue;

                nearest = player.Character;
                bestDistanceSquared = distanceSquared;
            }

            return nearest;
        }
        
        // ========== 目标搜索 ==========
        // ========== 目标搜索 ==========
        // ========== 目标搜索 ==========
    }
}