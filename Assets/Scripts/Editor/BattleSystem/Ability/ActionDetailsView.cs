using System;
using System.Collections.Generic;
using System.Linq;
using GamePlay.BattleSystem;
using GamePlay.BattleSystem.ActionEffects;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Utils.DataStruct;

namespace Editor
{
    /// <summary>
    /// 动作资产 Inspector 和时间轴共用的属性面板，始终只绑定当前选中的一项
    /// </summary>
    internal sealed class ActionDetailsView : VisualElement
    {
        private enum Page { Overview, Conditions, Effects, Interrupts }

        private readonly Label _title = new();
        private readonly Label _id = new();
        private readonly Button[] _tabs = new Button[4];
        private readonly VisualElement _browser = new();
        private readonly ToolbarSearchField _search = new();
        private readonly Button _add = new();
        private readonly List<int> _matches = new();
        private readonly ListView _rows = new() { fixedItemHeight = 29, selectionType = SelectionType.Single };
        private readonly Label _empty = new("没有匹配的配置");
        private readonly ScrollView _body = new();
        private readonly VisualElement _issues = new();
        private readonly VisualElement _form = new();
        private readonly int[] _indices = new int[4];
        private ActionConfig _action;
        private GameObject _prefab;
        private SerializedObject _data;
        private Action _refreshFields;
        private object _boundEntry;
        private int _boundCount;
        private int _boundIntervalCount;
        private int _interval;
        private Page _page;

        #region 属性
        public bool Trim { get; set; }
        public long Tick { get; set; }

        private int Index
        {
            get => _indices[(int)_page];
            set => _indices[(int)_page] = value;
        }

        private int Count => _page switch
        {
            Page.Conditions => _action.castConditions.Length,
            Page.Effects => _action.effects.Length,
            Page.Interrupts => _action.interruptRules.Length,
            _ => 0
        };

        private object Entry => Index >= Count ? null : _page switch
        {
            Page.Conditions => _action.castConditions[Index],
            Page.Effects => _action.effects[Index],
            Page.Interrupts => _action.interruptRules[Index],
            _ => null
        };

        private SerializedProperty Entries => _data.FindProperty(_page switch
        {
            Page.Conditions => nameof(ActionConfig.castConditions),
            Page.Effects => nameof(ActionConfig.effects),
            _ => nameof(ActionConfig.interruptRules)
        });

        private ActionEffectTimelineClip SelectedClip => _page switch
        {
            Page.Effects when Entry != null => new ActionEffectTimelineClip(Index),
            Page.Interrupts when Entry is ActionInterruptRule rule && rule.intervals.Length > 0 =>
                new ActionEffectTimelineClip(-1, Index, _interval),
            _ => new ActionEffectTimelineClip(-1)
        };
        #endregion

        #region 事件
        public event Action<int, int, int> ClipSelected;
        public event Action Changed;
        #endregion

        public ActionDetailsView()
        {
            AddToClassList("action-details");
            styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(
                "Assets/Scripts/Editor/BattleSystem/Ability/ActionDetails.uss"));

            VisualElement heading = Block(this, "sd-heading");
            _title.AddToClassList("sd-title");
            _id.AddToClassList("sd-muted");
            heading.Add(_title);
            heading.Add(_id);

            VisualElement tabs = Block(this, "sd-tabs");
            for (int i = 0; i < _tabs.Length; i++)
            {
                Page page = (Page)i;
                _tabs[i] = new Button(() => ShowPage(page, _indices[(int)page], 0, true));
                tabs.Add(_tabs[i]);
            }

