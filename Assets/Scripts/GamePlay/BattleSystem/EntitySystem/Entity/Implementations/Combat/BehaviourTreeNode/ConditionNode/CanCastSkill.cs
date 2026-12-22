using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Conditionals;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 判断敌人能否释放指定技能
    /// </summary>
    public sealed class CanCastSkill : ConditionalNode
    {
        public uint skillId;

        private EnemyAttackModule _enemy;

        public override void OnAwake()
        {
            _enemy = GetComponent<EnemyAttackModule>();
        }

        public override TaskStatus OnUpdate()
        {
            return _enemy.CanCastSkill(skillId) ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
