using BehaviorDesigner.Runtime.Tasks;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 等待指定数量的模拟 Tick 后返回成功
    /// </summary>
    public class WaitTickAction : EnemyBaseActionNode
    {
        [Tooltip("要等待的 Tick 数")] public uint waitTicks = 1;

        private uint _startTick;
        private uint _pauseTick;

        public override void OnStart()
        {
            _startTick = Context.CurrentTick;
        }

        public override TaskStatus OnUpdate()
        {
            return Context.CurrentTick - _startTick >= waitTicks
                ? TaskStatus.Success
                : TaskStatus.Running;
        }

        public override void OnPause(bool paused)
        {
            if (paused)
            {
                _pauseTick = Context.CurrentTick;
                return;
            }

            _startTick += Context.CurrentTick - _pauseTick;
        }
    }
}
