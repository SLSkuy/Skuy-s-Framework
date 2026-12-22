using System;
using System.Collections.Generic;
using System.Linq;
using GamePlay.BattleSystem;
using GamePlay.BattleSystem.ActionEffects;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Editor
{
    /// <summary>
    /// 技能编辑器的配置列表，动作表 Inspector 仅提供只读预览
    /// </summary>
    internal sealed class SkillLibraryView : VisualElement
    {
        private enum Filter { All, Skills, Actions }

        private const int ROW_HEIGHT = 44;
        private const string STYLE_PATH = "Assets/Scripts/Editor/BattleSystem/Ability/SkillLibrary.uss";

        private readonly List<(ActionConfig config, bool skill, int index)> _rows = new();
        private readonly ToolbarSearchField _search = new() { value = string.Empty, placeholderText = "搜索名称、ID 或效果" };
        private readonly Label _empty = new() { name = "library-empty" };
        private readonly Button[] _filters = new Button[3];
        private readonly ListView _list;
        private readonly Button _newAction;
        private readonly Button _newSkill;
        private readonly VisualElement _create = new() { name = "library-create" };
        private readonly TextField _name = new() { name = "library-name" };
        private readonly Button _confirm;
        private readonly Button _delete;
        private readonly bool _readOnly;
        private ActionTable _table;
        private ActionConfig _current;
        private Filter _filter;
        private int _tickRate;
        private bool _creatingSkill;

        #region 事件
        public event Action<ActionConfig> Selected;
        #endregion

        public SkillLibraryView(bool readOnly = false)
        {
            _readOnly = readOnly;
            AddToClassList("skill-library");
            EnableInClassList("library-inspector", readOnly);
            styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(STYLE_PATH));
            _list = new ListView(_rows, ROW_HEIGHT, MakeRow, BindRow)
            {
                name = "library-list",
                selectionType = readOnly ? SelectionType.None : SelectionType.Single,
                reorderMode = ListViewReorderMode.Simple
            };
            _search.name = "library-search";
            _search.RegisterValueChangedCallback(_ => RefreshRows(true));
            Add(_search);
            VisualElement filters = new() { name = "library-filters" };
            filters.AddToClassList("library-controls");
            foreach (Filter filter in Enum.GetValues(typeof(Filter)))
            {
                Button tab = new(() =>
                {
                    _filter = filter;
                    RefreshRows(true);
                });
                _filters[(int)filter] = tab;
                filters.Add(tab);
            }
            Add(filters);
            Add(_list);
            Add(_empty);
            if (readOnly) return;

            _search.RegisterCallback<KeyDownEvent>(OnSearchKey, TrickleDown.TrickleDown);
            _newAction = new Button(() => BeginCreate(false)) { name = "library-create-action", text = "+ 动作", tooltip = "新建动作并加入当前动作表" };
            _newSkill = new Button(() => BeginCreate(true)) { name = "library-create-skill", text = "+ 技能", tooltip = "新建技能并加入当前动作表" };
            _create.AddToClassList("library-controls");
            _create.style.display = DisplayStyle.None;
            _create.Add(_name);
            _confirm = new Button(CreateEntry) { name = "library-confirm" };
            _create.Add(_confirm);
            _create.Add(new Button(CancelCreate) { name = "library-cancel", text = "×", tooltip = "取消  Esc" });
            _name.RegisterValueChangedCallback(evt => _confirm.SetEnabled(!string.IsNullOrWhiteSpace(evt.newValue)));
            _name.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Escape) CancelCreate();
                else if (evt.keyCode is KeyCode.Return or KeyCode.KeypadEnter && _confirm.enabledInHierarchy) CreateEntry();
                else return;
                evt.StopPropagation();
            });

            _filters[(int)Filter.Skills].tooltip = "清空搜索后拖动排序，将同步更新技能 ID 和引用";
            _filters[(int)Filter.Actions].tooltip = "清空搜索后拖动排序，将同步更新动作 ID、资源目录和引用";

            _list.selectedIndicesChanged += OnSelectionChanged;
            _list.itemsChosen += _ => OnChosen();
            _list.itemIndexChanged += OnReorder;
            Add(_create);
            VisualElement buttons = new() { name = "library-buttons" };
            buttons.AddToClassList("library-controls");
            buttons.Add(_newAction);
            buttons.Add(_newSkill);
            Add(buttons);
            VisualElement removal = new() { name = "library-removal" };
            removal.AddToClassList("library-controls");
            _delete = new Button(OnDelete) { name = "library-delete" };
            removal.Add(_delete);
            Add(removal);
        }

        public void Refresh(ActionTable table, ActionConfig selected, int tickRate)
        {
            if (_readOnly)
            {
                _table = table;
                RefreshRows(false);
                return;
            }

            bool changed = table != _table || selected != _current;
            if (table != _table) CancelCreate();
            _table = table;
            _current = selected;
            _tickRate = tickRate;
            if (changed && (!selected || !Matches(selected, _search.value.Trim())))
                _search.SetValueWithoutNotify(string.Empty);
            if (changed && (!selected || (_filter == Filter.Skills && selected is not SkillConfig) ||
                (_filter == Filter.Actions && selected is SkillConfig)))
                _filter = Filter.All;
            bool canCreate = table && !EditorApplication.isPlayingOrWillChangePlaymode;
            _newAction.SetEnabled(canCreate);
            _newSkill.SetEnabled(canCreate);
            _create.SetEnabled(canCreate);
            RefreshRows(changed);
        }

        public void FocusSearch()
        {
            TextField input = _search.Q<TextField>();
            input.Focus();
            input.SelectAll();
        }

        private void RefreshRows(bool reveal)
        {
            string query = _search.value.Trim();
            int skills = _table ? _table.skills.Length : 0;
            int actions = _table ? _table.actions.Length : 0;
            _filters[0].text = $"全部 {skills + actions}";
            _filters[1].text = $"技能 {skills}";
            _filters[2].text = $"动作 {actions}";
            for (int i = 0; i < _filters.Length; i++)
                _filters[i].EnableInClassList("library-active", i == (int)_filter);

            _list.SetSelectionWithoutNotify(Array.Empty<int>());
            _rows.Clear();
            if (_table && _filter != Filter.Actions) AppendRows(_table.skills, true, query);
            if (_table && _filter != Filter.Skills) AppendRows(_table.actions, false, query);
            // 只有完整、单一的数组可以直接使用列表的拖放索引。
            _list.reorderable = !_readOnly && _rows.Count > 1 && query.Length == 0 && _filter != Filter.All &&
                !EditorApplication.isPlayingOrWillChangePlaymode;
            _list.style.display = _rows.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            _empty.style.display = _rows.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _empty.text = !_table ? "请选择动作表" : query.Length > 0 ? "没有找到匹配的配置" :
                _filter == Filter.Actions ? "暂无动作" : _filter == Filter.Skills ? "暂无技能" : "暂无配置";
            if (_readOnly) _list.style.height = Mathf.Min(_rows.Count, 12) * ROW_HEIGHT;
            _list.RefreshItems();
            if (_readOnly)
            {
                if (reveal && _rows.Count > 0) _list.ScrollToItem(0);
                return;
            }
            int index = _current ? _rows.FindIndex(row => row.config == _current) : -1;
            if (index >= 0) _list.SetSelectionWithoutNotify(new[] { index });
            if (reveal && _rows.Count > 0) _list.ScrollToItem(Math.Max(index, 0));
            UpdateActions();
        }

        private void AppendRows(ActionConfig[] entries, bool skill, string query)
        {
            for (int i = 0; i < entries.Length; i++)
                if (Matches(entries[i], query))
                    _rows.Add((entries[i], skill, i));
        }

        private static bool Matches(ActionConfig entry, string query)
        {
            if (query.Length == 0) return true;
            if (!entry) return "缺失引用".Contains(query);
            if ((entry.actionName ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                entry.actionId.ToString().Contains(query) || entry.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            foreach (ActionEffect effect in entry.effects)
            {
                if (SkillClipUtils.EffectName(effect?.GetType()).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
                if (effect is AnimationEffect animation && animation.clip &&
                    animation.clip.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        private VisualElement MakeRow()
        {
            VisualElement row = new();
            row.AddToClassList("library-row");
            row.AddToClassList("library-controls");
            row.Add(new Label { name = "kind" });
            VisualElement info = new() { name = "info" };
            info.Add(new Label { name = "entry-title" });
            info.Add(new Label { name = "meta" });
            row.Add(info);
            return row;
        }

        private void BindRow(VisualElement row, int index)
        {
            (ActionConfig config, bool skill, int sourceIndex) = _rows[index];
            row.EnableInClassList("library-skill", skill);
            row.EnableInClassList("library-missing", !config);
            row.Q<Label>("kind").text = skill ? "技" : "动";
            row.Q<Label>("entry-title").text = !config ? "缺失引用" :
                    string.IsNullOrWhiteSpace(config.actionName) ? "未命名" : config.actionName;
            row.Q<Label>("meta").text = config ? $"{config.actionId}  ·  {config.durationTicks} Tick" : $"第 {sourceIndex + 1} 项";
            row.tooltip = config ? $"{config.actionName}    {config.effects.Length} 个效果\n{AssetDatabase.GetAssetPath(config)}" :
                "请在技能编辑器中移除空引用";
        }

        private void OnSearchKey(KeyDownEvent evt)
        {
            if (_rows.Count == 0 || evt.keyCode is not (KeyCode.Return or KeyCode.KeypadEnter or KeyCode.DownArrow)) return;
            _list.Focus();
            _list.selectedIndex = 0;
            _list.ScrollToItem(0);
            evt.StopPropagation();
        }

        private void OnSelectionChanged(IEnumerable<int> indices)
        {
            UpdateActions();
            int index = _list.selectedIndex;
            if (index >= 0 && _rows[index].config && _rows[index].config != _current)
                Selected?.Invoke(_rows[index].config);
        }

        private void UpdateActions()
        {
            int index = _list.selectedIndex;
            _delete.SetEnabled(index >= 0 && !EditorApplication.isPlayingOrWillChangePlaymode);
            _delete.text = index < 0 ? "删除选中项" : !_rows[index].config ? "移除空引用" :
                _rows[index].skill ? "删除选中技能" : "删除选中动作";
        }

        private void OnChosen()
        {
            int index = _list.selectedIndex;
            if (index < 0 || !_rows[index].config) return;
            EditorGUIUtility.PingObject(_rows[index].config);
        }

        private void OnReorder(int from, int to)
        {
            if (from == to) return;
            // 拖动期间引用可能发生变化，不能用旧列表覆盖修改后的配置。
            ActionConfig[] source = _filter == Filter.Skills ? _table.skills : _table.actions;
            if (source.Length != _rows.Count || _rows.Any(row => source[row.index] != row.config))
            {
                schedule.Execute(() => RefreshRows(false));
                return;
            }
            bool isSkill = _filter == Filter.Skills;
            ActionConfig[] order = _rows.Select(row => row.config).ToArray();
            string error = SkillAssetUtils.ApplyOrder(_table, order, isSkill);
            if (error != null) EditorUtility.DisplayDialog(isSkill ? "技能排序失败" : "动作排序失败", error, "确定");
            schedule.Execute(() => RefreshRows(false));
        }

        private void BeginCreate(bool skill)
        {
            _creatingSkill = skill;
            _create.style.display = DisplayStyle.Flex;
            _name.textEdition.placeholder = skill ? "技能名称" : "动作名称";
            _confirm.text = skill ? "创建技能" : "创建动作";
            _name.SetValueWithoutNotify("");
            _confirm.SetEnabled(false);
            _name.schedule.Execute(() => _name.Focus());
        }

        private void CancelCreate()
        {
            _create.style.display = DisplayStyle.None;
        }

        private void CreateEntry()
        {
            string error = SkillAssetUtils.CreateAction(_table, _name.value, (uint)_tickRate, _creatingSkill, out ActionConfig config);
            if (error != null)
            {
                EditorUtility.DisplayDialog(_creatingSkill ? "新建技能失败" : "新建动作失败", error, "确定");
                return;
            }

            CancelCreate();
            _search.SetValueWithoutNotify(string.Empty);
            Selected?.Invoke(config);
        }

        private void OnDelete()
        {
            (ActionConfig config, bool isSkill, int index) = _rows[_list.selectedIndex];
            ActionConfig[] source = isSkill ? _table.skills : _table.actions;
            if (index >= source.Length || source[index] != config)
            {
                RefreshRows(false);
                return;
            }
            if (config)
            {
                string kind = isSkill ? "技能" : "动作";
                string message = $"将{kind}「{config.actionName}」的整个目录移到回收站，包括配置、动画和位移资源。\n" +
                    $"{SkillAssetUtils.GetFolder(config)}\n" +
                    (isSkill ? "" : "引用该动作的连招节点和相关连线也会删除。\n") +
                    $"将清空对该{kind}的引用，重排后续{kind}的 ID 和目录并同步引用。此操作无法通过 Unity 撤销。";
                if (!EditorUtility.DisplayDialog($"删除{kind}", message, "删除", "取消")) return;
                string error = SkillAssetUtils.DeleteEntry(_table, config);
                if (!string.IsNullOrEmpty(error))
                {
                    EditorUtility.DisplayDialog($"删除{kind}失败", error, "确定");
                    return;
                }
            }
            else
            {
                Undo.RecordObject(_table, isSkill ? "删除缺失技能条目" : "删除缺失动作条目");
                if (isSkill) _table.skills = _table.skills.Where((_, i) => i != index).ToArray();
                else _table.actions = _table.actions.Where((_, i) => i != index).ToArray();
                EditorUtility.SetDirty(_table);
                AssetDatabase.SaveAssetIfDirty(_table);
            }

            ActionConfig[] remaining = isSkill ? _table.skills : _table.actions;
            ActionConfig[] other = isSkill ? _table.actions : _table.skills;
            ActionConfig next = remaining.Skip(index).FirstOrDefault(item => item) ??
                remaining.LastOrDefault(item => item) ?? other.FirstOrDefault(item => item);
            Selected?.Invoke(next);
        }
    }
}
