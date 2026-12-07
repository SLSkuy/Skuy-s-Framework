using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 移动请求控制器，混合处理移动方向请求，输出最终裁定的移动结果
    /// </summary>
    public class MotionModule : EntityModuleBase
    {
        private EntityStateMachineModule _stateMachine;
        
        private MotionSlot<AttackAdsorptionMotionRequest> _adsorptionMotion;
        private MotionSlot<HorizontalMotionRequest> _horizontalMotion;
        private MotionSlot<VerticalMotionRequest> _verticalMotion;
        private MotionSlot<RotateMotionRequest> _rotateMotion;
        private MotionSlot<ControlPolicyRequest> _controlPolicy;
        
        private float _verticalVelocity;
        
        #region 属性
        public override ModuleType Type => ModuleType.Motion;
        #endregion

        /// <summary>
        /// 裁定本 Tick 的运动请求并计算最终位移
        /// </summary>
        public MotionResult ResolveMotion(float deltaTime)
        {
            // 获取控制策略
            ControlPolicy policy = _controlPolicy.MotionData.Policy;
            
            // 输入预制，适配手柄
            float inputThreshold = _horizontalMotion.MotionData.InputThreshold;

            // 记录本Tick的目标位移
            Vector2 deltaPosXZ = ResolveHorizontalMotion(policy);
            if (_adsorptionMotion.HasValue && _horizontalMotion.Priority <= _adsorptionMotion.Priority &&
                (!_rotateMotion.HasValue || _rotateMotion.Priority < _adsorptionMotion.Priority))
            {
                AttackAdsorptionMotionRequest adsorption = _adsorptionMotion.MotionData;
                // 将输入幅度计入实际步幅，沿目标朝向比较停距。
                deltaPosXZ *= inputThreshold;
                inputThreshold = 1f;
                if (adsorption.remainingGap > 0f && deltaPosXZ.y < adsorption.remainingGap)
                {
                    deltaPosXZ = Vector2.up * Mathf.Min(adsorption.stepDistance, adsorption.remainingGap);
                }
                else
                {
                    deltaPosXZ.y = Mathf.Min(deltaPosXZ.y, adsorption.remainingGap);
                }

                SubmitRotateMotion(new RotateMotionRequest { yaw = adsorption.targetYaw }, _adsorptionMotion.Priority);
            }

            float deltaPosY = ResolveVerticalMotion(deltaTime);
            
            MotionResult result = new MotionResult
            {
                Policy = policy,
                TargetYaw = _rotateMotion.HasValue ? _rotateMotion.MotionData.yaw : (float?)null,
                InputThreshold = inputThreshold,
                DeltaPos = new Vector3(deltaPosXZ.x, deltaPosY, deltaPosXZ.y),
            };
            
            ResetRequests();

            return result;
        }

        private Vector2 ResolveHorizontalMotion(ControlPolicy policy)
        {
            // 技能正在释放且技能没有位移效果，以及锁定基础移动，则沿用基础移动逻辑
            if ((policy & ControlPolicy.LockMovement) != ControlPolicy.None)
            {
                // LockMovement只频闭基础移动逻辑
                if(_horizontalMotion.Priority == MotionPriority.Locomotion) return Vector2.zero;
            }
            
            return _horizontalMotion.MotionData.Value;
        }
        
        private float ResolveVerticalMotion(float deltaTime)
        {
            bool isGrounded = _stateMachine.IsGrounded;

            // 技能接管 Y 时停止重力积分，接管结束后从零速度恢复。
            if (_verticalMotion.HasValue)
            {
                VerticalMotionRequestType type = _verticalMotion.MotionData.Type;
                if (type == VerticalMotionRequestType.Displacement)
                {
                    _verticalVelocity = 0;
                    return _verticalMotion.MotionData.Value;
                } 
                
                if (type == VerticalMotionRequestType.Velocity)
                {
                    _verticalVelocity = _verticalMotion.MotionData.Value;
                    return _verticalVelocity * deltaTime;
                }
            }

            if (isGrounded)
            {
                _verticalVelocity = -1f;
            }
            else
            {
                // TODO: 后续考虑接入角色特有重力控制属性
                _verticalVelocity = Mathf.Max(_verticalVelocity - GlobalConst.GRAVITY * deltaTime, -GlobalConst.MAX_FALL_SPEED);
            }

            return _verticalVelocity * deltaTime;
        }

        #region 移动意图处理

        public bool SubmitControlPolicy(in ControlPolicyRequest policy, MotionPriority priority)
        {
            return _controlPolicy.Submit(policy, priority);
        }

        public bool SubmitAttackAdsorptionMotion(in AttackAdsorptionMotionRequest motion, MotionPriority priority)
        {
            return _adsorptionMotion.Submit(motion, priority);
        }

        public bool SubmitRotateMotion(in RotateMotionRequest motion, MotionPriority priority)
        {
            return _rotateMotion.Submit(motion, priority);
        }

        public bool SubmitHorizontal(in HorizontalMotionRequest motion, MotionPriority priority)
        {
            return _horizontalMotion.Submit(motion, priority);
        }

        public bool SubmitVertical(in VerticalMotionRequest motion, MotionPriority priority)
        {
            return _verticalMotion.Submit(motion, priority);
        }

        #endregion

        private void ResetRequests()
        {
            _adsorptionMotion.Reset();
            _rotateMotion.Reset();
            _horizontalMotion.Reset();
            _verticalMotion.Reset();
            _controlPolicy.Reset();
        }

        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            _stateMachine = Context.Get<EntityStateMachineModule>();

            _horizontalMotion = new MotionSlot<HorizontalMotionRequest>();
            _verticalMotion = new MotionSlot<VerticalMotionRequest>();
            _rotateMotion = new MotionSlot<RotateMotionRequest>();
            _controlPolicy = new MotionSlot<ControlPolicyRequest>();
            _adsorptionMotion = new MotionSlot<AttackAdsorptionMotionRequest>();
        }

        public override void Reset()
        {
            ResetRequests();
            _verticalVelocity = 0f;
        }

        #endregion
    }
}
