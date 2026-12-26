using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 敌人实体行为树基础任务节点
    /// </summary>
    public abstract class EnemyBaseActionNode : ActionNode
    {
        #region 属性
        /// <summary>行为树对应实体</summary>
        protected EnemyCharacter Character { get; private set; }
        protected EnemyContext Context => (EnemyContext)Character.Context;
        #endregion

        public sealed override void OnAwake()
        {
            Character = GetComponent<EnemyCharacter>();
            Init();
        }

        /// <summary>
        /// 初始化节点
        /// </summary>
        public virtual void Init()
        {
            
        }

        /// <summary>
        /// 节点开始执行逻辑
        /// </summary>
        public override void OnStart()
        {
            // TODO: 占个位防止忘了ActionNode有哪些函数
        }

        /// <summary>
        /// 节点更新逻辑
        /// </summary>
        /// <returns>当前节点的执行状态</returns>
        public override TaskStatus OnUpdate()
        {
            return TaskStatus.Success;
        }

        /// <summary>
        /// 节点结束逻辑
        /// </summary>
        public override void OnEnd()
        {
            // TODO: 占个位防止忘了ActionNode有哪些函数
        }
    }
}