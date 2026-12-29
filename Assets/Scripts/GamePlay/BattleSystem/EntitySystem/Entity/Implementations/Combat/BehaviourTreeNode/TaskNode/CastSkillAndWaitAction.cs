using BehaviorDesigner.Runtime.Tasks;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 请求释放指定技能并等待整棵技能树的结果
    /// </summary>
    public class CastSkillAndWaitAction : EnemyBaseActionNode
    {
        [Tooltip("要释放的技能 ID")] public uint skillId;

        private SkillModule _skill;
        private TaskStatus _status;

        public override void Init()
        {
            _skill = Character.Get<SkillModule>();
        }

        public override void OnStart()
        {
            if (!_skill.TryCastSkill(new SkillCastRequest(skillId)).IsSuccess)
            {
                _status = TaskStatus.Failure;    
                return;
            }

            _status = TaskStatus.Running;
            _skill.SkillEnded += OnSkillEnded;
        }

        public override TaskStatus OnUpdate()
        {
            return _status;
        }

        public override void OnEnd()
        {
            _status = TaskStatus.Inactive;
            _skill.SkillEnded -= OnSkillEnded;
        }

        private void OnSkillEnded(SkillEndResult result)
        {
            if (result.skillId != skillId) return;
            _status = result.code == SkillEndCode.Completed ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
