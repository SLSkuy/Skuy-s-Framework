using UnityEngine;
using Utils;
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
            if (!_enemy.IsTargetValid()) return TaskStatus.Failure;

            float distanceSquared = MathUtils.PlanarDistanceSquared(_enemy.Character.transform.position,
                _enemy.CurrentTarget.transform.position);
            if (distanceSquared <= stoppingDistance * stoppingDistance) return TaskStatus.Success;

            _enemy.MoveToTarget();
            return TaskStatus.Running;
        }

        public override void OnEnd()
        {
            if (_enemy.HasTarget) _enemy.StopMove();
        }
    }
}