using BehaviorDesigner.Runtime.Tasks;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 设置敌人聚焦移动状态
    /// </summary>
    public class SetFocusAction : EnemyBaseActionNode
    {
        [Tooltip("是否启用聚焦移动")] public bool focus = true;

        public override TaskStatus OnUpdate()
        {
            Character.SetFocus(focus);
            return TaskStatus.Success;
        }
    }
}
