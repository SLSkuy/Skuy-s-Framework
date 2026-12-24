using Opsive.BehaviorDesigner.Runtime.Tasks;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 判断当前锁定目标是否仍在追踪范围内
    /// </summary>
    public class IsTargetInTrackingRangeCondition : EnemyBaseConditionNode
    {
        public override TaskStatus OnUpdate()
        {
            return Character.IsTargetInTrackingRange() ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
