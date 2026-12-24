using Opsive.BehaviorDesigner.Runtime.Tasks;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 判断当前锁定目标是否仍在追踪范围内
    /// </summary>
    public class IsTargetInTrackingRangeCondition : EnemyBaseConditionNode
    {
        private EnemyAttackModule _attack;

        public override void OnAwake()
        {
            _attack = Character.Get<EnemyAttackModule>();
        }
        
        public override TaskStatus OnUpdate()
        {
            return _attack.IsTargetInTrackingRange() ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
