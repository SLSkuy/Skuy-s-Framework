using System;
using System.Collections.Generic;
using System.Linq;
using GamePlay.BattleSystem;
using GamePlay.BattleSystem.ActionEffects;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Editor
{
    /// <summary>
    /// 管理时间轴选择、片段剪辑和预览播放控制
    /// </summary>
    internal sealed class ActionTimelineView : VisualElement
    {
        private enum DragMode { None, Scrub, Pan, Move, Left, Right }

        private readonly Type[] _effectTypes;
        private readonly VisualElement _tools = new();
        private readonly VisualElement _surface = new();
        private readonly ScrollView _tracks = new(ScrollViewMode.Vertical);
        private readonly List<ActionEffectTimelineTrack> _rows = new();
        private readonly LongField _tickField = new() { isDelayed = true, name = "tick" };
        private readonly Label _length = new();
        private readonly ActionTimelineRuler _ruler;
        private readonly Button _play;
        private readonly Button _snap;
        private readonly Button _trim;
        private readonly Button _split;
        private ActionConfig _action;
        private ActionEffectTimelineClip? _selected;
        private Label _dragLabel;
        private DragMode _drag;
        private long[] _edges;
        private float _previousX;
        private float _startX;
        private long _start;
        private long _end;
        private bool _moved;
        private bool _allowDrop;
        private bool _trimming;
        private bool _snapping = true;
        private bool _playing;
        private long _tick;

        #region 属性
        public float Speed { get; private set; } = 1;
        public uint? SelectedEffectId { get; private set; }
        public ActionEffect SelectedEffect => _action && _selected is { IsEffect: true } clip && clip.IsValid(_action)
            ? _action.effects[clip.EffectIndex] : null;
        private bool Editable => _action && !EditorApplication.isPlayingOrWillChangePlaymode;
        #endregion

        #region 事件
        public event Action<long> Scrubbed;
        public event Action PlayRequested;
        public event Action<bool> LoopChanged;
        public event Action<bool> TrimChanged;
        public event Action<int> RateChanged;
        public event Action<ActionEffectTimelineClip?> ClipSelected;
        public event Action Edited;
        public event Action<string> StatusChanged;
        #endregion

        public ActionTimelineView(int rate, bool loop, bool trim)
        {
            _effectTypes = TypeCache.GetTypesDerivedFrom<ActionEffect>()
                .Where(type => !type.IsAbstract && !type.ContainsGenericParameters && type.IsSerializable &&
                    type.GetConstructor(Type.EmptyTypes) != null).OrderBy(type => type.FullName).ToArray();
            _trimming = trim;
            focusable = true;
            AddToClassList("se-grow");
            Add(_tools);
            _tools.AddToClassList("se-bar");
            _tools.AddToClassList("se-tools");
            _tools.RegisterCallback<GeometryChangedEvent>(evt =>
                _tools.EnableInClassList("se-compact", evt.newRect.width < 800));

            AddTool("|<", "回到开头  Home", () => Seek(0));
            AddTool("<", "上一 Tick  ←", () => Seek(_tick - 1));
            _play = AddTool("播放", "播放 / 暂停  空格", () => PlayRequested?.Invoke());
            _play.AddToClassList("se-play");
            AddTool(">", "下一 Tick  →", () => Seek(_tick + 1));
            _tickField.RegisterValueChangedCallback(evt => Seek(evt.newValue));
            _tools.Add(_tickField);
            _length.AddToClassList("se-sub");
            _tools.Add(_length);
            IntegerField frequency = new() { value = rate, isDelayed = true, name = "rate", tooltip = "预览速度基准（Tick / 秒）" };
            frequency.RegisterValueChangedCallback(evt =>
            {
                int value = Math.Clamp(evt.newValue, 1, 1000);
                frequency.SetValueWithoutNotify(value);
                RateChanged?.Invoke(value);
            });
            _tools.Add(frequency);
            Label unit = new("Tick/s");
            unit.AddToClassList("se-sub");
            _tools.Add(unit);
            Button speed = AddTool("1×", "切换预览倍速", ShowSpeeds);
            speed.name = "speed";
            Button repeat = AddTool("循环", "循环预览", null);
            repeat.EnableInClassList("se-on", loop);
            repeat.clicked += () =>
            {
                loop = !loop;
                repeat.EnableInClassList("se-on", loop);
                LoopChanged?.Invoke(loop);
            };
            VisualElement space = new();
            space.AddToClassList("se-space");
            _tools.Add(space);
            _snap = AddTool("吸附", "吸附到播放头和其他片段边界  S\n按住 Alt 临时关闭", ToggleSnap);
            _snap.AddToClassList("se-on");
            _trim = AddTool("", "重叠时分层显示，按配置时间独立执行。\n自动修剪只缩短当前操作的片段，不改变相邻片段。", () =>
            {
                SetTrim(!_trimming);
                TrimChanged?.Invoke(_trimming);
            });
            SetTrim(trim);
            _split = AddTool("分割", "在播放头处分割所选片段  Ctrl + K", Split);
            Slider zoom = new(0, 1) { tooltip = "轨道缩放", style = { width = 92 } };
            _tools.Add(zoom);
            AddTool("适配", "显示完整时间轴  F", () => _ruler.Fit());

            _surface.AddToClassList("se-grow");
            _surface.AddToClassList("se-surface");
            Add(_surface);
            VisualElement header = new();
            header.AddToClassList("se-scale");
            Label title = new("轨道   /   Tick");
            title.AddToClassList("se-column");
            header.Add(title);
            _surface.Add(header);
            _tracks.AddToClassList("se-rows");
            _tracks.verticalScrollerVisibility = ScrollerVisibility.AlwaysVisible;
            _surface.Add(_tracks);
            _ruler = new ActionTimelineRuler(_surface);
            header.Add(_ruler);
            zoom.RegisterValueChangedCallback(evt => Zoom(Mathf.Pow(_ruler.MaxZoom, evt.newValue) / _ruler.ZoomFactor));
            _ruler.ViewChanged += () =>
            {
                zoom.SetEnabled(_ruler.MaxZoom > 1);
                zoom.SetValueWithoutNotify(_ruler.MaxZoom > 1 ? Mathf.Log(_ruler.ZoomFactor, _ruler.MaxZoom) : 0);
                foreach (ActionEffectTimelineTrack row in _rows) row.PositionClips(_ruler.Scale, _ruler.Offset);
            };
            _surface.RegisterCallback<PointerDownEvent>(OnPointerDown);
            _surface.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            _surface.RegisterCallback<PointerUpEvent>(OnPointerUp);
            _surface.RegisterCallback<PointerCaptureOutEvent>(evt =>
            {
                if (evt.target == _surface && _drag != DragMode.None) CancelDrag();
            });
            _surface.RegisterCallback<WheelEvent>(OnWheel, TrickleDown.TrickleDown);
        }

        public void BindAction(ActionConfig action, bool reset)
        {
            if (_drag != DragMode.None) CancelDrag();
            _action = action;
            _tools.SetEnabled(action);
            _rows.Clear();
            _tracks.Clear();
            if (reset)
            {
                _tracks.scrollOffset = Vector2.zero;
                _selected = null;
            }
            if (!_action)
            {
                _ruler.SetLength(1, true);
                StatusChanged?.Invoke("选择动作表中的动作");
                return;
            }

            IEnumerable<ActionEffectTimelineClip> effects = Enumerable.Range(0, action.effects.Length)
                .Where(i => action.effects[i] != null).Select(i => new ActionEffectTimelineClip(i));
            foreach (IGrouping<Type, ActionEffectTimelineClip> group in effects.GroupBy(c => ActionClipUtils.TrackType(action.effects[c.EffectIndex])))
                _rows.Add(new ActionEffectTimelineTrack(action, group, AddToTrack));
            IEnumerable<ActionEffectTimelineClip> windows = action.interruptRules.SelectMany((rule, i) =>
                Enumerable.Range(0, rule.intervals.Length).Select(j => new ActionEffectTimelineClip(-1, i, j)));
            foreach (IGrouping<ActionInterruptReason, ActionEffectTimelineClip> group in windows.GroupBy(c => action.interruptRules[c.RuleIndex].reason))
                _rows.Add(new ActionEffectTimelineTrack(action, group, AddToTrack));

            foreach (ActionEffectTimelineTrack row in _rows) _tracks.Add(row);
            if (_rows.Count == 0)
            {
                Label empty = new("右键点击时间轴，在指定位置添加效果或中断窗口");
                empty.AddToClassList("se-empty");
                _tracks.Add(empty);
            }
            _ruler.SetLength(Boundaries().Max(), reset);
            _length.text = $"/ {action.durationTicks}";
            Select(_selected, false);
        }

        public void SetTime(float tick, bool playing)
        {
            _tick = (long)tick;
            _tickField.SetValueWithoutNotify(_tick);
            if (playing != _playing)
            {
                _playing = playing;
                _play.text = playing ? "暂停" : "播放";
                _play.EnableInClassList("se-on", playing);
            }
            if (playing) _ruler.Reveal(tick);
            _ruler.SetTime(tick);
            _split.SetEnabled(Editable && _selected is { } clip && _tick > clip.Start(_action) && _tick < clip.End(_action));
        }

        public void Select(ActionEffectTimelineClip? clip, bool reveal)
        {
            _selected = clip.HasValue && clip.Value.IsValid(_action) ? clip : null;
            SelectedEffectId = _selected is { IsEffect: true } effect
                ? _action.effects[effect.EffectIndex].effectId : null;
            foreach (ActionEffectTimelineTrack row in _rows) row.Highlight(_selected);
            _split.SetEnabled(Editable && _selected is { } cut && _tick > cut.Start(_action) && _tick < cut.End(_action));
            if (_selected is { } active)
            {
                long start = active.Start(_action);
                long end = active.End(_action);
                if (reveal)
                {
                    _ruler.Reveal(start);
                    Label item = _rows.Select(row => row.FindClip(active)).First(label => label != null);
                    _tracks.schedule.Execute(() =>
                    {
                        if (item.panel != null) _tracks.ScrollTo(item);
                    });
                }
                string label = active.IsEffect ? ActionClipUtils.Describe(_action.effects[active.EffectIndex])
                    : $"中断 · {_action.interruptRules[active.RuleIndex].reason}";
                StatusChanged?.Invoke($"{label}     [{start}, {end})     {end - start} Tick");
            }
            else if (_action)
            {
                bool shared = _rows.Any(row => row.LaneCount > 1 &&
                    (row.EffectType == typeof(AnimationEffect) || row.EffectType == typeof(MoveEffect)));
                StatusChanged?.Invoke(shared ? "重叠动画或移动共用角色通道，实际表现受运行时优先级限制" :
                    $"{_rows.Count} 条轨道     {_action.effects.Length} 个效果     {_action.interruptRules.Length} 条中断规则");
            }
        }

        public bool HandleKey(KeyDownEvent evt)
        {
            if (_drag != DragMode.None)
            {
                if (evt.keyCode == KeyCode.Escape) CancelDrag();
                return true;
            }
            if (evt.actionKey)
            {
                if (!Editable || !_selected.HasValue) return false;
                if (evt.keyCode == KeyCode.K) Split();
                else if (evt.keyCode == KeyCode.D) Duplicate();
                else return false;
                return true;
            }
            switch (evt.keyCode)
            {
                case KeyCode.Space: PlayRequested?.Invoke(); break;
                case KeyCode.Home: Seek(0); break;
                case KeyCode.End: Seek(_action.durationTicks); break;
                case KeyCode.LeftArrow:
                case KeyCode.RightArrow:
                    long step = (evt.keyCode == KeyCode.LeftArrow ? -1 : 1) * (evt.shiftKey ? 10 : 1);
                    if (evt.altKey && Editable && _selected is { } clip)
                    {
                        long length = clip.End(_action) - clip.Start(_action);
                        long start = ClampStart(clip.Start(_action) + step, length);
                        Commit(clip, start, start + length, true);
                    }
                    else Seek(_tick + step);
                    break;
                case KeyCode.UpArrow: Seek(Boundaries().Where(t => t < _tick).DefaultIfEmpty().Max()); break;
                case KeyCode.DownArrow: Seek(Boundaries().Where(t => t > _tick).DefaultIfEmpty(_action.durationTicks).Min()); break;
                case KeyCode.S: ToggleSnap(); break;
                case KeyCode.F: _ruler.Fit(); break;
                case KeyCode.Equals:
                case KeyCode.Plus:
                case KeyCode.KeypadPlus: Zoom(1.25f); break;
                case KeyCode.Minus:
                case KeyCode.KeypadMinus: Zoom(.8f); break;
                case KeyCode.Delete:
                case KeyCode.Backspace:
                    if (!Editable || !_selected.HasValue) return false;
                    Delete();
                    break;
                case KeyCode.Escape: Choose(null); break;
                default: return false;
            }
            return true;
        }

        private Button AddTool(string text, string tooltip, Action onClick)
        {
            Button button = new(onClick) { text = text, tooltip = tooltip };
            button.AddToClassList("se-button");
            _tools.Add(button);
            return button;
        }

        private void ShowSpeeds()
        {
            GenericMenu menu = new();
            foreach (float speed in new[] { .25f, .5f, .75f, 1f, 1.5f, 2f })
                menu.AddItem(new GUIContent($"{speed}×"), Speed == speed, () =>
                {
                    Speed = speed;
                    _tools.Q<Button>("speed").text = $"{speed}×";
                });
            menu.ShowAsContext();
        }

        private void SetTrim(bool trim)
        {
            _trimming = trim;
            _trim.text = trim ? "自动修剪" : "允许重叠";
            _trim.EnableInClassList("se-on", trim);
        }

        private void ToggleSnap()
        {
            _snapping = !_snapping;
            _snap.EnableInClassList("se-on", _snapping);
        }

        private void Zoom(float factor)
        {
            float width = _ruler.layout.width;
            _ruler.Zoom(factor, Mathf.Clamp(_ruler.X(_tick), 0, width));
        }

        private void Seek(long tick)
        {
            tick = Math.Clamp(tick, 0, _action.durationTicks);
            Scrubbed?.Invoke(tick);
            _ruler.Reveal(tick);
        }

        private IEnumerable<long> Boundaries(ActionEffectTimelineClip? except = null)
        {
            yield return 0;
            yield return _action.durationTicks;
            foreach (ActionEffectTimelineTrack row in _rows)
                foreach (long tick in row.Boundaries(except))
                    yield return tick;
        }

        private void Choose(ActionEffectTimelineClip? clip)
        {
            Select(clip, false);
            ClipSelected?.Invoke(_selected);
        }

        private void Changed(ActionEffectTimelineClip? clip)
        {
            if (clip.HasValue && !clip.Value.IsValid(_action)) return;
            BindAction(_action, false);
            Edited?.Invoke();
            Select(clip, true);
            ClipSelected?.Invoke(_selected);
            Focus();
        }

        private void AddToTrack(ActionEffectTimelineTrack row)
        {
            if (!Editable) return;
            if (row.EffectType == typeof(AttackWarningEffect))
            {
                GenericMenu menu = new();
                foreach (Type type in _effectTypes.Where(t => typeof(AttackWarningEffect).IsAssignableFrom(t)))
                    menu.AddItem(new GUIContent(ActionClipUtils.EffectName(type)), false,
                        () => Changed(ActionClipUtils.AddEffect(_action, type, _tick, _trimming)));
                menu.ShowAsContext();
                return;
            }
            Changed(row.EffectType != null ? ActionClipUtils.AddEffect(_action, row.EffectType, _tick, _trimming)
                : ActionClipUtils.AddRule(_action, row.Reason, _tick, _trimming));
        }

        private void Split() => Changed(ActionClipUtils.Split(_action, _selected.Value, _tick));

        private void Duplicate() => Changed(ActionClipUtils.Duplicate(_action, _selected.Value, _tick, _trimming));

        private void Delete()
        {
            ActionClipUtils.Delete(_action, _selected.Value);
            Changed(null);
        }

        private void Commit(ActionEffectTimelineClip clip, long start, long end, bool move)
        {
            ActionClipUtils.SetRange(_action, clip, start, end, _trimming, move);
            Changed(clip);
        }

        private void ShowMenu(long tick, ActionEffectTimelineClip? clip)
        {
            GenericMenu menu = new();
            if (clip.HasValue)
            {
                menu.AddItem(new GUIContent("定位到片段开头"), false, () => Seek(clip.Value.Start(_action)));
                menu.AddItem(new GUIContent("复制到播放头    Ctrl+D"), false, Duplicate);
                if (_split.enabledSelf) menu.AddItem(new GUIContent("在播放头分割    Ctrl+K"), false, Split);
                else menu.AddDisabledItem(new GUIContent("在播放头分割    Ctrl+K"));
                if (clip.Value.IsEffect)
                {
                    ActionEffect effect = _action.effects[clip.Value.EffectIndex];
                    menu.AddItem(new GUIContent(effect.isActive ? "停用效果" : "启用效果"), false, () =>
                    {
                        Undo.RegisterCompleteObjectUndo(_action, "启用或停用效果");
                        effect.isActive = !effect.isActive;
                        EditorUtility.SetDirty(_action);
                        Changed(clip);
                    });
                }
                menu.AddItem(new GUIContent("删除片段    Delete"), false, Delete);
                menu.AddSeparator("");
            }
            foreach (Type type in _effectTypes)
                menu.AddItem(new GUIContent($"添加效果/{ActionClipUtils.MenuName(type)}"), false,
                    () => Changed(ActionClipUtils.AddEffect(_action, type, tick, _trimming)));
            foreach (ActionInterruptReason reason in Enum.GetValues(typeof(ActionInterruptReason)))
                menu.AddItem(new GUIContent($"中断窗口/{reason}"), false,
                    () => Changed(ActionClipUtils.AddRule(_action, reason, tick, _trimming)));
            menu.ShowAsContext();
        }

        private void OnWheel(WheelEvent evt)
        {
            if (_drag != DragMode.None) evt.StopPropagation();
            else if (evt.ctrlKey || evt.commandKey || evt.shiftKey || _ruler.worldBound.Contains(evt.mousePosition))
            {
                if (evt.shiftKey) _ruler.Pan(evt.delta.y * 28);
                else _ruler.Zoom(Mathf.Exp(-evt.delta.y * .08f), Mathf.Max(0, evt.mousePosition.x - _ruler.worldBound.x));
                evt.StopPropagation();
            }
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (!_action || _drag != DragMode.None || evt.position.x < _ruler.worldBound.x ||
                evt.position.x > _ruler.worldBound.xMax) return;
            VisualElement target = (VisualElement)evt.target;
            ActionEffectTimelineClip? clip = target.userData as ActionEffectTimelineClip?;
            float x = evt.position.x - _ruler.worldBound.x;
            Focus();
            if (evt.button == 1)
            {
                if (clip.HasValue) Choose(clip);
                if (Editable) ShowMenu(Math.Clamp(_ruler.Tick(x), 0, _action.durationTicks), clip);
                evt.StopPropagation();
                return;
            }
            if (evt.button == 2) _drag = DragMode.Pan;
            else if (evt.button != 0) return;
            else if (clip.HasValue)
            {
                Choose(clip);
                if (evt.clickCount == 2) Seek(clip.Value.Start(_action));
                if (!Editable || _action.durationTicks == 0) return;
                Scrubbed?.Invoke(_tick);
                _drag = HitMode(target, evt.position.x);
                _dragLabel = (Label)target;
                _edges = Boundaries(clip).Append(_tick).ToArray();
            }
            else
            {
                _drag = DragMode.Scrub;
                Seek(_ruler.Tick(x));
            }
            _moved = false;
            _startX = _previousX = evt.position.x;
            _surface.CapturePointer(evt.pointerId);
            evt.StopPropagation();
        }

        private DragMode HitMode(VisualElement target, float x)
        {
            ActionEffectTimelineClip clip = (ActionEffectTimelineClip)target.userData;
            if (clip.IsEffect && _action.effects[clip.EffectIndex].IsInstant) return DragMode.Move;
            Rect rect = target.worldBound;
            float grip = Mathf.Min(7, rect.width * .25f);
            if (x - rect.x < grip) return DragMode.Left;
            if (rect.xMax - x < grip) return DragMode.Right;
            return DragMode.Move;
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            float x = evt.position.x;
            if (_drag == DragMode.None)
            {
                if (evt.target is Label { userData: ActionEffectTimelineClip } label)
                {
                    bool edge = HitMode(label, x) != DragMode.Move;
                    label.EnableInClassList("se-resize", edge);
                }
                return;
            }
            if (!_surface.HasPointerCapture(evt.pointerId)) return;
            evt.StopPropagation();
            if (_drag == DragMode.Pan)
            {
                _ruler.Pan(_previousX - x);
                _previousX = x;
                return;
            }
            if (_drag == DragMode.Scrub)
            {
                Seek(_ruler.Tick(x - _ruler.worldBound.x));
                return;
            }

            if (!_moved && Mathf.Abs(x - _startX) < 2f) return;
            _moved = true;
            _surface.AddToClassList("se-dragging");
            ActionEffectTimelineClip clip = _selected.Value;
            _start = clip.Start(_action);
            _end = clip.End(_action);
            long length = _end - _start;
            long delta = (long)Math.Round((x - _startX) / _ruler.Scale);
            if (_drag == DragMode.Move)
            {
                _start = ClampStart(_start + delta, length);
                _end = _start + length;
            }
            else if (_drag == DragMode.Left) _start = Math.Clamp(_start + delta, 0, Math.Max(0, _end - 1));
            else _end = Math.Max(_start + 1, Math.Min(_action.durationTicks, _end + delta));

            long? guide = _snapping && !evt.altKey ? Snap() : null;
            long start = _start;
            long end = _end;
            _allowDrop = ActionClipUtils.TryFit(_action, clip, ref start, ref end, _trimming);
            _ruler.Guide(_allowDrop ? guide : null);
            ActionEffectTimelineTrack.PositionClip(_dragLabel, start, end, _ruler.Scale, _ruler.Offset);
            _dragLabel.EnableInClassList("se-rejected", !_allowDrop);
            string trim = start != _start || end != _end ? "自动修剪   " : string.Empty;
            _dragLabel.text = _allowDrop ? $"[{start}, {end})" : "无空位";
            StatusChanged?.Invoke(_allowDrop ? $"{trim}[{start}, {end})     {end - start} Tick      Esc 取消" :
                "没有可容纳片段的空档，松开将保留原区间");
        }

        private long ClampStart(long start, long length)
        {
            return Math.Clamp(start, 0, Math.Max(0, _action.durationTicks - length));
        }

        private long? Snap()
        {
            float best = 7f;
            long shift = 0;
            long? guide = null;
            foreach (long edge in _edges)
            {
                if (_drag != DragMode.Right) Check(edge, _start);
                if (_drag != DragMode.Left) Check(edge, _end);
            }
            if (_drag != DragMode.Right) _start += shift;
            if (_drag != DragMode.Left) _end += shift;
            return guide;

            void Check(long edge, long from)
            {
                long delta = edge - from;
                float distance = Math.Abs(delta) * _ruler.Scale;
                if (distance >= best) return;
                long start = _drag == DragMode.Right ? _start : _start + delta;
                long end = _drag == DragMode.Left ? _end : _end + delta;
                if (start < 0 || start >= end || end > _action.durationTicks) return;
                best = distance;
                shift = delta;
                guide = edge;
            }
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (_drag == DragMode.None || !_surface.HasPointerCapture(evt.pointerId)) return;
            bool edit = _dragLabel != null && _moved;
            bool move = _drag == DragMode.Move;
            EndDrag();
            if (edit && _allowDrop) Commit(_selected.Value, _start, _end, move);
            else if (edit) BindAction(_action, false);
            evt.StopPropagation();
        }

        private void CancelDrag()
        {
            bool reset = _dragLabel != null && _moved;
            EndDrag();
            if (reset) BindAction(_action, false);
        }

        private void EndDrag()
        {
            _drag = DragMode.None;
            _surface.RemoveFromClassList("se-dragging");
            _dragLabel = null;
            _ruler.Guide(null);
            if (_surface.HasPointerCapture(PointerId.mousePointerId)) _surface.ReleasePointer(PointerId.mousePointerId);
        }
    }
}
