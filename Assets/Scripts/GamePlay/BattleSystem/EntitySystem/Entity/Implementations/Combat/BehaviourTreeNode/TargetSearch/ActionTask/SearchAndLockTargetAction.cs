using Opsive.BehaviorDesigner.Runtime.Tasks;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 搜索最近的有效目标并更新敌人锁定模块中的目标任务节点
    /// </summary>
    public class SearchAndLockTargetAction : EnemyBaseActionNode
    {
        private EnemyLockModule _lock;
        
        public override void OnAwake()
        {
            _lock = (EnemyLockModule)Context.Get<SearchTargetModule>();
        }
        
        public override TaskStatus OnUpdate()
        {
            return _lock.FindAndLockTarget() ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
