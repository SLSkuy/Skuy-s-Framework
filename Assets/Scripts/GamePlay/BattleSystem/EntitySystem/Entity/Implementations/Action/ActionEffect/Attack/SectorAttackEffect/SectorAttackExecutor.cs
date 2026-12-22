#if UNITY_EDITOR
using System;
#endif
using System.Collections.Generic;
using UnityEngine;

namespace GamePlay.BattleSystem.ActionEffects
{
    /// <summary>在命中窗口内检测扇形柱体中的受击点，每个实体结算一次。</summary>
    public class SectorAttackExecutor : BaseActionEffectExecutor
    {
        private readonly HashSet<EntityCharacter> _hits = new();
        private Collider[] _overlapResults = new Collider[32];
        
        private readonly AttributeModule _attribute;
        private readonly MovementModule _movement;
        
        private SectorAttackEffect _effect;
        private bool _isAttacking;

        public SectorAttackExecutor(EntityCharacter character) : base(character)
        {
            _attribute = character.Context.Get<AttributeModule>();
            _movement = character.Context.Get<MovementModule>();
        }

        public override void StartEffect(ActionEffect effect, in ActionContext context)
        {
            _effect = (SectorAttackEffect)effect;
            _isAttacking = true;
        }

        public override void Tick(float deltaTime)
        {
            if(!_isAttacking) return;
            if (_effect == null) return;

            Quaternion rotation = _movement.Rotation;
            Vector3 origin = _movement.Position + rotation * _effect.originOffset;
            Quaternion facing = rotation * Quaternion.Euler(_effect.rotationOffset);
            float radius = _effect.radius;
            float angle = _effect.angle;
            float height = _effect.height;

#if UNITY_EDITOR
            RecordGizmos(origin, facing, radius, angle, height);
#endif

            Physics.SyncTransforms();
            
            Vector3 center = origin + facing * (Vector3.up * (height * 0.5f));
            Vector3 halfExtents = new Vector3(radius, height * 0.5f, radius);
            int layerMask = _character.Context.Config.Attack.targetLayerMask;
            int hitCount;
            while (true)
            {
                hitCount = Physics.OverlapBoxNonAlloc(center, halfExtents, _overlapResults, facing,
                    layerMask, QueryTriggerInteraction.Collide);
                if (hitCount < _overlapResults.Length) break;
                _overlapResults = new Collider[_overlapResults.Length * 2];
            }

            Quaternion inverseFacing = Quaternion.Inverse(facing);
            float radiusSquared = radius * radius;
            float halfAngleCosine = Mathf.Cos(angle * 0.5f * Mathf.Deg2Rad);
            for (int i = 0; i < hitCount; i++)
            {
                Collider collider = _overlapResults[i];
                _overlapResults[i] = null;

                if (!collider.TryGetComponent(out DamagedBox hurtBox)) continue;
                Vector3 localCenter = inverseFacing * (collider.bounds.center - origin);
                if (localCenter.y < 0f || localCenter.y > height) continue;

                float distanceSquared = localCenter.x * localCenter.x + localCenter.z * localCenter.z;
                if (distanceSquared > radiusSquared) continue;
                if (angle < 360f && localCenter.z < Mathf.Sqrt(distanceSquared) * halfAngleCosine) continue;

                EntityCharacter target = hurtBox.Owner;
                if (target == _character || !_hits.Add(target)) continue;
                target.Context.Get<AttributeModule>().Damage(_attribute);
            }
        }

        public override void StopEffect()
        {
            _isAttacking = false;
            _effect = null;
            _hits.Clear();
        }

        #region DEBUG

#if UNITY_EDITOR
        private readonly Queue<(Vector3 Origin, Quaternion Facing, float Radius, float Angle, float Height,
            float VisibleUntil)> _queryGizmos = new();

        private void RecordGizmos(Vector3 origin, Quaternion facing, float radius, float angle, float height)
        {
            float now = Time.unscaledTime;
            RemoveExpiredGizmos(now);
            _queryGizmos.Enqueue((origin, facing, radius, angle, height, now + GlobalConst.GIZMOS_VISIBLE_TIME));
        }

        internal void DrawGizmos()
        {
            RemoveExpiredGizmos(Time.unscaledTime);
            if (_queryGizmos.Count == 0) return;

            Color previousColor = Gizmos.color;
            Matrix4x4 previousMatrix = Gizmos.matrix;
            Gizmos.color = Color.yellow;
            Gizmos.matrix = Matrix4x4.identity;
            foreach (var query in _queryGizmos)
            {
                DrawWireSector(query.Origin, query.Facing, query.Radius, query.Angle, query.Height, Gizmos.DrawLine);
            }
            Gizmos.matrix = previousMatrix;
            Gizmos.color = previousColor;
        }

        /// <summary>绘制扇形柱体的上下边界和侧边，供实战 Gizmos 与技能预览共用。</summary>
        public static void DrawWireSector(Vector3 origin, Quaternion facing, float radius, float angle,
            float height, Action<Vector3, Vector3> drawLine)
        {
            int segments = Mathf.CeilToInt(angle / 10f);
            float halfAngle = angle * 0.5f;
            Vector3 topOffset = facing * (Vector3.up * height);
            Vector3 first = origin + facing * (Quaternion.Euler(0f, -halfAngle, 0f) * Vector3.forward * radius);
            Vector3 previous = first;
            drawLine(first, first + topOffset);
            for (int i = 1; i <= segments; i++)
            {
                float yaw = Mathf.Lerp(-halfAngle, halfAngle, (float)i / segments);
                Vector3 point = origin + facing * (Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * radius);
                drawLine(previous, point);
                drawLine(previous + topOffset, point + topOffset);
                if (i == segments || i % 3 == 0) drawLine(point, point + topOffset);
                previous = point;
            }

            if (angle >= 360f) return;
            drawLine(origin, origin + topOffset);
            drawLine(origin, first);
            drawLine(origin, previous);
            drawLine(origin + topOffset, first + topOffset);
            drawLine(origin + topOffset, previous + topOffset);
        }

        private void RemoveExpiredGizmos(float now)
        {
            while (_queryGizmos.Count > 0 && _queryGizmos.Peek().VisibleUntil <= now)
            {
                _queryGizmos.Dequeue();
            }
        }
#endif

        #endregion
    }
}
