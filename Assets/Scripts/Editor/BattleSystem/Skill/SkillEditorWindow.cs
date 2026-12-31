using System;
using System.Collections.Generic;
using System.Linq;
using BehaviorDesigner.Runtime;
using Framework;
using GamePlay.BattleSystem;
using Formation = Editor.SkillTargetLayout.Formation;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Button = UnityEngine.UIElements.Button;

namespace Editor
{
    /// <summary>
    /// 编辑敌人技能表的工作副本，在专用场景里手动执行选中技能
    /// </summary>
    public sealed class SkillEditorWindow : EditorWindow
    {
        [SerializeField] private int enemyIndex;
        [SerializeField] private int selected;
        [SerializeField] private SkillTable source;
        [SerializeField] private SkillTable draft;
        [SerializeField] private bool dirty;
        [SerializeField] private SkillTargetLayout layout = new() { distance = 18, count = 5, angleStep = 15, spacing = 2 };
        [SerializeField] private bool withTarget = true;

        private EntityResConfig[] _enemies;
        private SkillPreviewKernel _preview;
        private SkillPreviewHistory _history;
        private SkillTable _snapshot;
        private DropdownField _enemy;
        private ScrollView _list;
        private ScrollView _log;
        private VisualElement _details;
        private Label _state;
        private Label _status;
        private Label _live;
        private HelpBox _previewHint;
        private Button _start;
        private Button _stop;
        private Button _save;
        private Button _reload;
        private Button _cast;
        private Button _reset;
        private Button _place;
        private Button _remove;
        private Button _clear;
        private Button _add;
        private Button _delete;
        private string _error;
        private string _validation;
        private string _previewIssue;
        private bool _pending;
        private bool _opening;
        [NonSerialized] private EnemyEntityConfig _jumpTarget;

        #region 属性
        private SkillConfig Current => draft && selected >= 0 && selected < draft.skills.Length ? draft.skills[selected] : null;
        private bool Running => _preview?.Enemy;
        private bool Casting => Running && _preview.Enemy.Get<SkillModule>().IsCasting;
        #endregion

        [MenuItem("Tools/BattleSystem/技能编辑器 " + EditorShortcuts.SKILL_EDITOR)]
        public static void Open()
        {
            GetWindow<SkillEditorWindow>("技能编辑器").Show();
        }

        public static void Open(EnemyEntityConfig target)
        {
            SkillEditorWindow window = GetWindow<SkillEditorWindow>("技能编辑器");
            if (window._enemies != null)
            {
                window.Show();
                window.Focus();
                if (target) window.JumpTo(target);
                return;
            }
            window._jumpTarget = target;
            window.Show();
            window.Focus();
        }

        private void JumpTo(EnemyEntityConfig target)
        {
            int index = Array.FindIndex(_enemies, entry => entry.config == target);
            if (index < 0) return;
            if (index != enemyIndex || source != target.skillTable) SelectEnemy(index);
            _enemy.SetValueWithoutNotify(_enemy.choices[enemyIndex]);
        }

        public override void SaveChanges()
        {
            if (ValidateTable() != null)
            {
                ShowNotification(new GUIContent("请先修正技能配置"));
                return;
            }
            Undo.RegisterCompleteObjectUndo(source, "保存技能表");
            EditorUtility.CopySerializedManagedFieldsOnly(draft, source);
            EditorUtility.SetDirty(source);
            AssetDatabase.SaveAssetIfDirty(source);
            dirty = false;
            base.SaveChanges();
            Refresh();
        }

        public override void DiscardChanges()
        {
            dirty = false;
            base.DiscardChanges();
        }

        private bool ConfirmSave()
        {
            string warning = source.skills.Any(old => !draft.skills.Any(item => item.skillId == old.skillId))
                ? "\n\n有技能 ID 被移除或修改，请同步检查主树引用。工具不会修改行为树。" : "";
            if (!EditorUtility.DisplayDialog("保存技能表", $"将草稿写回 {source.name}？{warning}", "保存", "取消"))
                return false;
            SaveChanges();
            return !dirty;
        }

