using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using PhysicsShape = Unity.Physics;

namespace GamePlay.BattleSystem.ActionEffects
{
    // TODO: 重构，重新设计受击区域，不再使用Unity Collider
    public class WeaponAnchorSweepExecutor : BaseActionEffectExecutor
    {
        private readonly HashSet<EntityCharacter> _hits = new();
        private Collider[] _overlapResults = new Collider[32];

        private readonly AttributeModule _attribute;
        private readonly EquipmentModule _equipment;
        private WeaponAnchor _weaponAnchor;

        private Vector3[] _samplePoints;
        private Vector3[] _lastSamplePositions;
        private Vector3[] _currentSamplePositions;
        private bool _isAttacking;

        public WeaponAnchorSweepExecutor(EntityCharacter character) : base(character)
        {
            _attribute = character.Context.Get<AttributeModule>();
            _equipment = character.Context.Get<EquipmentModule>();
        }

        public override void StartEffect(ActionEffect effect, in ActionContext context)
        {
            if (effect is not WeaponAnchorSweepEffect weaponEffect) return;

            _hits.Clear();
#if UNITY_EDITOR
            _gizmoPointsVisibleUntil = 0f;
#endif
            _samplePoints = weaponEffect.samplePoints;
            int pointCount = _samplePoints.Length;
            _weaponAnchor = _equipment.WeaponAnchor;
            _isAttacking = _weaponAnchor && pointCount >= 2;
            if (!_isAttacking) return;

            if (_lastSamplePositions == null || _lastSamplePositions.Length < pointCount)
            {
                _lastSamplePositions = new Vector3[pointCount];
                _currentSamplePositions = new Vector3[pointCount];
            }

            SampleWorldPositions(_lastSamplePositions);
        }

        public override void Tick(float deltaTime)
        {
            if (!_isAttacking) return;
            if (!_weaponAnchor || _weaponAnchor != _equipment.WeaponAnchor)
            {
                StopEffect();
                return;
            }

            SampleWorldPositions(_currentSamplePositions);
#if UNITY_EDITOR
            RecordGizmos();
#endif
            Physics.SyncTransforms();

            for (int i = 1; i < _samplePoints.Length; i++)
            {
                CheckSweepFace(_lastSamplePositions[i - 1], _lastSamplePositions[i],
                    _currentSamplePositions[i], _currentSamplePositions[i - 1]);
            }

            (_lastSamplePositions, _currentSamplePositions) = (_currentSamplePositions, _lastSamplePositions);
        }

        public override void StopEffect()
        {
            _isAttacking = false;
            _weaponAnchor = null;
            _hits.Clear();
        }

        /// <summary>以武器挂点的位置和朝向为基准，将米制偏移转换到世界空间。</summary>
        public static Matrix4x4 GetSampleMatrix(Transform anchor)
        {
            return Matrix4x4.TRS(anchor.position, anchor.rotation, Vector3.one);
        }

        private void SampleWorldPositions(Vector3[] positions)
        {
            Matrix4x4 localToWorld = GetSampleMatrix(_weaponAnchor.transform);
            for (int i = 0; i < _samplePoints.Length; i++)
            {
                positions[i] = localToWorld.MultiplyPoint3x4(_samplePoints[i]);
            }
        }

        private void CheckSweepFace(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            // 四点可能不共面，沿对角线拆成两个零厚度三角形。
            bool hasFirstTriangle = HasTriangleArea(a, b, c);
            bool hasSecondTriangle = HasTriangleArea(a, c, d);
            if (!hasFirstTriangle && !hasSecondTriangle) return;

            Vector3 min = Vector3.Min(Vector3.Min(a, b), Vector3.Min(c, d));
            Vector3 max = Vector3.Max(Vector3.Max(a, b), Vector3.Max(c, d));
            Vector3 center = min + (max - min) * 0.5f;
            // 给粗筛盒的零长度轴保留查询余量，命中仍由三角形决定。
            Vector3 halfExtents = Vector3.Max((max - min) * 0.5f, Vector3.one * 0.00001f);

            int layerMask = _character.Context.Config.Attack.targetLayerMask;
            int hitCount;
            while (true)
            {
                hitCount = Physics.OverlapBoxNonAlloc(center, halfExtents, _overlapResults,
                    Quaternion.identity, layerMask, QueryTriggerInteraction.Collide);
                if (hitCount < _overlapResults.Length) break;

                _overlapResults = new Collider[_overlapResults.Length * 2];
            }

            if (hitCount == 0) return;

            BlobAssetReference<PhysicsShape.Collider> firstTriangle = default;
            BlobAssetReference<PhysicsShape.Collider> secondTriangle = default;
            try
            {
                if (hasFirstTriangle) firstTriangle = PhysicsShape.PolygonCollider.CreateTriangle(a, b, c);
                if (hasSecondTriangle) secondTriangle = PhysicsShape.PolygonCollider.CreateTriangle(a, c, d);

                for (int i = 0; i < hitCount; i++)
                {
                    Collider collider = _overlapResults[i];
                    if (!collider.TryGetComponent(out DamagedBox hurtBox)) continue;

                    EntityCharacter target = hurtBox.Owner;
                    if (_hits.Contains(target)) continue;

                    BlobAssetReference<PhysicsShape.Collider> hurtShape = CreateHurtShape(collider);
                    if (!hurtShape.IsCreated) continue;

                    using (hurtShape)
                    {
                        if (!IntersectsTriangle(hurtShape, firstTriangle) &&
                            !IntersectsTriangle(hurtShape, secondTriangle)) continue;
                    }

                    _hits.Add(target);
                    target.Context.Get<AttributeModule>().Damage(_attribute);
                }
            }
            finally
            {
                if (firstTriangle.IsCreated) firstTriangle.Dispose();
                if (secondTriangle.IsCreated) secondTriangle.Dispose();
                System.Array.Clear(_overlapResults, 0, hitCount);
            }
        }

