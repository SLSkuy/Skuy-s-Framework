using Opsive.BehaviorDesigner.Runtime.Tasks;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 判断当前锁定目标是否超出步行范围
    /// </summary>
    public class IsTargetBeyondWalkRangeCondition : EnemyBaseConditionNode
    {
        public override TaskStatus OnUpdate()
        {
            return Character.IsTargetBeyondWalkRange() ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
