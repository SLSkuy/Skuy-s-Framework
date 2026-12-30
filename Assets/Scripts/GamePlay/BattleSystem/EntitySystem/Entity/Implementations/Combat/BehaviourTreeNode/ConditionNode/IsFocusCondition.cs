using BehaviorDesigner.Runtime.Tasks;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 判断敌人是否处于聚焦移动模式
    /// </summary>
    public class IsFocusCondition : EnemyBaseConditionNode
    {
        public override TaskStatus OnUpdate()
        {
            return Character.IsFocus() ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
