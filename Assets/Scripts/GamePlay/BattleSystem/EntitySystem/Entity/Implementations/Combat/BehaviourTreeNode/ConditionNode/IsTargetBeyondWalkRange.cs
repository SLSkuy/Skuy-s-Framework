using UnityEngine;
using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Conditionals;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 有效目标是否超出步行范围
    /// </summary>
    public sealed class IsTargetBeyondWalkRange : ConditionalNode
    {
        [Tooltip("使用自定义距离代替配置中的步行范围")] public bool overrideDistance;
        [Min(0f)] public float distance;

        private EnemyAttackModule _enemy;

        public override void OnAwake()
        {
            _enemy = GetComponent<EnemyAttackModule>();
        }

        public override TaskStatus OnUpdate()
        {
            float? range = overrideDistance ? distance : (float?)null;
            return _enemy.IsTargetBeyondDistance(range) ? TaskStatus.Success : TaskStatus.Failure;
        }
    }
}
