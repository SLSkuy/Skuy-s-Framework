using System;
using System.Collections.Generic;
using System.Linq;
using GamePlay.BattleSystem;
using GamePlay.BattleSystem.ActionEffects;
using UnityEditor;
using UnityEngine;
using Utils.DataStruct;

namespace Editor
{
    /// <summary>
    /// 技能片段的显示和编辑，合轨只影响视图，执行顺序始终由配置数组决定
    /// </summary>
    internal static class ActionClipUtils
    {
        public static string VfxPath(string name) => $"Assets/Prefabs/VFX/{name}.prefab";

        public static Type TrackType(ActionEffect effect) =>
            effect is AttackWarningEffect ? typeof(AttackWarningEffect) : effect?.GetType();

        public static string MenuName(Type type) => typeof(AttackWarningEffect).IsAssignableFrom(type)
            ? "技能预警/" + (type == typeof(CircleWarningEffect) ? "圆形" : "矩形")
            : EffectName(type);

        public static string EffectName(Type type)
        {
            if (type == typeof(PlayVfxEffect)) return "播放特效";
            if (type == typeof(AttackWarningEffect)) return "技能预警";
            if (type == typeof(CircleWarningEffect)) return "技能预警 · 圆形";
            if (type == typeof(RectangleWarningEffect)) return "技能预警 · 矩形";
            if (type == typeof(AnimationEffect)) return "动画";
            if (type == typeof(MoveEffect)) return "移动";
            if (type == typeof(VerticalVelocityEffect)) return "垂直瞬时速度";
            if (type == typeof(HitBoxEffect)) return "盒形判定";
            if (type == typeof(SectorAttackEffect)) return "扇形范围攻击";
            if (type == typeof(WeaponCapsuleEffect)) return "武器胶囊判定";
            if (type == typeof(WeaponAnchorSweepEffect)) return "武器挂点扫掠";
            if (type == typeof(AttackAdsorptionEffect)) return "攻击吸附";
            return type?.Name ?? "缺失效果";
        }

        public static string Describe(ActionEffect effect) => effect switch
        {
            PlayVfxEffect vfx => string.IsNullOrEmpty(vfx.VFXResLocation) ? "未指定特效" : vfx.VFXResLocation,
            AnimationEffect animation => animation.clip ? animation.clip.name : "未指定动画",
            MoveEffect move => $"移动 {move.speed:0.##} m/s",
            VerticalVelocityEffect velocity => $"垂直 {velocity.Speed:0.##} m/s",
            HitBoxEffect box => $"{box.hitBoxSize.x:0.##} × {box.hitBoxSize.y:0.##} × {box.hitBoxSize.z:0.##} m",
            SectorAttackEffect sector => $"{sector.angle:0.#}° · 半径 {sector.radius:0.##} m",
            WeaponCapsuleEffect capsule => $"半径 {capsule.weaponRadius:0.##} m · {capsule.hitRate} 次",
            WeaponAnchorSweepEffect sweep => $"{sweep.samplePoints.Length} 个采样点",
            CircleWarningEffect circle => $"圆形预警 · 半径 {circle.radius:0.##} m",
            RectangleWarningEffect rectangle => $"矩形预警 · {rectangle.width:0.##} × {rectangle.length:0.##} m",
            _ => EffectName(effect?.GetType())
        };

        public static Color ColorFor(Type type)
        {
            if (type == null) return new Color32(250, 190, 96, 255);
            if (type == typeof(AnimationEffect)) return new Color32(109, 177, 255, 255);
            if (type == typeof(MoveEffect)) return new Color32(71, 212, 179, 255);
            if (type == typeof(VerticalVelocityEffect)) return new Color32(164, 222, 124, 255);
            if (type == typeof(HitBoxEffect)) return new Color32(255, 127, 139, 255);
            if (type == typeof(SectorAttackEffect)) return new Color32(255, 150, 113, 255);
            if (type == typeof(WeaponCapsuleEffect)) return new Color32(245, 135, 206, 255);
            if (type == typeof(WeaponAnchorSweepEffect)) return new Color32(201, 151, 255, 255);
            if (type == typeof(AttackAdsorptionEffect)) return new Color32(100, 211, 235, 255);
            return new Color32(181, 193, 216, 255);
        }

        public static ActionEffectTimelineClip AddEffect(ActionConfig action, Type type, long tick, bool trim)
        {
            ActionEffect effect = (ActionEffect)Activator.CreateInstance(type);
            effect.isActive = true;
            switch (effect)
            {
                case HitBoxEffect box:
                    box.hitBoxPivot = new Vector3(0f, 1f, 1f);
                    box.hitBoxSize = Vector3.one;
                    break;
                case WeaponCapsuleEffect capsule:
                    capsule.weaponHeight = 1f;
                    capsule.weaponRadius = 0.1f;
                    break;
                case WeaponAnchorSweepEffect sweep:
                    sweep.samplePoints = new[] { Vector3.zero, Vector3.forward };
                    break;
            }

            long end = effect.IsInstant || effect is HitBoxEffect or SectorAttackEffect or WeaponCapsuleEffect
                ? tick + 1 : action.durationTicks;
            return Insert(action, effect, default, -1, tick, end, trim, "添加效果");
        }

