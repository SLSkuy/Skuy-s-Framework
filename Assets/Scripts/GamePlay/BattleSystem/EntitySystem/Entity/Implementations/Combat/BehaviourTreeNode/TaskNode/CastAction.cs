using BehaviorDesigner.Runtime.Tasks;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 尝试释放一次动作，等待本次动作正常结束后返回成功
    /// </summary>
    public class CastAction : EnemyBaseActionNode
    {
        [Tooltip("要释放的动作 ID")] public uint actionId;
        [Tooltip("本次释放的动作类型")] public ActionType actionType;
        [Tooltip("是否等待行为释放结束")] public bool waitEnd;
        
        private ActionModule _actionModule;
        private TaskStatus _status;
        private uint _executionId;

        public override void Init()
        {
            _actionModule = Character.Get<ActionModule>();
        }

        public override void OnStart()
        {
            _executionId = 0;
            _actionModule.ActionStarted += OnActionStarted;
            _actionModule.ActionEnded += OnActionEnded;

            ActionRequest request = new(actionId, actionType);
            if (!_actionModule.TryCastAction(request).IsSuccess)
            {
                _status = TaskStatus.Failure;
            }
        }

        public override TaskStatus OnUpdate()
        {
            return _status;
        }

        public override void OnEnd()
        {
            _actionModule.ActionStarted -= OnActionStarted;
            _actionModule.ActionEnded -= OnActionEnded;
        }

        private void OnActionStarted(ActionContext context)
        {
            if (context.ActionId != actionId) return;
            _executionId = context.ExecutionId;
            _status = waitEnd ? TaskStatus.Running : TaskStatus.Success;
        }

        private void OnActionEnded(ActionEndResult result)
        {
            if (!waitEnd) return;
            if (result.ExecutionId != _executionId) return;
            _status = TaskStatus.Success;   // 结束仍然返回Success，以便执行后续行为，整体中断由SkillModule管理
        }
    }
}
