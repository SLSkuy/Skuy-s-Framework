using Opsive.BehaviorDesigner.Runtime.Tasks;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 判断当前锁定目标是否仍然有效
    /// </summary>
    public class IsTargetValidCondition : EnemyBaseConditionNode
    {
        public override TaskStatus OnUpdate()
        {
            return BattleSystemUtils.IsTargetValid(Character, Context.LockTarget) ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
