using System.Collections.Generic;
using Godot;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 面板工厂（P1e 第 14 批）：源仓 SceneSetupTool 的 CreateCenteredButton 与
    /// 二次确认卡（MainMenu/SavePanel 两处同款）的统一直译——按用户口径
    /// 「按钮工厂与二次确认卡按源仓语义统一实现，别各写一套」。
    ///
    /// 直译口径：按钮＝白 14% 底（源仓 Image color(1,1,1,0.14)）+ 20pt 白字居中，
    /// 四态经 StyleBoxFlat 分别覆写，颜色取源仓 Button 默认 ColorBlock（Unity 出厂值，
    /// 源仓未自定义）：highlighted 0.9607843、pressed 0.78431374、disabled alpha 0.5019608，
    /// 过渡 0.1s——等价源仓 Graphic.CrossFadeColor 的 ColorTint 语义（只染底图，文字不染）；
    /// 确认卡＝720×260 黑 98% 底 +
    /// 文案 18pt 顶部 + 确定/取消（-90/+90, -78）。
    /// </summary>
    public static class PanelFactory
    {
        /// <summary>Unity ColorBlock.highlightedColor（Button 出厂默认，RGB）。</summary>
        public static readonly Color TintHighlighted = new(0.9607843f, 0.9607843f, 0.9607843f, 1f);

        /// <summary>Unity ColorBlock.pressedColor（Button 出厂默认，RGB；disabled 的 RGB 同值）。</summary>
        public static readonly Color TintPressed = new(0.78431374f, 0.78431374f, 0.78431374f, 1f);

        /// <summary>Unity ColorBlock.disabledColor 的 alpha（Button 出厂默认）。</summary>
        public const float TintDisabledAlpha = 0.5019608f;

        /// <summary>Unity ColorBlock.fadeDuration（秒，Button 出厂默认）。</summary>
        public const float TintFadeDuration = 0.1f;

        /// <summary>D2：按按钮实例索引的渲染态缓存；选择本身仍由调用方按当前设置重算。</summary>
        private static readonly Dictionary<ulong, TintState> States = new();

        /// <summary>源仓 CreateCenteredButton 直译：父级中心锚偏移（源仓 y 正向上，
        /// Godot 中心锚 offset 正向下——内部取反承载，截图实证后修正）。</summary>
        public static Button MakeCenteredButton(Control parent, string name, string label,
            float offsetX, float offsetY, float width, float height)
        {
            float godotY = HudTheme.UnityY(offsetY); // 统一垂直换算（第 15 批收敛至此，语义等价）
            var button = new Button
            {
                Name = name,
                Text = label,
                // Godot Button 无 Image 等价：底色经 StyleBox 覆写 normal 态（布局直译非美化）
                Flat = false,
            };
            button.AnchorLeft = 0.5f; button.AnchorTop = 0.5f;
            button.AnchorRight = 0.5f; button.AnchorBottom = 0.5f;
            button.OffsetLeft = offsetX - width / 2f;
            button.OffsetRight = offsetX + width / 2f;
            button.OffsetTop = godotY - height / 2f;
            button.OffsetBottom = godotY + height / 2f;

            // 四态各自一份 StyleBox（源仓 Button 默认 ColorTint 的四档底色），
            // 过渡由 ApplyColorTint 的 0.1s 补间承担（引擎默认无淡入）
            ApplyColorTint(button, 0.14f);
            button.AddThemeFontOverride("font", HudTheme.CreateUiFont());
            button.AddThemeFontSizeOverride("font_size", HudTheme.ScaledFontSize(20));
            button.SetMeta("p9_base_font", 20);

            parent.AddChild(button);
            return button;
        }

        /// <summary>
        /// AUD-02：居中滑杆（0..1，步进 0.05）。只服务音量条，不改变既有按钮布局。
        /// </summary>
        public static HSlider MakeCenteredSlider(Control parent, string name,
            float offsetX, float offsetY, float width, float height, float value)
        {
            float godotY = HudTheme.UnityY(offsetY);
            var slider = new HSlider
            {
                Name = name,
                MinValue = 0f,
                MaxValue = 1f,
                Step = 0.05f,
                Value = value,
                MouseDefaultCursorShape = Control.CursorShape.PointingHand,
                FocusMode = Control.FocusModeEnum.All,
            };
            slider.AnchorLeft = 0.5f; slider.AnchorTop = 0.5f;
            slider.AnchorRight = 0.5f; slider.AnchorBottom = 0.5f;
            slider.OffsetLeft = offsetX - width / 2f;
            slider.OffsetRight = offsetX + width / 2f;
            slider.OffsetTop = godotY - height / 2f;
            slider.OffsetBottom = godotY + height / 2f;
            parent.AddChild(slider);
            return slider;
        }

        /// <summary>源仓 CreatePanelButton 直译：左上锚（topLeftOffset：x 右移、y 向下）
        /// + 白 12% 底（与 CreateCenteredButton 的 14% 是两档，源仓如此区分）+ 20pt 白字。
        /// 第 16 批新增（背包面板的「使用/丢弃」用这档）。</summary>
        public static Button MakeTopLeftButton(Control parent, string name, string label,
            float leftOffset, float topOffset, float width, float height)
        {
            var button = new Button
            {
                Name = name,
                Text = label,
            };
            // 源仓左上锚 (0,1)+pivot(0,1)、offset y 负=向下 → Godot 顶左锚 (0,0) 直映射
            button.AnchorLeft = 0f; button.AnchorTop = 0f;
            button.AnchorRight = 0f; button.AnchorBottom = 0f;
            button.OffsetLeft = leftOffset;
            button.OffsetRight = leftOffset + width;
            button.OffsetTop = topOffset;
            button.OffsetBottom = topOffset + height;

            // 源仓 CreatePanelButton 的底图是 12%（与 CreateCenteredButton 的 14% 两档），
            // 四态同样取 Button 默认 ColorTint
            ApplyColorTint(button, 0.12f);
            button.AddThemeFontOverride("font", HudTheme.CreateUiFont());
            button.AddThemeFontSizeOverride("font_size", HudTheme.ScaledFontSize(20));
            button.SetMeta("p9_base_font", 20);

            parent.AddChild(button);
            return button;
        }

        /// <summary>
        /// 二次确认卡（源仓 Confirm 同款，MainMenu/SavePanel 共用一套）：
        /// 720×260 黑 98% 底居中 + 文案 18pt（顶缘下 76，640×100）+ 确定/取消按钮。
        /// 默认隐藏；返回 (root, text, yes, no)。
        /// </summary>
        public static (Control root, Label text, Button yes, Button no) MakeConfirmCard(Control parent)
        {
            var confirm = new Control { Name = "Confirm" };
            confirm.AnchorLeft = 0.5f; confirm.AnchorTop = 0.5f;
            confirm.AnchorRight = 0.5f; confirm.AnchorBottom = 0.5f;
            confirm.OffsetLeft = -360f; confirm.OffsetRight = 360f;
            confirm.OffsetTop = -130f; confirm.OffsetBottom = 130f;
            parent.AddChild(confirm);

            // P9-D2：二次确认卡也走圆角窗口语言（720×260，半径 14）。
            Panel bg = HudTheme.MakeRoundedPanel("Background", new Vector2(720f, 260f), 14,
                new Color(0.02f, 0.02f, 0.03f, 0.98f));
            confirm.AddChild(bg);

            // 源仓 anchor(0.5,1) 顶缘内 76：Godot 顶锚=0，相对卡顶 76
            Label text = HudTheme.MakeLabel("ConfirmText", 18, HorizontalAlignment.Center);
            text.AnchorLeft = 0.5f; text.AnchorTop = 0f;
            text.AnchorRight = 0.5f; text.AnchorBottom = 0f;
            text.OffsetLeft = -320f; text.OffsetRight = 320f;
            text.OffsetTop = 76f; text.OffsetBottom = 176f;
            confirm.AddChild(text);

            Button yes = MakeCenteredButton(confirm, "ConfirmYesButton", "确定", -90f, -78f, 160f, 46f);
            Button no = MakeCenteredButton(confirm, "ConfirmNoButton", "取消", 90f, -78f, 160f, 46f);

            confirm.Visible = false;
            return (confirm, text, yes, no);
        }

        /// <summary>面板 Box：父级中心锚定尺寸盒 + 源仓底色（各面板传色）。</summary>
        public static Control MakeBox(Control parent, string name, float width, float height, Color bg)
        {
            var box = new Control { Name = name };
            box.AnchorLeft = 0.5f; box.AnchorTop = 0.5f;
            box.AnchorRight = 0.5f; box.AnchorBottom = 0.5f;
            box.OffsetLeft = -width / 2f; box.OffsetRight = width / 2f;
            box.OffsetTop = -height / 2f; box.OffsetBottom = height / 2f;
            parent.AddChild(box);

            var bgRect = HudTheme.MakeColorRect("Background", bg);
            bgRect.Position = Vector2.Zero;
            bgRect.Size = new Vector2(width, height);
            box.AddChild(bgRect);
            return box;
        }

        /// <summary>面板内居中锚文本（源仓 AddText 带 (0.5,0.5) 锚的直译：中心偏移 + 尺寸；
        /// 源仓 y 正向上——内部取反，与按钮同口径）。</summary>
        public static Label MakeCenteredLabel(Control parent, string name, string initialText,
            int fontSize, float offsetX, float offsetY, float width, float height,
            HorizontalAlignment alignment = HorizontalAlignment.Center)
        {
            float godotY = HudTheme.UnityY(offsetY); // 统一垂直换算（第 15 批收敛至此，语义等价）
            Label label = HudTheme.MakeLabel(name, fontSize, alignment);
            label.AnchorLeft = 0.5f; label.AnchorTop = 0.5f;
            label.AnchorRight = 0.5f; label.AnchorBottom = 0.5f;
            label.OffsetLeft = offsetX - width / 2f;
            label.OffsetRight = offsetX + width / 2f;
            label.OffsetTop = godotY - height / 2f;
            label.OffsetBottom = godotY + height / 2f;
            label.Text = initialText;
            parent.AddChild(label);
            return label;
        }

        /// <summary>
        /// 四态 ColorTint（源仓 Button 默认 ColorBlock 的 Godot 等价）。
        /// Unity 侧 Image 底色 1,1,1,base 被 CanvasRenderer 颜色相乘，
        /// 这里直接把乘积写进各态 StyleBox 的 BgColor；文字色不参与变色（源仓 targetGraphic 只有 Image）。
        /// D2：selected 为第五态，底色沿用源仓 selected=highlighted 的 0.9607843 乘法值；
        /// selected+hover 时底色保持 selected，只把字体色抬到纯白，避免 hover 把整钮带亮。
        /// </summary>
        private static void ApplyColorTint(Button button, float baseAlpha)
        {
            var state = new TintState
            {
                BaseAlpha = baseAlpha,
                NormalColor = new Color(1f, 1f, 1f, baseAlpha),
                HighlightColor = new Color(TintHighlighted.R, TintHighlighted.G, TintHighlighted.B, baseAlpha),
                PressedColor = new Color(TintPressed.R, TintPressed.G, TintPressed.B, baseAlpha),
                LastColor = new Color(1f, 1f, 1f, baseAlpha),
            };
            state.Normal = MakeTintStyle(state.NormalColor);
            state.Highlight = MakeTintStyle(state.HighlightColor);
            state.Pressed = MakeTintStyle(state.PressedColor);
            state.Disabled = MakeTintStyle(new Color(TintPressed.R, TintPressed.G, TintPressed.B,
                baseAlpha * TintDisabledAlpha));

            button.AddThemeStyleboxOverride("normal", state.Normal);
            button.AddThemeStyleboxOverride("hover", state.Highlight);
            button.AddThemeStyleboxOverride("pressed", state.Pressed);
            button.AddThemeStyleboxOverride("disabled", state.Disabled);

            // 源仓 ColorTint 只染 targetGraphic（Image 底色），文字与描边不参与任何一态。
            // Godot Button 默认会在 hover/pressed/focus/disabled 换字体色（默认主题在 0.92→1.0
            // 一档），于是同一按钮的「文本像素」悬停会变亮 ≈8.7%（整钮均摊 ≈2.3%）——
            // 这正是第三轮 B5 里「菜单变亮、暂停变暗」方向相反的来源：停的是底色（-4% 乘法），
            // 亮的是文字（与底色明暗无关，浅底深底都会亮）。六档全部钉回 TextColor。
            ApplyFontColors(button, state);

            // 源仓 Button 四态无描边（selected 与 highlighted 同为 0.9607843，只靠底色表达）；
            // Godot 的 focus 默认额外画一圈 outline，点击后常驻会再次把按钮量成「变亮」，故置空。
            button.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());

            ulong id = button.GetInstanceId();
            States[id] = state;
            button.TreeExiting += () => States.Remove(id);

            button.MouseEntered += () =>
            {
                state.Hovered = true;
                Fade(button, state, state.Highlight, state.HighlightColor);
            };
            button.MouseExited += () =>
            {
                state.Hovered = false;
                Fade(button, state, state.Normal, state.NormalColor);
            };
            button.ButtonDown += () => Fade(button, state, state.Pressed, state.PressedColor);
            button.ButtonUp += () => Fade(button, state,
                state.Hovered ? state.Highlight : state.Normal,
                state.Hovered ? state.HighlightColor : state.NormalColor);
        }

        /// <summary>
        /// D2：开关型按钮的选中态。由调用方按当前设置值重算（不把选择写进存档）。
        /// selected 底色 = 源仓 selectedColor（0.9607843）× baseAlpha；hover 仅字体变纯白。
        /// </summary>
        public static void SetSelected(Button button, bool selected)
        {
            if (!States.TryGetValue(button.GetInstanceId(), out TintState? state))
                return;

            if (state.Selected == selected)
            {
                ApplyFontColors(button, state);
                return;
            }

            state.Selected = selected;
            Color selectedColor = new(TintHighlighted.R, TintHighlighted.G, TintHighlighted.B, state.BaseAlpha);
            state.NormalColor = selected ? selectedColor : new Color(1f, 1f, 1f, state.BaseAlpha);
            state.HighlightColor = new Color(TintHighlighted.R, TintHighlighted.G, TintHighlighted.B, state.BaseAlpha);
            if (state.Fade != null && state.Fade.IsValid())
                state.Fade.Kill();
            state.Normal.BgColor = state.NormalColor;
            state.Highlight.BgColor = state.HighlightColor;
            state.LastColor = state.Hovered ? state.HighlightColor : state.NormalColor;
            ApplyFontColors(button, state);
        }

        public static bool IsSelected(Button button) =>
            States.TryGetValue(button.GetInstanceId(), out TintState? state) && state.Selected;

        private static void ApplyFontColors(Button button, TintState state)
        {
            // 常态六档钉回 TextColor（源仓文字不参与 ColorTint）。
            // selected+hover 只允许悬停字体升到纯白，底色仍由 Highlight 的 selected 值决定。
            Color hover = state.Selected ? new Color(1f, 1f, 1f, 1f) : HudTheme.TextColor;
            foreach (string slot in new[]
                     {
                         "font_color", "font_hover_color", "font_pressed_color",
                         "font_hover_pressed_color", "font_focus_color", "font_disabled_color",
                     })
            {
                button.AddThemeColorOverride(slot, slot.Contains("hover") ? hover : HudTheme.TextColor);
            }
        }

        private static StyleBoxFlat MakeTintStyle(Color bg) => new()
        {
            BgColor = bg,
            ContentMarginLeft = 0f, ContentMarginRight = 0f,
            ContentMarginTop = 0f, ContentMarginBottom = 0f,
        };

        /// <summary>
        /// Graphic.CrossFadeColor 等价：换态瞬间引擎已把该态 StyleBox 顶上显示，
        /// 先把它落回「上一态的目标色」再补间到目标色，避免硬切；0.1s 取自源仓默认。
        /// </summary>
        private static void Fade(Button button, TintState state, StyleBoxFlat target, Color targetColor)
        {
            if (state.Fade != null && state.Fade.IsValid())
                state.Fade.Kill();

            target.BgColor = state.LastColor;
            state.LastColor = targetColor;

            // P9-D3 动效关：直接落终值，不排补间（设置面板「动效」键）。
            if (!HudTheme.MotionEnabled)
            {
                target.BgColor = targetColor;
                return;
            }

            state.Fade = button.CreateTween();
            state.Fade.TweenProperty(target, "bg_color", targetColor, TintFadeDuration);
        }

        private sealed class TintState
        {
            public StyleBoxFlat Normal = null!;
            public StyleBoxFlat Highlight = null!;
            public StyleBoxFlat Pressed = null!;
            public StyleBoxFlat Disabled = null!;
            public Color NormalColor;
            public Color HighlightColor;
            public Color PressedColor;
            public Color LastColor;
            public Tween? Fade;
            public bool Hovered;
            public bool Selected;
            public float BaseAlpha;
        }
    }
}
