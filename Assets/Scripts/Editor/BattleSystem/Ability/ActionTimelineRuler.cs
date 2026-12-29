using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Editor
{
    /// <summary>
    /// 标尺和轨道共享同一套 Tick 到像素的转换，缩放时固定鼠标指向的时间
    /// </summary>
    internal sealed class ActionTimelineRuler : VisualElement
    {
        private const float PADDING = 14;
        private const float RULER_HEIGHT = 30;
        private readonly VisualElement _grid;
        private readonly VisualElement _head;
        private readonly VisualElement _guide;
        private long _length = 1;
        private float _zoom = 1;
        private float _time;
        private long _step;

        #region 属性
        public float Scale => (Width - PADDING * 2) / _length * _zoom;
        public float ZoomFactor => _zoom;
        public float MaxZoom => Mathf.Max(1, 80f * _length / (Width - PADDING * 2));
        public float Offset { get; private set; } = -PADDING;
        private float Width => float.IsNaN(layout.width) ? 100 : Mathf.Max(100, layout.width);
        #endregion

        #region 事件
        public event Action ViewChanged;
        #endregion

        public ActionTimelineRuler(VisualElement surface)
        {
            AddToClassList("se-ruler");
            _grid = new VisualElement { pickingMode = PickingMode.Ignore };
            _grid.AddToClassList("se-grid");
            _grid.generateVisualContent += DrawGrid;
            surface.Insert(0, _grid);
            _head = new VisualElement { pickingMode = PickingMode.Ignore };
            _head.AddToClassList("se-head");
            _head.generateVisualContent += DrawHead;
            surface.Add(_head);
            _guide = new VisualElement { pickingMode = PickingMode.Ignore };
            _guide.AddToClassList("se-guide");
            surface.Add(_guide);
            RegisterCallback<GeometryChangedEvent>(_ => Pan(0));
        }

        public void SetLength(long length, bool fit)
        {
            _length = Math.Max(1, length);
            if (fit) Fit();
            else Pan(0);
        }

        public void Fit()
        {
            _zoom = 1;
            Pan(-Offset - PADDING);
        }

        public float X(float tick) => tick * Scale - Offset;

        public long Tick(float x) => (long)Math.Round((x + Offset) / Scale);

        public void Zoom(float factor, float anchor)
        {
            float tick = (anchor + Offset) / Scale;
            _zoom = Mathf.Clamp(_zoom * factor, 1, MaxZoom);
            Pan(tick * Scale - anchor - Offset);
        }

        public void Pan(float delta)
        {
            _zoom = Mathf.Min(_zoom, MaxZoom);
            Offset = Mathf.Clamp(Offset + delta, -PADDING, Mathf.Max(-PADDING, Scale * _length + PADDING - Width));
            // 主刻度间距保持约一个标签宽，放大后精确显示到单 Tick。
            _step = 1;
            while (_step * Scale < 54)
            {
                if (_step * 2 * Scale >= 54) { _step *= 2; break; }
                if (_step * 5 * Scale >= 54) { _step *= 5; break; }
                _step *= 10;
            }
            long start = Math.Max(0, Tick(0) / _step * _step);
            int used = 0;
            for (long tick = start; tick <= _length && X(tick) < Width; tick += _step)
            {
                if (childCount == used) Add(new Label { pickingMode = PickingMode.Ignore });
                Label label = (Label)this[used++];
                label.text = tick.ToString();
                label.style.left = X(tick) - 25;
            }
            while (childCount > used) RemoveAt(childCount - 1);
            _grid.MarkDirtyRepaint();
            SetTime(_time);
            ViewChanged?.Invoke();
        }

        public void Reveal(float tick)
        {
            float x = X(tick);
            if (x < 0 || x > Width - 4) Pan(x - Width / 3);
        }

        public void SetTime(float time)
        {
            _time = time;
            float x = X(time);
            _head.style.display = x < 0 || x > Width ? DisplayStyle.None : DisplayStyle.Flex;
            _head.style.left = layout.x + x - 6;
        }

        public void Guide(long? tick)
        {
            _guide.style.display = tick.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            if (tick.HasValue) _guide.style.left = layout.x + X(tick.Value);
        }

        private void DrawGrid(MeshGenerationContext context)
        {
            if (_step == 0) return;
            Painter2D painter = context.painter2D;
            painter.lineWidth = 1;
            Color line = EditorGUIUtility.isProSkin ? new Color32(60, 60, 60, 255) : new Color32(164, 164, 164, 255);
            Color mark = EditorGUIUtility.isProSkin ? new Color32(106, 106, 106, 255) : new Color32(100, 100, 100, 255);
            long minor = _step % 5 == 0 ? _step / 5 : Math.Max(1, _step / 2);
            for (long tick = Math.Max(0, Tick(0) / minor * minor); tick <= _length && X(tick) < Width; tick += minor)
            {
                float x = Mathf.Round(X(tick)) + 0.5f;
                bool major = tick % _step == 0;
                painter.strokeColor = major ? line : mark;
                painter.BeginPath();
                painter.MoveTo(new Vector2(x, RULER_HEIGHT - (major ? 10 : 5)));
                painter.LineTo(new Vector2(x, major ? _grid.layout.height : RULER_HEIGHT));
                painter.Stroke();
            }
        }

        private static void DrawHead(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            painter.fillColor = painter.strokeColor = EditorGUIUtility.isProSkin
                ? new Color32(91, 164, 229, 255) : new Color32(22, 93, 167, 255);
            painter.BeginPath();
            painter.MoveTo(new Vector2(0, 17));
            painter.LineTo(new Vector2(12, 17));
            painter.LineTo(new Vector2(12, 24));
            painter.LineTo(new Vector2(6, 30));
            painter.LineTo(new Vector2(0, 24));
            painter.ClosePath();
            painter.Fill();
            painter.lineWidth = 1.6f;
            painter.BeginPath();
            painter.MoveTo(new Vector2(6, 26));
            painter.LineTo(new Vector2(6, context.visualElement.layout.height));
            painter.Stroke();
        }
    }
}
