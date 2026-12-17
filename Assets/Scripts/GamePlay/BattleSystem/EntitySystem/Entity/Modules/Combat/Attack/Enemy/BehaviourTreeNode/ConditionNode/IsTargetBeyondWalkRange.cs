using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Conditionals;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 有效目标是否超出步行范围
    /// </summary>
    public sealed class IsTargetBeyondWalkRange : ConditionalNode
    {
        private EnemyAttackModule _enemy;

        public override void OnAwake()
        {
            _enemy = GetComponent<EnemyAttackModule>();
        }

        public override TaskStatus OnUpdate()
        {
            return _enemy.IsTargetBeyondWalkRange() ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
