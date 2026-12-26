using Opsive.BehaviorDesigner.Runtime.Tasks;
using UnityEngine;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 尝试释放一次动作，等待本次动作正常结束后返回成功
    /// </summary>
    public class CastActionAndWaitAction : EnemyBaseActionNode
    {
        [Tooltip("要释放的动作 ID")] public uint actionId;
        [Tooltip("本次释放的动作类型")] public ActionType actionType;
        
        private ActionModule _actionModule;
        private TaskStatus _status;
        private uint _executionId;

        public override void Init()
        {
            _actionModule = Character.Get<ActionModule>();
            _actionModule.ActionStarted += OnActionStarted;
            _actionModule.ActionEnded += OnActionEnded;
        }

        public override void OnStart()
        {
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

        private void OnActionStarted(ActionContext context)
        {
            if (context.ActionId != actionId) return;
            _executionId = context.ExecutionId;
            _status = TaskStatus.Running;
        }

        private void OnActionEnded(ActionEndResult result)
        {
            if (result.ExecutionId != _executionId) return;
            _status = result.Code == ActionEndCode.Completed ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