        private void SelectEnemy(int index)
        {
            if (dirty)
            {
                int decision = EditorUtility.DisplayDialogComplex("技能表尚未保存", $"是否保存 {source.name} 的草稿？",
                    "保存", "取消", "放弃草稿");
                if (decision == 1 || (decision == 0 && !ConfirmSave()))
                {
                    _enemy.SetValueWithoutNotify(_enemy.choices[enemyIndex]);
                    return;
                }
            }
            enemyIndex = index;
            selected = 0;
            LoadDraft();
            Rebuild();
        }

        private void LoadDraft()
        {
            if (draft) DestroyImmediate(draft);
            EnemyEntityConfig config = (EnemyEntityConfig)_enemies[enemyIndex].config;
            source = config.skillTable;
            draft = source ? Instantiate(source) : null;
            if (draft) draft.hideFlags = HideFlags.HideAndDontSave;
            dirty = false;
            _error = null;
            _pending = Running;
            RefreshPreviewIssue();
        }

        private void RefreshPreviewIssue()
        {
            if (_enemies == null || enemyIndex < 0 || enemyIndex >= _enemies.Length) return;
            GameObject prefab = _enemies[enemyIndex].config.previewPrefab;
            _previewIssue = prefab ? SkillPreviewKernel.CheckPrefab(prefab) : null;
        }

        private void AddSkill()
        {
            uint id = 1000;
            while (draft.skills.Any(s => s.skillId == id)) id++;
            selected = draft.skills.Length;
            ArrayUtility.Add(ref draft.skills, new SkillConfig { skillId = id, skillName = "新技能" });
            Changed();
            Rebuild();
        }

        private void DeleteSkill()
        {
            if (!EditorUtility.DisplayDialog("移除技能", $"从草稿移除 {Current.skillName}？外部行为树将保留。", "移除", "取消")) return;
            ArrayUtility.RemoveAt(ref draft.skills, selected);
            selected = Mathf.Max(0, selected - 1);
            Changed();
            Rebuild();
        }

        private void Changed()
        {
            dirty = true;
            _pending = Running;
            _error = null;
            UpdateList();
            Refresh();
        }

        private string ValidateTable()
        {
            if (!source || !draft) return "请先为此敌人绑定技能表。";
            HashSet<uint> ids = new();
            foreach (SkillConfig item in draft.skills)
            {
                if (!ids.Add(item.skillId)) return $"技能 ID {item.skillId} 重复。";
                if (!float.IsFinite(item.cooldown) || item.cooldown < 0) return $"技能 {item.skillId} 的冷却时间无效。";
                if (!item.behaviorTree) return $"技能 {item.skillId} 尚未绑定技能树。";
                if (item.conditions.Any(condition => condition == null || condition.isActive))
                    return $"技能 {item.skillId} 使用了尚未支持的释放条件。";
            }
            return null;
        }

        private void Refresh()
        {
            _validation = ValidateTable();
            hasUnsavedChanges = dirty;
            saveChangesMessage = "技能表草稿尚未保存。保存不会同步修改行为树中的技能 ID。";
            _state.text = !source ? "未绑定技能表" : source.name + (dirty ? "  ·  未保存" : "  ·  已保存");
            _save.SetEnabled(dirty && _validation == null);
            _add.SetEnabled(draft);
            _delete.SetEnabled(Current != null);
            UpdateControls();
        }

