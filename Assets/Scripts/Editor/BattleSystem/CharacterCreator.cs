using System;
using System.IO;
using System.Linq;
using GamePlay.BattleSystem;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Editor
{
    internal sealed class CharacterCreator
    {
        private const string CONFIG_ROOT = "Assets/CombatConfigs/CharacterConfigs";
        private const string PREFAB_ROOT = "Assets/Prefabs/Entity";
        private const string PLACEHOLDER = "visual/mesh/替代模型";

        private readonly GameObject _model;
        private readonly bool _player;
        private readonly string _folder;
        private readonly string _prefabPath;

        public Avatar Avatar { get; }
        public GameObject Template { get; }
        public EntityConfig Config { get; }

        public CharacterCreator(GameObject model, bool player)
        {
            _model = model;
            _player = player;
            string type = player ? "Player" : "Enemy";
            _folder = $"{CONFIG_ROOT}/{model.name}";
            _prefabPath = $"{PREFAB_ROOT}/{type}_{model.name}.prefab";
            Template = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFAB_ROOT}/@{type}_Template.prefab");
            Config = AssetDatabase.LoadAssetAtPath<EntityConfig>(
                $"{CONFIG_ROOT}/@{type}Template/{type}EntityConfig.asset");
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
            if (_player
                ? !Template.GetComponent<PlayerCharacter>() || !Template.GetComponent<PlayerIdentity>() || Config is not PlayerEntityConfig
                : !Template.GetComponent<EnemyCharacter>() || !Template.GetComponent<EntityIdentity>() || Config is not EnemyEntityConfig)
                return "角色模板组件或配置模板与角色类型不匹配。";
            string name = _model.name;
            if (string.IsNullOrWhiteSpace(name) || name.StartsWith("@") || name.StartsWith(".") ||
                name.EndsWith(".") || name.Trim() != name || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                return "模型名称不能用作角色目录，请修改模型名称。";
            if (Directory.Exists(_folder) || File.Exists(_folder) || File.Exists(_prefabPath))
                return "同名角色目录或预制体已存在，请更换模型名称。";
            return null;
        }

        public GameObject Create()
        {
            string error = Validate();
            if (error != null) throw new InvalidOperationException(error);

            GameObject root = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(Template));
            string folderGuid = null;
            try
            {
                root.name = Path.GetFileNameWithoutExtension(_prefabPath);
                Transform placeholder = root.transform.Find(PLACEHOLDER);
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(_model, placeholder.parent);
                instance.transform.SetLocalPositionAndRotation(placeholder.localPosition, placeholder.localRotation);
                instance.transform.localScale = placeholder.localScale;
                Object.DestroyImmediate(placeholder.gameObject);
                foreach (Animator animator in instance.GetComponentsInChildren<Animator>(true))
                    animator.enabled = false;
                root.GetComponent<Animator>().avatar = Avatar;

                folderGuid = AssetDatabase.CreateFolder(CONFIG_ROOT, _model.name);
                if (string.IsNullOrEmpty(folderGuid) || AssetDatabase.GUIDToAssetPath(folderGuid) != _folder)
                    throw new IOException($"无法创建目录 {_folder}");

                string prefix = $"{_folder}/{_model.name}";
                SkillTable table = ScriptableObject.CreateInstance<SkillTable>();
                EntityConfig config = Object.Instantiate(Config);
                config.skillTable = table;
                AssetDatabase.CreateAsset(table, $"{prefix}SkillTable.asset");
                if (config is PlayerEntityConfig player)
                {
                    BehaviourConfig behaviour = ScriptableObject.CreateInstance<BehaviourConfig>();
                    behaviour.skillTable = table;
                    AssetDatabase.CreateAsset(behaviour, $"{prefix}BehaviourConfig.asset");
                    player.behaviourConfig = behaviour;
                }
                AssetDatabase.CreateAsset(config, $"{prefix}EntityConfig.asset");
                root.GetComponent<EntityCharacter>().config = config;
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, _prefabPath);
                if (!prefab) throw new IOException($"无法保存 {_prefabPath}");

                table.previewPrefab = prefab;
                config.previewPrefab = prefab;
                SaveConfig(table);
                SaveConfig(config);
                if (config is PlayerEntityConfig playerConfig)
                {
                    playerConfig.behaviourConfig.previewPrefab = prefab;
                    SaveConfig(playerConfig.behaviourConfig);
                }
                return prefab;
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
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void SaveConfig(ScriptableObject asset)
        {
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
        }
    }
}
