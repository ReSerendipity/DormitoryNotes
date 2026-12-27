using Godot;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 单枚手柄按键图标（EXT-01 运行期提示接入，2026-12-27）。
    /// 复用 addons/gamepad_glyphs/gamepad_glyph.gd 的 size_of / paint（纯代码像素画，零贴图）；
    /// family = -1 → 按 GamepadKind.glyph_family() 自动切 Xbox / PlayStation / Switch 字形。
    /// 用在 HUD 手柄键位条（KeyHintsPad）与 [E] 交互提示（PromptGlyph），键鼠模式隐藏。
    /// </summary>
    public partial class GamepadGlyphView : Control
    {
        /// <summary>GamepadKind.TOKENS 里的 Token：A / B / X / Y / LB / RB / LT / RT / LS / RS / DPAD / START / BACK。</summary>
        public string Token { get; set; } = "A";
        /// <summary>每个像素画格的画布像素数（2＝原画 1 像素对应画布 2 像素，A 键 18×18）。</summary>
        public float Cell { get; set; } = 2f;

        private Font? _font;
        private GDScript? _glyphScript;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            Resized += QueueRedraw;
            Vector2 size = MeasureGlyph(Token, Cell);
            CustomMinimumSize = size;
            if (Size.X <= 0f || Size.Y <= 0f)
                Size = size;
        }

        /// <summary>字形家族 / Token 变了：重算最小尺寸并重绘。</summary>
        public void Refresh()
        {
            Vector2 size = MeasureGlyph(Token, Cell);
            CustomMinimumSize = size;
            if (Size.X <= 0f || Size.Y <= 0f)
                Size = size;
            QueueRedraw();
        }

        /// <summary>某 Token 在 cell 像素/格下的画布尺寸（A 键 @ cell 2 → 18×18）。</summary>
        public static Vector2 MeasureGlyph(string token, float cell = 2f)
        {
            GDScript? glyph = GD.Load<GDScript>(GamepadGlyphStrip.GlyphScriptPath);
            return glyph == null
                ? new Vector2(18f * cell / 2f, 18f * cell / 2f)
                : glyph.Call("size_of", token, -1, cell).AsVector2();
        }

        public override void _Draw()
        {
            _font ??= HudTheme.CreateUiFont();
            _glyphScript ??= GD.Load<GDScript>(GamepadGlyphStrip.GlyphScriptPath);
            if (_font == null || _glyphScript == null)
                return;

            Font font = _font;
            var painter = new Godot.Collections.Dictionary
            {
                { "fill", Callable.From<Rect2, Color>((rect, color) => DrawRect(rect, color)) },
                {
                    "label",
                    Callable.From<Rect2, string, Color>((box, text, color) =>
                        DrawString(font, new Vector2(box.Position.X, box.End.Y - 1f), text,
                            HorizontalAlignment.Center, box.Size.X, Mathf.Max(6, (int)box.Size.Y), color))
                },
            };
            _glyphScript.Call("paint", Token, Vector2.Zero, painter, Cell, false, -1);
        }
    }
}