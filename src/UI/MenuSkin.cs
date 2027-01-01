using Godot;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 「夜校」UI 系统（2026-12-31 重构）：主菜单封面页与开机启动画面共用的一套设计语言。
    ///
    /// 起因：原主菜单是「默认 UI」拼装——`PanelFactory.ApplyColorTint` 的白 14% 实心灰块按钮、
    /// 20px 圆角深色大卡、冷灰细体字、居中横贯的操作提示。与电影感夜景封面完全是两套东西。
    /// 本类把这套语言重新定义一次：色板、字体阶梯、间距尺度、标题块、菜单项、脚注、暗角层。
    ///
    /// 设计要点（对应封面的夜景校门）：
    /// - 墨蓝夜底 + 暖金主色（呼应封面上的金色校名与暖黄路灯）；
    /// - 菜单项默认「透明底 + 左侧暖金短杠」，悬停时短杠延展、文字转纯白；
    /// - 标题块 = 金色强调条 + 展示宋体大标题 + 暖灰金副标题；
    /// - 画面靠版式分层，UI 只做「暗角 + 极细分隔线 + 呼吸感指示条」，不抢画面。
    /// </summary>
    public static class MenuSkin
    {
        // —— 色板 ——
        public static readonly Color Ink = new(0.020f, 0.027f, 0.047f);        // 墨蓝夜底
        public static readonly Color Gold = new(0.949f, 0.784f, 0.416f);       // 暖金主色
        public static readonly Color WarmWhite = new(0.969f, 0.953f, 0.898f);  // 暖白主文字
        public static readonly Color Muted = new(0.588f, 0.608f, 0.647f);      // 灰蓝次要文字
        public static readonly Color Footnote = new(0.596f, 0.580f, 0.545f);   // 脚注灰

        // —— 字体阶梯 ——
        public const int TitleSize = 58;
        public const int TitleSizeLarge = 96;
        public const int SubtitleSize = 17;
        public const int ItemSize = 20;
        public const int FootnoteSize = 12;

        // —— 字重变体（2026-12-31）——
        // Noto Serif SC / Noto Sans SC 都是可变字体，默认实例落在最轻的字重上：
        // 96pt 的大标题只剩一两根细线，再被描边一包就「发虚发灰」（实跑放大取证确认）。
        // 这里用 FontVariation 取 wght 轴做半粗/中粗，不动 HudTheme.CreateDisplayFont /
        // CreateUiFont 的返回值类型（AUD-827 / AUD-828 要求它们仍返回 FontFile 本身）。
        private static Font? _displayBold;
        private static Font? _uiSemibold;

        /// <summary>展示字体半粗变体（wght 600 + 轻微合成加粗）。</summary>
        public static Font DisplayBoldFont()
        {
            if (_displayBold != null)
                return _displayBold;
            var variation = new FontVariation { BaseFont = HudTheme.CreateDisplayFont() };
            var axis = new Godot.Collections.Dictionary();
            axis["wght"] = 700f;
            variation.VariationOpentype = axis;
            variation.VariationEmbolden = 0.08f;
            _displayBold = variation;
            return _displayBold;
        }

        /// <summary>正文中粗变体（wght 500），给菜单项与脚注用。</summary>
        public static Font UiSemiboldFont()
        {
            if (_uiSemibold != null)
                return _uiSemibold;
            var variation = new FontVariation { BaseFont = HudTheme.CreateUiFont() };
            var axis = new Godot.Collections.Dictionary();
            axis["wght"] = 500f;
            variation.VariationOpentype = axis;
            variation.VariationEmbolden = 0.015f;
            _uiSemibold = variation;
            return _uiSemibold;
        }

        // —— 尺度（8pt 栅格）——
        public const int AccentWidth = 76;
        public const int AccentHeight = 3;
        public const int RuleHeight = 1;
        public const int MenuLeft = 300;
        public const int ItemHeight = 52;
        public const int ItemGap = 62;

        /// <summary>普通文字标签（暖白系，配描边）。</summary>
        public static Label MakeLabel(string name, int size, HorizontalAlignment align, Color color)
        {
            var label = HudTheme.MakeLabel(name, size, align);
            label.AddThemeColorOverride("font_color", color);
            label.AddThemeColorOverride("font_outline_color", new Color(0.015f, 0.020f, 0.032f, 0.46f));
            label.AddThemeConstantOverride("outline_size", 4);
            // 关掉 HudTheme 的 1px 黑投影：投影 + 描边叠在一起会在细笔画外糊出一圈灰雾。
            label.AddThemeConstantOverride("shadow_offset_x", 0);
            label.AddThemeConstantOverride("shadow_offset_y", 0);
            return label;
        }

        /// <summary>脚注：12pt 淡灰、无描边、几乎退到画面之后。</summary>
        public static Label MakeFootnote(string name, string text, HorizontalAlignment align)
        {
            var label = HudTheme.MakeLabel(name, FootnoteSize, align);
            label.Text = text;
            label.AddThemeFontOverride("font", UiSemiboldFont());
            label.AddThemeColorOverride("font_color", Footnote);
            label.AddThemeConstantOverride("outline_size", 3);
            label.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.45f));
            return label;
        }

        /// <summary>标题块：金色强调条 + 展示宋体标题 + 暖灰金副标题，作为一个容器返回。</summary>
        public static Control MakeTitleBlock(Control parent, string name, string titleText, string subtitleText,
            int titleSize = TitleSize)
        {
            var block = new Control { Name = name, MouseFilter = Control.MouseFilterEnum.Ignore };
            parent.AddChild(block);

            var accent = new ColorRect
            {
                Name = "Accent",
                Color = new Color(Gold.R, Gold.G, Gold.B, 0.92f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            HudTheme.PlaceTopLeft(accent, 0f, 0f, AccentWidth, AccentHeight);
            block.AddChild(accent);

            float titleH = titleSize * 1.55f;
            var title = MakeLabel("Title", titleSize, HorizontalAlignment.Left, WarmWhite);
            title.Text = titleText;
            title.AddThemeFontOverride("font", DisplayBoldFont());
            title.AddThemeConstantOverride("outline_size", 7);
            HudTheme.PlaceTopLeft(title, 0f, 24f, 900f, titleH);
            block.AddChild(title);

            var subtitle = MakeLabel("Subtitle", SubtitleSize, HorizontalAlignment.Left, new Color(0.84f, 0.80f, 0.70f));
            subtitle.Text = subtitleText;
            HudTheme.PlaceTopLeft(subtitle, 6f, 24f + titleH + 8f, 900f, 30f);
            block.AddChild(subtitle);

            return block;
        }

        /// <summary>底部暗带：上透明 → 下压暗，把底部横排菜单与标题落在稳定底子上。</summary>
        public static Control MakeBottomScrim(Control parent, string name, float strength = 0.78f)
        {
            var gradient = new Gradient();
            gradient.Colors = new Color[]
            {
                new Color(0.006f, 0.009f, 0.017f, 0f),
                new Color(0.006f, 0.009f, 0.017f, 0.10f),
                new Color(0.006f, 0.009f, 0.017f, strength),
            };
            gradient.Offsets = new float[] { 0f, 0.48f, 1f };

            var texture = new GradientTexture2D
            {
                Gradient = gradient,
                Width = 8,
                Height = 512,
                Fill = GradientTexture2D.FillEnum.Linear,
                FillFrom = new Vector2(0f, 0f),
                FillTo = new Vector2(0f, 1f),
            };

            var rect = new TextureRect
            {
                Name = name,
                Texture = texture,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            parent.AddChild(rect);
            return rect;
        }

        /// <summary>菜单项：透明底 + 左对齐文字 + 左侧暖金指示条（悬停延展）。</summary>
        public static MenuItem MakeItem(Control parent, string name, string text)
        {
            var item = new MenuItem { Name = name, Text = text };
            parent.AddChild(item);
            return item;
        }

        /// <summary>横排菜单项：透明底 + 居中文字 + 底部暖金下划线（悬停时整条铺满）。</summary>
        public static MenuItem MakeTab(Control parent, string name, string text)
        {
            var item = new MenuItem { Name = name, Text = text, Layout = MenuItem.LayoutMode.Horizontal };
            parent.AddChild(item);
            return item;
        }

        /// <summary>细分隔线（暖金 22%）。</summary>
        public static ColorRect MakeRule(Control parent, string name, float width)
        {
            var rule = new ColorRect
            {
                Name = name,
                Color = new Color(Gold.R, Gold.G, Gold.B, 0.22f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            HudTheme.PlaceTopLeft(rule, 0f, 0f, width, RuleHeight);
            parent.AddChild(rule);
            return rule;
        }

        /// <summary>暗角层：上暗 → 中透 → 下暗，让 UI 文字落在稳定底子上又不遮画面。</summary>
        public static Control MakeVignette(Control parent, string name)
        {
            var gradient = new Gradient();
            gradient.Colors = new Color[]
            {
                new Color(0.008f, 0.012f, 0.022f, 0.62f),
                new Color(0.008f, 0.012f, 0.022f, 0.05f),
                new Color(0.008f, 0.012f, 0.022f, 0.55f),
            };
            gradient.Offsets = new float[] { 0f, 0.45f, 1f };

            var texture = new GradientTexture2D
            {
                Gradient = gradient,
                Width = 8,
                Height = 512,
                Fill = GradientTexture2D.FillEnum.Linear,
                FillFrom = new Vector2(0f, 0f),
                FillTo = new Vector2(0f, 1f),
            };

            var rect = new TextureRect
            {
                Name = name,
                Texture = texture,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            parent.AddChild(rect);
            return rect;
        }
    }
}
