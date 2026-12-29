using System;
using UnityEngine;

namespace Editor
{
    /// <summary>
    /// 以敌人水平朝向为基准的可重复站位。序号从零开始，零号始终位于起始方位
    /// </summary>
    [Serializable]
    internal struct SkillTargetLayout
    {
        internal enum Formation
        {
            Single,
            Fan,
            Ring,
            Column
        }

        public Formation formation;
        public int count;
        public float distance;
        public float angle;
        public float angleStep;
        public float spacing;

        internal int TargetCount => formation == Formation.Single ? 1 : count;

        internal string Validate(float enemyRadius, float playerRadius)
        {
            if (formation != Formation.Single && (count < 2 || count > 64)) return "多靶数量需在 2 到 64 之间。";
            if (!float.IsFinite(distance) || distance < enemyRadius + playerRadius || !float.IsFinite(angle))
                return $"距离至少为 {enemyRadius + playerRadius:g} m，请输入有效方位。";
            if (formation == Formation.Fan && (!float.IsFinite(angleStep) || angleStep <= 0 || angleStep * (count - 1) >= 360))
                return "扇形角间隔须大于零，展开总角度须小于 360°。";
            if (formation == Formation.Column && (!float.IsFinite(spacing) || spacing < playerRadius * 2))
                return $"纵队间距至少为 {playerRadius * 2:g} m。";
            if (formation == Formation.Fan || formation == Formation.Ring)
            {
                float step = formation == Formation.Ring ? 360f / count : Mathf.Min(angleStep, 360f - angleStep * (count - 1));
                if (distance * Mathf.Sin(step * Mathf.Deg2Rad * 0.5f) < playerRadius)
                    return "靶子会重叠，请增大半径、调整角间隔或减少数量。";
            }
            return null;
        }

        internal Vector3 Offset(int index, Vector3 forward)
        {
            float yaw = angle;
            float radius = distance;
            switch (formation)
            {
                case Formation.Fan:
                    // 中间、左一、右一、左二、右二……
                    yaw += (index % 2 == 0 ? index / 2 : -(index + 1) / 2) * angleStep;
                    break;
                case Formation.Ring:
                    yaw += index * 360f / count;
                    break;
                case Formation.Column:
                    radius += index * spacing;
                    break;
            }
            return Quaternion.AngleAxis(yaw, Vector3.up) * forward * radius;
        }
    }
}