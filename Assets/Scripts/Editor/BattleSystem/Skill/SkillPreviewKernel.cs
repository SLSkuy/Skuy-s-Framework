using System;
using System.Collections.Generic;
using System.Linq;
using Framework;
using GamePlay;
using GamePlay.BattleSystem;
using GamePlay.DataProxy;
using UnityEditor;
using UnityEngine;
using YooAsset;
using Object = UnityEngine.Object;

namespace Editor
{
    /// <summary>
    /// 仅供技能场景使用的本地模拟，角色不进对象池，避免复用上一轮绑定的技能实例
    /// </summary>
    internal sealed class SkillPreviewKernel : SubSystemBase
    {
        private readonly List<SimulationPlayer> _targets = new();
        private readonly EntityResConfigProxy _resources = Global.GetDataProxy<EntityResConfigProxy>();
        private EnemyEntityConfig _config;
        private SkillTargetLayout _layout;
        private uint _enemyId;
        private Camera _camera;
        private SkillTargetLabels _labels;
        private bool _alignAfterBirth;

        #region 属性
        private Simulator Kernel { get; set; }
        public override int Priority => (int)GamePlaySystemPriority.BattleManager + 1;
        internal EnemyCharacter Enemy { get; private set; }
        internal IReadOnlyList<SimulationPlayer> Targets => _targets;
        internal string LockedTargetText
        {
            get
            {
                EntityCharacter target = Enemy.Context.LockTarget;
                if (!target) return "未锁定";
                int index = _targets.FindIndex(player => player.Character == target);
                string name = index < 0 ? target.name : $"靶子 {index + 1}";
                return $"{name}  ·  {Mathf.Sqrt(Enemy.GetTargetPlanarDistanceSquared()):F2} m";
            }
        }
        #endregion

        internal static string CheckPrefab(GameObject actor)
        {
            if (!actor.TryGetComponent(out EnemyCharacter enemy) || !actor.TryGetComponent<EntityIdentity>(out _))
                return $"无法试放：预制体 {actor.name} 缺少 EnemyCharacter 或 EntityIdentity 组件。";
            using SerializedObject data = new(enemy);
            Object main = data.FindProperty("mainBehaviorTree").objectReferenceValue;
            Object skill = data.FindProperty("skillBehaviorTree").objectReferenceValue;
            if (!main && !skill)
                return $"无法试放：预制体 {actor.name} 的 EnemyCharacter 尚未绑定主行为树和技能行为树。请在预制体上为 EnemyCharacter 绑定两个独立的 BehaviorTree 组件。";
            if (!main)
                return $"无法试放：预制体 {actor.name} 的 EnemyCharacter 尚未绑定主行为树（mainBehaviorTree）。请在预制体上为其绑定 BehaviorTree 组件。";
            if (!skill)
                return $"无法试放：预制体 {actor.name} 的 EnemyCharacter 尚未绑定技能行为树（skillBehaviorTree）。请在预制体上为其绑定独立的 BehaviorTree 组件。";
            if (main == skill)
                return $"无法试放：预制体 {actor.name} 的主行为树和技能行为树指向同一组件。请为 EnemyCharacter 分别绑定两个独立的 BehaviorTree 组件。";
            return null;
        }

        /// <summary>
        /// 在绑定能力之前替换实例的配置，原始预制体和技能表保持不变
        /// </summary>
        internal void SpawnEnemy(ushort id, SkillTable snapshot)
        {
            ClearActors();
            GameObject actor = Spawn(id, Vector3.zero);
            try
            {
                string issue = CheckPrefab(actor);
                if (issue != null) throw new InvalidOperationException(issue);
                EnemyCharacter enemy = actor.GetComponent<EnemyCharacter>();
                EntityIdentity identity = actor.GetComponent<EntityIdentity>();

                _config = Object.Instantiate((EnemyEntityConfig)enemy.config);
                _config.skillTable = snapshot;
                enemy.config = _config;
                _enemyId = Kernel.EntityManager.AllocateId(true);
                identity.BindInfo(_enemyId, EntityType.Enemy, EntityRole.AI);
                enemy.Init();
                // 出生可能同步完成，也可能等待出生动作。两条路径都在主树首次 Tick 前停止。
                EnemyAttackModule attack = enemy.Get<EnemyAttackModule>();
                attack.SetEnabled(false);
                enemy.Context.Events.BornAnimationFinished += OnEnemyBorn;
                Kernel.Register(new SimulationEntity(identity, enemy, id));
                Enemy = enemy;
            }
            catch
            {
                Global.Release(actor);
                ClearActors();
                throw;
            }
        }

