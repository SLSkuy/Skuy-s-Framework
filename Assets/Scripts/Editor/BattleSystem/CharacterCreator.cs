using System;
using System.IO;
using System.Linq;
using GamePlay.BattleSystem;
using GamePlay.BattleSystem.Combo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Editor
{
    internal sealed class CharacterCreator
    {
        internal const string CONFIG_ROOT = "Assets/CombatConfigs/CharacterConfigs";
        private const string TEMPLATE_ROOT = CONFIG_ROOT + "/@EntityTemplate";
        private const string ENTITY_CONTROLLER = TEMPLATE_ROOT + "/Entity.controller";
        internal const string PREFAB_ROOT = "Assets/Prefabs/Entity";
        private const string PLACEHOLDER = "visual/mesh/替代模型";

        private readonly EntityTable _entities;
        private readonly GameObject _model;
        private readonly EntityType _type;
        private readonly string _name;
        private readonly string _folder;
        private readonly string _prefabPath;

        #region 属性
        public ushort? ResourceId { get; }
        public string ResourceName { get; }
        public Avatar Avatar { get; }
        public GameObject Template { get; }
        public EntityConfig Config { get; }
        #endregion

        public CharacterCreator(EntityTable entities, GameObject model, EntityType type, string characterName)
        {
            _entities = entities;
            _model = model;
            _name = characterName;
            _type = type;
            ResourceId = EntityAssetUtils.FindAvailableId(entities, type);
            ResourceName = $"{type}_{_name}";
            _folder = $"{CONFIG_ROOT}/{_name}";
            _prefabPath = $"{PREFAB_ROOT}/{ResourceName}.prefab";
            Template = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFAB_ROOT}/@{type}_Template.prefab");
            Config = AssetDatabase.LoadAssetAtPath<EntityConfig>(
                $"{TEMPLATE_ROOT}/{type}EntityConfig.asset");
            Avatar = model.GetComponentsInChildren<Animator>(true)
                .Select(animator => animator.avatar).FirstOrDefault(avatar => avatar && avatar.isValid);
            if (!Avatar)
                Avatar = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(model))
                    .OfType<Avatar>().FirstOrDefault(avatar => avatar.isValid);
        }

        public string Validate()
        {
            if (!AssetDatabase.IsMainAsset(_model) || !PrefabUtility.IsPartOfPrefabAsset(_model))
                return "请选择模型或预制体根资源。";
            if (!Avatar) return "未找到有效 Avatar，请检查模型的 Rig 导入设置。";
            if (!Template || !Template.GetComponent<Animator>() || !Template.transform.Find(PLACEHOLDER))
                return $"角色模板缺失，或缺少根 Animator、{PLACEHOLDER}。";
            if (_type == EntityType.Player
                ? !Template.GetComponent<PlayerCharacter>() || !Template.GetComponent<PlayerIdentity>() || Config is not PlayerEntityConfig
                : !Template.GetComponent<EnemyCharacter>() || !Template.GetComponent<EntityIdentity>() || Config is not EnemyEntityConfig)
                return "角色模板组件或配置模板与角色类型不匹配。";
            if (_type == EntityType.Enemy && !AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ENTITY_CONTROLLER))
                return $"缺少动画控制器模板 {ENTITY_CONTROLLER}";
            string name = _name;
            if (string.IsNullOrWhiteSpace(name) || name.StartsWith("@") || name.StartsWith(".") ||
                name.EndsWith(".") || name.Trim() != name || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                return "请输入有效的角色名称，不能包含路径符号或以 @、点开头。";
            if (!ResourceId.HasValue) return $"{_type} 的实体资源序号已用尽。";
            if (Directory.Exists(_folder) || File.Exists(_folder) || File.Exists(_prefabPath) ||
                _entities.entityResConfigs.Any(entry => string.Equals(entry.resName, ResourceName, StringComparison.OrdinalIgnoreCase)))
                return "同名角色目录或预制体已存在，请更换角色名称。";
            return null;
        }

        public EntityResConfig Create()
        {
            string error = Validate();
            if (error != null) throw new InvalidOperationException(error);
            ushort id = ResourceId.Value;
            if (_entities.entityResConfigs.Any(entry => entry.id == id) || ActionAssetUtils.LoadOwnedActions(id).Any())
                throw new InvalidOperationException($"资源 ID {id} 已被占用，请检查实体表和动作资源。");

            Scene scene = EditorSceneManager.NewPreviewScene();
            string folderGuid = null;
            try
            {
                GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(Template, scene);
                root.name = ResourceName;
                PrefabUtility.RecordPrefabInstancePropertyModifications(root);
                Transform placeholder = root.transform.Find(PLACEHOLDER);
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(_model, placeholder.parent);
                instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                instance.transform.localScale = Vector3.one;
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                // 变体不能删除继承的节点，隐藏模板占位模型。
                placeholder.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(placeholder.gameObject);
                foreach (Animator animator in instance.GetComponentsInChildren<Animator>(true))
                {
                    animator.enabled = false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
                }
                Animator rootAnimator = root.GetComponent<Animator>();
                rootAnimator.avatar = Avatar;
                PrefabUtility.RecordPrefabInstancePropertyModifications(rootAnimator);

                folderGuid = AssetDatabase.CreateFolder(CONFIG_ROOT, _name);
                if (string.IsNullOrEmpty(folderGuid) || AssetDatabase.GUIDToAssetPath(folderGuid) != _folder)
                    throw new IOException($"无法创建目录 {_folder}");

                foreach (string folder in new[] { "Behaviours", "LocomotionClips" })
                {
                    if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(_folder, folder)))
                        throw new IOException($"无法创建目录 {_folder}/{folder}");
                }

                string prefix = $"{_folder}/{_name}";
                ActionTable table = ScriptableObject.CreateInstance<ActionTable>();
                EntityConfig config = Object.Instantiate(Config);
                config.actionTable = table;
                AssetDatabase.CreateAsset(table, $"{prefix}ActionTable.asset");
                if (config is PlayerEntityConfig player)
                {
                    ComboConfig combo = ScriptableObject.CreateInstance<ComboConfig>();
                    combo.actionTable = table;
                    AssetDatabase.CreateAsset(combo, $"{prefix}BehaviourConfig.asset");
                    player.comboConfig = combo;
                }
                else if (config is EnemyEntityConfig enemy)
                {
                    SkillTable skillTable = enemy.skillTable
                        ? Object.Instantiate(enemy.skillTable)
                        : ScriptableObject.CreateInstance<SkillTable>();
                    AssetDatabase.CreateAsset(skillTable, $"{prefix}SkillTable.asset");
                    enemy.skillTable = skillTable;

                    string controllerPath = $"{prefix}.controller";
                    if (!AssetDatabase.CopyAsset(ENTITY_CONTROLLER, controllerPath))
                        throw new IOException($"无法复制动画控制器到 {controllerPath}");
                    RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
                    if (!controller) throw new IOException($"无法加载动画控制器 {controllerPath}");
                    config.animationConfig.animatorController = controller;
                }
                AssetDatabase.CreateAsset(config, $"{prefix}EntityConfig.asset");
                EntityCharacter character = root.GetComponent<EntityCharacter>();
                character.config = config;
                PrefabUtility.RecordPrefabInstancePropertyModifications(character);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, _prefabPath);
                if (!prefab) throw new IOException($"无法保存 {_prefabPath}");

                table.previewPrefab = prefab;
                config.previewPrefab = prefab;
                SaveConfig(table);
                SaveConfig(config);
                if (config is PlayerEntityConfig playerConfig)
                {
                    playerConfig.comboConfig.previewPrefab = prefab;
                    SaveConfig(playerConfig.comboConfig);
                }
                EntityResConfig entry = new() { id = id, resName = ResourceName, config = config };
                EntityAssetUtils.SaveEntries(_entities, _entities.entityResConfigs.Append(entry).ToArray());
                return entry;
            }
            catch
            {
                if (File.Exists(_prefabPath)) AssetDatabase.DeleteAsset(_prefabPath);
                if (!string.IsNullOrEmpty(folderGuid))
                    AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(folderGuid));
                throw;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void SaveConfig(ScriptableObject asset)
        {
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
        }
    }
}