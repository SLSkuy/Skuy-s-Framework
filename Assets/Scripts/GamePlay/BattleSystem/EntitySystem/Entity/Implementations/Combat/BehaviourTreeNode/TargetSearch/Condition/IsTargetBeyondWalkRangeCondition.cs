using Opsive.BehaviorDesigner.Runtime.Tasks;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 判断当前锁定目标是否超出步行范围
    /// </summary>
    public class IsTargetBeyondWalkRangeCondition : EnemyBaseConditionNode
    {
        private EnemyAttackModule _attack;

        public override void OnAwake()
        {
            _attack = Character.Get<EnemyAttackModule>();
        }

        public override TaskStatus OnUpdate()
        {
            return _attack.IsTargetBeyondWalkRange() ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