        internal string PlaceTargets(SkillTargetLayout layout)
        {
            ushort id = _resources.DefaultPlayerResourceId;
            EntityConfig player = _resources.Resources.First(entry => entry.id == id).config;
            string error = layout.Validate(Enemy.config.movementConfig.radius, player.movementConfig.radius);
            if (error != null) return error;

            Vector3 forward = Vector3.ProjectOnPlane(Enemy.OrientationForward, Vector3.up).normalized;
            Vector3 origin = Enemy.transform.position;
            Vector3[] offsets = new Vector3[layout.TargetCount];
            for (int i = 0; i < offsets.Length; i++)
            {
                offsets[i] = layout.Offset(i, forward);
                Vector3 position = origin + offsets[i];
                if (Mathf.Abs(position.x) > 99 || Mathf.Abs(position.z) > 99)
                    return "站位超出训练场，请缩短距离或间距。";
            }

            _layout = layout;
            Enemy.ClearTarget();
            while (_targets.Count > offsets.Length) RemoveLastTarget();
            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 position = origin + offsets[i];
                if (i == _targets.Count) AddTarget(id, position);
                PlayerCharacter target = _targets[i].Character;
                PlayerSnapshot pose = target.CaptureSnapshot();
                pose.movement.rootPosition = position;
                pose.movement.meshRotation = Quaternion.LookRotation(-offsets[i]);
                pose.view.yaw = pose.movement.meshRotation.eulerAngles.y;
                target.ApplySnapshotAndVisual(pose);
            }
            Physics.SyncTransforms();
            return null;
        }

        internal void RemoveTargets()
        {
            Enemy.ClearTarget();
            while (_targets.Count > 0) RemoveLastTarget();
        }

        private void AddTarget(ushort id, Vector3 position)
        {
            GameObject actor = Spawn(id, position);
            try
            {
                actor.name = $"靶子 {_targets.Count + 1}";
                PlayerIdentity identity = actor.GetComponent<PlayerIdentity>();
                identity.BindInfo(Kernel.EntityManager.AllocateId(), EntityType.Player, EntityRole.Authority);
                identity.BindPlayerID(Guid.NewGuid());
                PlayerCharacter player = actor.GetComponent<PlayerCharacter>();
                player.Init();
                SimulationPlayer target = new(identity, player, id);
                Kernel.Register(target);
                _targets.Add(target);
            }
            catch
            {
                Global.Release(actor);
                throw;
            }
        }

        private void RemoveLastTarget()
        {
            SimulationPlayer target = _targets[^1];
            // 让旧受击盒在同一帧立即退出索敌查询。
            target.Character.gameObject.SetActive(false);
            Kernel.Unregister(target.Identity.EntityId);
            _targets.RemoveAt(_targets.Count - 1);
        }

        private GameObject Spawn(ushort id, Vector3 position)
        {
            return Global.InstantiateUnpooled(_resources.GetEntityLocation(id),
                new InstantiateOptions(true, position, Quaternion.identity));
        }

        private void OnEnemyBorn()
        {
            Enemy.Get<EnemyAttackModule>().StopBehaviourTree();
            _alignAfterBirth = true;
        }

        private void ClearActors()
        {
            if (Enemy)
            {
                Enemy.Context.Events.BornAnimationFinished -= OnEnemyBorn;
                Enemy.Get<SkillModule>().InterruptSkill();
                RemoveTargets();
                Enemy.gameObject.SetActive(false);
                Kernel.Unregister(_enemyId);
            }
            _alignAfterBirth = false;
            Enemy = null;
            if (_config) Object.Destroy(_config);
            _config = null;
        }

        #region 子系统生命周期
        public override void Init()
        {
            _camera = Camera.main;
            Kernel = SkillPreviewBattle.Start();
            _labels = new SkillTargetLabels();
        }

        public override void LateUpdate()
        {
            if (!Enemy) return;
            if (_alignAfterBirth)
            {
                _alignAfterBirth = false;
                if (_targets.Count > 0) PlaceTargets(_layout);
            }

            Bounds bounds = new(Enemy.transform.position, Vector3.zero);
            foreach (SimulationPlayer player in _targets) bounds.Encapsulate(player.Character.transform.position);
            Vector3 center = bounds.center + Vector3.up * 1.65f;
            float height = _layout.formation == SkillTargetLayout.Formation.Ring ? 1.2f : 0.55f;
            Quaternion rotation = Quaternion.LookRotation(new Vector3(-1, -height, 0.3f));
            Quaternion inverse = Quaternion.Inverse(rotation);
            float tan = Mathf.Tan(_camera.fieldOfView * Mathf.Deg2Rad * 0.5f);
            float depth = Mathf.Max(9, RequiredDepth(Enemy.transform.position));
            foreach (SimulationPlayer player in _targets)
                depth = Mathf.Max(depth, RequiredDepth(player.Character.transform.position));
            _camera.transform.SetPositionAndRotation(center - rotation * Vector3.forward * depth, rotation);
            _labels.Draw(_camera, _targets, Enemy.Context.LockTarget);

            // 对每个角色单独计算容纳它所需的镜头距离，兼顾近侧和远侧靶子。
            float RequiredDepth(Vector3 position)
            {
                Vector3 local = inverse * (position + Vector3.up * 1.65f - center);
                float x = (Mathf.Abs(local.x) + 2.2f) / _camera.aspect;
                float y = Mathf.Abs(local.y) + 2.5f;
                return Mathf.Max(x, y) / tan - local.z + 1;
            }
        }

        public override void Destroy()
        {
            ClearActors();
            _labels.Dispose();
            Global.UnregisterHandler<BattleServerHandler>();
        }
        #endregion
    }
}