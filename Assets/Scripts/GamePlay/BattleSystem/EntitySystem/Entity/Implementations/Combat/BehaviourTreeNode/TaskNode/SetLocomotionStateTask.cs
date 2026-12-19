using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions;
using UnityEngine;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 切换移动状态，待机时停止移动
    /// </summary>
    public sealed class SetLocomotionStateTask : ActionNode
    {
        [Tooltip("目标移动状态")] public LocomotionState state = LocomotionState.WALK;

        private EnemyAttackModule _enemy;

        public override void OnAwake()
        {
            _enemy = GetComponent<EnemyAttackModule>();
        }

        public override TaskStatus OnUpdate()
        {
            return _enemy.SetLocomotionState(state) ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
