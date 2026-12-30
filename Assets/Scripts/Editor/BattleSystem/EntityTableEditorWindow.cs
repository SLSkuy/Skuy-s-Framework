using System;
using System.Linq;
using Framework;
using GamePlay.BattleSystem;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace Editor
{
    /// <summary>
    /// 统一管理实体资源、配置预览和战局实例
    /// </summary>
    public sealed class EntityTableEditorWindow : EditorWindow
    {
        private const float LIBRARY_WIDTH = 218;
        private const float MIN_PREVIEW = 325;
        private const float MIN_DETAILS = 360;
        private const float SPLITTER = 7;
        private const string SEARCH_CONTROL = "EntityLibrarySearch";
        private static readonly string[] Tabs = { "配置", "战局" };
        private static readonly string[] CompactTabs = { "配置", "战局", "预览" };
        private static readonly string[] Groups = { "基础与装备", "移动与视角", "战斗与反应" };
        private static readonly EntityType[] Types = (EntityType[])Enum.GetValues(typeof(EntityType));
        private static readonly string[] TypeLabels = Types
            .Select(type => type == EntityType.None ? "全部类型" : type.ToString()).ToArray();

        [SerializeField] private EntityConfig config;
        [SerializeField] private int resourceId = -1;
        [SerializeField] private float previewRatio = 0.5f;
        [SerializeField] private string filter = string.Empty;
        [SerializeField] private int typeIndex;
        [SerializeField] private Vector2 listScroll;
        [SerializeField] private int group;
        [SerializeField] private bool battleMode;
        [SerializeField] private EntityBattlePanel battlePanel = new();

        private readonly EntityModelPreview _preview = new();
        private EntityTable _table;
        private EntityCreationPanel _creation;
        private SerializedObject _data;
        private BattleManager _battle;
        private Vector2 _scroll;
        private float _dragOffset;
        private bool _picker;
        private bool _previewOnly;
        private bool _focusSearch;

        /// <summary>
        /// 打开配置页并定位指定配置
        /// </summary>
        public static void Open(EntityConfig asset)
        {
            EntityTableEditorWindow window = GetWindow<EntityTableEditorWindow>("实体管理器");
            window.SwitchMode(false);
            if (asset) window.SelectConfig(asset);
            window.Show();
        }

        [MenuItem("Tools/BattleSystem/实体管理器 " + EditorShortcuts.ENTITY_EDITOR)]
        private static void OpenWindow()
        {
            if (!HasOpenInstances<EntityTableEditorWindow>())
                Open(Selection.activeObject as EntityConfig);
            else
                GetWindow<EntityTableEditorWindow>("实体管理器").Focus();
        }

        [OnOpenAsset]
        private static bool OnOpenAsset(EntityId instanceId, int line)
        {
            UnityEngine.Object asset = EditorUtility.EntityIdToObject(instanceId);
            if (asset is EntityConfig entity)
                Open(entity);
            else if (asset is EntityTable && AssetDatabase.GetAssetPath(asset) == EntityTable.ASSET_PATH)
                Open(null);
            else
                return false;
            return true;
        }

        internal static void DrawBackground(Rect rect, bool active, bool hover)
        {
            bool dark = EditorGUIUtility.isProSkin;
            Color fill = dark ? new Color32(69, 69, 69, 255) : new Color32(223, 223, 223, 255);
            if (hover) fill = dark ? new Color32(79, 79, 79, 255) : new Color32(235, 235, 235, 255);
            if (active) fill = dark ? new Color32(44, 93, 135, 255) : new Color32(158, 200, 244, 255);
            EditorGUI.DrawRect(rect, dark ? new Color32(38, 38, 38, 255) : new Color32(150, 150, 150, 255));
            EditorGUI.DrawRect(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), fill);
        }

        private EntityResConfig Selected()
        {
            if (!_table) return null;
            return config ? Array.Find(_table.entityResConfigs, entry => entry.config == config)
                : Array.Find(_table.entityResConfigs, entry => entry.id == resourceId);
        }

        private void SwitchMode(bool battle)
        {
            battleMode = battle;
            _previewOnly = _picker = false;
            _creation?.Dispose();
            _creation = null;
            _scroll = Vector2.zero;
            Repaint();
        }

        private void Bind(EntityConfig asset, int id = -1)
        {
            _creation?.Dispose();
            _creation = null;
            _picker = false;
            config = asset;
            resourceId = id;
            _data?.Dispose();
            _data = asset ? new SerializedObject(asset) : null;
            _scroll = Vector2.zero;
            Repaint();
        }

        private void SelectConfig(EntityConfig asset)
        {
            Bind(asset);
            Reveal(Selected());
        }

        private void SelectResource(EntityResConfig entry)
        {
            Bind(entry.config, entry.id);
            Reveal(entry);
        }

        private void Reveal(EntityResConfig entry)
        {
            if (entry == null) return;
            if (!Matches(entry))
            {
                typeIndex = 0;
                filter = string.Empty;
            }

            float top = 0;
            foreach (EntityResConfig item in _table.entityResConfigs)
            {
                if (item == entry) break;
                if (Matches(item)) top += 42;
            }
            float height = Mathf.Max(42, position.height - 205);
            listScroll.y = Mathf.Clamp(listScroll.y, top + 42 - height, top);
        }

        private bool Matches(EntityResConfig entry)
        {
            return (Types[typeIndex] == EntityType.None || entry.Type == Types[typeIndex]) &&
                ($"{entry.id} {entry.resName}").IndexOf(filter.Trim(), StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void DrawHeader(EntityResConfig selected, bool compact)
        {
            float width = position.width;
            float start = width - 127;
            string name = selected != null ? selected.resName : config ? $"{config.name}（未登记）" : "选择实体";
            string info = selected == null ? name :
                $"{name}     ID {selected.id}   ·   {selected.Type}   ·   序号 {EntityIdUtils.GetIndex(selected.id)}";
            Rect identity = new Rect(6, 7, start - 12, 23);
            if (compact)
            {
                string label = selected != null && width < 560 ? $"{name}   ·   ID {selected.id}" : info;
                if (GUI.Button(identity, new GUIContent(_picker ? "返回  ·  " + name : label, info), EditorStyles.popup))
                {
                    _picker = !_picker;
                    _focusSearch = _picker;
                    GUI.FocusControl(null);
                    GUIUtility.ExitGUI();
                }
            }
            else GUI.Label(identity, new GUIContent(info, info), EditorStyles.boldLabel);

            using (new EditorGUI.DisabledScope(!config))
            {
                if (GUI.Button(new Rect(start, 7, 60, 23), config && EditorUtility.IsDirty(config) ? "保存 *" : "保存"))
                    Save();
            }

            Rect help = new Rect(width - 63, 7, 57, 23);
            if (GUI.Button(help, "快捷键")) PopupWindow.Show(help, new Shortcuts());
        }

        private void Save()
        {
            AssetDatabase.SaveAssetIfDirty(config);
            ShowNotification(new GUIContent(EditorUtility.IsDirty(config) ? "配置未保存，请检查文件权限" : "配置已保存"));
        }

        private void DrawLibrary(EntityResConfig selected)
        {
            GUILayout.Label($"资源库   {_table.entityResConfigs.Length}", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            GUI.SetNextControlName(SEARCH_CONTROL);
            filter = EditorGUILayout.TextField(filter, EditorStyles.toolbarSearchField);
            if (filter.Length == 0 && GUI.GetNameOfFocusedControl() != SEARCH_CONTROL)
            {
                Rect hint = GUILayoutUtility.GetLastRect();
                hint.xMin += 18;
                GUI.Label(hint, "名称或资源 ID", EditorStyles.miniLabel);
            }
            if (_focusSearch && Event.current.type == EventType.Repaint)
            {
                EditorGUI.FocusTextInControl(SEARCH_CONTROL);
                _focusSearch = false;
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                typeIndex = EditorGUILayout.Popup(typeIndex, TypeLabels);
                if (GUILayout.Button("重置", GUILayout.Width(48)))
                {
                    typeIndex = 0;
                    filter = string.Empty;
                    GUI.FocusControl(null);
                    GUI.changed = true;
                }
            }
            if (EditorGUI.EndChangeCheck()) listScroll = Vector2.zero;
            GUILayout.Space(4);
            listScroll = EditorGUILayout.BeginScrollView(listScroll);
            bool any = false;
            foreach (EntityResConfig entry in _table.entityResConfigs)
            {
                if (!Matches(entry)) continue;
                any = true;
                Rect row = EditorGUILayout.GetControlRect(false, 40);
                bool active = entry == selected;
                DrawBackground(row, active, row.Contains(Event.current.mousePosition));
                GUI.Label(new Rect(row.x + 8, row.y + 2, row.width - 16, 19),
                    new GUIContent(entry.resName, entry.resName), EditorStyles.boldLabel);
                string info = $"ID {entry.id}    ·    {entry.Type}" + (!entry.config ? "   缺少配置" : "");
                GUI.Label(new Rect(row.x + 8, row.y + 20, row.width - 16, 17), info, EditorStyles.miniLabel);
                if (!GUI.Button(row, GUIContent.none, GUIStyle.none)) continue;
                GUI.FocusControl(null);
                SelectResource(entry);
                GUIUtility.ExitGUI();
            }
            if (!any) GUILayout.Label("没有匹配的资源", EditorStyles.centeredGreyMiniLabel);
            EditorGUILayout.EndScrollView();
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("＋  添加实体", GUILayout.Height(27)))
                {
                    GUI.FocusControl(null);
                    _creation = new EntityCreationPanel();
                    GUIUtility.ExitGUI();
                }
                using (new EditorGUI.DisabledScope(!config || selected == null || !Matches(selected)))
                {
                    if (GUILayout.Button("删除实体…", GUILayout.Height(25))) DeleteEntity(selected);
                }
            }
        }

        private void DeleteEntity(EntityResConfig selected)
        {
            try
            {
                if (!EntityAssetUtils.Delete(_table, selected)) return;
            }
            catch (Exception exception)
            {
                EditorUtility.DisplayDialog("无法删除实体", exception.Message, "确定");
                return;
            }
            GUI.FocusControl(null);
            SelectConfig(FirstConfig());
            ShowNotification(new GUIContent($"已删除 {selected.resName}"));
            GUIUtility.ExitGUI();
        }

        private void DrawCreation()
        {
            EntityResConfig created = _creation.Draw(this, _table, out bool cancelled);
            if (cancelled)
            {
                GUI.FocusControl(null);
                _creation.Dispose();
                _creation = null;
                GUIUtility.ExitGUI();
            }
            if (created == null) return;
            GUI.FocusControl(null);
            SwitchMode(false);
            SelectResource(created);
            ShowNotification(new GUIContent($"已创建 {created.resName}"));
            GUIUtility.ExitGUI();
        }

        private void DrawDetails(bool compact, EntityResConfig selected)
        {
            int current = compact && _previewOnly ? 2 : battleMode ? 1 : 0;
            int next = GUILayout.Toolbar(current, compact ? CompactTabs : Tabs, GUILayout.Height(25));
            if (next != current)
            {
                GUI.FocusControl(null);
                if (next == 2) _previewOnly = true;
                else SwitchMode(next == 1);
                GUIUtility.ExitGUI();
            }
            GUILayout.Space(4);
            if (current == 2) DrawPreview();
            else if (battleMode)
            {
                battlePanel.DrawSpawn(_battle, selected);
                battlePanel.DrawInstances(_battle, _table, selected, OnOpenConfig);
                if (compact && _battle == null && position.height >= 460)
                {
                    GUILayout.Space(5);
                    DrawPreview();
                }
            }
            else if (config)
            {
                int tab = GUILayout.Toolbar(group, Groups, GUILayout.Height(21));
                if (tab != group)
                {
                    group = tab;
                    GUI.FocusControl(null);
                    _scroll = Vector2.zero;
                    GUIUtility.ExitGUI();
                }
                GUILayout.Space(4);
                _data.Update();
                _scroll = EditorGUILayout.BeginScrollView(_scroll);
                float previous = EditorGUIUtility.labelWidth;
                EditorGUIUtility.labelWidth = 118;
                EntityConfigEditor.DrawModules(_data, group);
                EditorGUIUtility.labelWidth = previous;
                EditorGUILayout.EndScrollView();
                if (_data.ApplyModifiedProperties()) Repaint();
            }
            else EditorGUILayout.HelpBox("请在资源库选择带有配置的实体。", MessageType.Info);
        }

        private void DrawEditorButtons(Rect footer)
        {
            float half = Mathf.Floor((footer.width - 4) / 2);
            using (new EditorGUI.DisabledScope(!config || !config.actionTable))
            {
                if (GUI.Button(new Rect(footer.x, footer.y, half, footer.height), "编辑动作"))
                    ActionEditorWindow.Open(config.actionTable);
            }

            Rect right = new Rect(footer.x + half + 4, footer.y, footer.width - half - 4, footer.height);
            if (config is EnemyEntityConfig enemy)
            {
                using (new EditorGUI.DisabledScope(!enemy.skillTable))
                {
                    if (GUI.Button(right, "技能编辑器"))
                        SkillEditorWindow.Open(enemy);
                }
                return;
            }

            PlayerEntityConfig player = config as PlayerEntityConfig;
            using (new EditorGUI.DisabledScope(!player || !player.comboConfig))
            {
                if (GUI.Button(right, "行为图"))
                    BehaviourGraphEditorWindow.Open(player.comboConfig);
            }
        }

        private void OnOpenConfig(EntityConfig asset)
        {
            GUI.FocusControl(null);
            SwitchMode(false);
            SelectConfig(asset);
            GUIUtility.ExitGUI();
        }

        private void DrawPreview()
        {
            if (config) _preview.Draw(this, config);
            else EditorGUILayout.HelpBox("请选择带有配置的资源进行预览。", MessageType.Info);
        }

        private void DrawSplitter(Rect rect, float width, float available)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive);
            EditorGUIUtility.AddCursorRect(rect, MouseCursor.ResizeHorizontal, control);
            bool dark = EditorGUIUtility.isProSkin;
            EditorGUI.DrawRect(rect, dark ? new Color32(54, 54, 54, 255) : new Color32(200, 200, 200, 255));
            EditorGUI.DrawRect(new Rect(rect.x + 3, rect.y, 1, rect.height), new Color(0, 0, 0, 0.4f));
            EditorGUI.DrawRect(new Rect(rect.x + 2, rect.center.y - 18, 3, 36),
                GUIUtility.hotControl == control ? EditorStyles.label.normal.textColor : Color.gray);

            Event current = Event.current;
            if (current.type == EventType.MouseDown && current.button == 0 && rect.Contains(current.mousePosition))
            {
                GUIUtility.hotControl = control;
                _dragOffset = current.mousePosition.x - width;
                current.Use();
            }
            else if (GUIUtility.hotControl == control && current.type == EventType.MouseDrag)
            {
                previewRatio = Mathf.Clamp(current.mousePosition.x - _dragOffset, MIN_PREVIEW, available - MIN_DETAILS) / available;
                current.Use();
                Repaint();
            }
            else if (GUIUtility.hotControl == control && current.rawType == EventType.MouseUp)
            {
                GUIUtility.hotControl = 0;
                current.Use();
            }
        }

        private sealed class Shortcuts : PopupWindowContent
        {
            public override Vector2 GetWindowSize() => new Vector2(240, 132);

            public override void OnGUI(Rect rect)
            {
                GUILayout.Space(5);
                EditorGUILayout.LabelField("Ctrl + F", "查找资源");
                EditorGUILayout.LabelField("Ctrl + S", "保存配置");
                EditorGUILayout.LabelField("Alt + 左键", "旋转预览");
                EditorGUILayout.LabelField("中键", "平移预览");
                EditorGUILayout.LabelField("滚轮", "缩放预览");
                EditorGUILayout.LabelField("Esc", "退出选择器或弹窗");
            }
        }

        #region 生命周期

        private void OnGUI()
        {
            if (Event.current.type == EventType.Layout)
            {
                BattleManager manager = Application.isPlaying ? Global.Get<BattleManager>() : null;
                BattleManager running = manager != null && manager.IsRunning ? manager : null;
                if (_battle != null && _battle != running) battlePanel.ResetSession();
                _battle = running;
            }

            if (Event.current.type == EventType.MouseMove) Repaint();
            if (_creation != null)
            {
                DrawCreation();
                return;
            }

            float width = position.width;
            bool compact = width < LIBRARY_WIDTH + MIN_PREVIEW + MIN_DETAILS + SPLITTER + 24;
            Event current = Event.current;
            if (_picker && current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape)
            {
                _picker = _focusSearch = false;
                GUI.FocusControl(null);
                current.Use();
                Repaint();
                GUIUtility.ExitGUI();
            }
            if (current.type == EventType.KeyDown && (current.control || current.command))
            {
                if (current.keyCode == KeyCode.F)
                {
                    _picker = compact;
                    _focusSearch = true;
                    current.Use();
                    Repaint();
                    GUIUtility.ExitGUI();
                }
                else if (current.keyCode == KeyCode.S && config)
                {
                    Save();
                    current.Use();
                }
            }

            EntityResConfig selected = Selected();
            DrawHeader(selected, compact);
            const float top = 37;
            float height = position.height - top - 6;
            EditorGUI.DrawRect(new Rect(0, top - 3, width, 1), new Color(0, 0, 0, 0.4f));
            if (!compact || _picker)
            {
                using (new GUILayout.AreaScope(new Rect(5, top, compact ? width - 10 : LIBRARY_WIDTH - 10, height)))
                {
                    if (_table) DrawLibrary(selected);
                    else EditorGUILayout.HelpBox($"未找到实体表 {EntityTable.ASSET_PATH}", MessageType.Error);
                }
                if (compact) return;
            }

            float left = 5;
            if (!compact)
            {
                _previewOnly = _picker = false;
                EditorGUI.DrawRect(new Rect(LIBRARY_WIDTH, top - 2, 1, height + 8), new Color(0, 0, 0, 0.4f));
                float available = width - LIBRARY_WIDTH - SPLITTER - 20;
                float preview = Mathf.Clamp(available * previewRatio, MIN_PREVIEW, available - MIN_DETAILS);
                using (new GUILayout.AreaScope(new Rect(LIBRARY_WIDTH + 6, top, preview, height)))
                    DrawPreview();
                float edge = LIBRARY_WIDTH + preview + 10;
                DrawSplitter(new Rect(edge, top - 2, SPLITTER, height + 8), preview, available);
                left = edge + SPLITTER + 4;
            }

            Rect details = new Rect(left, top, width - left - 5, height);
            if (!_previewOnly)
            {
                Rect footer = new Rect(left + 2, details.yMax - 27, details.width - 4, 27);
                details.yMax = footer.y - 5;
                DrawEditorButtons(footer);
            }
            using (new GUILayout.AreaScope(details))
                DrawDetails(compact, selected);
        }

        private void OnInspectorUpdate()
        {
            if (Application.isPlaying || _battle != null) Repaint();
        }

        private void OnEnable()
        {
            minSize = new Vector2(480, 320);
            wantsMouseMove = true;
            _table = AssetDatabase.LoadAssetAtPath<EntityTable>(EntityTable.ASSET_PATH);
            Undo.undoRedoPerformed += Repaint;
            Undo.postprocessModifications += OnModifications;
            Bind(config ? config : Selected() != null ? Selected().config : FirstConfig(), resourceId);
        }

        private EntityConfig FirstConfig()
        {
            return _table ? Array.Find(_table.entityResConfigs, entry => entry.config)?.config : null;
        }

        private void OnProjectChange()
        {
            _preview.Dispose();
            _creation?.OnProjectChange();
            if (!_table) _table = AssetDatabase.LoadAssetAtPath<EntityTable>(EntityTable.ASSET_PATH);
            if (_creation == null && !config && Selected() == null) Bind(FirstConfig());
            Repaint();
        }

        private UndoPropertyModification[] OnModifications(UndoPropertyModification[] changes)
        {
            foreach (UndoPropertyModification change in changes)
            {
                if (change.currentValue.target != config && change.currentValue.target != _preview.Weapon) continue;
                Repaint();
                break;
            }
            return changes;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= Repaint;
            Undo.postprocessModifications -= OnModifications;
            _creation?.Dispose();
            _creation = null;
            _data?.Dispose();
            _data = null;
            _preview.Dispose();
            battlePanel.ResetSession();
        }

        #endregion
    }
}
