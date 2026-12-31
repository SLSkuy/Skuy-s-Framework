using System;
using System.Collections.Generic;
using Framework;
using UnityEngine;
using Utils;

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
        
        /// <summary>实体能力组件集合</summary>
        private readonly Dictionary<Type, EntityModuleBase> _modules = new();
        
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
        protected SearchTargetModule _targetLock;
        // ========== 基础能力组件 ==========
        
        private bool _isInitialized;
        private bool _isInitAbility;    // 能力组件是否已经初始化，防止池化后重复构建能力组件

        #region 属性
        public EntityContext Context { get; private set; }
        public bool IsInitialized => _isInitialized;
        
        /// <summary>角色模型在世界空间中的旋转</summary>
        public Quaternion MeshRotation => _movement.Rotation;
        /// <summary>角色模型在世界空间中的前方向量</summary>
        public Vector3 MeshForward => MeshRotation * Vector3.forward;
        /// <summary>视角偏转角</summary>
        public float Yaw => _view.Yaw;
        /// <summary>视角朝向</summary>
        public Vector3 OrientationForward => _view.Orientation.forward;
        #endregion

        #region 事件
        /// <summary>实体死亡事件</summary>
        public event Action Death;
        #endregion

        #region 初始化

        /// <summary>
        /// 初始化实体入口
        /// </summary>
        public void Init(bool isReplica = false)
        {
            // 判断实体是否已经初始化能力组件
            if (!_isInitAbility)
            {
                Context = InitContext();   // 注册实体上下文
            
                // 注册所有实体通用能力组件
                _stateMachine = InitLocomotion();                               // 状态机
                _visualPresentation = AddAbility<EntityVisualPresentation>();   // 快照插值
                _attribute = AddAbility<AttributeModule>();                     // 属性
                _movement = AddAbility<MovementModule>();                       // 移动能力
                _view = AddAbility<ViewModule>();                               // 视角能力
                _animation = AddAbility<AnimationModule>();                     // 动画能力
                _equipment = AddAbility<EquipmentModule>();                     // 装备
                _action = AddAbility<ActionModule>();                           // 独占动作
                _skill = AddAbility<SkillModule>();                             // 技能释放能力
                _motion = AddAbility<MotionModule>();                           // 移动意图混合器
                _reaction = InitReaction();                                     // 被动反应
                _targetLock = InitTargetLock();                                 // 目标锁定
                InitCharacterCapacity();                                        // 派生实体特殊能力
                
                // 基础实体事件
                Context.Events.BornAnimationFinished += OnBorn;
                Context.Events.DeathAnimationFinished += OnDeath;

                BindAbilities();  // 全部能力登记后统一绑定并初始化，防止组件间依赖导致空引用
                _isInitAbility = true;
            } 
            
            SetReplicaMode(isReplica);  // 设置实体运行模式
            
            // 实体能力注册完毕之后切换到待机状态
            _stateMachine.ChangeState(LocomotionState.IDLE);
            _reaction.OnBorn();    // 播放出生动画
            
            // 设置出生点 TODO: 考虑调整下位置，提供完整的生命周期（出生->死亡）
            Context.SpawnPosition = transform.position;
            _isInitialized = true;
        }

        /// <summary>注册实体角色上下文</summary>
        protected abstract EntityContext InitContext();
        /// <summary>注册实体角色状态机</summary>
        protected abstract LocomotionStateMachineModule InitLocomotion();
        /// <summary>注册角色的被动反应组件</summary>
        protected abstract ReactionModule InitReaction();
        /// <summary>注册角色的目标锁定组件</summary>
        protected abstract SearchTargetModule InitTargetLock();
        /// <summary>注册角色特有实体组件</summary>
        protected virtual void InitCharacterCapacity() { }

        #endregion

        #region 实体行为

        /// <summary>发起一次攻击实体目标行为</summary>
        public virtual void Attack(EntityCharacter defender, in AttackData data)
        {
            // TODO: 接收攻击造成的结构
            defender.Damage(this, data);
        }

        /// <summary>受到一次攻击</summary>
        public virtual void Damage(EntityCharacter attacker, in AttackData data)
        {
            // TODO: 受伤攻击占位
            _attribute.Damage(attacker.Get<AttributeModule>());
        }

        #endregion
        
        #region 模拟入口
        public abstract void Tick(uint tick, float deltaTime);

        /// <summary>
        /// 结算移动意图，并在攻击吸附窗口内修正模型朝向和位移
        /// </summary>
        protected void TickMovement(float deltaTime)
        {
            // 获取最终移动目标
            MotionResult motion = _motion.ResolveMotion(deltaTime);
            AdsorptionMotionResult adsorptionMotion = _targetLock.TickAttackAdsorption(motion, deltaTime);

            // 视角旋转
            if ((motion.Policy & ControlPolicy.LockViewRotate) == ControlPolicy.None)
                _view.Look(Context.AimInput, deltaTime);

            // 吸附朝向和位移独立生效
            if (adsorptionMotion.TargetYaw is { } targetYaw)
                _movement.RotateTo(targetYaw);
            else if (motion.RotateToMoveInput)
                _movement.RotateTo(motion.Yaw);
            else if ((motion.Policy & ControlPolicy.LockMeshRotate) == ControlPolicy.None && !Context.IsFocus)
                _movement.Rotate(Context.MoveInput, Yaw, deltaTime);

            if (adsorptionMotion.HasDistanceOverride)
                _movement.Move(1f, adsorptionMotion.AdsorptionDeltaPos);
            else
                _movement.Move(motion.InputThreshold, motion.DeltaPos);
        }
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

        #region 能力组件管理

        /// <summary>
        /// 按具体类型获取必需模块；未装配时直接暴露注册错误。
        /// 高频调用方应在初始化时缓存结果。
        /// </summary>
        public T Get<T>() where T : EntityModuleBase
        {
            return (T)_modules[typeof(T)];
        }

        /// <summary>
        /// 查询可能未装配的可选能力，不创建或初始化组件。
        /// </summary>
        public bool TryGet<T>(out T module) where T : EntityModuleBase
        {
            if (_modules.TryGetValue(typeof(T), out EntityModuleBase value))
            {
                module = (T)value;
                return true;
            }

            module = null;
            return false;
        }

        /// <summary>
        /// 收集并登记实体能力组件，此阶段不绑定或初始化组件。
        /// </summary>
        public T AddAbility<T>() where T : EntityModuleBase => AddAbility<T, T>();

        /// <summary>
        /// 以公共模块类型登记具体组件，生命周期只调度一次
        /// </summary>
        public TBase AddAbility<TBase, TModule>() where TBase : EntityModuleBase where TModule : TBase
        {
            if (_modules.TryGetValue(typeof(TBase), out EntityModuleBase existing)) return (TBase)existing;

            TModule module = this.GetOrAddComponent<TModule>();
            _modules.Add(typeof(TBase), module);
            return module;
        }

        // ReSharper disable Unity.PerformanceAnalysis
        /// <summary>
        /// 所有能力收集完成后统一绑定并初始化，模块不依赖绑定顺序
        /// </summary>
        private void BindAbilities()
        {
            foreach (EntityModuleBase module in _modules.Values)
            {
                module.Bind(this);
            }
        }
        
        // ReSharper disable Unity.PerformanceAnalysis
        private void SetReplicaMode(bool isReplica)
        {
            foreach (EntityModuleBase module in _modules.Values)
            {
                module.SetReplicaMode(isReplica);
            }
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
            
            foreach (EntityModuleBase module in _modules.Values) module.Reset();
        }

        private void OnDestroy()
        {
            _isInitialized = false;
            _isInitAbility = false;
            
            Death = null;
        }
    }
}
