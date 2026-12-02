using Framework;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 场景角色实体：装配模块与状态机，并托管固定 Tick 模拟
    /// </summary>
    public class EntityCharacter : MonoBehaviour, IPoolable
    {
        [Header("实体配置")] public EntityConfig config;
        
        // TODO: 独立的装备管理模块处理武器信息
        [Header("武器根节点")] public WeaponAnchor anchor;
        
        // 能力组件
        protected EntityVisualPresentation _visualPresentation;
        protected EntitySimulator _simulator;
        protected EntityContext _context;
        
        private bool _isInitialized;

        #region 属性
        public EntityContext Context => _context;
        public bool IsInitialized => _isInitialized;
        #endregion

        /// <summary>
        /// 初始化实体入口。
        /// </summary>
        public void Init(bool isReplica = false)
        {
            if (_isInitialized) return;
            
            _context = InitContext();   // 注册实体上下文
            
            // 注册所有实体通用能力组件
            EntityStateMachineModule stateMachine = _context.AddAbility<EntityStateMachineModule>();    // 状态机
            _visualPresentation = _context.AddAbility<EntityVisualPresentation>();  // 快照插值
            _context.AddAbility<AttributeModule>(); // 属性
            _context.AddAbility<MovementModule>();  // 移动能力
            _context.AddAbility<ViewModule>();      // 视角能力
            _context.AddAbility<AnimationModule>(); // 动画能力
            _context.AddAbility<AbilityModule>();   // 技能释放能力
            _context.AddAbility<MotionModule>();    // 移动意图混合器
            
            InitAbility();  // 注册实体特有能力组件
            _context.BindAbilities(isReplica);  // 全部能力登记后统一绑定并初始化，防止组件间依赖导致空引用
            _simulator = InitSimulator();   // 注册模拟控制器

            // 实体能力注册完毕之后切换到待机状态
            stateMachine.ChangeState(EntityLocomotionState.IDLE);
            _isInitialized = true;
        }

        /// <summary>
        /// 注册实体角色上下文
        /// </summary>
        protected virtual EntityContext InitContext()
        {
            // 注册上下文    TODO: 使用数据代理获取配置文件，暂直接在编辑器中拖拽
            // EntityConfig config = Global.GetDataProxy<EntityConfigProxy>().Config;
            return new EntityContext(this, config);
        }
        
        /// <summary>注册实体特有能力组件</summary>
        protected virtual void InitAbility() { }
        
        protected virtual EntitySimulator InitSimulator() => new(_context);
        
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
        
        /// <summary>
        /// 还池时清掉上一场的运动、视角和状态。
        /// </summary>
        public void Reset()
        {
            if (!_isInitialized) return;
            _isInitialized = false;
            
            // 重置上下文
            _context.Reset();

            foreach (EntityModuleBase module in _context.Abilities)
            {
                if (module == _visualPresentation) continue;
                module.Reset();
            }

            // 移动和视角重置后，再采样最终视觉位姿
            _visualPresentation.Reset();
        }
    }
}
