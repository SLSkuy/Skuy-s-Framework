using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Conditionals;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 受击时中断低优先级行为
    /// </summary>
    public sealed class IsInReaction : ConditionalNode
    {
        private EnemyAttackModule _enemy;

        public override void OnAwake()
        {
            _enemy = GetComponent<EnemyAttackModule>();
        }

        public override TaskStatus OnUpdate()
        {
            return _enemy.IsInReaction() ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