        public static ActionEffectTimelineClip AddRule(ActionConfig action, ActionInterruptReason reason, long tick, bool trim)
        {
            return Insert(action, null, reason, -1, tick, action.durationTicks, trim, "添加中断窗口");
        }

        public static ActionEffectTimelineClip AddInterval(ActionConfig action, int ruleIndex, long tick, bool trim)
        {
            return Insert(action, null, action.interruptRules[ruleIndex].reason, ruleIndex,
                tick, action.durationTicks, trim, "添加中断区间");
        }

        public static ActionEffectTimelineClip Duplicate(ActionConfig action, ActionEffectTimelineClip clip, long tick, bool trim)
        {
            long length = clip.End(action) - clip.Start(action);
            ActionEffect copy = clip.IsEffect ? Clone(action.effects[clip.EffectIndex]) : null;
            ActionInterruptReason reason = clip.IsEffect ? default : action.interruptRules[clip.RuleIndex].reason;
            return Insert(action, copy, reason, clip.RuleIndex, tick, tick + length, trim, "复制片段");
        }

        public static ActionEffectTimelineClip Split(ActionConfig action, ActionEffectTimelineClip clip, long tick)
        {
            long start = clip.Start(action);
            long end = clip.End(action);
            if (tick <= start || tick >= end || end > action.durationTicks)
                return Notify("请将播放头移到有效片段内部再分割");

            ActionEffect copy = clip.IsEffect ? Clone(action.effects[clip.EffectIndex]) : null;
            Undo.RegisterCompleteObjectUndo(action, "分割片段");
            WriteRange(action, clip, start, tick, 0);
            ActionEffectTimelineClip right = Append(action, copy, clip.RuleIndex);
            WriteRange(action, right, tick, end, tick - start);
            EditorUtility.SetDirty(action);
            return right;
        }

        public static void Delete(ActionConfig action, ActionEffectTimelineClip clip)
        {
            Undo.RegisterCompleteObjectUndo(action, "删除片段");
            if (clip.IsEffect)
            {
                ArrayUtility.RemoveAt(ref action.effects, clip.EffectIndex);
            }
            else
            {
                ActionInterruptRule rule = action.interruptRules[clip.RuleIndex];
                if (rule.intervals.Length == 1) ArrayUtility.RemoveAt(ref action.interruptRules, clip.RuleIndex);
                else ArrayUtility.RemoveAt(ref rule.intervals, clip.IntervalIndex);
            }
            EditorUtility.SetDirty(action);
        }

        /// <summary>
        /// 移动时保留采样起点，左裁时同步改变动画和根运动的采样偏移
        /// </summary>
        public static void SetRange(ActionConfig action, ActionEffectTimelineClip clip, long start, long end, bool trim, bool move)
        {
            long sampleStart = move ? start : clip.Start(action);
            if (!TryFit(action, clip, ref start, ref end, trim))
            {
                NotifyNoSpace(action);
                return;
            }

            if (start == clip.Start(action) && end == clip.End(action)) return;
            Undo.RegisterCompleteObjectUndo(action, move ? "移动片段" : "修剪片段");
            WriteRange(action, clip, start, end, start - sampleStart);
            EditorUtility.SetDirty(action);
        }

        /// <summary>
        /// 预览目标区间，仅裁切正在编辑的片段，保留轨道上其他片段的原始数据
        /// </summary>
        public static bool TryFit(ActionConfig action, ActionEffectTimelineClip clip, ref long start, ref long end, bool trim)
        {
            ActionEffect effect = clip.IsEffect ? action.effects[clip.EffectIndex] : null;
            ActionInterruptReason reason = clip.IsEffect ? default : action.interruptRules[clip.RuleIndex].reason;
            return TryFit(action, effect, reason, ref start, ref end, trim, clip);
        }