            _browser.AddToClassList("sd-browser");
            Add(_browser);
            VisualElement filter = Block(_browser, "sd-filter");
            filter.Add(_search);
            _search.RegisterValueChangedCallback(_ => PopulateRows(false));
            _search.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (_matches.Count == 0 || evt.keyCode is not (KeyCode.Return or KeyCode.KeypadEnter)) return;
                ShowPage(_page, _matches[0], 0, true);
                evt.StopPropagation();
            });
            filter.Add(_add);
            _add.clicked += ShowAddMenu;
            _rows.AddToClassList("sd-rows");
            _rows.makeItem = MakeRow;
            _rows.bindItem = BindRow;
            _rows.itemsSource = _matches;
            _rows.reorderMode = ListViewReorderMode.Simple;
            _rows.itemIndexChanged += ReorderEntry;
            _browser.Add(_rows);
            _empty.AddToClassList("sd-hint");
            _browser.Add(_empty);
            _body.AddToClassList("sd-body");
            _body.Add(_issues);
            _body.Add(_form);
            Add(_body);

            RegisterCallback<DetachFromPanelEvent>(_ => ReleaseData());
            RegisterCallback<AttachToPanelEvent>(_ => BindAction(_action, _prefab));
        }

        public void BindAction(ActionConfig action, GameObject prefab)
        {
            if (_action != action)
            {
                ReleaseData();
                _action = action;
                _page = Page.Overview;
                _interval = 0;
                Array.Clear(_indices, 0, _indices.Length);
                _search.SetValueWithoutNotify("");
            }

            _prefab = prefab;
            if (panel == null) return;

            _title.text = action ? action.actionName : "请选择动作";
            _id.text = "";
            _tabs[0].parent.style.display = action ? DisplayStyle.Flex : DisplayStyle.None;
            _body.style.display = action ? DisplayStyle.Flex : DisplayStyle.None;
            _browser.style.display = DisplayStyle.None;
            if (!action) return;

            if (_data == null)
            {
                _data = new SerializedObject(action);
                _title.TrackSerializedObjectValue(_data, OnSerializedChange);
            }
            ShowPage(_page, Index, _interval, false);
        }

        public void SelectClip(int effectIndex, int ruleIndex, int intervalIndex)
        {
            if (!_action) return;
            if (effectIndex >= 0) ShowPage(Page.Effects, effectIndex, 0, false);
            else if (ruleIndex >= 0) ShowPage(Page.Interrupts, ruleIndex, intervalIndex, false);
            else ShowPage(Page.Overview, 0, 0, false);
        }

        private void ReleaseData()
        {
            _matches.Clear();
            _rows.RefreshItems();
            _form.Unbind();
            _form.Clear();
            _refreshFields = null;
            _boundEntry = null;
            _title.Unbind();
            _data?.Dispose();
            _data = null;
        }

        private static VisualElement Block(VisualElement parent, string className)
        {
            VisualElement element = new();
            element.AddToClassList(className);
            parent.Add(element);
            return element;
        }

        private static Label Text(VisualElement parent, string value, string className)
        {
            Label label = new(value);
            label.AddToClassList(className);
            parent.Add(label);
            return label;
        }

        private static string PageName(Page page) => page switch
        {
            Page.Conditions => "条件",
            Page.Effects => "效果",
            Page.Interrupts => "中断",
            _ => "概览"
        };

        private void ShowPage(Page page, int index, int interval, bool notify)
        {
            if (_page != page || !notify) _search.SetValueWithoutNotify("");
            _page = page;
            Index = Mathf.Clamp(index, 0, Math.Max(0, Count - 1));
            _interval = Entry is ActionInterruptRule rule ? Mathf.Clamp(interval, 0, Math.Max(0, rule.intervals.Length - 1)) : 0;
            if (_data == null) return;

            _data.Update();
            _form.Unbind();
            _form.Clear();
            _body.scrollOffset = Vector2.zero;
            _refreshFields = null;
            _boundEntry = Entry;
            _boundCount = Count;
            _boundIntervalCount = (_boundEntry as ActionInterruptRule)?.intervals.Length ?? 0;
            _browser.style.display = page == Page.Overview ? DisplayStyle.None : DisplayStyle.Flex;
            _add.text = "+ " + PageName(page);
            _search.tooltip = page switch
            {
                Page.Effects => "搜索类型、片段名称、效果 ID 或 Tick",
                Page.Conditions => "搜索条件类型或排除的状态",
                _ => "搜索中断原因或 Tick"
            };
            _search.Q<TextField>().textEdition.placeholder = _search.tooltip;
            _add.SetEnabled(!EditorApplication.isPlayingOrWillChangePlaymode);
            _form.SetEnabled(!EditorApplication.isPlayingOrWillChangePlaymode);
            for (int i = 0; i < _tabs.Length; i++) _tabs[i].EnableInClassList("sd-active", (int)_page == i);

            if (page == Page.Overview) DrawOverview();
            else if (Count > 0) DrawSelection();
            else Text(_form, $"还没有{PageName(page)}，点击上方「+ {PageName(page)}」添加。", "sd-hint");
            _form.Bind(_data);
            Refresh(true);

            if (!notify) return;
            ActionEffectTimelineClip selected = SelectedClip;
            ClipSelected?.Invoke(selected.EffectIndex, selected.RuleIndex, selected.IntervalIndex);
        }

        private void OnSerializedChange(SerializedObject data)
        {
            if (!_action) return;
            if (_boundCount != Count || !ReferenceEquals(_boundEntry, Entry) ||
                Entry is ActionInterruptRule rule && rule.intervals.Length != _boundIntervalCount)
                ShowPage(_page, Index, _interval, false);
            else
                Refresh(false);
            Changed?.Invoke();
        }

        private void Refresh(bool scroll)
        {
            _title.text = _title.tooltip = _action.actionName;
            _id.text = $"ID  {_action.actionId}";
            _tabs[0].text = "概览";
            _tabs[1].text = $"条件 {_action.castConditions.Length}";
            _tabs[2].text = $"效果 {_action.effects.Length}";
            _tabs[3].text = $"中断 {_action.interruptRules.Length}";
            _refreshFields?.Invoke();
            if (_page != Page.Overview) PopulateRows(scroll);
            DrawWarnings();
        }

        private static string ConditionName(Type type) => type == typeof(StateCondition) ? "移动状态限制" : type?.Name ?? "缺失条件";

        private void PopulateRows(bool scroll)
        {
            _rows.SetSelectionWithoutNotify(Array.Empty<int>());
            _matches.Clear();
            string query = _search.value.Trim();
            _rows.reorderable = Count > 1 && query.Length == 0 &&
                !EditorApplication.isPlayingOrWillChangePlaymode;
            for (int i = 0; i < Count; i++)
            {
                if (query.Length == 0 || DescribeRow(i).info.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    _matches.Add(i);
            }

            _empty.style.display = _matches.Count == 0 && Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _rows.style.height = _rows.fixedItemHeight * Math.Min(4, _matches.Count);
            _rows.RefreshItems();
            int selected = _matches.IndexOf(Index);
            if (selected >= 0) _rows.SetSelectionWithoutNotify(new[] { selected });
            if (scroll && _matches.Count > 4)
                _rows.schedule.Execute(() =>
                {
                    int position = _matches.IndexOf(Index);
                    if (position >= 0) _rows.ScrollToItem(position);
                });
        }

        private VisualElement MakeRow()
        {
            VisualElement row = new();
            row.AddToClassList("sd-row");
            row.RegisterCallback<ClickEvent>(evt =>
            {
                if (evt.button == 0) ShowPage(_page, (int)row.userData, 0, true);
            });
            Text(row, "", "sd-grow");
            Text(row, "", "sd-muted");
            return row;
        }

        private void BindRow(VisualElement row, int position)
        {
            int index = _matches[position];
            (string title, string detail, string info, Color? color) = DescribeRow(index);
            row.userData = index;
            row.tooltip = info;
            row.EnableInClassList("sd-active", index == Index);
            row.style.borderLeftColor = color.HasValue ? new StyleColor(color.Value) : StyleKeyword.Null;
            ((Label)row[0]).text = title;
            ((Label)row[1]).text = detail;
        }

        private (string title, string detail, string info, Color? color) DescribeRow(int i)
        {
            string title, detail, keywords;
            Color? color = null;
            if (_page == Page.Effects)
            {
                ActionEffect effect = _action.effects[i];
                title = ActionClipUtils.EffectName(effect?.GetType());
                detail = "";
                keywords = "";
                if (effect != null)
                {
                    title = $"#{effect.effectId}   {title}";
                    if (!effect.isActive) title += " · 停用";
                    detail = effect.IsInstant ? $"{effect.effectInterval.Start} T" : $"{effect.effectInterval.Start} – {effect.effectInterval.End}";
                    keywords = $"{effect.GetType().Name}   {ActionClipUtils.Describe(effect)}";
                    color = ActionClipUtils.ColorFor(effect.GetType());
                }
            }
            else if (_page == Page.Conditions)
            {
                ConditionBase condition = _action.castConditions[i];
                title = $"{i + 1}   {ConditionName(condition?.GetType())}";
                detail = condition?.isActive == true ? "启用" : "停用";
                keywords = condition?.GetType().Name;
                if (condition is StateCondition state)
                    keywords += $"  {string.Join(", ", state.exclusiveStates)}  {string.Join(", ", state.exclusiveModes)}";
            }
            else
            {
                ActionInterruptRule rule = _action.interruptRules[i];
                title = $"{i + 1}   {rule.reason}";
                detail = rule.intervals.Length == 1 ? $"{rule.intervals[0].Start} – {rule.intervals[0].End}" : $"{rule.intervals.Length} 区间";
                keywords = string.Join(", ", rule.intervals);
            }
            return (title, detail, $"{title}  {detail}  {keywords}", color);
        }

        private void ShowAddMenu()
        {
            GenericMenu menu = new();
            if (_page == Page.Interrupts)
            {
                foreach (ActionInterruptReason reason in Enum.GetValues(typeof(ActionInterruptReason)))
                    menu.AddItem(new GUIContent(reason.ToString()), false,
                        () => SelectAdded(ActionClipUtils.AddRule(_action, reason, Tick, Trim)));
            }
            else
            {
                bool effect = _page == Page.Effects;
                Type baseType = effect ? typeof(ActionEffect) : typeof(ConditionBase);
                foreach (Type type in TypeCache.GetTypesDerivedFrom(baseType).Where(t => t.IsClass && !t.IsAbstract &&
                    !t.ContainsGenericParameters && t.IsSerializable && t.GetConstructor(Type.EmptyTypes) != null).OrderBy(t => t.FullName))
                {
                    if (effect)
                        menu.AddItem(new GUIContent(ActionClipUtils.MenuName(type)), false,
                            () => SelectAdded(ActionClipUtils.AddEffect(_action, type, Tick, Trim)));
                    else
                        menu.AddItem(new GUIContent(ConditionName(type)), false, () => AddCondition(type));
                }
            }
            menu.DropDown(_add.worldBound);
        }

        private void SelectAdded(ActionEffectTimelineClip clip)
        {
            if (!clip.IsValid(_action)) return;
            _search.SetValueWithoutNotify("");
            // 先让时间轴按新数组重建，再定位新增的片段。
            Changed?.Invoke();
            if (clip.IsEffect) ShowPage(Page.Effects, clip.EffectIndex, 0, true);
            else ShowPage(Page.Interrupts, clip.RuleIndex, clip.IntervalIndex, true);
        }

        private void AddCondition(Type type)
        {
            _data.Update();
            SerializedProperty conditions = Entries;
            int index = conditions.arraySize++;
            conditions.GetArrayElementAtIndex(index).managedReferenceValue = Activator.CreateInstance(type);
            _data.ApplyModifiedProperties();
            _search.SetValueWithoutNotify("");
            Changed?.Invoke();
            ShowPage(Page.Conditions, index, 0, true);
        }

        private void ReorderEntry(int from, int to)
        {
            if (from == to) return;
            _form.Unbind();
            _data.Update();
            int interval = from == Index ? _interval : 0;
            SerializedProperty entries = Entries;
            entries.MoveArrayElement(from, to);
            if (_page == Page.Effects)
            {
                for (int i = 0; i < entries.arraySize; i++)
                {
                    SerializedProperty id = entries.GetArrayElementAtIndex(i).FindPropertyRelative(nameof(ActionEffect.effectId));
                    if (id != null) id.uintValue = (uint)i + 1;
                }
            }
            _data.ApplyModifiedProperties();
            Changed?.Invoke();
            ShowPage(_page, to, interval, true);
        }

        private void RemoveEntry()
        {
            ActionEffectTimelineClip clip = SelectedClip;
            _form.Unbind();
            if (clip.IsValid(_action))
                ActionClipUtils.Delete(_action, clip);
            else
            {
                _data.Update();
                Entries.DeleteArrayElementAtIndex(Index);
                _data.ApplyModifiedProperties();
            }
            Changed?.Invoke();
            ShowPage(_page, Index, _interval, true);
        }

        private VisualElement Section(string title)
        {
            VisualElement section = Block(_form, "sd-section");
            Text(section, title, "sd-subheading");
            return section;
        }

        private static PropertyField Field(VisualElement parent, SerializedProperty property, string label = null, string tooltip = null)
        {
            PropertyField field = new(property, label ?? property.displayName);
            if (tooltip != null) field.tooltip = tooltip;
            parent.Add(field);
            return field;
        }

        private void DrawOverview()
        {
            VisualElement identity = Section("基本信息");
            ActionConfig entry = _action;
            TextField name = new("动作名称") { isDelayed = true };
            _refreshFields += () => name.SetValueWithoutNotify(entry.actionName);
            name.RegisterValueChangedCallback(evt =>
            {
                string value = evt.newValue.Trim();
                if (value != entry.actionName)
                {
                    string error = ActionAssetUtils.RenameEntry(entry, value);
                    if (!string.IsNullOrEmpty(error)) EditorUtility.DisplayDialog("修改动作失败", error, "确定");
                }
                name.SetValueWithoutNotify(entry.actionName);
            });
            identity.Add(name);

            VisualElement timing = Section("时序与控制");
            Field(timing, _data.FindProperty(nameof(ActionConfig.durationTicks)), "持续 Tick");
            Text(timing, "动作期间锁定", "sd-hint");
            VisualElement policy = Block(timing, "sd-policy");
            policy.tooltip = "动作持续期间锁定以下操作，可组合启用。";
            AddLock(policy, "模型旋转", ControlPolicy.LockMeshRotate);
            AddLock(policy, "视角旋转", ControlPolicy.LockViewRotate);
            AddLock(policy, "移动", ControlPolicy.LockMovement);

            VisualElement summary = Section("配置索引");
            for (int i = 1; i < _tabs.Length; i++)
            {
                Page page = (Page)i;
                Button link = new(() => ShowPage(page, _indices[(int)page], 0, true));
                link.AddToClassList("sd-link");
                Text(link, PageName(page), "sd-link-name");
                Label value = Text(link, "", "sd-grow");
                Text(link, "›", "sd-muted");
                summary.Add(link);
                _refreshFields += () =>
                {
                    IEnumerable<string> names = page switch
                    {
                        Page.Conditions => _action.castConditions.Select(c => ConditionName(c?.GetType())),
                        Page.Effects => _action.effects.Select(e => ActionClipUtils.EffectName(e?.GetType())),
                        _ => _action.interruptRules.Select(r => r.reason.ToString())
                    };
                    value.text = value.tooltip = string.Join(" · ", names.Distinct().DefaultIfEmpty("未配置"));
                };
            }
        }

        private void AddLock(VisualElement parent, string label, ControlPolicy flag)
        {
            Toggle toggle = new() { text = label };
            toggle.tooltip = "动作期间锁定" + label;
            _refreshFields += () => toggle.SetValueWithoutNotify((_action.controlPolicy & flag) != 0);
            toggle.RegisterValueChangedCallback(evt =>
            {
                _data.Update();
                SerializedProperty policy = _data.FindProperty(nameof(ActionConfig.controlPolicy));
                policy.intValue = evt.newValue ? policy.intValue | (int)flag : policy.intValue & ~(int)flag;
                _data.ApplyModifiedProperties();
            });
            parent.Add(toggle);
        }

        private void DrawSelection()
        {
            VisualElement controls = Block(_form, "sd-controls");
            Label name = Text(controls, Entry switch
            {
                ActionEffect effect => ActionClipUtils.EffectName(effect.GetType()),
                ConditionBase condition => ConditionName(condition.GetType()),
                ActionInterruptRule => "中断规则",
                _ => "引用缺失"
            }, "sd-grow");
            name.AddToClassList("sd-subheading");
            if (Entry is ActionEffect selected)
                _refreshFields += () => name.text = $"#{selected.effectId}   {ActionClipUtils.EffectName(selected.GetType())}";
            Button delete = new(RemoveEntry)
            {
                text = Entry is ActionInterruptRule rule && rule.intervals.Length > 1 ? "删除区间" : "删除"
            };
            delete.AddToClassList("sd-delete");
            controls.Add(delete);

            SerializedProperty entry = Entries.GetArrayElementAtIndex(Index);
            switch (Entry)
            {
                case ActionEffect effect:
                    DrawEffect(entry, effect);
                    break;
                case ConditionBase condition:
                    DrawCondition(entry, condition);
                    break;
                case ActionInterruptRule interrupt:
                    DrawInterrupt(entry, interrupt);
                    break;
            }
        }

        private void DrawInterrupt(SerializedProperty entry, ActionInterruptRule rule)
        {
            VisualElement section = Section("中断窗口");
            Field(section, entry.FindPropertyRelative(nameof(ActionInterruptRule.reason)), "中断原因");
            VisualElement row = Block(section, "sd-filter");
            if (rule.intervals.Length > 0)
            {
                DropdownField picker = new();
                picker.AddToClassList("sd-grow");
                row.Add(picker);
                _refreshFields += () =>
                {
                    picker.choices = rule.intervals.Select((v, i) => $"区间 {i + 1}     {v.Start} – {v.End}").ToList();
                    picker.SetValueWithoutNotify(picker.choices[_interval]);
                };
                picker.RegisterValueChangedCallback(_ => ShowPage(Page.Interrupts, Index, picker.index, true));
                DrawTime(section, false);
            }
            row.Add(new Button(() => SelectAdded(ActionClipUtils.AddInterval(_action, Index, Tick, Trim))) { text = "+ 区间" });
        }

        private void DrawTime(VisualElement section, bool instant)
        {
            ActionEffectTimelineClip clip = SelectedClip;
            VisualElement row = Block(section, "sd-time");
            LongField start = new(instant ? "触发" : "起点") { isDelayed = true };
            LongField end = new("终点") { isDelayed = true };
            row.Add(start);
            if (!instant) row.Add(end);
            Label duration = Text(row, "", "sd-muted");
            row.tooltip = instant ? "只在该 Tick 触发一次" : "包含起点，不包含终点。调整动画起点会同步调整采样偏移。";
            Label issue = Text(section, "", "sd-warning");
            issue.style.display = DisplayStyle.None;

            void RefreshTime()
            {
                long first = clip.Start(_action);
                long last = clip.End(_action);
                start.SetValueWithoutNotify(first);
                end.SetValueWithoutNotify(last);
                duration.text = instant ? "瞬时" : $"{last - first} T";
            }

            void Commit(ChangeEvent<long> evt)
            {
                long stop = instant ? start.value + 1 : end.value;
                if (start.value >= 0 && stop > start.value && stop <= _action.durationTicks)
                {
                    issue.style.display = DisplayStyle.None;
                    ActionClipUtils.SetRange(_action, clip, start.value, stop, Trim, false);
                    Changed?.Invoke();
                }
                else
                {
                    issue.text = instant ? $"触发 Tick 应满足 0 ≤ Tick < {_action.durationTicks}" :
                        $"区间应满足 0 ≤ 起点 < 终点 ≤ {_action.durationTicks}";
                    issue.style.display = DisplayStyle.Flex;
                }
                RefreshTime();
            }

            start.RegisterValueChangedCallback(Commit);
            end.RegisterValueChangedCallback(Commit);
            _refreshFields += RefreshTime;
        }

        private void DrawCondition(SerializedProperty entry, ConditionBase condition)
        {
            VisualElement section = Section("释放条件");
            Field(section, entry.FindPropertyRelative(nameof(ConditionBase.isActive)), "启用");
            if (condition is StateCondition state)
            {
                AddMask(section, entry, "禁止移动状态", nameof(StateCondition.exclusiveStates), () => state.exclusiveStates);
                AddMask(section, entry, "禁止移动模式", nameof(StateCondition.exclusiveModes), () => state.exclusiveModes);
                Text(section, "命中任一排除项时禁止释放，留空则不限制。", "sd-hint");
            }
            else
            {
                foreach (SerializedProperty child in Children(entry))
                    if (child.name != nameof(ConditionBase.isActive)) Field(section, child);
            }
        }

        private void AddMask<T>(VisualElement parent, SerializedProperty entry, string label, string name, Func<T[]> read)
            where T : Enum
        {
            List<string> choices = Enum.GetNames(typeof(T)).Where(n => n != nameof(LocomotionState.None)).ToList();
            MaskField field = new(label, choices, 0);
            _refreshFields += () =>
            {
                int mask = 0;
                foreach (T value in read())
                {
                    int index = choices.IndexOf(value.ToString());
                    if (index >= 0) mask |= 1 << index;
                }
                field.SetValueWithoutNotify(mask);
            };
            field.RegisterValueChangedCallback(evt =>
            {
                _data.Update();
                SerializedProperty values = entry.FindPropertyRelative(name);
                values.ClearArray();
                for (int i = 0; i < choices.Count; i++)
                {
                    if ((evt.newValue & (1 << i)) == 0) continue;
                    int index = values.arraySize++;
                    values.GetArrayElementAtIndex(index).uintValue = Convert.ToUInt32(Enum.Parse(typeof(T), choices[i]));
                }
                _data.ApplyModifiedProperties();
            });
            parent.Add(field);
        }

        private static IEnumerable<SerializedProperty> Children(SerializedProperty entry)
        {
            SerializedProperty child = entry.Copy();
            SerializedProperty end = child.GetEndProperty();
            bool enter = true;
            while (child.NextVisible(enter) && !SerializedProperty.EqualContents(child, end))
            {
                yield return child.Copy();
                enter = false;
            }
        }

        private void DrawWarning(SerializedProperty entry, AttackWarningEffect warning)
        {
            VisualElement section = Section("技能预警");
            bool circle = warning is CircleWarningEffect;
            DropdownField shape = new("形状", new List<string> { "圆形", "矩形" }, circle ? 0 : 1);
            section.Add(shape);
            shape.RegisterValueChangedCallback(evt =>
            {
                int index = Index;
                AttackWarningEffect next = evt.newValue == "圆形"
                    ? new CircleWarningEffect { radius = warning.Size.x * 0.5f }
                    : new RectangleWarningEffect { width = warning.Size.x, length = warning.Size.y };
                next.isActive = warning.isActive;
                next.effectId = warning.effectId;
                next.effectInterval = warning.effectInterval;
                next.endPolicy = warning.endPolicy;
                next.atTarget = warning.atTarget;
                next.localOffset = warning.localOffset;
                next.yawOffset = warning.yawOffset;
                next.tracking = warning.tracking;
                next.lockTick = warning.lockTick;
                Undo.RegisterCompleteObjectUndo(_action, "切换预警形状");
                _action.effects[index] = next;
                EditorUtility.SetDirty(_action);
                _data.Update();
                Changed?.Invoke();
                ShowPage(Page.Effects, index, 0, true);
            });

            if (circle)
                Field(section, entry.FindPropertyRelative(nameof(CircleWarningEffect.radius)), "半径（米）");
            else
            {
                Field(section, entry.FindPropertyRelative(nameof(RectangleWarningEffect.width)), "宽度（米）");
                Field(section, entry.FindPropertyRelative(nameof(RectangleWarningEffect.length)), "长度（米）");
            }

            Foldout placement = new() { text = "定位设置", value = false };
            section.Add(placement);
            Field(placement, entry.FindPropertyRelative(nameof(warning.atTarget)), "以目标为中心");
            Field(placement, entry.FindPropertyRelative(nameof(warning.localOffset)), "局部偏移（米）");
            Field(placement, entry.FindPropertyRelative(nameof(warning.yawOffset)), "水平偏转（度）");
            Field(placement, entry.FindPropertyRelative(nameof(warning.tracking)), "位置更新");
            PropertyField lockField = Field(placement, entry.FindPropertyRelative(nameof(warning.lockTick)), "锁定时刻（相对 Tick）");
            _refreshFields += () => lockField.style.display =
                warning.tracking == AttackWarningEffect.Tracking.FollowThenLock ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void DrawEffect(SerializedProperty entry, ActionEffect effect)
        {
            VisualElement timing = Section("片段");
            Field(timing, entry.FindPropertyRelative(nameof(ActionEffect.isActive)), "启用");
            Field(timing, entry.FindPropertyRelative(nameof(ActionEffect.effectId)), "效果 ID");
            DrawTime(timing, effect.IsInstant);
            if (effect is PlayVfxEffect vfx)
            {
                DrawVfx(entry, vfx);
                return;
            }
            Field(timing, entry.FindPropertyRelative(nameof(ActionEffect.endPolicy)), "结束策略");

            if (effect is AttackWarningEffect warning)
            {
                DrawWarning(entry, warning);
                return;
            }

            VisualElement parameters = null;
            foreach (SerializedProperty child in Children(entry))
            {
                if (child.name is nameof(ActionEffect.isActive) or nameof(ActionEffect.effectId)
                    or nameof(ActionEffect.effectInterval) or nameof(ActionEffect.endPolicy)) continue;

                parameters ??= Section(effect is AnimationEffect ? "动画" : "效果参数");
                if (effect is AnimationEffect animation)
                {
                    if (child.name == nameof(AnimationEffect.clip))
                    {
                        AddAsset(parameters, child, "动画片段", () => animation.clip);
                        continue;
                    }
                    if (child.name == nameof(AnimationEffect.enableRootMotion))
                    {
                        VisualElement motion = Section("根运动");
                        Field(motion, child, "启用根运动");
                        parameters = new VisualElement();
                        motion.Add(parameters);
                        VisualElement extra = parameters;
                        _refreshFields += () => extra.style.display = animation.enableRootMotion ? DisplayStyle.Flex : DisplayStyle.None;
                        continue;
                    }
                    if (child.name == nameof(AnimationEffect.motionData))
                    {
                        AddAsset(parameters, child, "根运动数据", () => animation.motionData);
                        continue;
                    }
                }

                if (effect is HitBoxEffect box && child.name == nameof(HitBoxEffect.hitBoxRotation))
                {
                    Vector3Field rotation = new("本地旋转") { tooltip = "相对角色朝向的欧拉角，单位为度。" };
                    _refreshFields += () => rotation.SetValueWithoutNotify(box.hitBoxRotation.eulerAngles);
                    rotation.RegisterValueChangedCallback(evt =>
                    {
                        _data.Update();
                        child.quaternionValue = Quaternion.Euler(evt.newValue);
                        _data.ApplyModifiedProperties();
                    });
                    parameters.Add(rotation);
                    continue;
                }
                (string label, string tooltip) = child.name switch
                {
                    nameof(AnimationEffect.sampleOffset) => ("采样偏移", "动画和根运动的起始采样 Tick。"),
                    nameof(AnimationEffect.blendIn) => ("淡入（秒）", "从移动动画或上一动作切入此动作。设为 0 时立即切换。"),
                    nameof(AnimationEffect.blendOut) => ("淡出（秒）", "此动作结束或被打断后过渡回移动动画。设为 0 时立即切换。"),
                    nameof(AnimationEffect.ignoreY) => ("忽略 Y 轴", "仅应用 XZ 根运动，Y 轴由重力驱动。取消勾选后应用 XYZ 位移。"),
                    nameof(AnimationEffect.collisionPolicy) => ("碰撞策略", null),
                    nameof(HitBoxEffect.hitBoxPivot) => ("中心偏移", "相对角色朝向的本地坐标。"),
                    nameof(HitBoxEffect.hitBoxSize) => ("盒尺寸", "盒子在各轴上的完整尺寸。"),
                    nameof(SectorAttackEffect.radius) => ("半径", "扇形在底面上的最大检测距离。"),
                    nameof(SectorAttackEffect.angle) => ("角度", "以检测方向为中线的总张角，单位为度。"),
                    nameof(SectorAttackEffect.height) => ("检测高度", "从扇形起始点向上延伸的高度。"),
                    nameof(SectorAttackEffect.rotationOffset) => ("旋转偏移", "以检测起点为中心的本地欧拉角。Y 轴正值向右偏转。"),
                    nameof(SectorAttackEffect.originOffset) => ("检测起点", "扇形底面的圆心。受击碰撞体中心落在范围内时命中。"),
                    nameof(WeaponCapsuleEffect.weaponHeight) => ("胶囊总长", "沿武器挂点局部 +Z 方向延伸，含两端半球。总长至少为两倍半径。"),
                    nameof(WeaponCapsuleEffect.weaponRadius) => ("胶囊半径", "武器胶囊查询使用的世界空间半径。"),
                    nameof(WeaponCapsuleEffect.hitRate) => ("检测次数", "从窗口首 Tick 开始分布检测。最多为窗口 Tick 数的一半，单 Tick 窗口检测一次。"),
                    nameof(WeaponAnchorSweepEffect.samplePoints) => ("采样点", "以武器挂点为原点和朝向的偏移，单位为米。沿武器依次排列，至少配置两个点。"),
                    nameof(VerticalVelocityEffect.Speed) => ("垂直速度", "在起始 Tick 设置一次世界 Y 轴速度，单位为米/秒。正值向上，负值向下，后续由重力处理。"),
                    nameof(MoveEffect.speed) => ("位移速度", null),
                    nameof(AttackAdsorptionEffect.enableDistance) => ("吸附距离", "根据目标间距修正前进距离，关闭时保留原始位移。"),
                    nameof(AttackAdsorptionEffect.enableRotation) => ("吸附旋转", "使角色朝向吸附目标，关闭时沿用原有旋转逻辑。"),
                    nameof(AttackAdsorptionEffect.rotateOnlyOnStart) => ("仅开始时吸附旋转", "仅在效果开始时修正一次朝向，之后不再追踪目标。"),
                    _ => (null, null)
                };
                PropertyField field = Field(parameters, child, label, tooltip);
                if (effect is AttackAdsorptionEffect adsorption && child.name == nameof(AttackAdsorptionEffect.rotateOnlyOnStart))
                    _refreshFields += () => field.style.display = adsorption.enableRotation ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (effect is AnimationEffect source)
            {
                Button bake = new(() => AnimationMotionBakerWindow.Open(_action, _prefab, source.clip, source.effectId))
                {
                    text = "烘焙根运动"
                };
                _refreshFields += () => bake.SetEnabled(source.clip);
                _form.Add(bake);
            }
        }

        private void AddAsset<T>(VisualElement parent, SerializedProperty field, string label, Func<T> read) where T : UnityEngine.Object
        {
            ObjectField picker = new(label) { objectType = typeof(T), allowSceneObjects = false };
            _refreshFields += () => picker.SetValueWithoutNotify(read());
            // 在提交引用前完成资源本地化，保留旧引用以供清理。
            picker.RegisterValueChangedCallback(evt =>
            {
                _data.Update();
                field.objectReferenceValue = evt.newValue;
                ActionAssetUtils.ApplyEffectProperties(_data);
                picker.SetValueWithoutNotify(read());
            });
            parent.Add(picker);
        }

        private void DrawVfx(SerializedProperty entry, PlayVfxEffect effect)
        {
            VisualElement section = Section("刀光");
            ObjectField picker = new("特效预制体") { objectType = typeof(GameObject), allowSceneObjects = false };
            picker.RegisterValueChangedCallback(evt =>
            {
                GameObject prefab = (GameObject)evt.newValue;
                if (prefab && (AssetDatabase.GetAssetPath(prefab) != ActionClipUtils.VfxPath(prefab.name) ||
                    !prefab.TryGetComponent(out ActionVfx view) || !view.clip))
                {
                    picker.SetValueWithoutNotify(evt.previousValue);
                    EditorUtility.DisplayDialog("特效配置", "请选择 Assets/Prefabs/VFX 下配置有效的 ActionVfx 预制体", "确定");
                    return;
                }
                _data.Update();
                entry.FindPropertyRelative(nameof(effect.VFXResLocation)).stringValue = prefab ? prefab.name : "";
                _data.ApplyModifiedProperties();
            });
            section.Add(picker);
            _refreshFields += () => picker.SetValueWithoutNotify(
                AssetDatabase.LoadAssetAtPath<GameObject>(ActionClipUtils.VfxPath(effect.VFXResLocation)));
            Field(section, entry.FindPropertyRelative(nameof(effect.localOffset)), "局部位置（米）");
            Field(section, entry.FindPropertyRelative(nameof(effect.localEuler)), "局部旋转（度）");
            Field(section, entry.FindPropertyRelative(nameof(effect.scale)), "等比缩放");
        }

        private void DrawWarnings()
        {
            _issues.Clear();
            if (_action.actionId == 0 || _action.durationTicks == 0)
                Text(_issues, "动作 ID 和持续 Tick 必须大于零。", "sd-warning");
            if (!EntityIdUtils.IsValidActionId(_action.actionId))
                Text(_issues, "动作 ID 应在 1000–9999 范围内。", "sd-warning");

            IntervalUInt actionRange = new(0, _action.durationTicks);
            actionRange.SetBounds(true, false);
            bool Invalid(IntervalUInt range) => range.IsEmpty || !actionRange.Contains(range);
            void Report(Page page, int index, string message)
            {
                if (_page != Page.Overview && (page != _page || index != Index)) return;
                Button warning = new(() => ShowPage(page, index, 0, true)) { text = message };
                warning.AddToClassList("sd-warning");
                _issues.Add(warning);
            }

            HashSet<uint> ids = new();
            for (int i = 0; i < _action.effects.Length; i++)
            {
                ActionEffect effect = _action.effects[i];
                if (effect == null)
                {
                    Report(Page.Effects, i, $"片段 {i + 1} 缺少效果引用");
                    continue;
                }
                if (effect.effectId == 0 || !ids.Add(effect.effectId))
                    Report(Page.Effects, i, $"片段 {i + 1} 的 ID 为零或重复");
                if (!effect.isActive) continue;
                if (effect.IsInstant ? !actionRange.Contains(effect.effectInterval.Start) : Invalid(effect.effectInterval))
                    Report(Page.Effects, i, $"效果 #{effect.effectId} 为空或越界");
                if (effect is AnimationEffect animation && animation.enableRootMotion && !animation.motionData)
                    Report(Page.Effects, i, $"动画 #{effect.effectId} 需要烘焙或选择根运动数据");
            }

            for (int i = 0; i < _action.interruptRules.Length; i++)
            {
                ActionInterruptRule rule = _action.interruptRules[i];
                if (rule.intervals.Length == 0 || rule.intervals.Any(Invalid))
                    Report(Page.Interrupts, i, $"{rule.reason} 中断区间为空或越界");
            }
            for (int i = 0; i < _action.castConditions.Length; i++)
                if (_action.castConditions[i] == null)
                    Report(Page.Conditions, i, $"条件 {i + 1} 缺少引用");
        }
    }
}
