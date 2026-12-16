using Opsive.BehaviorDesigner.Runtime;
using UnityEngine;
using Utils;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 敌人行为树控制组件，产出行为意图，交由能力组件播放对应能力
    /// </summary>
    public class EnemyAttackModule : EnemyModuleBase
    {
        private BehaviorTree _behaviorTree;
        
        private AbilityModule _ability;
        private ViewModule _view;
        
        internal float TickDeltaTime { get; private set; }
        internal Vector3 SpawnPosition { get; private set; }
        
        /// <summary>当前是否开启行为树</summary>
        private bool _started;
        
        #region 条件节点

        /// <summary>判断当前锁定目标是否有效</summary>
        public bool IsTargetValid()
        {
            return true;
        }

        /// <summary>判断目标当前是否在可视范围内</summary>
        public bool IsTargetInRange()
        {
            return true;
        }

        /// <summary>判断当前是否朝向目标</summary>
        public bool IsFacingTarget()
        {
            return true;
        }

        /// <summary>判断当前是否能够行动</summary>
        public bool CanMove()
        {
            return true;
        }

        /// <summary>判断当前是否能够执行目标技能</summary>
        public bool CanCastAction(uint skillId)
        {
            SkillExecutionCheckResult result = _ability.CheckCast(skillId, SkillInterruptReason.Replace);
            return result.IsSuccess;
        }

        #endregion

        #region 执行接口

        public void FindTarget()
        {
            
        }

        public void ClearTarget()
        {
            
        }

        public void MoveToTarget()
        {
            
        }

        /// <summary>
        /// 将世界方向转成移动模块使用的视角相对输入，到达时返回 true
        /// </summary>
        public bool MoveToPosition(Vector3 position)
        {
            Vector3 offset = position - Character.transform.position;
            Vector2 direction = new Vector2(offset.x, offset.z);
            
            // 抵达距离预制
            const float arrivalRadius = 0.1f;
            if (direction.sqrMagnitude <= arrivalRadius * arrivalRadius)
            {
                StopMove();
                return true;
            }

            // 计算移动方向
            Context.MoveInput = direction.RotateVectorY(-_view.Yaw).normalized;
            return false;
        }

        public void StopMove()
        {
            Context.MoveInput = Vector2.zero;
        }

        public void FaceTarget()
        {
            
        }

        /// <summary>
        /// 执行单个攻击动作
        /// </summary>
        public void CastAction(uint skillId)
        {
            _ability.CastSkill(skillId, SkillInterruptReason.Replace);
        }

        #endregion

        #region 行为树调度

        private void InitBehaviourTree()
        {
            _behaviorTree = Character.GetOrAddComponent<BehaviorTree>();
            SpawnPosition = Character.transform.position;
        }

        private void StartBehaviourTree()
        {
            if(_started) return;
            
            _behaviorTree.StartBehavior();
            _started = true;
        }

        private void StopBehaviourTree()
        {
            if (!_started) return;
            
            // TODO: 关闭所有行为树行为
            StopMove();
            
            _behaviorTree.StopBehavior();
            _started = false;
        }

        private void ResolveBehaviourTree()
        {
            if(!_started || !_behaviorTree.IsActive()) return;
            
            _behaviorTree.Tick();
        }

        #endregion

        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            _ability = Context.Get<AbilityModule>();
            _view = Context.Get<ViewModule>();

            InitBehaviourTree();
            StartBehaviourTree();
        }

        public override void Tick(float deltaTime)
        {
            if (!IsEnabled) return;
            
            // TODO: 弄一个全局时间读取处
            TickDeltaTime = deltaTime;
            
            ResolveBehaviourTree();
        }

        protected override void OnEnabledChanged(bool isEnabled)
        {
            if (!isEnabled) Reset();
        }

        protected override void OnUnbound(EntityCharacter oldTarget)
        {
            StopBehaviourTree();
        }
        
        public override void Reset()
        {
            StopBehaviourTree();
        }

        #endregion
    }
}
