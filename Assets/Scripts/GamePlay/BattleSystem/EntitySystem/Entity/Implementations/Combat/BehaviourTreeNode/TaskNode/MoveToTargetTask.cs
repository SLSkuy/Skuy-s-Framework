using UnityEngine;
using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 追击到停止距离，任务中断时清除移动输入
    /// </summary>
    public sealed class MoveToTargetTask : ActionNode
    {
        [Min(0.1f), Tooltip("追击停止距离")] public float stoppingDistance = 2f;

        private EnemyAttackModule _enemy;

        public override void OnAwake()
        {
            _enemy = GetComponent<EnemyAttackModule>();
        }

        public override TaskStatus OnUpdate()
        {
            if (!_enemy.TryMoveToTarget(stoppingDistance, out bool arrived)) return TaskStatus.Failure;
            return arrived ? TaskStatus.Success : TaskStatus.Running;
        }

        public override void OnEnd()
        {
            if (_enemy.HasTarget) _enemy.StopMove();
        }
    }
}