        private void UpdateControls()
        {
            bool idle = !EditorApplication.isPlayingOrWillChangePlaymode && !SkillPreviewScene.OwnsPlayMode;
            bool valid = _validation == null && Current != null;
            bool casting = Casting;
            bool running = Running;
            _enemy.SetEnabled(idle);
            _previewHint.text = _previewIssue ?? string.Empty;
            _previewHint.style.display = _previewIssue == null ? DisplayStyle.None : DisplayStyle.Flex;
            _start.tooltip = _previewIssue ?? string.Empty;
            _start.SetEnabled(idle && valid && _previewIssue == null && !EditorApplication.isCompiling);
            _stop.SetEnabled(SkillPreviewScene.OwnsPlayMode);
            _reload.SetEnabled(_preview != null && valid && !casting);
            _reset.SetEnabled(_snapshot && _preview != null);
            _place.SetEnabled(running && !casting);
            _remove.SetEnabled(running && _preview.Targets.Count > 0 && !casting);
            _clear.SetEnabled(_history is { CanClear: true });
            _place.text = running && _preview.Targets.Count > 0 ? "应用站位" : "添加靶子";
            _cast.SetEnabled(running && !_pending && valid);
            _status.text = _error ?? _validation ?? _previewIssue ?? (_pending ? "草稿已更改，请重新加载后试放。" :
                running ? "主树已暂停，手动释放选中技能。" :
                SkillPreviewScene.OwnsPlayMode ? "正在启动测试场景…" : idle ? "就绪" : "其他场景正在运行");
            if (!running)
            {
                _live.text = "在 Game 视图中预览";
                return;
            }
            _live.text = $"{_preview.Targets.Count} 个靶子    /    {_preview.LockedTargetText}";
        }

        private void BeginPreview()
        {
            _opening = true;
            _preview = Global.Register<SkillPreviewKernel>();
            _history = new SkillPreviewHistory();
            _history.Changed += DrawHistory;
            DrawHistory();
            Reload();
        }

        private void Reload()
        {
            if (_snapshot) DestroyImmediate(_snapshot);
            _snapshot = Instantiate(draft);
            _snapshot.hideFlags = HideFlags.HideAndDontSave;
            ResetPreview();
            _pending = false;
        }

        private void ResetPreview()
        {
            if (Casting) _preview.Enemy.Get<SkillModule>().InterruptSkill();
            _history.Dispose();
            _preview.SpawnEnemy(_enemies[enemyIndex].id, _snapshot);
            _history.Bind(_preview);
            if (withTarget) PlaceTarget();
        }

        private void PlaceTarget()
        {
            _error = _preview.PlaceTargets(layout);
            if (_error == null) withTarget = true;
        }

        private void Cast()
        {
            _history.Cast(_snapshot.skills[selected]);
        }

        private void Execute(Action operation)
        {
            _error = null;
            try
            {
                operation();
            }
            catch (Exception exception)
            {
                _error = exception.Message;
                Debug.LogException(exception);
            }
            UpdateControls();
        }

        private void Rebuild()
        {
            UpdateList();
            _details.Clear();
            SkillConfig item = Current;
            if (item == null)
            {
                _details.Add(new Label("暂无技能，可在左侧添加。"));
            }
            else
            {
                UnsignedIntegerField id = new("技能 ID") { value = item.skillId };
                TextField title = new("名称") { value = item.skillName };
                FloatField cooldown = new("冷却（秒）") { value = item.cooldown };
                ObjectField tree = new("技能树") { objectType = typeof(ExternalBehavior), allowSceneObjects = false, value = item.behaviorTree };
                id.RegisterValueChangedCallback(evt => { item.skillId = evt.newValue; Changed(); });
                title.RegisterValueChangedCallback(evt => { item.skillName = evt.newValue; Changed(); });
                cooldown.RegisterValueChangedCallback(evt => { item.cooldown = evt.newValue; Changed(); });
                tree.RegisterValueChangedCallback(evt => { item.behaviorTree = (ExternalBehavior)evt.newValue; Changed(); });
                _details.Add(id);
                _details.Add(title);
                _details.Add(cooldown);
                _details.Add(tree);
            }
            Refresh();
        }

        private void UpdateList()
        {
            _list.Clear();
            if (!draft) return;
            for (int i = 0; i < draft.skills.Length; i++)
            {
                int index = i;
                SkillConfig item = draft.skills[i];
                Button row = new(() => { selected = index; Rebuild(); }) { text = $"{item.skillId}    {item.skillName}" };
                row.AddToClassList("skill-item");
                row.EnableInClassList("current", index == selected);
                _list.Add(row);
            }
        }

