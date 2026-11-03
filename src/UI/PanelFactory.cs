using Godot;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 面板工厂（P1e 第 14 批）：源仓 SceneSetupTool 的 CreateCenteredButton 与
    /// 二次确认卡（MainMenu/SavePanel 两处同款）的统一直译——按用户口径
    /// 「按钮工厂与二次确认卡按源仓语义统一实现，别各写一套」。
    ///
    /// 直译口径：按钮＝白 14% 底（源仓 Image color(1,1,1,0.14)）+ 20pt 白字居中，
    /// 底色经 StyleBoxFlat 覆写 Button 的 normal 态（hover/pressed 用引擎默认过渡，
    /// 等价源仓 Button 默认 ColorTint，注记）；确认卡＝720×260 黑 98% 底 +
    /// 文案 18pt 顶部 + 确定/取消（-90/+90, -78）。
    /// </summary>
    public static class PanelFactory
    {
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

            var style = new StyleBoxFlat
            {
                BgColor = new Color(1f, 1f, 1f, 0.14f),
                ContentMarginLeft = 0f, ContentMarginRight = 0f,
                ContentMarginTop = 0f, ContentMarginBottom = 0f,
            };
            button.AddThemeStyleboxOverride("normal", style);
            button.AddThemeStyleboxOverride("hover", style);
            button.AddThemeStyleboxOverride("pressed", style);
            button.AddThemeStyleboxOverride("disabled", style);
            button.AddThemeFontOverride("font", HudTheme.CreateUiFont());
            button.AddThemeFontSizeOverride("font_size", 20);
            button.AddThemeColorOverride("font_color", HudTheme.TextColor);
            button.AddThemeColorOverride("font_disabled_color", new Color(0.55f, 0.55f, 0.55f, 1f));

            parent.AddChild(button);
            return button;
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

            var style = new StyleBoxFlat
            {
                BgColor = new Color(1f, 1f, 1f, 0.12f),
                ContentMarginLeft = 0f, ContentMarginRight = 0f,
                ContentMarginTop = 0f, ContentMarginBottom = 0f,
            };
            button.AddThemeStyleboxOverride("normal", style);
            button.AddThemeStyleboxOverride("hover", style);
            button.AddThemeStyleboxOverride("pressed", style);
            button.AddThemeStyleboxOverride("disabled", style);
            button.AddThemeFontOverride("font", HudTheme.CreateUiFont());
            button.AddThemeFontSizeOverride("font_size", 20);
            button.AddThemeColorOverride("font_color", HudTheme.TextColor);
            button.AddThemeColorOverride("font_disabled_color", new Color(0.55f, 0.55f, 0.55f, 1f));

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

            var bg = HudTheme.MakeColorRect("Background", new Color(0.02f, 0.02f, 0.03f, 0.98f));
            bg.Position = Vector2.Zero;
            bg.Size = new Vector2(720f, 260f);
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
    }
}
