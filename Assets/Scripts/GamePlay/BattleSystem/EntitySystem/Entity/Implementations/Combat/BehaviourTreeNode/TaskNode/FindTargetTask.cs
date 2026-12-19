using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 搜索最近的有效玩家
    /// </summary>
    public sealed class FindTargetTask : ActionNode
    {
        private EnemyAttackModule _enemy;

        public override void OnAwake()
        {
            _enemy = GetComponent<EnemyAttackModule>();
        }

        public override TaskStatus OnUpdate()
        {
            _enemy.FindTarget();
            return _enemy.CurrentTarget ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}