using Opsive.BehaviorDesigner.Runtime.Tasks;
using UnityEngine;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 切换敌人当前的移动步态
    /// </summary>
    public class SetLocomotionStateAction : EnemyBaseActionNode
    {
        [Tooltip("目标移动步态")] public LocomotionState state = LocomotionState.WALK;

        public override TaskStatus OnUpdate()
        {
            return Character.SetLocomotionState(state) ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
