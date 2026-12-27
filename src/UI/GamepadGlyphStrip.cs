using Godot;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 操作说明面板的「手柄」图标条（2026-12-27 首批外部素材接入 · docs/external-assets.md）。
    /// 图标由 addons/gamepad_glyphs 的 GamepadGlyph（GDScript class_name，纯代码像素画，零贴图）绘制，
    /// C# 侧经 GDScript.Call 调静态函数 size_of / paint；字形随当前手柄家族
    /// （Xbox / PlayStation / Switch）自动切换，未接手柄时按 Xbox 字形兜底。
    /// Token 与 InputActions 的默认手柄映射一一对应：
    /// LS 移动 · RS 视角 · A 跳/推进对话 · B 蹲 · X 交互 · Y 切视角 ·
    /// DPAD 选项 1–4 · LB/RB 选项 5/6。
    /// </summary>
    public partial class GamepadGlyphStrip : Control
    {
        public const string KindScriptPath = "res://addons/gamepad_glyphs/gamepad_kind.gd";
        public const string GlyphScriptPath = "res://addons/gamepad_glyphs/gamepad_glyph.gd";
        /// <summary>每个像素画格的画布像素数（cell 2＝原画 1 像素对应画布 2 像素）。</summary>
        public const float Cell = 2f;

        private const float GlyphTextGap = 4f;
        private const float ItemGap = 14f;
        private const float RowGap = 6f;
        private const float GlyphBox = 20f;
        private const float FallbackWidth = 860f;

        /// <summary>图标条条目（顺序即绘制顺序）：手柄 Token + 中文动作名。</summary>
        public static readonly (string Token, string Label)[] Items =
        {
            ("LS", "移动"), ("RS", "视角"), ("A", "跳/推进"), ("B", "蹲"),
            ("X", "交互"), ("Y", "切视角"), ("DPAD", "选项 1–4"), ("LB", "选项 5"), ("RB", "选项 6"),
        };

        private Font? _font;
        private GDScript? _glyphScript;

        /// <summary>
        /// headless 自检/审计探针（不依赖渲染）：GDScript 静态函数可调 +
        /// 画一枚 A 键时的填充矩形数 / 文字回调数 / 覆盖矩形。返回 false 时 detail 说明原因。
        /// </summary>
        public static bool ProbeAddon(out string detail)
        {
            GDScript? kind = GD.Load<GDScript>(KindScriptPath);
            GDScript? glyph = GD.Load<GDScript>(GlyphScriptPath);
            if (kind == null || glyph == null)
            {
                detail = $"脚本缺失 kind={kind != null} glyph={glyph != null}";
                return false;
            }

            Vector2 size = glyph.Call("size_of", "A", -1, Cell).AsVector2();
            int fills = 0;
            int labels = 0;
            var painter = new Godot.Collections.Dictionary
            {
                { "fill", Callable.From<Rect2, Color>((_, _) => fills++) },
                { "label", Callable.From<Rect2, string, Color>((_, _, _) => labels++) },
            };
            Rect2 rect = glyph.Call("paint", "A", Vector2.Zero, painter, Cell, false, -1).AsRect2();
            bool ok = Mathf.IsEqualApprox(size.X, 18f) && Mathf.IsEqualApprox(size.Y, 18f)
                      && fills > 0 && labels == 1
                      && Mathf.IsEqualApprox(rect.Size.X, 18f) && Mathf.IsEqualApprox(rect.Size.Y, 18f);
            detail = $"size={size} rect={rect} fills={fills} labels={labels}";
            return ok;
        }

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            Resized += QueueRedraw;
        }

        public override Vector2 _GetMinimumSize()
        {
            float width = Size.X > 80f ? Size.X : FallbackWidth;
            return new Vector2(0f, MeasureHeight(width));
        }

        private float MeasureHeight(float width)
        {
            _font ??= HudTheme.CreateUiFont();
            _glyphScript ??= GD.Load<GDScript>(GlyphScriptPath);
            if (_glyphScript == null || _font == null)
                return GlyphBox;

            int fontSize = HudTheme.ScaledFontSize(15);
            float maxW = width;
            float x = 0f;
            float y = 0f;
            foreach ((string token, string label) in Items)
            {
                Vector2 gsize = _glyphScript.Call("size_of", token, -1, Cell).AsVector2();
                float labelW = _font.GetStringSize(label, HorizontalAlignment.Left, -1, fontSize).X;
                float itemW = gsize.X + GlyphTextGap + labelW;
                if (x > 0f && x + itemW > maxW)
                {
                    x = 0f;
                    y += GlyphBox + RowGap;
                }
                x += itemW + ItemGap;
            }
            return y + GlyphBox;
        }

        public override void _Draw()
        {
            _font ??= HudTheme.CreateUiFont();
            _glyphScript ??= GD.Load<GDScript>(GlyphScriptPath);
            if (_glyphScript == null || _font == null)
                return;

            Font font = _font;
            GDScript glyph = _glyphScript;
            int fontSize = HudTheme.ScaledFontSize(15);
            Color ink = HudTheme.BodyText;
            // 宽度未定（<80）时按面板正文宽度 860 先量/先拍行。
            float maxW = Size.X > 80f ? Size.X : FallbackWidth;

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

            float x = 0f;
            float y = 0f;
            foreach ((string token, string label) in Items)
            {
                Vector2 gsize = glyph.Call("size_of", token, -1, Cell).AsVector2();
                float labelW = font.GetStringSize(label, HorizontalAlignment.Left, -1, fontSize).X;
                float itemW = gsize.X + GlyphTextGap + labelW;
                if (x > 0f && x + itemW > maxW)
                {
                    x = 0f;
                    y += GlyphBox + RowGap;
                }

                glyph.Call("paint", token,
                    new Vector2(x, y + (GlyphBox - gsize.Y) * 0.5f), painter, Cell, false, -1);
                DrawString(font,
                    new Vector2(x + gsize.X + GlyphTextGap, y + GlyphBox * 0.5f + fontSize * 0.36f),
                    label, HorizontalAlignment.Left, -1, fontSize, ink);
                x += itemW + ItemGap;
            }
        }
    }
}