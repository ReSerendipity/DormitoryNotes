using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// HUD/Panels 的字体与布局真源（P1e 第 12 批）。
    ///
    /// 字体注记（拍板#3）：源仓 ChineseFontApplier 在运行期取系统黑体为 TMP 生成字体——
    /// Godot 侧用 SystemFont 引系统字体名，零资源引入、思路同源。
    /// **P2 资产管线批定型打包字体时，只需替换下面 CreateUiFont() 一行实现**
    /// （改为 load .ttf 的 FontFile），所有 Label 经它取字体，全 HUD 一处切换。
    ///
    /// 布局注记（拍板#4）：全部像素值按源仓 1920×1080 基准逐值直译；
    /// Unity 两画布 match 0.5/1 的差异由全局 stretch（project.godot canvas_items/expand，
    /// 子批 1 已落地）承载，边缘拉伸比例差异不再另设双缩放系统。
    /// 坐标系换算：Unity RectTransform 左下锚 + y 向上为正 → Godot Control y 向下为正，
    /// 垂直翻转统一走 <see cref="UnityY"/>（第 15 批起的单一真源，见其注释）；
    /// 锚点/边距模型同构（Anchor + 四边 Offset）。
    /// </summary>
    public static class HudTheme
    {
        /// <summary>
        /// 统一垂直坐标换算（P1e 第 15 批新增，4b 用户口径）：源仓 Unity「y 正向上」的
        /// 垂直偏移 → Godot「y 正向下」。凡从源仓直译的垂直 offset 一律先过这里，
        /// 不在调用点各自取反——垂直翻转已实证三处（顶底锚/中心锚/左下锚，
        /// 均为窗口截图实证后修正），收敛单一真源后新锚形态不再各自踩坑。
        /// 既有面板行为零变化：HUD 六件的 Place* 组合式换算维持原实现；
        /// PanelFactory 中心锚的内部取反已改为调用本方法（纯收敛，取反语义等价）。
        /// </summary>
        public static float UnityY(float y) => -y;

        /// <summary>
        /// UI 正文字体。2026-12-27 起优先用 OFL 收编的 Noto Sans SC 可变字体（assets/ui/fonts/，
        /// 桌面与 Android 字形固定）；资源缺失时回落原来的系统黑体 SystemFont（SimHei → 雅黑 → Noto → 思源）。
        /// </summary>
        public const string UiFontPath = "res://assets/ui/fonts/NotoSansSC-VF.ttf";

        private static Font? _uiFont;

        public static Font CreateUiFont()
        {
            if (_uiFont != null)
                return _uiFont;

            if (ResourceLoader.Exists(UiFontPath))
            {
                FontFile? file = GD.Load<FontFile>(UiFontPath);
                if (file != null)
                {
                    _uiFont = file;
                    return file;
                }
            }

            var font = new SystemFont
            {
                // SimHei 优先（源仓同款系统黑体），缺字体系统退雅黑/黑体，
                // 再退跨平台常见的开源 CJK 黑体，最后退引擎默认。
                FontNames = new[]
                {
                    "SimHei", "Microsoft YaHei", "黑体",
                    "Noto Sans CJK SC", "Source Han Sans SC", "WenQuanYi Micro Hei",
                },
            };
            _uiFont = font;
            return font;
        }

        /// <summary>
        /// 展示字体（M7AM 结局面板 / boot 标题）：只用于结局标题与数值，给收尾页一点“成绩单/纪念页”
        /// 的纸质气质。2026-12-27 起优先用 OFL 收编的 Noto Serif SC 可变字体（assets/ui/fonts/，
        /// 桌面与 Android 字形固定）；资源缺失时回落原来的系统衬线 SystemFont（思源宋体 → 宋体 → 黑体）。
        /// </summary>
        public const string DisplayFontPath = "res://assets/ui/fonts/NotoSerifSC-VF.ttf";

        private static Font? _displayFont;

        public static Font CreateDisplayFont()
        {
            if (_displayFont != null)
                return _displayFont;

            if (ResourceLoader.Exists(DisplayFontPath))
            {
                FontFile? file = GD.Load<FontFile>(DisplayFontPath);
                if (file != null)
                {
                    _displayFont = file;
                    return file;
                }
            }

            _displayFont = new SystemFont
            {
                FontNames = new[]
                {
                    "Noto Serif CJK SC", "Source Han Serif SC", "STSong", "SimSun", "宋体",
                    "Microsoft YaHei", "SimHei", "Noto Sans CJK SC",
                },
            };
            return _displayFont;
        }

        /// <summary>源仓默认白字（建造段 AddText 的字色）。</summary>
        public static readonly Color TextColor = new(0.92f, 0.92f, 0.92f, 1f);

        // ── P9-D3 可访问性（2026-11-18）：字号档 + 高对比 ──
        /// <summary>当前字号比例（1.0 / 1.25 / 1.5），由 UiSettings 读档或设置面板写入。</summary>
        public static float FontScale { get; private set; } = 1f;

        /// <summary>高对比：提高所有玻璃/窗口底板的 α 与边线亮度（正文色不变）。</summary>
        public static bool HighContrast { get; private set; }

        /// <summary>动效开关：false 时通知条/任务面板/按钮补间直接落终值，不做淡入淡出。</summary>
        public static bool MotionEnabled { get; private set; } = true;

        /// <summary>GUI 启动时在 HUD 建造前调用一次；headless 不调用，保持默认 100%。</summary>
        public static void LoadPersistedAccessibility()
        {
            if (UiSettings.TryLoad(out float scale, out bool highContrast, out bool motion))
            {
                FontScale = UiAccessibilityRules.SanitizeScale(scale);
                HighContrast = highContrast;
                MotionEnabled = motion;
            }
        }

        /// <summary>运行时动效开关：只改全局值，三个 Tween 调用点各自读取并短路。</summary>
        public static void SetMotionEnabled(bool enabled)
        {
            MotionEnabled = enabled;
        }

        /// <summary>源字号 → 应用当前档位的实际像素。所有 HudTheme 文本共用。</summary>
        public static int ScaledFontSize(int basePixels)
        {
            return Mathf.Max(8, Mathf.RoundToInt(basePixels * FontScale));
        }

        /// <summary>运行时切档：先改全局值，再刷新已建树的 Label/RichTextLabel/Button，
        /// 最后派发 IFontScaleAware 重排布局（2026-12-29：只放大字号不重排会让 HUD 时间块/
        /// 主菜单标题/结局正文在 125%/150% 档叠字）。</summary>
        public static void SetFontScale(Node? root, float scale)
        {
            FontScale = UiAccessibilityRules.SanitizeScale(scale);
            if (root != null)
            {
                ApplyFontScaleRecursive(root);
                FontScaleLayout.ApplyRecursive(root, FontScale);
            }
        }

        /// <summary>运行时切对比档：改全局值并刷新已建树面板的圆角底与边线。</summary>
        public static void SetHighContrast(Node? root, bool highContrast)
        {
            HighContrast = highContrast;
            if (root != null)
                ApplyContrastRecursive(root);
        }

        private static void ApplyFontScaleRecursive(Node node)
        {
            switch (node)
            {
                case Label label when label.HasMeta("p9_base_font"):
                    label.AddThemeFontSizeOverride("font_size",
                        ScaledFontSize(label.GetMeta("p9_base_font").AsInt32()));
                    break;
                case RichTextLabel rich when rich.HasMeta("p9_base_font"):
                    rich.AddThemeFontSizeOverride("normal_font_size",
                        ScaledFontSize(rich.GetMeta("p9_base_font").AsInt32()));
                    break;
                case Button button when button.HasMeta("p9_base_font"):
                    button.AddThemeFontSizeOverride("font_size",
                        ScaledFontSize(button.GetMeta("p9_base_font").AsInt32()));
                    break;
            }

            foreach (Node child in node.GetChildren())
                ApplyFontScaleRecursive(child);
        }

        private static void ApplyContrastRecursive(Node node)
        {
            if (node is Panel panel && panel.HasMeta("p9_bg_alpha")
                && panel.GetThemeStylebox("panel") is StyleBoxFlat style)
            {
                float bgAlpha = panel.GetMeta("p9_bg_alpha").AsSingle();
                float borderAlpha = panel.GetMeta("p9_border_alpha").AsSingle();
                style.BgColor = new Color(style.BgColor.R, style.BgColor.G, style.BgColor.B,
                    ContrastPanelAlpha(bgAlpha));
                style.BorderColor = new Color(style.BorderColor.R, style.BorderColor.G,
                    style.BorderColor.B, ContrastBorderAlpha(borderAlpha));
            }

            foreach (Node child in node.GetChildren())
                ApplyContrastRecursive(child);
        }

        private static float ContrastPanelAlpha(float baseAlpha)
        {
            return HighContrast ? Mathf.Min(1f, baseAlpha + 0.30f) : baseAlpha;
        }

        private static float ContrastBorderAlpha(float baseAlpha)
        {
            return HighContrast ? Mathf.Min(1f, baseAlpha + 0.40f) : baseAlpha;
        }

        // ── P9-D1 主题 token（2026-11-18）：暗玻璃底板 + 冷灰边 + 暖橙强调 ──
        public static readonly Color PanelBg = new(0.045f, 0.065f, 0.085f);
        public static readonly Color PanelBorder = new(0.62f, 0.70f, 0.78f);
        public static readonly Color Accent = new(0.91f, 0.64f, 0.29f);

        // ── 2026-12-19 UI 主题化：深海军蓝玻璃窗 + 暖橙强调 + 幽灵/主按钮 ──
        /// <summary>窗口底色（比 HUD 玻璃更沉的深海军蓝，配合 0.88–0.94 α）。</summary>
        public static readonly Color WindowBg = new(0.050f, 0.070f, 0.098f);
        /// <summary>面板内分隔线 / 次要描边（冷灰 22%）。</summary>
        public static readonly Color DividerColor = new(0.62f, 0.70f, 0.78f, 0.22f);
        /// <summary>操作提示字色（比正文暗一档，不抢正文）。</summary>
        public static readonly Color HintColor = new(0.78f, 0.82f, 0.88f, 0.85f);
        /// <summary>暖橙强调字色（说话人名 / 选项序号 / 当前焦点，亮底可读）。</summary>
        public static readonly Color AccentText = new(0.96f, 0.70f, 0.36f);
        /// <summary>警戒/惩罚字色（P1-2：时段行「(禁足)」等状态标记）——暖红，比源仓 #8B0000
        /// 在深海军蓝玻璃底上亮一档，与 Accent 同属暖色系。</summary>
        public static readonly Color DangerText = new(0.95f, 0.44f, 0.38f);
        /// <summary>次级正文（P1-2：任务卡描述等说明行）——比 TextColor 暗一档的冷灰白。</summary>
        public static readonly Color BodyText = new(0.86f, 0.89f, 0.93f);

        /// <summary>Color → RichText/BBcode 的十六进制色串（#RRGGBB），供 BBCode 内联色标统一取 token。</summary>
        public static string ToHex(Color color) => $"#{color.R8:X2}{color.G8:X2}{color.B8:X2}";

        /// <summary>暖橙强调竖条（面板标题 / 说话人左侧装饰条）。</summary>
        public static ColorRect MakeAccentBar(Control parent, string name, float x, float y,
            float width, float height)
        {
            var bar = new ColorRect
            {
                Name = name,
                Color = Accent,
                Position = new Vector2(x, y),
                Size = new Vector2(width, height),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            parent.AddChild(bar);
            return bar;
        }

        /// <summary>面板内分隔线（冷灰 22%；横向传 width×1，纵向传 1×height）。</summary>
        public static ColorRect MakeDivider(Control parent, string name, float x, float y,
            float width, float height = 1f)
        {
            var line = new ColorRect
            {
                Name = name,
                Color = DividerColor,
                Position = new Vector2(x, y),
                Size = new Vector2(width, height),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            parent.AddChild(line);
            return line;
        }

        /// <summary>幽灵按钮（次要操作）：透明玻璃底 + 1px 冷灰边；悬停/聚焦暖橙描边。</summary>
        public static void ApplyGhostButton(Button button, int fontSize = 16)
        {
            StyleBoxFlat Make(Color bg, Color border) => new()
            {
                BgColor = bg,
                BorderColor = border,
                BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
                CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8,
                CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8,
                ContentMarginLeft = 6f, ContentMarginRight = 6f,
                ContentMarginTop = 2f, ContentMarginBottom = 2f,
            };
            Color borderSoft = new(PanelBorder.R, PanelBorder.G, PanelBorder.B, 0.30f);
            Color accentSoft = new(Accent.R, Accent.G, Accent.B, 0.85f);
            StyleBoxFlat normal = Make(new Color(1f, 1f, 1f, 0.05f), borderSoft);
            StyleBoxFlat hover = Make(new Color(Accent.R, Accent.G, Accent.B, 0.16f), accentSoft);
            StyleBoxFlat pressed = Make(new Color(Accent.R, Accent.G, Accent.B, 0.30f), Accent);
            StyleBoxFlat disabled = Make(new Color(1f, 1f, 1f, 0.02f),
                new Color(PanelBorder.R, PanelBorder.G, PanelBorder.B, 0.14f));
            button.AddThemeStyleboxOverride("normal", normal);
            button.AddThemeStyleboxOverride("hover", hover);
            button.AddThemeStyleboxOverride("pressed", pressed);
            button.AddThemeStyleboxOverride("focus", hover);
            button.AddThemeStyleboxOverride("disabled", disabled);
            button.AddThemeColorOverride("font_color", new Color(0.90f, 0.92f, 0.95f));
            button.AddThemeColorOverride("font_hover_color", new Color(1f, 0.93f, 0.82f));
            button.AddThemeColorOverride("font_pressed_color", Accent);
            button.AddThemeColorOverride("font_focus_color", new Color(1f, 0.93f, 0.82f));
            button.AddThemeColorOverride("font_disabled_color", new Color(0.62f, 0.66f, 0.72f, 0.55f));
            button.AddThemeFontOverride("font", CreateUiFont());
            button.AddThemeFontSizeOverride("font_size", ScaledFontSize(fontSize));
            button.SetMeta("p9_base_font", fontSize);
        }

        /// <summary>主按钮（主操作）：暖橙实底 + 深色字；悬停提亮、禁用退成冷灰。</summary>
        public static void ApplyPrimaryButton(Button button, int fontSize = 20)
        {
            StyleBoxFlat Make(Color bg) => new()
            {
                BgColor = bg,
                CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8,
                CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8,
                ContentMarginLeft = 6f, ContentMarginRight = 6f,
                ContentMarginTop = 2f, ContentMarginBottom = 2f,
            };
            StyleBoxFlat normal = Make(new Color(Accent.R, Accent.G, Accent.B, 0.95f));
            StyleBoxFlat hover = Make(new Color(1f, 0.74f, 0.40f, 1f));
            StyleBoxFlat pressed = Make(new Color(Accent.R * 0.86f, Accent.G * 0.86f, Accent.B * 0.86f, 1f));
            button.AddThemeStyleboxOverride("normal", normal);
            button.AddThemeStyleboxOverride("hover", hover);
            button.AddThemeStyleboxOverride("pressed", pressed);
            button.AddThemeStyleboxOverride("focus", hover);
            button.AddThemeStyleboxOverride("disabled", Make(new Color(0.62f, 0.70f, 0.78f, 0.18f)));
            Color dark = new(0.06f, 0.07f, 0.09f);
            button.AddThemeColorOverride("font_color", dark);
            button.AddThemeColorOverride("font_hover_color", dark);
            button.AddThemeColorOverride("font_pressed_color", dark);
            button.AddThemeColorOverride("font_focus_color", dark);
            button.AddThemeColorOverride("font_disabled_color", new Color(0.62f, 0.66f, 0.72f, 0.60f));
            button.AddThemeFontOverride("font", CreateUiFont());
            button.AddThemeFontSizeOverride("font_size", ScaledFontSize(fontSize));
            button.SetMeta("p9_base_font", fontSize);
        }

        /// <summary>
        /// 2026-12-29（UI 审查收口）：音量滑杆统一深色主题皮肤。
        /// Godot 默认 HSlider 是白细轨 + 白圆点，放在深海军蓝窗口里格格不入；
        /// 这里只覆写 StyleBox（暗轨 + 暖橙已填段）与 grabber 图标，不改范围/步进/信号。
        /// </summary>
        public static void ApplySliderTheme(HSlider slider)
        {
            StyleBoxFlat track = new()
            {
                BgColor = new Color(1f, 1f, 1f, 0.10f),
                BorderColor = new Color(PanelBorder.R, PanelBorder.G, PanelBorder.B, 0.26f),
                BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
                CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4,
                CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4,
                ContentMarginTop = 3f, ContentMarginBottom = 3f,
            };
            StyleBoxFlat fill = new()
            {
                BgColor = new Color(Accent.R, Accent.G, Accent.B, 0.82f),
                CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4,
                CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4,
            };
            StyleBoxFlat fillHover = new()
            {
                BgColor = new Color(1f, 0.74f, 0.40f, 0.95f),
                CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4,
                CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4,
            };
            slider.AddThemeStyleboxOverride("slider", track);
            slider.AddThemeStyleboxOverride("grabber_area", fill);
            slider.AddThemeStyleboxOverride("grabber_area_highlight", fillHover);
            slider.AddThemeIconOverride("grabber",
                MakeGrabberTexture(18, new Color(0.95f, 0.92f, 0.84f), Accent));
            slider.AddThemeIconOverride("grabber_highlight",
                MakeGrabberTexture(18, new Color(1f, 0.95f, 0.86f), new Color(1f, 0.74f, 0.40f)));
            slider.AddThemeIconOverride("grabber_disabled",
                MakeGrabberTexture(18, new Color(0.55f, 0.58f, 0.62f, 0.7f),
                    new Color(0.55f, 0.58f, 0.62f, 0.7f)));
        }

        /// <summary>滑杆圆点：暖橙描边 + 米白实心的 18×18 抗锯齿圆片（运行时生成，无外部资源）。</summary>
        private static ImageTexture MakeGrabberTexture(int size, Color fill, Color ring)
        {
            float center = (size - 1) * 0.5f;
            float outer = size * 0.5f - 0.5f;
            float inner = outer - 2.4f;
            byte[] bytes = new byte[size * size * 4];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp(outer + 0.5f - d, 0f, 1f);
                    float innerMix = Mathf.Clamp(inner + 0.5f - d, 0f, 1f);
                    Color c = ring.Lerp(fill, innerMix);
                    int i = (y * size + x) * 4;
                    bytes[i + 0] = (byte)Mathf.RoundToInt(Mathf.Clamp(c.R, 0f, 1f) * 255f);
                    bytes[i + 1] = (byte)Mathf.RoundToInt(Mathf.Clamp(c.G, 0f, 1f) * 255f);
                    bytes[i + 2] = (byte)Mathf.RoundToInt(Mathf.Clamp(c.B, 0f, 1f) * 255f);
                    bytes[i + 3] = (byte)Mathf.RoundToInt(Mathf.Clamp(alpha * c.A, 0f, 1f) * 255f);
                }
            }
            Image image = Image.CreateFromData(size, size, false, Image.Format.Rgba8, bytes);
            return ImageTexture.CreateFromImage(image);
        }

        /// <summary>
        /// P9-D1 暗玻璃底板：圆角 Panel + 1px 冷灰边；MouseFilter 恒 Ignore，
        /// 不改变既有 HUD 的命中/布局，只做可读性底衬。
        /// </summary>
        public static Panel MakeGlassPanel(string name, Vector2 size, int radius,
            float alpha = 0.55f, bool border = true)
        {
            float borderAlpha = 0.22f;
            var style = new StyleBoxFlat
            {
                BgColor = new Color(PanelBg.R, PanelBg.G, PanelBg.B, ContrastPanelAlpha(alpha)),
                BorderColor = new Color(PanelBorder.R, PanelBorder.G, PanelBorder.B,
                    ContrastBorderAlpha(borderAlpha)),
                BorderWidthLeft = border ? 1 : 0,
                BorderWidthTop = border ? 1 : 0,
                BorderWidthRight = border ? 1 : 0,
                BorderWidthBottom = border ? 1 : 0,
                CornerRadiusTopLeft = radius,
                CornerRadiusTopRight = radius,
                CornerRadiusBottomLeft = radius,
                CornerRadiusBottomRight = radius,
            };
            var panel = new Panel
            {
                Name = name,
                Size = size,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            panel.SetMeta("p9_bg_alpha", alpha);
            panel.SetMeta("p9_border_alpha", borderAlpha);
            panel.AddThemeStyleboxOverride("panel", style);
            return panel;
        }

        /// <summary>
        /// P9-D2 窗口面板：可传自定义底色的圆角 Panel + 1px 冷灰边。
        /// 与 <see cref="MakeGlassPanel"/> 的区别只在底色（HUD 底衬固定 PanelBg；
        /// 面板窗口按各面板原底色/不透明度落地）。MouseFilter 与窗口 Box 一致交给宿主，
        /// 这里固定 Ignore，避免改变既有按钮命中。
        /// P9-D3：高对比档在此把底 α 提高 0.30、边线提高 0.40（封顶 1.0）。
        /// </summary>
        public static Panel MakeRoundedPanel(string name, Vector2 size, int radius, Color bg,
            bool border = true, float borderAlpha = 0.30f)
        {
            var style = new StyleBoxFlat
            {
                BgColor = new Color(bg.R, bg.G, bg.B, ContrastPanelAlpha(bg.A)),
                BorderColor = new Color(PanelBorder.R, PanelBorder.G, PanelBorder.B,
                    ContrastBorderAlpha(borderAlpha)),
                BorderWidthLeft = border ? 1 : 0,
                BorderWidthTop = border ? 1 : 0,
                BorderWidthRight = border ? 1 : 0,
                BorderWidthBottom = border ? 1 : 0,
                CornerRadiusTopLeft = radius,
                CornerRadiusTopRight = radius,
                CornerRadiusBottomLeft = radius,
                CornerRadiusBottomRight = radius,
            };
            var panel = new Panel
            {
                Name = name,
                Size = size,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            panel.SetMeta("p9_bg_alpha", bg.A);
            panel.SetMeta("p9_border_alpha", borderAlpha);
            panel.AddThemeStyleboxOverride("panel", style);
            return panel;
        }

        /// <summary>
        /// Unity NewRect(anchorMin, anchorMax, pivot, anchoredPosition, size) 的直译：
        /// 顶部/底部/中央锚四边展开为 Godot 的四边 Offset（含 y 向取反）。
        /// 本 HUD 六件只用四种锚形态，逐形态直译（不做通用换算器——过度设计）。
        /// </summary>
        public static void PlaceTopLeft(Control control, float x, float topOffset, float width, float height)
        {
            // Unity: anchor(0,1)（y=1 为顶）→ Godot 垂直锚 0 为顶（两侧相反，截图验证实证后修正）
            control.AnchorLeft = 0f; control.AnchorTop = 0f; control.AnchorRight = 0f; control.AnchorBottom = 0f;
            control.OffsetLeft = x; control.OffsetRight = x + width;
            control.OffsetTop = topOffset; control.OffsetBottom = topOffset + height;
        }

        public static void PlaceTopRight(Control control, float rightOffset, float topOffset, float width, float height)
        {
            // Unity: anchor(1,1) pivot(1,1) → Godot 顶缘锚
            control.AnchorLeft = 1f; control.AnchorTop = 0f; control.AnchorRight = 1f; control.AnchorBottom = 0f;
            control.OffsetLeft = -rightOffset - width; control.OffsetRight = -rightOffset;
            control.OffsetTop = topOffset; control.OffsetBottom = topOffset + height;
        }

        public static void PlaceBottomCenter(Control control, float bottomOffset, float width, float height)
        {
            // Unity: anchor(0.5,0) pivot(0.5,0)（y=0 为底）→ Godot 底缘锚=1；
            // offset 相对底缘为负向上
            control.AnchorLeft = 0.5f; control.AnchorTop = 1f; control.AnchorRight = 0.5f; control.AnchorBottom = 1f;
            control.OffsetLeft = -width / 2f; control.OffsetRight = width / 2f;
            control.OffsetTop = -(bottomOffset + height); control.OffsetBottom = -bottomOffset;
        }

        public static void PlaceCenter(Control control, float yBelowCenter, float width, float height)
        {
            // Unity: anchor(0.5,0.5) pivot(0.5,0.5) anchored(0, -yBelowCenter)
            control.AnchorLeft = 0.5f; control.AnchorTop = 0.5f; control.AnchorRight = 0.5f; control.AnchorBottom = 0.5f;
            control.OffsetLeft = -width / 2f; control.OffsetRight = width / 2f;
            control.OffsetTop = yBelowCenter - height / 2f; control.OffsetBottom = yBelowCenter + height / 2f;
        }

        public static void PlaceRightEdge(Control control, float rightOffset, float yAboveCenter, float width, float height)
        {
            // Unity: anchor(1,0.5) pivot(1,0.5) anchored(-rightOffset, yAboveCenter)
            control.AnchorLeft = 1f; control.AnchorTop = 0.5f; control.AnchorRight = 1f; control.AnchorBottom = 0.5f;
            control.OffsetLeft = -rightOffset - width; control.OffsetRight = -rightOffset;
            control.OffsetTop = yAboveCenter - height / 2f; control.OffsetBottom = yAboveCenter + height / 2f;
        }

        // ── 以下三个形态为 P1e 第 15 批新增（4b 四面板需要的锚形态）──

        /// <summary>顶中锚（源仓 anchor(0.5,1)/pivot(0.5,1)，offset y 负=向下）：
        /// Godot 顶中锚=0.5,0（垂直锚 0 为顶）；topOffset 为顶缘下移量。</summary>
        public static void PlaceTopCenter(Control control, float topOffset, float width, float height)
        {
            control.AnchorLeft = 0.5f; control.AnchorTop = 0f;
            control.AnchorRight = 0.5f; control.AnchorBottom = 0f;
            control.OffsetLeft = -width / 2f; control.OffsetRight = width / 2f;
            control.OffsetTop = topOffset; control.OffsetBottom = topOffset + height;
        }

        /// <summary>左底锚（源仓 anchor(0,0)/pivot(0,0)，y 正=向上）：Godot 左底锚=0,1；
        /// bottomOffset 为底缘上移量（经 UnityY 口径：源仓「距底缘向上 b」）。</summary>
        public static void PlaceBottomLeft(Control control, float x, float bottomOffset, float width, float height)
        {
            control.AnchorLeft = 0f; control.AnchorTop = 1f;
            control.AnchorRight = 0f; control.AnchorBottom = 1f;
            control.OffsetLeft = x; control.OffsetRight = x + width;
            control.OffsetTop = UnityY(bottomOffset) - height; control.OffsetBottom = UnityY(bottomOffset);
        }

        /// <summary>右底锚（源仓 anchor(1,1)/pivot(1,1)，offset(-r,-b)：r=距右缘、b=距底缘）。</summary>
        public static void PlaceBottomRight(Control control, float rightOffset, float bottomOffset, float width, float height)
        {
            control.AnchorLeft = 1f; control.AnchorTop = 1f;
            control.AnchorRight = 1f; control.AnchorBottom = 1f;
            control.OffsetLeft = -rightOffset - width; control.OffsetRight = -rightOffset;
            control.OffsetTop = UnityY(bottomOffset) - height; control.OffsetBottom = UnityY(bottomOffset);
        }

        /// <summary>源仓 AddText 的直译：Label + 默认字色 + 对齐（纯文本）。</summary>
        public static Label MakeLabel(string name, int fontSize, HorizontalAlignment alignment)
        {
            var label = new Label
            {
                Name = name,
                HorizontalAlignment = alignment,
            };
            label.AddThemeFontOverride("font", CreateUiFont());
            label.AddThemeFontSizeOverride("font_size", ScaledFontSize(fontSize));
            label.SetMeta("p9_base_font", fontSize);
            label.AddThemeColorOverride("font_color", TextColor);
            // P9-D1：1px 投影，亮天空/暗墙面两种背景下都不糊。
            label.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.72f));
            label.AddThemeConstantOverride("shadow_offset_x", 1);
            label.AddThemeConstantOverride("shadow_offset_y", 2);
            return label;
        }

        /// <summary>
        /// 富文本行（源仓 TMP &lt;color=...&gt; 富文本的直译）：Godot 的 Label 不解析
        /// 富文本，时段行这类带内联色标的用 RichTextLabel（bbcode_enabled）承载。
        /// </summary>
        public static RichTextLabel MakeRichLabel(string name, int fontSize, HorizontalAlignment alignment)
        {
            var label = new RichTextLabel
            {
                Name = name,
                BbcodeEnabled = true,
                ScrollActive = false,
                // RichTextLabel 不吃 font_size 主题覆盖的行高约束，尺寸由布局给定
            };
            label.AddThemeFontOverride("normal_font", CreateUiFont());
            label.AddThemeFontSizeOverride("normal_font_size", ScaledFontSize(fontSize));
            label.SetMeta("p9_base_font", fontSize);
            label.AddThemeColorOverride("default_color", TextColor);
            return label;
        }

        /// <summary>源仓纯色 Image 的直译。</summary>
        public static ColorRect MakeColorRect(string name, Color color)
        {
            return new ColorRect { Name = name, Color = color, MouseFilter = Control.MouseFilterEnum.Ignore };
        }
    }
}
