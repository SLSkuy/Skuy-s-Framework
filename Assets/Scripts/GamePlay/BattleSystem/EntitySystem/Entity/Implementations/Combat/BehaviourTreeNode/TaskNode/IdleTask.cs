using Framework;
using UnityEngine;
using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 每次进入待机时，在配置的秒数区间内随机取一次时长
    /// </summary>
    public class IdleTask : ActionNode
    {
        [Min(0f)] public float minDuration;
        [Min(0f)] public float maxDuration;

        private EnemyAttackModule _enemy;
        private float _nextActionTime;

        public override void OnAwake()
        {
            _enemy = GetComponent<EnemyAttackModule>();
        }

        public override void OnStart()
        {
            _enemy.StopMove();
            _nextActionTime = Global.CurrentTime + Random.Range(minDuration, maxDuration);
        }

        public override TaskStatus OnUpdate()
        {
            return Global.CurrentTime <= _nextActionTime ? TaskStatus.Running : TaskStatus.Success;
        }
    }
}
