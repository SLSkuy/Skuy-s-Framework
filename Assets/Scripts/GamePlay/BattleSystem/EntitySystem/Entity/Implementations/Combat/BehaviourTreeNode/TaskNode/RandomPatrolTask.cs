using UnityEngine;
using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 敌人随机巡逻任务节点，每次随机计算一个巡逻范围内的落点
    /// </summary>
    public sealed class RandomPatrolTask : ActionNode
    {
        [Tooltip("巡逻圆心相对出生点的偏移（X、Z）")] public Vector2 offset;
        [Tooltip("巡逻半径")][Min(0f)] public float patrolRadius;
        [Min(0.1f), Tooltip("巡逻停止距离")] public float stoppingDistance = 0.1f;

        private EnemyAttackModule _enemy;
        private Vector3 _target;

        public override void OnAwake()
        {
            _enemy = GetComponent<EnemyAttackModule>();
        }

        public override void OnStart()
        {
            Vector2 point = offset + Random.insideUnitCircle * patrolRadius;
            _target = _enemy.SpawnPosition + new Vector3(point.x, 0f, point.y);
        }

        public override TaskStatus OnUpdate()
        {
            if (!_enemy.TryMoveToPosition(_target, stoppingDistance, out bool arrived)) return TaskStatus.Failure;
            return arrived ? TaskStatus.Success : TaskStatus.Running;
        }

        public override void OnEnd()
        {
            if (_enemy.HasTarget) _enemy.StopMove();
        }
    }
}
