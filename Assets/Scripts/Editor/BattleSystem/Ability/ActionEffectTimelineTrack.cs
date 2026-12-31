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
    /// 同类片段共用一个轨道，按起点排列显示层，不改变配置中的执行顺序
    /// </summary>
    internal sealed class ActionEffectTimelineTrack : VisualElement
    {
        private const int LINE_HEIGHT = 34;
        private sealed class Item
        {
            public Label bar;
            public Label caption;
            public string id;
            public long nextStart = long.MaxValue;
        }

        private readonly Dictionary<ActionEffectTimelineClip, Item> _items = new();
        private readonly ActionConfig _action;

        #region 属性
        public Type EffectType { get; }
        public ActionInterruptReason Reason { get; }
        public int LaneCount { get; }
        #endregion

        public ActionEffectTimelineTrack(ActionConfig action, IEnumerable<ActionEffectTimelineClip> clips,
            Action<ActionEffectTimelineTrack> add)
        {
            _action = action;
            ActionEffectTimelineClip first = clips.First();
            if (first.IsEffect) EffectType = ActionClipUtils.TrackType(action.effects[first.EffectIndex]);
            else Reason = action.interruptRules[first.RuleIndex].reason;
            Color color = ActionClipUtils.ColorFor(EffectType);
            string title = EffectType != null ? ActionClipUtils.EffectName(EffectType) : $"中断 · {Reason}";
            AddToClassList("se-track");
            VisualElement header = new VisualElement();
            header.AddToClassList("se-track-header");
            header.style.borderLeftColor = color;
            Label nameLabel = new Label(title) { tooltip = title };
            nameLabel.AddToClassList("se-ellipsis");
            header.Add(nameLabel);
            Add(header);
            VisualElement body = new VisualElement();
            body.AddToClassList("se-lanes");
            Add(body);

            List<long> ends = new();
            List<Item> previous = new();
            foreach (ActionEffectTimelineClip clip in clips.OrderBy(item => item.Start(action)))
            {
                long start = clip.Start(action);
                long end = clip.End(action);
                int lane = ends.FindIndex(tick => tick <= start);
                if (lane < 0)
                {
                    lane = ends.Count;
                    ends.Add(end);
                    previous.Add(null);
                }
                else
                {
                    ends[lane] = end;
                    previous[lane].nextStart = start;
                }

                ActionEffect effect = clip.IsEffect ? action.effects[clip.EffectIndex] : null;
                string id = effect != null ? $"#{effect.effectId}" : $"#{clip.RuleIndex + 1}.{clip.IntervalIndex + 1}";
                string summary = effect != null ? ActionClipUtils.Describe(effect) : Reason.ToString();
                string timing = effect?.IsInstant == true ? $"瞬时  {start}" : $"{start} – {end}  ·  {end - start} T";
                bool invalid = start >= end || end > action.durationTicks;
                bool disabled = effect is { isActive: false };
                string status = invalid ? "越界  " : disabled ? "停用  " : "";
                Label label = new Label
                {
                    userData = clip,
                    tooltip = $"{status}{title}  {id}    {summary}\n{timing}\n拖动移动，拖两端修剪，双击定位起点，右键编辑"
                };
                label.AddToClassList("se-clip");
                label.style.top = 5 + lane * LINE_HEIGHT;
                label.style.backgroundColor = Color.Lerp(new Color32(36, 36, 36, 255), color, disabled ? .13f : .36f);
                label.style.borderTopColor = invalid ? (Color)new Color32(255, 96, 98, 255) : color;
                label.EnableInClassList("se-inactive", disabled);
                body.Add(label);
                Label caption = new($"{status}{summary}   |   {timing}") { pickingMode = PickingMode.Ignore };
                caption.AddToClassList("se-caption");
                caption.style.top = label.style.top;
                caption.style.color = EditorGUIUtility.isProSkin ? color : Color.Lerp(color, Color.black, .55f);
                body.Add(caption);
                Item item = new() { bar = label, caption = caption, id = id };
                previous[lane] = item;
                _items.Add(clip, item);
            }
            LaneCount = ends.Count;
            style.height = 8 + LaneCount * LINE_HEIGHT;
            if (_items.Count > 1)
            {
                Label count = new Label(_items.Count.ToString());
                count.style.color = EditorGUIUtility.isProSkin ? color : Color.Lerp(color, Color.black, .55f);
                header.Add(count);
            }
            Button plus = new Button(() => add(this)) { text = "+", tooltip = $"在播放头添加「{title}」" };
            plus.AddToClassList("se-add-track");
            header.Add(plus);
        }

        public void PositionClips(float scale, float offset)
        {
            foreach (KeyValuePair<ActionEffectTimelineClip, Item> pair in _items)
            {
                Item item = pair.Value;
                long start = pair.Key.Start(_action);
                long end = pair.Key.End(_action);
                PositionClip(item.bar, start, end, scale, offset);
                float width = item.bar.style.width.value.value;
                float space = Mathf.Min(330, (item.nextStart - end) * scale - 10);
                bool small = width < 145 && space > 60;
                item.bar.EnableInClassList("se-short", small);
                item.bar.text = width < 21 ? "" : small ? item.id : $"{item.id}   ·   {item.caption.text}";
                item.caption.style.display = small ? DisplayStyle.Flex : DisplayStyle.None;
                item.caption.style.left = start * scale - offset + width + 6;
                item.caption.style.width = Mathf.Max(0, space);
            }
        }

        public static void PositionClip(Label label, long start, long end, float scale, float offset)
        {
            label.style.left = start * scale - offset;
            label.style.width = Mathf.Max(10, (end - start) * scale - 1);
        }

        public void Highlight(ActionEffectTimelineClip? selected)
        {
            bool active = false;
            foreach (KeyValuePair<ActionEffectTimelineClip, Item> item in _items)
            {
                bool match = selected.HasValue && item.Key.Equals(selected.Value);
                item.Value.bar.EnableInClassList("se-clip-selected", match);
                if (!match) continue;
                item.Value.bar.BringToFront();
                active = true;
            }
            EnableInClassList("se-track-selected", active);
        }

        public Label FindClip(ActionEffectTimelineClip clip)
        {
            return _items.GetValueOrDefault(clip)?.bar;
        }

        public IEnumerable<long> Boundaries(ActionEffectTimelineClip? except)
        {
            foreach (ActionEffectTimelineClip clip in _items.Keys)
            {
                if (except.HasValue && clip.Equals(except.Value)) continue;
                yield return clip.Start(_action);
                yield return clip.End(_action);
            }
        }
    }
}
