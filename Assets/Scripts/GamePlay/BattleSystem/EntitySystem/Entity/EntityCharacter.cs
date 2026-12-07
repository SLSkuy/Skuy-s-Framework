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
        
        // TODO: 独立的装备管理模块处理武器信息
        [Header("武器根节点")] public WeaponAnchor anchor;
        
        // ========== 基础能力组件 ==========
        protected LocomotionStateMachineModule _stateMachine;
        protected EntityVisualPresentation _visualPresentation;
        protected AttributeModule _attribute;
        protected MovementModule _movement;
        protected ViewModule _view;
        protected AnimationModule _animation;
        protected TargetLockModule _targetLock;
        protected AbilityModule _ability;
        protected MotionModule _motion;
        protected BehaviourModule _behaviour;
        // ========== 基础能力组件 ==========
        
        private bool _isInitialized;
        private bool _isInitAbility;    // 能力组件是否已经初始化，防止池化后重复构建能力组件

        #region 属性
        public EntityContext Context { get; private set; }
        public bool IsInitialized => _isInitialized;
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
                _stateMachine = Context.AddAbility<LocomotionStateMachineModule>();         // 状态机
                _visualPresentation = Context.AddAbility<EntityVisualPresentation>();   // 快照插值
                _attribute = Context.AddAbility<AttributeModule>();                     // 属性
                _movement = Context.AddAbility<MovementModule>();                       // 移动能力
                _view = Context.AddAbility<ViewModule>();                               // 视角能力
                _animation = Context.AddAbility<AnimationModule>();                     // 动画能力
                _targetLock = Context.AddAbility<TargetLockModule>();                   // 目标查询
                _ability = Context.AddAbility<AbilityModule>();                         // 技能释放能力
                _motion = Context.AddAbility<MotionModule>();                           // 移动意图混合器
                _behaviour = InitBehaviour();                                           // 行为控制能力
                _behaviour.DeathPresentationFinished += OnDeath;
            
                InitCharacterCapacity();                                                // 派生实体特殊能力

                Context.BindAbilities();  // 全部能力登记后统一绑定并初始化，防止组件间依赖导致空引用
                _isInitAbility = true;
            } 
            
            Context.SetReplicaMode(isReplica);  // 设置实体运行模式

            // 实体能力注册完毕之后切换到待机状态
            _stateMachine.ChangeState(LocomotionState.IDLE);
            _isInitialized = true;
        }

        /// <summary>注册实体角色上下文</summary>
        protected abstract EntityContext InitContext();
        /// <summary>注册实体特有能力组件</summary>
        protected abstract BehaviourModule InitBehaviour();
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

            foreach (EntityModuleBase module in Context.Abilities)
            {
                if (module == _visualPresentation) continue;
                module.Reset();
            }

            // 移动和视角重置后，再采样最终视觉位姿
            _visualPresentation.Reset();
        }

        private void OnDestroy()
        {
            _isInitialized = false;
            _isInitAbility = false;
            
            Death = null;
        }
    }
}
