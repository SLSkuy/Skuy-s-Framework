using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Conditionals;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 判断敌人能否执行指定攻击动作
    /// </summary>
    public sealed class CanCastAction : ConditionalNode
    {
        public uint skillId;

        private EnemyAttackModule _enemy;

        public override void OnAwake()
        {
            _enemy = GetComponent<EnemyAttackModule>();
        }

        public override TaskStatus OnUpdate()
        {
            return _enemy.CanCastAction(skillId) ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
