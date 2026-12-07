using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 攻击吸附，目标锁定组件组件
    /// </summary>
    public class TargetLockModule : EntityModuleBase
    {
        private ViewModule _view;
        private AbilityModule _ability;
        
        private Collider[] _overlapResults = new Collider[16];
        private EntityCharacter _lockTarget;

        #region 属性
        public override ModuleType Type => ModuleType.TargetLock;
        #endregion

        /// <summary>
        /// 优先选取最接近水平参考方向的目标，方向相同时优先选近处目标
        /// </summary>
        public EntityCharacter SearchBestTarget(LayerMask targetLayers, float range, float halfAngle)
        {
            Vector3 origin = Character.transform.position;
            
            // 球形范围内搜索所有实体
            int hitCount;
            while (true)
            {
                hitCount = Physics.OverlapSphereNonAlloc(origin, range, _overlapResults,
                    targetLayers, QueryTriggerInteraction.Collide);
                if (hitCount < _overlapResults.Length) break;

                _overlapResults = new Collider[_overlapResults.Length * 2];
            }

            EnemyCharacter bestTarget = null;
            float bestAlignment = halfAngle;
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
                if (distanceSquared > range * range || alignment < bestAlignment) continue;
                if (Mathf.Approximately(alignment, bestAlignment) && distanceSquared >= bestDistanceSquared) continue;
                if (target.Context.Get<AttributeModule>().IsHealthEmpty) continue;

                bestTarget = target;
                bestAlignment = alignment;
                bestDistanceSquared = distanceSquared;
            }
            
            return bestTarget;
        }

        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            _view = Context.Get<ViewModule>();
            _ability = Context.Get<AbilityModule>();
        }

        #endregion
    }
}
