using Godot;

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

        /// <summary>UI 正文字体（一行切换点，见类头注记）。</summary>
        public static Font CreateUiFont()
        {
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
            return font;
        }

        /// <summary>源仓默认白字（建造段 AddText 的字色）。</summary>
        public static readonly Color TextColor = new(0.92f, 0.92f, 0.92f, 1f);

        // ── P9-D1 主题 token（2026-11-18）：暗玻璃底板 + 冷灰边 + 暖橙强调 ──
        public static readonly Color PanelBg = new(0.045f, 0.065f, 0.085f);
        public static readonly Color PanelBorder = new(0.62f, 0.70f, 0.78f);
        public static readonly Color Accent = new(0.91f, 0.64f, 0.29f);

        /// <summary>
        /// P9-D1 暗玻璃底板：圆角 Panel + 1px 冷灰边；MouseFilter 恒 Ignore，
        /// 不改变既有 HUD 的命中/布局，只做可读性底衬。
        /// </summary>
        public static Panel MakeGlassPanel(string name, Vector2 size, int radius,
            float alpha = 0.55f, bool border = true)
        {
            var style = new StyleBoxFlat
            {
                BgColor = new Color(PanelBg.R, PanelBg.G, PanelBg.B, alpha),
                BorderColor = new Color(PanelBorder.R, PanelBorder.G, PanelBorder.B, 0.22f),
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
            panel.AddThemeStyleboxOverride("panel", style);
            return panel;
        }

        /// <summary>
        /// P9-D2 窗口面板：可传自定义底色的圆角 Panel + 1px 冷灰边。
        /// 与 <see cref="MakeGlassPanel"/> 的区别只在底色（HUD 底衬固定 PanelBg；
        /// 面板窗口按各面板原底色/不透明度落地）。MouseFilter 与窗口 Box 一致交给宿主，
        /// 这里固定 Ignore，避免改变既有按钮命中。
        /// </summary>
        public static Panel MakeRoundedPanel(string name, Vector2 size, int radius, Color bg,
            bool border = true, float borderAlpha = 0.30f)
        {
            var style = new StyleBoxFlat
            {
                BgColor = bg,
                BorderColor = new Color(PanelBorder.R, PanelBorder.G, PanelBorder.B, borderAlpha),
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
            label.AddThemeFontSizeOverride("font_size", fontSize);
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
            label.AddThemeFontSizeOverride("normal_font_size", fontSize);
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
