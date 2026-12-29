using BehaviorDesigner.Runtime.Tasks;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 敌人实体行为树基础条件判断节点
    /// </summary>
    public abstract class EnemyBaseConditionNode : Conditional
    {
        #region 属性
        /// <summary>行为树对应实体</summary>
        protected EnemyCharacter Character { get; private set; }
        protected EnemyContext Context => (EnemyContext)Character.Context;
        #endregion

        public override void OnAwake()
        {
            Character = GetComponent<EnemyCharacter>();
        }
        
        /// <summary>
        /// 节点更新逻辑
        /// </summary>
        /// <returns>当前节点的执行状态</returns>
        public abstract override TaskStatus OnUpdate();
    }
}