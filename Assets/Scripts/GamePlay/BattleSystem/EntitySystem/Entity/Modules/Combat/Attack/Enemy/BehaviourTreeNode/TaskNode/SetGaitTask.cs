using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions;
using UnityEngine;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>设置移动步态，停止时重置，自动追击按距离重新决定步态。</summary>
    public sealed class SetGaitTask : ActionNode
    {
        [Tooltip("移动步态")] public EnemyGait gait;

        private EnemyAttackModule _enemy;

        public override void OnAwake()
        {
            _enemy = GetComponent<EnemyAttackModule>();
        }

        public override TaskStatus OnUpdate()
        {
            _enemy.Context.DesiredGait = gait;
            return TaskStatus.Success;
        }
    }
}
