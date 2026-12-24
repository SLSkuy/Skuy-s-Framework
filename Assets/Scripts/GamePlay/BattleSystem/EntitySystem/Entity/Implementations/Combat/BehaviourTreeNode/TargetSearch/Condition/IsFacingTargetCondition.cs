using Opsive.BehaviorDesigner.Runtime.Tasks;
using UnityEngine;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 判断当前锁定目标是否位于水平朝向的允许夹角内
    /// </summary>
    public class IsFacingTargetCondition : EnemyBaseConditionNode
    {
        [Range(0f, 180f), Tooltip("允许的水平夹角")] public float facingTolerance = 5f;

        private EnemyAttackModule _attack;

        public override void OnAwake()
        {
            _attack = Character.Get<EnemyAttackModule>();
        }

        public override TaskStatus OnUpdate()
        {
            return _attack.IsFacingTarget(facingTolerance) ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
