using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>按位置、方向和目标层查询范围内的有效战斗目标。</summary>
    public sealed class TargetLockModule : EntityModuleBase
    {
        private Collider[] _overlapResults = new Collider[16];

        #region 属性
        public override ModuleType Type => ModuleType.TargetLock;
        #endregion

        /// <summary>优先选取最接近水平参考方向的目标，方向相同时优先选近处目标。</summary>
        public EntityCharacter SearchBestTarget(Vector3 origin, Vector3 direction, LayerMask targetLayers,
            float range, float halfAngle)
        {
            if (range <= 0f || targetLayers.value == 0) return null;

            direction.y = 0f;
            direction.Normalize();
            float minAlignment = Mathf.Cos(halfAngle * Mathf.Deg2Rad);
            float rangeSquared = range * range;

            Physics.SyncTransforms();
            int hitCount;
            while (true)
            {
                hitCount = Physics.OverlapSphereNonAlloc(origin, range, _overlapResults,
                    targetLayers, QueryTriggerInteraction.Collide);
                if (hitCount < _overlapResults.Length) break;

                _overlapResults = new Collider[_overlapResults.Length * 2];
            }

            EntityCharacter bestTarget = null;
            float bestAlignment = minAlignment;
            float bestDistanceSquared = float.PositiveInfinity;
            for (int i = 0; i < hitCount; i++)
            {
                Collider collider = _overlapResults[i];
                _overlapResults[i] = null;
                if (!collider.TryGetComponent(out DamagedBox hurtBox)) continue;

                EntityCharacter target = hurtBox.Owner;
                if (!target || target == Character || !target.isActiveAndEnabled || !target.IsInitialized) continue;

                Vector3 offset = target.transform.position - origin;
                float distanceSquared = offset.sqrMagnitude;
                if (distanceSquared > rangeSquared) continue;

                offset.y = 0f;
                float alignment = offset == Vector3.zero || direction == Vector3.zero
                    ? 1f
                    : Mathf.Clamp(Vector3.Dot(direction, offset.normalized), -1f, 1f);
                if (alignment < bestAlignment ||
                    (alignment == bestAlignment && distanceSquared >= bestDistanceSquared)) continue;
                if (target.Context.Get<AttributeModule>().IsHealthEmpty) continue;

                bestTarget = target;
                bestAlignment = alignment;
                bestDistanceSquared = distanceSquared;
            }

            return bestTarget;
        }
    }
}