        private static bool HasTriangleArea(Vector3 a, Vector3 b, Vector3 c)
        {
            return Vector3.Cross(b - a, c - a).sqrMagnitude > 0f;
        }

        private static bool IntersectsTriangle(BlobAssetReference<PhysicsShape.Collider> hurtShape,
            BlobAssetReference<PhysicsShape.Collider> triangle)
        {
            if (!triangle.IsCreated) return false;

            // 距离查询使用开区间，略提高上限以取得恰好接触的结果。
            PhysicsShape.ColliderDistanceInput input = new(triangle, 0.00001f, RigidTransform.identity);
            return hurtShape.Value.CalculateDistance(input, out PhysicsShape.DistanceHit hit) && hit.Distance <= 0f;
        }

        private static BlobAssetReference<PhysicsShape.Collider> CreateHurtShape(Collider collider)
        {
            Transform shapeTransform = collider.transform;
            float3 scale = math.abs((float3)shapeTransform.lossyScale);

            switch (collider)
            {
                case CapsuleCollider capsule:
                {
                    int axis = capsule.direction;
                    float radius = capsule.radius * math.max(scale[(axis + 1) % 3], scale[(axis + 2) % 3]);
                    float halfSegment = math.max(0f, capsule.height * scale[axis] * 0.5f - radius);
                    Vector3 localAxis = Vector3.zero;
                    localAxis[axis] = 1f;
                    Vector3 offset = shapeTransform.TransformDirection(localAxis) * halfSegment;
                    Vector3 center = shapeTransform.TransformPoint(capsule.center);
                    return PhysicsShape.CapsuleCollider.Create(new PhysicsShape.CapsuleGeometry
                    {
                        Vertex0 = center - offset,
                        Vertex1 = center + offset,
                        Radius = radius
                    });
                }
                case SphereCollider sphere:
                    return PhysicsShape.SphereCollider.Create(new PhysicsShape.SphereGeometry
                    {
                        Center = shapeTransform.TransformPoint(sphere.center),
                        Radius = sphere.radius * math.cmax(scale)
                    });
                case BoxCollider box:
                    return PhysicsShape.BoxCollider.Create(new PhysicsShape.BoxGeometry
                    {
                        Center = shapeTransform.TransformPoint(box.center),
                        Orientation = shapeTransform.rotation,
                        Size = (float3)box.size * scale,
                        BevelRadius = 0f
                    });
                default:
                    return default;
            }
        }

        #region DEBUG

#if UNITY_EDITOR
        private readonly Queue<(Vector3 Start, Vector3 End, float VisibleUntil)> _gizmoLines = new();
        private float _gizmoPointsVisibleUntil;

        internal void DrawGizmos()
        {
            float now = Time.unscaledTime;
            RemoveExpiredGizmoLines(now);
            bool showPoints = now < _gizmoPointsVisibleUntil;
            if (!showPoints && _gizmoLines.Count == 0) return;

            Color previousColor = Gizmos.color;
            Matrix4x4 previousMatrix = Gizmos.matrix;
            Gizmos.color = Color.yellow;
            Gizmos.matrix = Matrix4x4.identity;
            foreach ((Vector3 start, Vector3 end, float _) in _gizmoLines)
            {
                Gizmos.DrawLine(start, end);
            }
            if (showPoints)
            {
                for (int i = 0; i < _samplePoints.Length; i++)
                {
                    Gizmos.DrawSphere(_lastSamplePositions[i], 0.015f);
                }
            }
            Gizmos.matrix = previousMatrix;
            Gizmos.color = previousColor;
        }

        private void RecordGizmos()
        {
            float now = Time.unscaledTime;
            RemoveExpiredGizmoLines(now);
            float visibleUntil = now + GlobalConst.GIZMOS_VISIBLE_TIME;
            _gizmoPointsVisibleUntil = visibleUntil;
            for (int i = 0; i < _samplePoints.Length; i++)
            {
                Vector3 currentPoint = _currentSamplePositions[i];
                Vector3 lastPoint = _lastSamplePositions[i];
                _gizmoLines.Enqueue((lastPoint, currentPoint, visibleUntil));
                if (i > 0)
                {
                    _gizmoLines.Enqueue((_currentSamplePositions[i - 1], currentPoint, visibleUntil));
                    _gizmoLines.Enqueue((_lastSamplePositions[i - 1], lastPoint, visibleUntil));
                }
            }
        }

        private void RemoveExpiredGizmoLines(float now)
        {
            while (_gizmoLines.Count > 0 && _gizmoLines.Peek().VisibleUntil <= now)
            {
                _gizmoLines.Dequeue();
            }
        }
#endif

        #endregion
    }
}
