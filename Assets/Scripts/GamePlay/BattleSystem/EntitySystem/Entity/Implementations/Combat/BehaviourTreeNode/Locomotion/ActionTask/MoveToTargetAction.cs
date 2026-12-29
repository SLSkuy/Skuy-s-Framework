using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;
using Tooltip = BehaviorDesigner.Runtime.Tasks.TooltipAttribute;


namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 将当前锁定目标的位置写入路径点并朝其移动，抵达停止距离后返回成功
    /// </summary>
    public class MoveToTargetAction : EnemyBaseActionNode
    {
        [Min(0f), Tooltip("停止移动的距离")] public float stoppingDistance = 2f;

        public override TaskStatus OnUpdate()
        {
            if (!Character.TryMoveToTarget(stoppingDistance, out bool arrived))
                return TaskStatus.Failure;

            return arrived ? TaskStatus.Success : TaskStatus.Running;
        }

        public override void OnEnd()
        {
            Character.StopMove();
        }
    }
}
