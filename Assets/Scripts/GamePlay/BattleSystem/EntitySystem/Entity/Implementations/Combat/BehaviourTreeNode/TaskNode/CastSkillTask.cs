using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 尝试释放指定技能，成功启动后立即返回成功
    /// </summary>
    public sealed class CastSkillTask : ActionNode
    {
        public uint skillId;

        private EnemyAttackModule _enemy;

        public override void OnAwake()
        {
            _enemy = GetComponent<EnemyAttackModule>();
        }

        public override TaskStatus OnUpdate()
        {
            return _enemy.TryCastSkill(skillId) ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
