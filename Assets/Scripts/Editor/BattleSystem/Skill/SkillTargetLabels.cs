using System.Collections.Generic;
using GamePlay.BattleSystem;
using UnityEngine;
using UnityEngine.UI;

namespace Editor
{
    /// <summary>
    /// 仅在测试场景中显示与记录一致的靶子编号，突出实际锁定目标
    /// </summary>
    internal sealed class SkillTargetLabels
    {
        private readonly Canvas _canvas;
        private readonly List<Text> _labels = new();
        private readonly Font _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        internal SkillTargetLabels()
        {
            _canvas = new GameObject("靶子编号", typeof(Canvas)).GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 1;
            CanvasScaler scaler = _canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;
        }

        internal void Draw(Camera camera, IReadOnlyList<SimulationPlayer> targets, EntityCharacter locked)
        {
            int count = targets.Count > 1 ? targets.Count : 0;
            while (_labels.Count < count) AddLabel();
            for (int i = 0; i < _labels.Count; i++)
            {
                Text label = _labels[i];
                bool visible = i < count;
                if (label.enabled != visible) label.enabled = visible;
                if (!visible) continue;
                PlayerCharacter actor = targets[i].Character;
                Vector3 head = actor.transform.position + Vector3.up * actor.config.movementConfig.height;
                Vector3 screen = camera.WorldToScreenPoint(head);
                label.rectTransform.position = new Vector3(screen.x, screen.y + 14 * _canvas.scaleFactor, 0);
                label.color = actor == locked ? new Color(1, 0.77f, 0.17f) : Color.white;
            }
        }

        internal void Dispose()
        {
            if (_canvas) Object.Destroy(_canvas.gameObject);
        }

        private void AddLabel()
        {
            Text label = new GameObject("编号", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(_canvas.transform, false);
            label.rectTransform.sizeDelta = new Vector2(60, 38);
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            label.font = _font;
            label.fontSize = 23;
            label.fontStyle = FontStyle.Bold;
            label.text = (_labels.Count + 1).ToString();
            Outline outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.07f, 0.1f, 0.95f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            _labels.Add(label);
        }
    }
}