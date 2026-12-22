using System;
using Framework;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 可捕获快照实体角色
    /// </summary>
    public abstract class EntityCharacter<TSnapshot> : EntityCharacter where TSnapshot : struct
    {
        public abstract TSnapshot CaptureSnapshot();
        public abstract void RestoreSnapshot(in TSnapshot snapshot);
    }
    
    /// <summary>
    /// 场景角色实体：装配模块与状态机，并托管固定 Tick 模拟
    /// </summary>
    public abstract class EntityCharacter: MonoBehaviour, IPoolable
    {
        [Header("实体配置")] public EntityConfig config;
        
        // ========== 基础能力组件 ==========
        protected LocomotionStateMachineModule _stateMachine;
        protected EntityVisualPresentation _visualPresentation;
        protected AttributeModule _attribute;
        protected MovementModule _movement;
        protected ViewModule _view;
        protected AnimationModule _animation;
        protected EquipmentModule _equipment;
        protected SkillModule _skill;
        protected ActionModule _action;
        protected MotionModule _motion;
        protected ReactionModule _reaction;
        // ========== 基础能力组件 ==========
        
        private bool _isInitialized;
        private bool _isInitAbility;    // 能力组件是否已经初始化，防止池化后重复构建能力组件

        #region 属性
        public EntityContext Context { get; private set; }
        public bool IsInitialized => _isInitialized;

        /// <summary>视角偏转角</summary>
        public float Yaw => _view.Yaw;
        /// <summary>角色模型在世界空间中的前方向量</summary>
        public Vector3 Forward => _movement.Rotation * Vector3.forward;
        #endregion

        #region 事件
        /// <summary>实体死亡事件</summary>
        public event Action Death;
        #endregion

        #region 初始化

        /// <summary>
        /// 初始化实体入口。
        /// </summary>
        public void Init(bool isReplica = false)
        {
            // 判断实体是否已经初始化能力组件
            if (!_isInitAbility)
            {
                Context = InitContext();   // 注册实体上下文
            
                // 注册所有实体通用能力组件
                _stateMachine = InitLocomotion();                                 // 状态机
                _visualPresentation = Context.AddAbility<EntityVisualPresentation>();   // 快照插值
                _attribute = Context.AddAbility<AttributeModule>();                     // 属性
                _movement = Context.AddAbility<MovementModule>();                       // 移动能力
                _view = Context.AddAbility<ViewModule>();                               // 视角能力
                _animation = Context.AddAbility<AnimationModule>();                     // 动画能力
                _equipment = Context.AddAbility<EquipmentModule>();                     // 装备
                _action = Context.AddAbility<ActionModule>();                           // 独占动作
                _skill = Context.AddAbility<SkillModule>();                         // 技能释放能力
                _motion = Context.AddAbility<MotionModule>();                           // 移动意图混合器
                _reaction = InitReaction();                                             // 被动反应
                Context.Events.BornAnimationFinished += OnBorn;
                Context.Events.DeathAnimationFinished += OnDeath;
            
                InitCharacterCapacity();                                                // 派生实体特殊能力

                Context.BindAbilities();  // 全部能力登记后统一绑定并初始化，防止组件间依赖导致空引用
                _isInitAbility = true;
            } 
            
            Context.SetReplicaMode(isReplica);  // 设置实体运行模式
            
            // 实体能力注册完毕之后切换到待机状态
            _stateMachine.ChangeState(LocomotionState.IDLE);
            _reaction.OnBorn();    // 播放出生动画
            _isInitialized = true;
        }

        /// <summary>注册实体角色上下文</summary>
        protected abstract EntityContext InitContext();

        protected abstract LocomotionStateMachineModule InitLocomotion();
        /// <summary>注册角色的被动反应组件</summary>
        protected abstract ReactionModule InitReaction();
        /// <summary>注册角色特有实体组件</summary>
        protected virtual void InitCharacterCapacity() { }

        #endregion

        #region 实体行为

        /// <summary>发起一次攻击实体目标行为</summary>
        public virtual void Attack(EntityCharacter defender) { }

        /// <summary>受到一次攻击</summary>
        public virtual void Damage(EntityCharacter attacker) { }

        #endregion
        
        #region 模拟入口
        public abstract void Tick(uint tick, float deltaTime);
        #endregion
        
        #region 画面插值
        
        /// <summary>
        /// 步进前归位画面节点与权威旋转
        /// </summary>
        public void PrepareSimulationTick()
        {
            _visualPresentation.PrepareSimulation();
        }

        /// <summary>
        /// 步进后收录权威位置
        /// </summary>
        public void CaptureAuthorityAfterTick()
        {
            _visualPresentation.CaptureAuthority();
        }

        /// <summary>
        /// 按残差写出画面位姿
        /// </summary>
        public void PresentVisualPose(float alpha)
        {
            _visualPresentation.Present(alpha);
        }
        
        /// <summary>
        /// 按远端插值结果写出画面位姿，不改权威拍缓存
        /// </summary>
        public void PresentReplicaPose(Vector3 rootPosition, Quaternion meshRotation, Quaternion viewRotation)
        {
            _visualPresentation.PresentPose(rootPosition, meshRotation, viewRotation);
        }
        
        /// <summary>
        /// 把当前逻辑旋转写入画面当前拍，不改位置采样。
        /// </summary>
        public void SyncPresentationRotation()
        {
            _visualPresentation.SyncLogicalRotation();
        }
        
        #endregion

        #region 事件回调
        
        protected virtual void OnBorn()
        {
            // TODO: 实体出生动画完成，处理AI行为树开始逻辑
        }

        /// <summary>
        /// 实体死亡回收流程
        /// </summary>
        protected virtual void OnDeath()
        {
            // TODO: 播放实体销毁特效
            Death?.Invoke();
        }

        #endregion
        
        /// <summary>
        /// 还池时清掉上一场的运动、视角和状态。
        /// </summary>
        public void Reset()
        {
            if (!_isInitialized) return;
            _isInitialized = false;
            
            // 重置上下文
            Context.Reset();
        }

        private void OnDestroy()
        {
            _isInitialized = false;
            _isInitAbility = false;
            
            Death = null;
        }
    }
}
