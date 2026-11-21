using Godot;
using System.Collections.Generic;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// P11-2 HUD 按需显示：常驻块（左上时间、右上状态）在画面无信息变化时淡出，
    /// 内容一变就淡回。只做 modulate 透明度，不改布局、不改文字、不动鼠标过滤，
    /// 因此所有既有 HUD 断言（文字/坐标/尺寸）保持有效。
    /// </summary>
    public partial class HudAutoFade : Node
    {
        private readonly List<CanvasItem> _targets = new();
        private readonly List<CanvasItem> _watch = new();
        private readonly List<string> _lastText = new();
        private float _idle;
        private float _idleLimit = 8f;
        private bool _shown = true;
        private Tween? _tween;

        /// <summary>挂在 HUD 层下：targets 是要淡的元素，watch 是“有变化就唤醒”的元素。</summary>
        public static HudAutoFade Attach(Node parent, float idleLimit,
            IEnumerable<CanvasItem> targets, IEnumerable<CanvasItem> watch)
        {
            var node = new HudAutoFade { Name = "HudAutoFade" };
            node._idleLimit = idleLimit;
            node._targets.AddRange(targets);
            node._watch.AddRange(watch);
            foreach (CanvasItem item in node._watch)
                node._lastText.Add(TextOf(item));
            parent.AddChild(node);
            return node;
        }

        /// <summary>外部唤醒（对话、任务更新等）；重复调用无副作用。</summary>
        public void Poke()
        {
            _idle = 0f;
            if (!_shown)
                SetShown(true);
        }

        public override void _Process(double delta)
        {
            for (int i = 0; i < _watch.Count; i++)
            {
                string now = TextOf(_watch[i]);
                if (now == _lastText[i])
                    continue;
                _lastText[i] = now;
                Poke();
            }

            if (!_shown)
                return;

            _idle += (float)delta;
            if (_idle >= _idleLimit)
                SetShown(false);
        }

        private static string TextOf(CanvasItem item)
        {
            return item switch
            {
                Label label => label.Text,
                RichTextLabel rich => rich.GetParsedText(),
                _ => string.Empty,
            };
        }

        private void SetShown(bool shown)
        {
            _shown = shown;
            float alpha = shown ? 1f : 0f;

            if (_tween != null && _tween.IsValid())
                _tween.Kill();

            // 动效关闭（无障碍设置）时直接跳变，不做渐变。
            if (!HudTheme.MotionEnabled)
            {
                foreach (CanvasItem item in _targets)
                {
                    Color c = item.Modulate;
                    c.A = alpha;
                    item.Modulate = c;
                }
                return;
            }

            _tween = CreateTween();
            float seconds = shown ? 0.25f : 0.5f;
            foreach (CanvasItem item in _targets)
                _tween.Parallel().TweenProperty(item, "modulate:a", alpha, seconds);
        }
    }
}
