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
        private SkillModule _skill;
        private ActionModule _action;
        private ReactionModule _reaction;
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

        /// <summary>是否正在执行受击反应</summary>
        public bool IsInReaction()
        {
            return _reaction.ReactionState != ReactionState.None;
        }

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
        public bool IsTargetInTrackingRange()
        {
            if (!IsTargetValid()) return false;

            float range = Mathf.Max(Config.attackConfig.loseTargetRange, Config.attackConfig.searchRange);
            return MathUtils.PlanarDistanceSquared(Character.transform.position, CurrentTarget.transform.position) <= range * range;
        }

        /// <summary>
        /// 目标是否超出指定距离，未指定时使用步行追击距离
        /// </summary>
        public bool IsTargetBeyondDistance(float? distance = null)
        {
            if (!IsTargetValid()) return false;

            // 未指定距离时，使用默认的行走距离
            float range = distance ?? Config.attackConfig.walkRange;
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
        /// 判断敌人能否提交基础移动输入，移动锁定由运动模块统一处理
        /// </summary>
        public bool CanMove()
        {
            return IsEnabled && Context.Alive && !IsInReaction() && _movement.IsEnabled && _stateMachine.IsEnabled;
        }

        /// <summary>
        /// 判断当前是否能够执行主动行为
        /// </summary>
        public bool CanCastAction(uint actionId)
        {
            if (!IsEnabled || !Context.Alive || IsInReaction()) return false;

            return _action.CheckCastAction(actionId, ActionType.Attack, ActionInterruptReason.Combo).IsSuccess;
        }

        /// <summary>
        /// 判断当前是否能够执行目标技能
        /// </summary>
        public bool CanCastSkill(uint skillId)
        {
            if (!IsEnabled || !Context.Alive || IsInReaction()) return false;
            
            return _skill.CheckCastSkill(CreateCastRequest(skillId)).IsSuccess;
        }
        
        /// <summary>
        /// 检测技能施法目标，创建施法请求
        /// </summary>
        private SkillCastRequest CreateCastRequest(uint skillId)
        {
            if (!IsTargetValid()) return new SkillCastRequest(skillId);

            Vector3 position = CurrentTarget.transform.position;
            Vector3 direction = position - Character.transform.position;
            return new SkillCastRequest(skillId, CurrentTarget, position, direction);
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
        public bool TryMoveToTarget(float stoppingDistance, out bool arrived)
        {
            if (!IsTargetValid())
            {
                StopMove();
                arrived = false;
                return false;
            }

            return TryMoveToPosition(CurrentTarget.transform.position, stoppingDistance, out arrived);
        }

        /// <summary>
        /// 提交视角相对移动输入，返回是否可执行，arrived 表示已进入停止范围
        /// </summary>
        public bool TryMoveToPosition(Vector3 position, float stoppingDistance, out bool arrived)
        {
            if (!CanMove())
            {
                StopMove();
                arrived = false;
                return false;
            }

            Vector2 direction = (position - Character.transform.position).ToPlane();
            arrived = direction.sqrMagnitude <= stoppingDistance * stoppingDistance;
            if (arrived)
            {
                StopMove();
                return true;
            }

            // 待机时默认步行，保留行为树指定的步态
            if (_stateMachine.LocomotionState == LocomotionState.IDLE)
                _stateMachine.ChangeState(LocomotionState.WALK);

            // 计算移动方向
            Context.MoveInput = direction.RotateVectorY(-_view.Yaw).normalized;
            return true;
        }

        /// <summary>切换移动状态，待机时停止移动。</summary>
        public bool SetLocomotionState(LocomotionState state)
        {
            if (state != LocomotionState.IDLE && state != LocomotionState.WALK && state != LocomotionState.RUN)
                return false;

            if (state != LocomotionState.IDLE && !CanMove()) return false;
            if (state == LocomotionState.IDLE) StopMove();

            if (_stateMachine.LocomotionState != state) _stateMachine.ChangeState(state);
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
        /// 尝试提交单个攻击动作，返回是否成功启动行为
        /// </summary>
        public bool TryCastAction(uint actionId)
        {
            if (!IsEnabled || !Context.Alive || IsInReaction()) return false;

            return _action.TryCastAction(new ActionRequest(actionId, ActionType.Attack, ActionInterruptReason.Combo,
                IsTargetValid() ? CurrentTarget : null));
        }

        /// <summary>
        /// 尝试提交单个技能，返回是否成功启动技能
        /// </summary>
        public bool TryCastSkill(uint skillId)
        {
            if (!IsEnabled || !Context.Alive || IsInReaction()) return false;

            return _skill.TryCastSkill(CreateCastRequest(skillId));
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
            if (_started || !Context.Alive) return;
            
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
            _battle = Global.Get<BattleManager>();
            
            _stateMachine = Context.Get<LocomotionStateMachineModule>();
            _skill = Context.Get<SkillModule>();
            _action = Context.Get<ActionModule>();
            _reaction = Context.Get<ReactionModule>();
            _view = Context.Get<ViewModule>();
            _movement = Context.Get<MovementModule>();
            _motion = Context.Get<MotionModule>();

            InitBehaviourTree();
            Context.Events.HealthDepleted += OnHealthDepleted;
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