        private void DrawLayoutFields(VisualElement training)
        {
            VisualElement row = Group(training, "row");
            DropdownField preset = new("预设", new List<string> { "单目标", "扇形展开", "圆形环绕", "直线纵队" }, (int)layout.formation);
            IntegerField count = new("数量") { value = layout.count, tooltip = "多目标可放置 2 到 64 个靶子" };
            row.Add(preset);
            row.Add(count);
            VisualElement placement = Group(training, "row");
            FloatField range = new("距离（m）") { value = layout.distance };
            FloatField bearing = new("方位（°）") { value = layout.angle, tooltip = "以敌人朝向为基准，0° 为正前方" };
            FloatField step = new("角距（°）") { value = layout.angleStep, tooltip = "从正前方开始，依次向左、右展开" };
            FloatField gap = new("间距（m）") { value = layout.spacing };
            placement.Add(range);
            placement.Add(bearing);
            placement.Add(step);
            placement.Add(gap);
            preset.RegisterValueChangedCallback(_ =>
            {
                layout.formation = (Formation)preset.index;
                UpdateFields();
            });
            count.RegisterValueChangedCallback(evt => layout.count = evt.newValue);
            range.RegisterValueChangedCallback(evt => layout.distance = evt.newValue);
            bearing.RegisterValueChangedCallback(evt => layout.angle = evt.newValue);
            step.RegisterValueChangedCallback(evt => layout.angleStep = evt.newValue);
            gap.RegisterValueChangedCallback(evt => layout.spacing = evt.newValue);
            UpdateFields();

            void UpdateFields()
            {
                bool single = layout.formation == Formation.Single;
                count.SetValueWithoutNotify(single ? 1 : layout.count);
                count.SetEnabled(!single);
                range.label = layout.formation switch
                {
                    Formation.Fan or Formation.Ring => "半径（m）",
                    Formation.Column => "首距（m）",
                    _ => "距离（m）"
                };
                step.style.display = layout.formation == Formation.Fan ? DisplayStyle.Flex : DisplayStyle.None;
                gap.style.display = layout.formation == Formation.Column ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private void DrawHistory()
        {
            _log.Clear();
            if (_history == null || _history.Attempts.Count == 0)
            {
                _log.Add(new Label("试放后显示实际锁定的靶子、距离和技能结果。"));
                return;
            }
            foreach (SkillPreviewHistory.Attempt attempt in _history.Attempts)
            {
                VisualElement record = Group(_log, "record");
                record.Add(new Label($"{attempt.title}      {attempt.result}"));
            }
        }

        private static VisualElement Group(VisualElement parent, string style)
        {
            VisualElement group = new();
            group.AddToClassList(style);
            parent.Add(group);
            return group;
        }

        private static Label Heading(VisualElement parent, string text)
        {
            Label title = new(text);
            title.AddToClassList("heading");
            parent.Add(title);
            return title;
        }

        private Button Control(VisualElement parent, string title, Action operation)
        {
            Button button = new(() => Execute(operation)) { text = title };
            parent.Add(button);
            return button;
        }

        #region 生命周期
        private void OnEnable()
        {
            minSize = new Vector2(770, 550);
            Undo.undoRedoPerformed += OnUndo;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void CreateGUI()
        {
            _error = null;
            VisualElement root = rootVisualElement;
            root.Clear();
            root.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/Scripts/Editor/BattleSystem/Skill/SkillEditor.uss"));
            EntityTable table = AssetDatabase.LoadAssetAtPath<EntityTable>(EntityTable.ASSET_PATH);
            _enemies = table.entityResConfigs.Where(entry => entry.config is EnemyEntityConfig).ToArray();
            if (_enemies.Length == 0)
            {
                root.Add(new HelpBox("实体表中没有可用敌人。", HelpBoxMessageType.Info));
                return;
            }
            enemyIndex = Mathf.Clamp(enemyIndex, 0, _enemies.Length - 1);
            if (draft)
            {
                int index = Array.FindIndex(_enemies, entry => ((EnemyEntityConfig)entry.config).skillTable == source);
                if (index >= 0) enemyIndex = index;
                RefreshPreviewIssue();
            }
            else LoadDraft();

            VisualElement bar = Group(root, "bar");
            Heading(bar, "敌人");
            _enemy = new DropdownField(_enemies.Select(entry => $"{entry.resName}  ·  {entry.id}").ToList(), enemyIndex);
            _enemy.RegisterValueChangedCallback(_ => SelectEnemy(_enemy.index));
            bar.Add(_enemy);
            _state = new Label();
            _state.AddToClassList("expand");
            bar.Add(_state);
            _save = Control(bar, "保存到技能表", () => ConfirmSave());
            _start = Control(bar, "启动测试", SkillPreviewScene.Start);
            _stop = Control(bar, "停止测试", SkillPreviewScene.Stop);

            _previewHint = new HelpBox(string.Empty, HelpBoxMessageType.Warning);
            _previewHint.style.marginLeft = 6;
            _previewHint.style.marginRight = 6;
            _previewHint.style.marginTop = 6;
            _previewHint.style.marginBottom = 0;
            _previewHint.style.flexShrink = 0;
            root.Add(_previewHint);

            VisualElement body = Group(root, "body");
            VisualElement library = Group(body, "library");
            VisualElement listBar = Group(library, "row");
            Heading(listBar, "技能").AddToClassList("expand");
            _add = Control(listBar, "＋ 添加", AddSkill);
            _delete = Control(listBar, "移除", DeleteSkill);
            _list = new ScrollView();
            library.Add(_list);

            VisualElement main = Group(body, "main");
            VisualElement config = Group(main, "block");
            VisualElement configBar = Group(config, "row");
            Heading(configBar, "技能配置").AddToClassList("expand");
            _reload = Control(configBar, "重新加载草稿", Reload);
            _details = Group(config, "fields");

            VisualElement training = Group(main, "block");
            VisualElement targetBar = Group(training, "row");
            Heading(targetBar, "玩家靶子").AddToClassList("expand");
            _live = new Label();
            targetBar.Add(_live);
            DrawLayoutFields(training);
            VisualElement controls = Group(training, "row");
            _place = Control(controls, "应用站位", PlaceTarget);
            _remove = Control(controls, "移除全部", () => { _preview.RemoveTargets(); withTarget = false; });
            _cast = Control(controls, "释放选中技能", Cast);
            _cast.AddToClassList("expand");
            _reset = Control(controls, "复位双方", ResetPreview);

            VisualElement logBar = Group(main, "row");
            Heading(logBar, "试放记录").AddToClassList("expand");
            _clear = Control(logBar, "清空记录", () => _history.ClearFinished());
            _clear.tooltip = "清空已结束的记录，保留本次释放";
            _log = new ScrollView();
            main.Add(_log);
            _status = new Label();
            _status.AddToClassList("footer");
            root.Add(_status);
            Rebuild();
            DrawHistory();
            if (_jumpTarget)
            {
                EnemyEntityConfig target = _jumpTarget;
                _jumpTarget = null;
                JumpTo(target);
            }
        }

        private void Update()
        {
            if (_status == null) return;
            if (!_opening && SkillPreviewScene.IsReady) Execute(BeginPreview);
            UpdateControls();
        }

        private void OnFocus()
        {
            if (_status == null) return;
            RefreshPreviewIssue();
            UpdateControls();
        }

        private void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode) return;
            _history?.Dispose();
            _preview = null;
            _opening = false;
            _pending = false;
            _error = null;
            if (_snapshot) DestroyImmediate(_snapshot);
        }

        private void OnUndo()
        {
            if (dirty || _status == null || !source || !draft) return;
            using SerializedObject saved = new(source);
            using SerializedObject copy = new(draft);
            if (SerializedProperty.DataEquals(saved.FindProperty("skills"), copy.FindProperty("skills"))) return;
            LoadDraft();
            selected = Mathf.Clamp(selected, 0, Mathf.Max(0, draft ? draft.skills.Length - 1 : 0));
            Rebuild();
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndo;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        }

        private void OnDestroy()
        {
            SkillPreviewScene.Stop();
            _history?.Dispose();
            if (_snapshot) DestroyImmediate(_snapshot);
            if (draft) DestroyImmediate(draft);
        }
        #endregion
    }
}