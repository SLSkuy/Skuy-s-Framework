using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 移动请求控制器，混合处理移动方向请求，输出最终裁定的移动结果
    /// </summary>
    public class MotionModule : EntityModuleBase
    {
        private EntityStateMachineModule _stateMachine;
        
        private MotionSlot<HorizontalMotionRequest> _horizontalMotion;
        private MotionSlot<VerticalMotionRequest> _verticalMotion;
        private MotionSlot<ControlPolicyRequest> _controlPolicy;
        
        private float _verticalVelocity;
        private int _jumpCount;
        
        #region 属性
        public override ModuleType Type => ModuleType.Motion;
        #endregion

        /// <summary>
        /// 解析本Tick的Motion数据，写入Context供MovementModule读取使用
        /// </summary>
        public MotionResult ResolveMotion()
        {
            // 获取控制策略
            ControlPolicy policy = _controlPolicy.MotionData.Policy;
            
            // 输入预制，适配手柄
            float inputThreshold = _horizontalMotion.MotionData.InputThreshold;
            
            // 记录本Tick的目标位移
            Vector2 deltaPosXZ = _horizontalMotion.MotionData.DeltaXZ;
            float deltaPosY = _verticalMotion.MotionData.DeltaY;
            
            MotionResult result = new MotionResult
            {
                Policy = policy,
                InputThreshold = inputThreshold,
                DeltaPos = new Vector3(deltaPosXZ.x, deltaPosY, deltaPosXZ.y),
            };
            
            // 处理完成后，清理残余请求信息，每Tick重置
            Reset();

            return result;
        }

        /// <summary>
        /// 解析基础物理运动请求
        /// </summary>
        private void ResolvePhysicsMotion(float dt)
        {
            // TODO: 添加重力控制策略（对于无Y轴位移的技能，技能释放期间是否忽略重力影响）
            if (_stateMachine.IsGrounded)
            {
                if (_verticalVelocity < 0f)
                {
                    _verticalVelocity = -1f;
                    _jumpCount = 0;
                }
            }
            else
            {
                if (_jumpCount < 1) _jumpCount = 1;
                _verticalVelocity -= GlobalConst.GRAVITY * dt;
            }
        
            // TODO: 后续考虑接入角色特有重力控制属性
            float maxFallSpeed = GlobalConst.MAX_FALL_SPEED;
            if (_verticalVelocity < -maxFallSpeed)
            {
                _verticalVelocity = -maxFallSpeed;
            }

            // 物理更新
            float deltaPosY = _verticalVelocity * dt;
            SubmitVertical(new VerticalMotionRequest(deltaPosY), MotionPriority.Locomotion);
        }

        #region 移动意图处理

        public bool SubmitControlPolicy(in ControlPolicyRequest policy, MotionPriority priority)
        {
            return _controlPolicy.Submit(policy, priority);
        }

        public bool SubmitHorizontal(in HorizontalMotionRequest motion, MotionPriority priority)
        {
            return _horizontalMotion.Submit(motion, priority);
        }

        public bool SubmitVertical(in VerticalMotionRequest motion, MotionPriority priority)
        {
            return _verticalMotion.Submit(motion, priority);
        }

        public void SubmitJump(in JumpMotionRequest motion)
        {
            // TODO: 万一有释放期间又能跳跃的技能，考虑优化
            if (_stateMachine.IsCasting) return;    // 技能释放期间不能进行跳跃
            if (_jumpCount >= motion.MaxJumpCount) return;

            _jumpCount++;
            _verticalVelocity = motion.JumpSpeed;
        }
        
        #endregion

        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            _stateMachine = Context.Get<EntityStateMachineModule>();
        }

        public override void Tick(float deltaTime)
        {
            ResolvePhysicsMotion(deltaTime);
        }

        public override void Reset()
        {
            _horizontalMotion.Clear();
            _verticalMotion.Clear();
            _controlPolicy.Clear();
        }

        #endregion
    }
}