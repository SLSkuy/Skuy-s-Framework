using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;
using Tooltip = BehaviorDesigner.Runtime.Tasks.TooltipAttribute;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 转向当前锁定目标直至模型面向目标
    /// </summary>
    public class FaceTargetAction : EnemyBaseActionNode
    {
        [Range(0f, 180f), Tooltip("允许的水平夹角")] public float facingTolerance = 5f;
        
        public override TaskStatus OnUpdate()
        {
            if (!Character.IsTargetValid()) return TaskStatus.Failure;
            if (Character.IsFacingTarget(facingTolerance)) return TaskStatus.Success;

            Character.FaceTarget();
            return TaskStatus.Running;
        }
    }
}
