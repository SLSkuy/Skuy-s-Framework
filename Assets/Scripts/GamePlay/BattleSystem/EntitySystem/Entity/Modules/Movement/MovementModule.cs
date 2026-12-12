using UnityEngine;
using Utils;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体根节点 Transform 能力：位置模拟、mesh 身体偏航与 Replica 碰撞切换
    /// 根节点旋转保持为单位四元数；身体朝向写在直接子节点 mesh 上
    /// </summary>
    public class MovementModule : EntitySnapshotModuleBase<MovementSnapshot>
    {
        private const string MESH_CHILD_NAME = "mesh";

        private MovementConfig _config;
        
        private CharacterController _controller;
        private Transform _mesh;

        private Vector3 _lastMoveDir;

        #region 属性
        public Vector3 Position => transform.position;
        public Quaternion Rotation => _mesh ? _mesh.rotation : Quaternion.identity;
        // public Vector3 LinearVelocity { get; private set; }
        // public Vector3 AngularVelocity { get; private set; }
        #endregion

        /// <summary>
        /// 绑定后解析移动节点和角色控制器。
        /// </summary>
        protected override void OnBound(EntityCharacter target)
        {
            _mesh = transform.Find($"{EntityVisualPresentation.VISUAL_CHILD_NAME}/{MESH_CHILD_NAME}");
            _controller = GetComponent<CharacterController>();

            _config = Config.movementConfig;
        }
        
        /// <summary>
        /// 直接设置实体根位置
        /// </summary>
        public void Teleport(Vector3 position)
        {
            bool wasEnabled = _controller && _controller.enabled;
            if (wasEnabled) _controller.enabled = false;

            transform.position = position;

            if (wasEnabled) _controller.enabled = true;
        }

        /// <summary>
        /// 按视角相对移动输入，将 mesh 转向该目标朝向；不旋转根节点
        /// </summary>
        public void Rotate(Vector2 move, float viewYaw, float deltaTime)
        {
            if (deltaTime <= 0f) return;

            Vector3 planarDirection = move.RotateVectorY(viewYaw).ToWorld();
            if (planarDirection.sqrMagnitude <= Mathf.Epsilon)
            {
                // AngularVelocity = Vector3.zero;
                return;
            }

            Quaternion previousRotation = _mesh.rotation;
            Quaternion targetRotation = Quaternion.LookRotation(planarDirection.normalized, Vector3.up);
            _mesh.rotation = Quaternion.RotateTowards(previousRotation, targetRotation, 
                _config.meshTurnSpeed * deltaTime);

            // Quaternion deltaRotation = _mesh.rotation * Quaternion.Inverse(previousRotation);
            // deltaRotation.ToAngleAxis(out float angle, out Vector3 axis);
            // if (angle > 180f) angle -= 360f;
            // AngularVelocity = axis.sqrMagnitude > Mathf.Epsilon ? axis.normalized * (angle / deltaTime) : Vector3.zero;
        }

        /// <summary>
        /// 立刻将模型朝向旋转到目标朝向
        /// </summary>
        public void RotateTo(float viewYaw)
        {
            _mesh.rotation = Quaternion.Euler(0f, viewYaw, 0f);
        }

        /// <summary>
        /// 顺时针旋转给定角度
        /// </summary>
        public void Rotate(float deltaAngle)
        {
            _mesh.Rotate(Vector3.up, deltaAngle);
        }

        /// <summary>
        /// 纯动画驱动位移，忽视重力
        /// </summary>
        public void Move(float inputThreshold, Vector3 deltaPos)
        {
            if(!_controller) return;
            
            UpdateMoveVectorLength(inputThreshold);
            
            Vector3 forward = _lastMoveDir;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 movement = right * deltaPos.x + forward * deltaPos.z + Vector3.up * deltaPos.y; 
            _controller.Move(movement);
        }
        
        /// <summary>
        /// 沿模型水平朝向计算移动向量，输入仅提供幅度，决定应用的速度程度，不决定方向
        /// </summary>
        private void UpdateMoveVectorLength(float input)
        {
            if (input <= Mathf.Epsilon)
            {
                _lastMoveDir = Vector3.zero;
                return;
            }

            Vector3 meshForward = _mesh.forward;
            meshForward.y = 0f;
            if (meshForward.sqrMagnitude <= Mathf.Epsilon)
            {
                meshForward = Vector3.forward;
            }

            _lastMoveDir = meshForward.normalized * input;
        }

        #region 快照逻辑
        
        /// <summary>
        /// 按 Replica 切换驱动 CharacterController 或静态胶囊。
        /// </summary>
        public override void SetReplicaMode(bool isReplica)
        {
            if (isReplica)
            {
                _controller = GetComponent<CharacterController>();
                if (_controller) _controller.enabled = false;

                CapsuleCollider collider = gameObject.GetOrAddComponent<CapsuleCollider>();
                collider.height = _config.height;
                collider.radius = _config.radius;
                collider.center = new Vector3(0, _config.height / 2, 0);
            }
            else
            {
                _controller = gameObject.GetOrAddComponent<CharacterController>();
                _controller.height = _config.height;
                _controller.radius = _config.radius;
                _controller.skinWidth = 0.0001f;
                _controller.minMoveDistance = 0f;
                _controller.center = new Vector3(0, _config.height / 2, 0);
                _controller.enabled = true;
            }
        }

        /// <summary>
        /// 直接应用 mesh 世界空间旋转；根节点保持单位旋转
        /// </summary>
        public void Restore(Quaternion rotation)
        {
            _mesh.rotation = MathUtils.SafeNormalize(rotation);
            // AngularVelocity = angularVelocity;
        }

        /// <summary>
        /// 捕获移动模块完整回滚状态
        /// </summary>
        public override MovementSnapshot CaptureSnapshot()
        {
            return new MovementSnapshot
            {
                rootPosition = Position,
                meshRotation = Rotation,
                // rootLinearVelocity = LinearVelocity,
                // meshAngularVelocity = AngularVelocity,
                lastMoveDirection = _lastMoveDir,
            };
        }

        /// <summary>
        /// 恢复位置、姿态和全部移动内部状态
        /// </summary>
        public override void RestoreSnapshot(in MovementSnapshot state)
        {
            Teleport(state.rootPosition);
            // Restore(state.meshRotation, state.meshAngularVelocity);
            Restore(state.meshRotation);
            // LinearVelocity = state.rootLinearVelocity;
            // LinearVelocity = Vector3.zero;
            _lastMoveDir = state.lastMoveDirection;
        }

        #endregion
        
        /// <summary>
        /// 清掉上一场留下的移动信息
        /// </summary>
        public void ResetMotion()
        {
            _lastMoveDir = Vector3.zero;
            // LinearVelocity = Vector3.zero;
            // AngularVelocity = Vector3.zero;
        }
        
        public override void Reset()
        {
            ResetMotion();
            Restore(Quaternion.identity);
        }
    }
}
