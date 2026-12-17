using System;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    [Serializable]
    public class EnemyAttackConfig : AttackConfig
    {
        [Min(0f), Tooltip("近距离步行范围，超出后跑步追击")] public float walkRange = 4f;
        [Min(0f), Tooltip("脱战距离，实际值不小于搜索范围")] public float loseTargetRange = 12f;
    }
}
