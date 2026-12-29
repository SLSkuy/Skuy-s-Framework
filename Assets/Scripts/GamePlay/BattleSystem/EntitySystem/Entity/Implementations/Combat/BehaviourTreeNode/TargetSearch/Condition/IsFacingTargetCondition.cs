using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;
using Tooltip = BehaviorDesigner.Runtime.Tasks.TooltipAttribute;


namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 判断当前锁定目标是否位于水平朝向的允许夹角内
    /// </summary>
    public class IsFacingTargetCondition : EnemyBaseConditionNode
    {
        [Range(0f, 180f), Tooltip("允许的水平夹角")] public float facingTolerance = 5f;
        
        public override TaskStatus OnUpdate()
        {
            return Character.IsFacingTarget(facingTolerance) ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
