using Framework;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 锁定视角组件（玩家特有）
    /// </summary>
    public class LockOnModule : EntityModuleBase
    {
        private PlayerIdentity _identity;
        
        private const float SEARCH_RADIUS = 15f;
        private const float MIN_VIEW_ALIGNMENT = 0.5f; // cos(60°)
        
        private CameraManager _cameraManager;
        private ViewModule _view;
        
        private Collider[] _overlapResults = new Collider[16];
        private EntityCharacter _lockTarget;
        private Transform _lockTargetTransform;
        
        #region 属性
        public override ModuleType Type => ModuleType.LockOn;
        public bool IsFocus => _lockTarget;
        #endregion
        
        public void Lock(EntityCharacter character = null)
        {
            if (_lockTarget)
            {
                UnlockTarget();
            }
            else
            {
                LockTarget(character);
            }
        }
        
        /// <summary>
        /// 更新当前视角朝向
        /// </summary>
        public void UpdateView()
        {
            if(_identity.IsLocalPlayer)
                _view.Restore(_cameraManager.MainCamera.transform.rotation);
            else
            {
                // 非本地玩家直接将视野对准
                Vector3 dir = _lockTargetTransform.position - _view.Orientation.position;
                Quaternion rotation = Quaternion.LookRotation(dir);
                _view.Restore(rotation);
            }
        }

        private void LockTarget(EntityCharacter character)
        {
            _lockTarget = character ? character : SearchBestTarget();
            if (!_lockTarget) return;
            
            _lockTarget.Context.Get<AttributeModule>().OnHealthEmpty += OnTargetDestroy;
            _lockTargetTransform = _lockTarget.Context.Get<ViewModule>().Orientation;
            
            _cameraManager.SetLookAt(GameCameraState.Lock, _lockTargetTransform);
            _cameraManager.SwitchTo(GameCameraState.Lock);
        }

        private void UnlockTarget()
        {
            _lockTarget.Context.Get<AttributeModule>().OnHealthEmpty -= OnTargetDestroy;
            _lockTarget = null;
            
            _cameraManager.SwitchTo(GameCameraState.Normal);
        }

        private EntityCharacter SearchBestTarget()
        {
            Vector3 origin = Character.transform.position;
            
            // 球形范围内搜索所有实体
            int hitCount;
            while (true)
            {
                hitCount = Physics.OverlapSphereNonAlloc(origin, SEARCH_RADIUS, _overlapResults,
                    GlobalConst.EnemyLayerMask, QueryTriggerInteraction.Collide);
                if (hitCount < _overlapResults.Length) break;

                _overlapResults = new Collider[_overlapResults.Length * 2];
            }

            EntityCharacter bestTarget = null;
            float bestAlignment = MIN_VIEW_ALIGNMENT;
            float bestDistanceSquared = float.PositiveInfinity;
            for (int i = 0; i < hitCount; i++)
            {
                Collider collider = _overlapResults[i];
                _overlapResults[i] = null;
                if (!collider.TryGetComponent(out DamagedBox hurtBox)) continue;
                if (hurtBox.Owner is not EnemyCharacter target) continue;

                // 计算目标位置信息
                Vector3 targetPosition = target.Context.Get<ViewModule>().Orientation.position;
                Vector3 direction = targetPosition - _view.Orientation.position;
                float alignment = Vector3.Dot(_view.Orientation.forward, direction.normalized);
                float distanceSquared = (target.transform.position - origin).sqrMagnitude;
                
                // 更新最优目标选择
                if (distanceSquared > SEARCH_RADIUS * SEARCH_RADIUS || alignment < bestAlignment) continue;
                if (Mathf.Approximately(alignment, bestAlignment) && distanceSquared >= bestDistanceSquared) continue;
                if (target.Context.Get<AttributeModule>().IsHealthEmpty) continue;

                bestTarget = target;
                bestAlignment = alignment;
                bestDistanceSquared = distanceSquared;
            }
            
            return bestTarget;
        }
        
        #region 事件回调

        private void OnTargetDestroy()
        {
            UnlockTarget();
        }

        #endregion

        #region 生命周期
        
        protected override void OnBound(EntityCharacter target)
        {
            _identity = GetComponent<PlayerIdentity>();
            _cameraManager = Global.Get<CameraManager>();
            _view = Context.Get<ViewModule>();
        }
        
        public override void Reset()
        {
            if (_lockTarget) UnlockTarget();
        }

        #endregion
    }
}