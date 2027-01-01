using Godot;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 菜单项（2026-12-31 重构）：透明底，**不占用实心底色**——底色交给画面本身，
    /// 指示条承担「当前项」的语义。
    ///
    /// 两种版式：
    /// - <see cref="LayoutMode.Vertical"/>：左对齐文字 + 左侧暖金短杠，悬停时短杠延展变亮；
    /// - <see cref="LayoutMode.Horizontal"/>：居中文字 + 底部暖金下划线，悬停时下划线自左铺满整项。
    /// </summary>
    public partial class MenuItem : Button
    {
        public enum LayoutMode
        {
            Vertical,
            Horizontal,
        }

        /// <summary>版式（需在入树前设定）。</summary>
        public LayoutMode Layout { get; set; } = LayoutMode.Vertical;

        private ColorRect _indicator = null!;
        private Tween? _tween;

        private const float BarHeight = 24f;
        private const float BarRest = 2f;
        private const float BarActive = 22f;
        private const float UnderlineRest = 0.32f;

        public override void _Ready()
        {
            Flat = true;
            bool horizontal = Layout == LayoutMode.Horizontal;
            Alignment = horizontal ? HorizontalAlignment.Center : HorizontalAlignment.Left;
            FocusMode = FocusModeEnum.All;
            MouseDefaultCursorShape = Control.CursorShape.PointingHand;

            var normal = new StyleBoxFlat
            {
                BgColor = new Color(0f, 0f, 0f, 0f),
                ContentMarginLeft = horizontal ? 0f : 34f,
                ContentMarginRight = 12f,
                ContentMarginTop = 0f,
                ContentMarginBottom = horizontal ? 10f : 0f,
            };
            var hover = new StyleBoxFlat
            {
                BgColor = new Color(MenuSkin.Gold.R, MenuSkin.Gold.G, MenuSkin.Gold.B, 0.07f),
                ContentMarginLeft = horizontal ? 0f : 34f,
                ContentMarginRight = 12f,
                ContentMarginTop = 0f,
                ContentMarginBottom = horizontal ? 10f : 0f,
            };
            AddThemeStyleboxOverride("normal", normal);
            AddThemeStyleboxOverride("hover", hover);
            AddThemeStyleboxOverride("pressed", hover);
            AddThemeStyleboxOverride("focus", normal);
            AddThemeStyleboxOverride("disabled", normal);

            AddThemeFontOverride("font", MenuSkin.UiSemiboldFont());
            AddThemeFontSizeOverride("font_size", HudTheme.ScaledFontSize(MenuSkin.ItemSize));
            AddThemeColorOverride("font_color", MenuSkin.WarmWhite);
            AddThemeColorOverride("font_hover_color", new Color(1f, 0.99f, 0.96f));
            AddThemeColorOverride("font_pressed_color", new Color(1f, 0.99f, 0.96f));
            AddThemeColorOverride("font_focus_color", new Color(1f, 0.99f, 0.96f));
            AddThemeColorOverride("font_disabled_color", new Color(0.588f, 0.608f, 0.647f, 0.45f));
            AddThemeConstantOverride("outline_size", 2);
            AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.55f));

            _indicator = new ColorRect
            {
                Name = "Indicator",
                Color = new Color(MenuSkin.Gold.R, MenuSkin.Gold.G, MenuSkin.Gold.B, 0.34f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            if (horizontal)
            {
                // 底部下划线：贴文字下沿，轴心在左端，悬停时自左铺满整项。
                _indicator.AnchorLeft = 0f;
                _indicator.AnchorRight = 1f;
                _indicator.AnchorTop = 1f;
                _indicator.AnchorBottom = 1f;
                _indicator.OffsetLeft = 0f;
                _indicator.OffsetRight = 0f;
                _indicator.OffsetTop = -2f;
                _indicator.OffsetBottom = 0f;
                _indicator.PivotOffset = Vector2.Zero;
                _indicator.Scale = new Vector2(UnderlineRest, 1f);
            }
            else
            {
                // 左侧短杠：常态 2px，悬停时延展到 22px。
                _indicator.AnchorLeft = 0f;
                _indicator.AnchorRight = 0f;
                _indicator.AnchorTop = 0.5f;
                _indicator.AnchorBottom = 0.5f;
                _indicator.OffsetLeft = 0f;
                _indicator.OffsetRight = BarRest;
                _indicator.OffsetTop = -BarHeight / 2f;
                _indicator.OffsetBottom = BarHeight / 2f;
            }
            AddChild(_indicator);

            MouseEntered += () => SetActive(true);
            MouseExited += () => SetActive(false);
            FocusEntered += () => SetActive(true);
            FocusExited += () => SetActive(false);
        }

        private void SetActive(bool active)
        {
            if (Disabled)
                active = false;

            _tween?.Kill();
            _tween = CreateTween();
            _tween.SetParallel(true);
            _tween.SetTrans(Tween.TransitionType.Cubic);
            _tween.SetEase(Tween.EaseType.Out);

            if (Layout == LayoutMode.Horizontal)
                _tween.TweenProperty(_indicator, "scale:x", active ? 1f : UnderlineRest, 0.18f);
            else
                _tween.TweenProperty(_indicator, "offset_right", active ? BarActive : BarRest, 0.16f);

            var c = _indicator.Color;
            _tween.TweenProperty(_indicator, "color",
                new Color(c.R, c.G, c.B, active ? 1.0f : 0.34f), 0.16f);
        }
    }
}
