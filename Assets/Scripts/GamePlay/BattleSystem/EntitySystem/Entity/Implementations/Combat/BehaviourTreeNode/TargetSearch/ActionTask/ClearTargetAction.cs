using Opsive.BehaviorDesigner.Runtime.Tasks;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 清理当前选中的目标
    /// </summary>
    public class ClearTargetAction : EnemyBaseActionNode
    {
        public override TaskStatus OnUpdate()
        {
            // 清理前有锁定目标范围True，否则范围False
            return Character.ClearTarget() ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}