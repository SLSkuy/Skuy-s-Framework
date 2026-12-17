using Framework;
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
        
        private LocomotionStateMachineModule _stateMachine;
        private AbilityModule _ability;
        private ViewModule _view;
        private MovementModule _movement;
        private MotionModule _motion;
        
        private BattleManager _battle;
        private PlayerCharacter _target;   // 当前锁定目标
        
        /// <summary>当前是否开启行为树</summary>
        private bool _started;
        
        #region 属性
        // TODO: 考虑移动到上下文中
        internal Vector3 SpawnPosition { get; private set; }
        public EntityCharacter CurrentTarget => _target;
        // TODO: 考虑移动到上下文中
        #endregion

        #region 条件节点

        /// <summary>
        /// 判断当前锁定目标是否有效
        /// </summary>
        public bool IsTargetValid()
        {
            return BattleSystemUtils.IsTargetValid(Character, CurrentTarget);
        }

        /// <summary>
        /// 判断当前目标是否仍在追踪范围内
        /// </summary>
        public bool IsTargetInRange()
        {
            if (!IsTargetValid()) return false;

            float range = Mathf.Max(Config.attackConfig.loseTargetRange, Config.attackConfig.searchRange);
            return MathUtils.PlanarDistanceSquared(Character.transform.position, CurrentTarget.transform.position) <= range * range;
        }

        /// <summary>
        /// 目标是否超出步行追击距离
        /// </summary>
        public bool IsTargetBeyondWalkRange()
        {
            if(!IsTargetValid()) return false;
            
            float range = Config.attackConfig.walkRange;
            return MathUtils.PlanarDistanceSquared(Character.transform.position, CurrentTarget.transform.position) > range * range;
        }

        /// <summary>
        /// 判断当前是否朝向目标
        /// </summary>
        public bool IsFacingTarget()
        {
            if (!IsTargetValid()) return false;

            const float facingTolerance = 5f;
            Vector2 direction = (CurrentTarget.transform.position - Character.transform.position).ToPlane();
            if (direction.sqrMagnitude <= Mathf.Epsilon) return true;

            Vector2 forward = (_movement.Rotation * Vector3.forward).ToPlane();
            return Vector2.Angle(forward, direction) <= facingTolerance;
        }

        /// <summary>
        /// 判断当前是否能够行动
        /// </summary>
        public bool CanMove()
        {
            return true;
        }

        /// <summary>
        /// 判断当前是否能够执行目标技能
        /// </summary>
        public bool CanCastAction(uint skillId)
        {
            SkillExecutionCheckResult result = _ability.CheckCast(skillId, SkillInterruptReason.Replace);
            return result.IsSuccess;
        }

        #endregion

        #region 执行接口

        /// <summary>
        /// 搜索最近的有效玩家并更新目标
        /// </summary>
        public void FindTarget()
        {
            _target = BattleSystemUtils.FindNearestPlayer(Character, _battle.Players.Values, Config.attackConfig.searchRange);
        }

        /// <summary>
        /// 释放当前目标
        /// </summary>
        public void ClearTarget()
        {
            _target = null;
        }

        /// <summary>
        /// 追踪目标当前位置，目标失效时停止移动
        /// </summary>
        public void MoveToTarget()
        {
            if (!IsTargetValid())
            {
                StopMove();
                return;
            }

            MoveToPosition(CurrentTarget.transform.position);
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

        /// <summary>切换移动状态，待机时停止移动。</summary>
        public bool SetLocomotionState(LocomotionState state)
        {
            if (state == LocomotionState.None) return false;
            if (state == LocomotionState.IDLE) StopMove();

            _stateMachine.ChangeState(state);
            return true;
        }

        public void StopMove()
        {
            Context.MoveInput = Vector2.zero;
        }

        /// <summary>
        /// 提交朝向目标的基础旋转请求，保留移动输入
        /// </summary>
        public void FaceTarget()
        {
            if (!IsTargetValid()) return;

            Vector2 direction = (CurrentTarget.transform.position - Character.transform.position).ToPlane();
            if (direction.sqrMagnitude <= Mathf.Epsilon) return;

            _motion.SubmitRotate(new RotateMotionRequest(direction.ToYaw()), MotionPriority.Locomotion);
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

        public void StartBehaviourTree()
        {
            if(_started) return;
            
            _behaviorTree.StartBehavior();
            _started = true;
        }

        public void StopBehaviourTree()
        {
            if (!_started) return;
            
            StopMove();
            ClearTarget();
            // TODO: 关闭所有行为树行为
            
            _behaviorTree.StopBehavior();
            _started = false;
        }

        private void ResolveBehaviourTree(float deltaTime)
        {
            if(!_started || !_behaviorTree.IsActive()) return;
            
            _behaviorTree.Tick();
        }

        #endregion

        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            _battle = Global.Get<BattleManager>();
            
            _stateMachine = Context.Get<LocomotionStateMachineModule>();
            _ability = Context.Get<AbilityModule>();
            _view = Context.Get<ViewModule>();
            _movement = Context.Get<MovementModule>();
            _motion = Context.Get<MotionModule>();

            InitBehaviourTree();
        }

        public override void Tick(float deltaTime)
        {
            if (!IsEnabled) return;
            
            ResolveBehaviourTree(deltaTime);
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
