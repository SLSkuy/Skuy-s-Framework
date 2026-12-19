using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 清除主动移动输入，等待受击反应结束后重新决策
    /// </summary>
    public sealed class WaitReactionEndTask : ActionNode
    {
        private EnemyAttackModule _enemy;

        public override void OnAwake()
        {
            _enemy = GetComponent<EnemyAttackModule>();
        }

        public override void OnStart()
        {
            _enemy.StopMove();
        }

        public override TaskStatus OnUpdate()
        {
            return _enemy.IsInReaction() ? TaskStatus.Running : TaskStatus.Success;
        }
    }
}
