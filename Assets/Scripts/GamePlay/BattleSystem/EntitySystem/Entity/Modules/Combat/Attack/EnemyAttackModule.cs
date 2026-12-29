using BehaviorDesigner.Runtime;
using Utils;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 敌人行为树控制组件，产出行为意图，交由能力组件播放对应能力
    /// </summary>
    public class EnemyAttackModule : EnemyModuleBase
    {
        private BehaviorTree _behaviorTree;
        
        /// <summary>当前是否开启行为树</summary>
        private bool _started;
        
        #region 行为树调度

        private void InitBehaviourTree()
        {
            _behaviorTree = Character.GetOrAddComponent<BehaviorTree>();
            _behaviorTree.StartWhenEnabled = false;
        }

        public void StartBehaviourTree()
        {
            if (_started || !Context.Alive) return;

            _behaviorTree.EnableBehavior();
            _started = true;
        }

        public void StopBehaviourTree()
        {
            if (!_started) return;
            
            Character.StopMove();
            
            _behaviorTree.DisableBehavior();
            _started = false;
        }

        private void ResolveBehaviourTree()
        {
            if (!_started || !BehaviorManager.instance.IsBehaviorEnabled(_behaviorTree)) return;

            BehaviorManager.instance.Tick(_behaviorTree);
        }

        #endregion

        #region 事件回调

        /// <summary>
        /// 角色生命值清空
        /// </summary>
        private void OnHealthDepleted()
        {
            StopBehaviourTree();
        }

        #endregion

        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            InitBehaviourTree();
            
            Context.Events.HealthDepleted += OnHealthDepleted;
        }

        public override void Tick(float deltaTime)
        {
            if (!IsEnabled) return;
            
            ResolveBehaviourTree();
        }

        protected override void OnEnabledChanged(bool isEnabled)
        {
            if (!isEnabled) Reset();
        }

        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            oldTarget.Context.Events.HealthDepleted -= OnHealthDepleted;
            
            StopBehaviourTree();
        }
        
        public override void Reset()
        {
            StopBehaviourTree();
        }

        #endregion
    }
}
