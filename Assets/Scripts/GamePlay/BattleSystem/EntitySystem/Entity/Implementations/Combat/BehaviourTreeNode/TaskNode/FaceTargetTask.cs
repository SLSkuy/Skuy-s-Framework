using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 提交旋转请求，等待模型实际朝向目标
    /// </summary>
    public sealed class FaceTargetTask : ActionNode
    {
        private EnemyAttackModule _enemy;

        public override void OnAwake()
        {
            _enemy = GetComponent<EnemyAttackModule>();
        }

        public override TaskStatus OnUpdate()
        {
            if (!_enemy.IsTargetValid()) return TaskStatus.Failure;
            if (_enemy.IsFacingTarget()) return TaskStatus.Success;

            _enemy.FaceTarget();
            return TaskStatus.Running;
        }
    }
}