        private static bool TryFit(ActionConfig action, ActionEffect effect, ActionInterruptReason reason,
            ref long start, ref long end, bool trim, ActionEffectTimelineClip? source = null)
        {
            if (effect?.IsInstant == true) end = start + 1;
            start = Math.Max(0, start);
            end = Math.Min(action.durationTicks, end);
            if (start >= end) return false;
            if (!trim) return true;

            // 拉动左侧手柄时保留尾部，否则优先保留请求区间内最靠前的连续空隙。
            bool keepEnd = source.HasValue && end == source.Value.End(action) && start != source.Value.Start(action);
            long cursor = start;
            long fitStart = 0;
            long fitEnd = 0;
            foreach (ActionEffectTimelineClip other in TrackClips(action, TrackType(effect), reason).OrderBy(c => c.Start(action)))
            {
                if (other == source) continue;
                long left = other.Start(action);
                long right = other.End(action);
                if (left >= end) break;
                if (right <= cursor || right <= left) continue;
                if (cursor < left)
                {
                    fitStart = cursor;
                    fitEnd = left;
                    if (!keepEnd) break;
                }

                cursor = right;
                if (cursor >= end) break;
            }

            if (cursor < end && (keepEnd || fitStart == fitEnd))
            {
                fitStart = cursor;
                fitEnd = end;
            }
            if (fitStart == fitEnd) return false;
            start = fitStart;
            end = fitEnd;
            return true;
        }

        private static IEnumerable<ActionEffectTimelineClip> TrackClips(ActionConfig action, Type type, ActionInterruptReason reason)
        {
            if (type != null)
            {
                for (int i = 0; i < action.effects.Length; i++)
                    if (TrackType(action.effects[i]) == type) yield return new ActionEffectTimelineClip(i);
                yield break;
            }

            for (int i = 0; i < action.interruptRules.Length; i++)
            {
                ActionInterruptRule rule = action.interruptRules[i];
                if (rule.reason != reason) continue;
                for (int j = 0; j < rule.intervals.Length; j++)
                    yield return new ActionEffectTimelineClip(-1, i, j);
            }
        }

        private static ActionEffectTimelineClip Insert(ActionConfig action, ActionEffect effect, ActionInterruptReason reason,
            int ruleIndex, long start, long end, bool trim, string undoName)
        {
            long originalStart = start;
            if (!TryFit(action, effect, reason, ref start, ref end, trim)) return NotifyNoSpace(action);

            Undo.RegisterCompleteObjectUndo(action, undoName);
            if (effect == null && ruleIndex < 0)
            {
                ruleIndex = action.interruptRules.Length;
                ArrayUtility.Add(ref action.interruptRules, new ActionInterruptRule { reason = reason });
            }
            ActionEffectTimelineClip clip = Append(action, effect, ruleIndex);
            WriteRange(action, clip, start, end, start - originalStart);
            EditorUtility.SetDirty(action);
            return clip;
        }

        private static ActionEffectTimelineClip Append(ActionConfig action, ActionEffect effect, int ruleIndex)
        {
            if (effect == null)
            {
                ActionInterruptRule rule = action.interruptRules[ruleIndex];
                ArrayUtility.Add(ref rule.intervals, default);
                return new ActionEffectTimelineClip(-1, ruleIndex, rule.intervals.Length - 1);
            }

            // 烘焙窗口和资源本地化按效果 ID 定位动画，复制和分割均需分配新 ID。
            HashSet<uint> ids = action.effects.Where(item => item != null).Select(item => item.effectId).ToHashSet();
            uint id = ids.Count == 0 ? 1 : unchecked(ids.Max() + 1);
            while (id == 0 || ids.Contains(id)) id++;
            effect.effectId = id;
            ArrayUtility.Add(ref action.effects, effect);
            return new ActionEffectTimelineClip(action.effects.Length - 1);
        }

        private static void WriteRange(ActionConfig action, ActionEffectTimelineClip clip, long start, long end, long sampleDelta)
        {
            IntervalUInt interval = new((uint)start, (uint)end);
            interval.SetBounds(true, false);
            if (clip.IsEffect)
            {
                ActionEffect effect = action.effects[clip.EffectIndex];
                effect.effectInterval = interval;
                if (effect is AnimationEffect animation)
                    animation.sampleOffset = (uint)Math.Clamp(animation.sampleOffset + sampleDelta, 0, uint.MaxValue);
            }
            else action.interruptRules[clip.RuleIndex].intervals[clip.IntervalIndex] = interval;
        }

        private static ActionEffect Clone(ActionEffect effect)
        {
            // 按实际类型深拷贝托管字段（如扫掠采样点），保留动画和烘焙资源引用。
            return (ActionEffect)JsonUtility.FromJson(JsonUtility.ToJson(effect), effect.GetType());
        }

        private static ActionEffectTimelineClip NotifyNoSpace(ActionConfig action)
        {
            return Notify(action.durationTicks == 0 ? "请先设置动作时长" : "目标区间无可用 Tick，请移动到空白处或允许重叠");
        }

        private static ActionEffectTimelineClip Notify(string message)
        {
            EditorWindow.focusedWindow?.ShowNotification(new GUIContent(message));
            return new ActionEffectTimelineClip(-1);
        }
    }
}
