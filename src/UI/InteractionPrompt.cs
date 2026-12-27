using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 准心位置的交互提示。检测到可交互物体时显示 [E] 操作描述。
    /// Godot 迁移注记（P1e 第 12 批）：CanvasGroup.alpha → Control.Modulate:A；
    /// 布局直译：屏中下 60px、320×28、15pt 居中。
    /// EXT-01（2026-12-27 运行期提示）：手柄操作时把 "[E] 文案" 的前缀换成手柄交互键图标
    /// （Gamepad Glyphs，Token 对应 InputActions.Interact → JoyButton.X），文案保留；
    /// 键鼠操作时原样显示 "[E] 文案"（既有断言口径不变）。
    /// 图标节点 PromptGlyph 由 HudCanvasBuilder 预建并经 Bind 注入（_Ready 里给忙碌父节点
    /// add_child 会被引擎拒绝，builder 预建才是本仓口径）。
    /// </summary>
    public partial class InteractionPrompt : Control
    {
        public const string PadInteractToken = "X";
        private const string KeyboardPrefix = "[E] ";
        private const float PadGlyphGap = 6f;
        private const float Width = 320f;
        private const float Height = 28f;

        private Label? _promptText;
        private Control? _root;
        private GamepadGlyphView? _glyph;
        private string _rawText = string.Empty;

        public override void _EnterTree()
        {
            GamepadHands.Changed += OnHandsChanged;
        }

        public override void _ExitTree()
        {
            GamepadHands.Changed -= OnHandsChanged;
        }

        public override void _Ready()
        {
            // 淡入淡出必须作用在整条提示（胶囊底 + 文字）的宿主上；
            // 只淡自己会让 PromptBack 永远留在屏幕中间变成空胶囊。
            _root = GetParent() as Control;
            ApplyMode();
            SetAlpha(0f);
        }

        public void Bind(Label promptText, GamepadGlyphView promptGlyph)
        {
            _promptText = promptText;
            _glyph = promptGlyph;
            ApplyMode();
        }

        public void UpdatePrompt(string text, bool visible)
        {
            _rawText = text ?? string.Empty;
            ApplyMode();
            SetAlpha(visible ? 1f : 0f);
        }

        private void OnHandsChanged()
        {
            ApplyMode();
        }

        /// <summary>手柄持握且提示以 "[E] " 开头：图标 + 文案居中；否则原文整行居中。</summary>
        private void ApplyMode()
        {
            if (_promptText == null)
                return;

            bool pad = GamepadHands.PadActive && _rawText.StartsWith(KeyboardPrefix, System.StringComparison.Ordinal);
            if (!pad)
            {
                _promptText.Text = _rawText;
                _promptText.HorizontalAlignment = HorizontalAlignment.Center;
                _promptText.Position = Vector2.Zero;
                _promptText.Size = new Vector2(Width, Height);
                if (_glyph != null)
                    _glyph.Visible = false;
                return;
            }

            string body = _rawText.Substring(KeyboardPrefix.Length);
            _promptText.Text = body;
            _promptText.HorizontalAlignment = HorizontalAlignment.Left;

            Vector2 glyphSize = GamepadGlyphView.MeasureGlyph(PadInteractToken);
            Font? font = _promptText.GetThemeFont("font");
            int fontSize = _promptText.GetThemeFontSize("font_size");
            float textWidth = font != null
                ? font.GetStringSize(body, HorizontalAlignment.Left, -1, fontSize).X
                : 0f;
            float total = glyphSize.X + PadGlyphGap + textWidth;
            float startX = Mathf.Max(0f, (Width - total) * 0.5f);

            if (_glyph != null)
            {
                _glyph.Visible = true;
                _glyph.Cell = 2f;
                _glyph.Size = glyphSize;
                _glyph.Position = new Vector2(startX, (Height - glyphSize.Y) * 0.5f);
                _glyph.Refresh();
            }
            _promptText.Position = new Vector2(startX + glyphSize.X + PadGlyphGap, 0f);
            _promptText.Size = new Vector2(textWidth + 4f, Height);
        }

        private void SetAlpha(float alpha)
        {
            // 自身 alpha 供既有 P1a 断言读取；宿主 alpha 才是真正让胶囊底一起淡出的那一层。
            Modulate = new Color(1f, 1f, 1f, alpha);
            if (_root != null)
                _root.Modulate = new Color(1f, 1f, 1f, alpha);
        }
    }
}