using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;
using Tooltip = BehaviorDesigner.Runtime.Tasks.TooltipAttribute;


namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 判断当前锁定目标是否在指定水平距离内
    /// </summary>
    public class IsTargetWithinDistanceCondition : EnemyBaseConditionNode
    {
        [Min(0f), Tooltip("与锁定目标的最大水平距离（米）")] public float distance = 2f;

        public override TaskStatus OnUpdate()
        {
            if (!Character.IsTargetValid()) return TaskStatus.Failure;

            float distanceSquared = Character.GetTargetPlanarDistanceSquared();
            return distanceSquared <= distance * distance ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
