using Godot;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// HUD 画布程序化搭建（P1e 第 12 批）。对应源仓 SceneSetupTool.CreateHud 段的
    /// 逐值直译（布局/字号/色值/文案一律不改，锚点模型见 HudTheme 类头注记）：
    /// HUD Canvas（ScreenSpaceOverlay，layer 1）→ CanvasLayer(1)。
    /// NoticePanel 例外：源仓把它建在 Panels 画布（HUD 会被整体禁用而背包提示
    /// 必须能弹），Godot 侧同语义建到 layer=10 的 Panels CanvasLayer。
    /// </summary>
    public static class HudCanvasBuilder
    {
        // 触屏端不预设键盘/鼠标：底部提示换成返回键与右上暂停键，避免出现 Esc 误导。
        // 2026-12-29 阶段 6：改 public，地图/任务本子浮层提示与右上图标同一判定口径。
        public static bool MobileUi =>
            DisplayServer.GetName() == "android" || OS.HasFeature("mobile");

        /// <summary>
        /// 右上四图标下的标签文案（2026-12-29 UI 审查）：桌面显示「键名 动作」，
        /// 移动端只显示动作名——安卓真机上不该再出现 Tab/J/M/O 这类键盘键名。
        /// 纯函数，供 xUnit 直测。
        /// </summary>
        public static string IconLabelText(bool mobile, string key, string name) =>
            mobile ? name : key + " " + name;

        /// <summary>地图浮层底部提示（2026-12-29 导航审查·阶段 6）：桌面带 M 键名，移动端只说返回键。</summary>
        public static string MapHintText(bool mobile) => mobile
            ? "返回键 关闭 · 示意图，方位以左上罗盘为准 · 红菱形是当前目标"
            : "M 关闭 · 示意图，方位以左上罗盘为准 · 红菱形是当前目标";

        /// <summary>任务本子底部提示（2026-12-29 导航审查·阶段 6）：桌面 J/Esc，移动端只说返回键。</summary>
        public static string QuestLogHintText(bool mobile) => mobile
            ? "返回键 合上本子 · 同一时间只想着一件事"
            : "J/Esc 合上本子 · 同一时间只想着一件事";

        /// <summary>建造整个 HUD（HUD 层 + Panels 层的 NoticePanel），返回总控。</summary>
        public static HUDManager Build(Node parent)
        {
            var hud = new HUDManager { Name = "HUDCanvas", Layer = 1 };
            bool mobile = DisplayServer.GetName() == "android" || OS.HasFeature("mobile");

            // ── 左上：参考图罗盘 + 时间 + 任务（TopLeft 420×300，左缘内 120px、顶缘内 28px）──
            var topLeft = new Control { Name = "TopLeft" };
            HudTheme.PlaceTopLeft(topLeft, 120f, 28f, 420f, 300f);
            topLeft.MouseFilter = Control.MouseFilterEnum.Ignore;
            hud.AddChild(topLeft);

            // TimeBack 保留原名与“暗玻璃 Panel + 可访问性高对比”口径，改成圆形罗盘底。
            Panel timeBack = HudTheme.MakeGlassPanel("TimeBack", new Vector2(180f, 180f), 90, 0.07f);
            timeBack.Position = Vector2.Zero;
            topLeft.AddChild(timeBack);

            var compass = new HudCompass { Name = "Compass" };
            compass.Position = Vector2.Zero;
            compass.Size = new Vector2(180f, 180f);
            topLeft.AddChild(compass);

            foreach ((string text, Vector2 pos) in new[]
                     {
                         ("N", new Vector2(81f, 3f)),
                         ("E", new Vector2(158f, 79f)),
                         ("S", new Vector2(81f, 158f)),
                         ("W", new Vector2(4f, 79f)),
                     })
            {
                Label cardinal = HudTheme.MakeLabel("Compass" + text, 13, HorizontalAlignment.Center);
                cardinal.Position = pos;
                cardinal.Size = new Vector2(18f, 18f);
                // P1-2：罗盘方位字与提示字同 token（次要读数降一档）
                cardinal.AddThemeColorOverride("font_color", HudTheme.HintColor);
                topLeft.AddChild(cardinal);
            }

            Label time = HudTheme.MakeLabel("TimeDisplay", 30, HorizontalAlignment.Left);
            time.Position = new Vector2(196f, -2f);
            time.Size = new Vector2(196f, 38f);
            topLeft.AddChild(time);

            Label day = HudTheme.MakeLabel("DayDisplay", 16, HorizontalAlignment.Left);
            day.Position = new Vector2(196f, 40f);
            day.Size = new Vector2(200f, 22f);
            topLeft.AddChild(day);

            RichTextLabel period = HudTheme.MakeRichLabel("PeriodDisplay", 15, HorizontalAlignment.Left);
            period.Position = new Vector2(196f, 63f);
            period.Size = new Vector2(200f, 22f);
            topLeft.AddChild(period);

            var timeDisplay = new TimeDisplay { Name = "TimeDisplayNode" };
            topLeft.AddChild(timeDisplay);
            timeDisplay.Bind(time, day, period);
            hud.TimeDisplay = timeDisplay;

            // ── 左上紧凑状态：保留既有三行 Label / 数值绑定，只在罗盘右侧缩小呈现 ──
            Label sanity = HudTheme.MakeLabel("SanityText", 13, HorizontalAlignment.Left);
            sanity.Position = new Vector2(196f, 94f);
            sanity.Size = new Vector2(210f, 18f);
            topLeft.AddChild(sanity);

            Label staminaTop = HudTheme.MakeLabel("StaminaTextTop", 13, HorizontalAlignment.Left);
            staminaTop.Position = new Vector2(196f, 112f);
            staminaTop.Size = new Vector2(210f, 18f);
            topLeft.AddChild(staminaTop);

            Label battery = HudTheme.MakeLabel("BatteryText", 13, HorizontalAlignment.Left);
            battery.Position = new Vector2(196f, 130f);
            battery.Size = new Vector2(210f, 18f);
            topLeft.AddChild(battery);

            // 源仓占位初始文本（建造段 AddText 的字面量）；2026-12-29 三格统一「名称 空格 数值」。
            sanity.Text = "理智 100%";
            staminaTop.Text = "体力 100%";
            battery.Text = "手电 100%";
            // P1-2：三行次级读数统一降一档为 HintColor（原默认 TextColor，与时刻主读数抢视线）
            sanity.AddThemeColorOverride("font_color", HudTheme.HintColor);
            staminaTop.AddThemeColorOverride("font_color", HudTheme.HintColor);
            battery.AddThemeColorOverride("font_color", HudTheme.HintColor);

            // ── 底部左侧体力条（保持 220×8 的可断言 Fill 宽度，锚点改左下）──
            // 桌面按参考图内缩 132px；移动端摇杆占左下，体力条让到摇杆右侧 330px，避免压住「移动」标签。
            float staminaLeft = mobile ? 330f : 132f;
            float staminaFrameLeft = mobile ? 328f : 130f;
            var barBack = HudTheme.MakeColorRect("StaminaBar", new Color(0f, 0f, 0f, 0.55f));
            HudTheme.PlaceBottomLeft(barBack, staminaLeft, 38f, 220f, 8f);
            hud.AddChild(barBack);

            var fill = HudTheme.MakeColorRect("Fill", new Color(0.90f, 0.92f, 0.94f));
            fill.Position = Vector2.Zero;
            fill.Size = new Vector2(220f, 8f); // Filled 横向：宽度即比例
            barBack.AddChild(fill);

            // P9-D1：体力条 1px 圆角外框（透明底，只画边；Fill 仍是可断言的 ColorRect）
            Panel barFrame = HudTheme.MakeGlassPanel("StaminaFrame", new Vector2(224f, 12f), 6, 0f);
            HudTheme.PlaceBottomLeft(barFrame, staminaFrameLeft, 36f, 224f, 12f);
            hud.AddChild(barFrame);

            var staminaGlyph = new HudGlyph
            {
                Name = "StaminaIcon",
                Kind = HudGlyphKind.Stamina,
                Position = new Vector2(20f, -80f),
                Size = new Vector2(28f, 28f),
            };
            barBack.AddChild(staminaGlyph); // 跟随体力条左下锚，不单独占屏
            staminaGlyph.Position = new Vector2(-36f, -10f);

            Label staminaValue = HudTheme.MakeLabel("StaminaValue", 15, HorizontalAlignment.Left);
            HudTheme.PlaceBottomLeft(staminaValue, staminaLeft, 54f, 220f, 22f);
            staminaValue.Text = "100%";
            hud.AddChild(staminaValue);

            var statsBar = new StatsBar { Name = "StatsBarNode" };
            hud.AddChild(statsBar);
            statsBar.Bind(fill, staminaValue, sanity, staminaTop, battery, 220f);
            hud.StatsBar = statsBar;

            // ── 右上：参考图四图标（背包/任务/地图/设置），下方保留紧凑数值 ──
            var topRight = new Control { Name = "TopRight" };
            HudTheme.PlaceTopRight(topRight, 120f, 28f, 320f, 120f);
            topRight.MouseFilter = Control.MouseFilterEnum.Ignore;
            hud.AddChild(topRight);

            // 2026-12-29（UI 审查）：0.02 几乎等于没有底衬，白天亮天空前 11/12pt 小字全靠字影；
            // 抬到 0.26 与其它暗玻璃同系（高对比档仍按 +0.30 叠加）。
            Panel statusBack = HudTheme.MakeGlassPanel("StatusBack", new Vector2(320f, 118f), 12, 0.26f);
            statusBack.Position = Vector2.Zero;
            topRight.AddChild(statusBack);

            var iconKinds = new[]
            {
                (HudGlyphKind.Backpack, "背包", "Tab"),
                (HudGlyphKind.Quest, "本子", "J"),
                (HudGlyphKind.Map, "地图", "M"),
                (HudGlyphKind.Settings, "设置", "O"),
            };
            for (int i = 0; i < iconKinds.Length; i++)
            {
                float x = 2f + i * 78f;
                var glyph = new HudGlyph
                {
                    Name = "Icon" + (i + 1),
                    Kind = iconKinds[i].Item1,
                    Position = new Vector2(x + 14f, 6f),
                    Size = new Vector2(38f, 38f),
                };
                topRight.AddChild(glyph);

                Label iconLabel = HudTheme.MakeLabel("IconLabel" + (i + 1), 12, HorizontalAlignment.Center);
                iconLabel.Position = new Vector2(x, 45f);
                iconLabel.Size = new Vector2(66f, 20f);
                // 桌面「Tab 背包」；移动端只显示「背包」（安卓没有 Tab/J/M/O）。
                iconLabel.Text = IconLabelText(MobileUi, iconKinds[i].Item3, iconKinds[i].Item2);
                topRight.AddChild(iconLabel);

                // 整格透明按钮：图标和文字不再只是装饰；键盘快捷键仍由 HudHotkeys 处理。
                int iconIndex = i;
                var hit = new Button
                {
                    Name = "IconButton" + (i + 1),
                    Flat = true,
                    Position = new Vector2(x, 4f),
                    Size = new Vector2(66f, 64f),
                    FocusMode = Control.FocusModeEnum.None,
                    TooltipText = IconLabelText(MobileUi, iconKinds[i].Item3, iconKinds[i].Item2),
                };
                hit.Pressed += () =>
                {
                    var hotkeys = HudHotkeys.Instance;
                    if (hotkeys == null)
                        return;
                    if (iconIndex == 0) hotkeys.OpenInventoryFromHud();
                    else if (iconIndex == 1) hotkeys.ToggleQuestFromHud();
                    else if (iconIndex == 2) hotkeys.ToggleMapFromHud();
                    else hotkeys.ToggleSettingsFromHud();
                };
                topRight.AddChild(hit);
            }

            // 三行数值缩成图标下的一行，保留原节点路径与事件绑定。
            sanity.Reparent(topRight);
            sanity.Position = new Vector2(6f, 86f);
            sanity.Size = new Vector2(92f, 20f);
            sanity.HorizontalAlignment = HorizontalAlignment.Center;
            sanity.AddThemeFontSizeOverride("font_size", 12);

            staminaTop.Reparent(topRight);
            staminaTop.Position = new Vector2(102f, 86f);
            staminaTop.Size = new Vector2(92f, 20f);
            staminaTop.HorizontalAlignment = HorizontalAlignment.Center;
            staminaTop.AddThemeFontSizeOverride("font_size", 12);

            battery.Reparent(topRight);
            battery.Position = new Vector2(198f, 86f);
            battery.Size = new Vector2(96f, 20f);
            battery.HorizontalAlignment = HorizontalAlignment.Center;
            battery.AddThemeFontSizeOverride("font_size", 12);

            // ── 右下：PC 按 T44 显示键位提示；移动端操作键由 MobileControls 统一绘制 ──
            // 2026-12-28：移除旧移动端装饰圆钮 SprintOrb / CrouchOrb（不可点击、与 MobileControls 的
            // 冲刺/蹲伏键重复）；触屏 6 键 + 摇杆标记现在都走 assets/ui/hud_icons/ 自绘 SVG。
            if (!OS.HasFeature("mobile"))
            {
                // T44：PC 不再画移动端圆钮，改成右下角一行键位提示。
                // 2026-12-27（EXT-01）：接入 Playful Inputs 暗色键帽 SVG
                // （assets/ui/input_icons/playful_keyboard_dark_svg）+ 文字；节点名 KeyHints 保留。
                var keyHints = new HBoxContainer
                {
                    Name = "KeyHints",
                    Alignment = BoxContainer.AlignmentMode.End,
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                    // 2026-12-28：桌面键鼠默认不显示右下角键位条（不占屏；操作说明 F1 仍有完整键位表）。
                    Visible = false,
                };
                keyHints.AddThemeConstantOverride("separation", 6);
                HudTheme.PlaceBottomRight(keyHints, 18f, 26f, 300f, 24f);
                hud.AddChild(keyHints);
                AddKeyHint(keyHints, "Keyboard_Shift_vector.svg", "冲刺", false);
                AddKeyHint(keyHints, "Keyboard_C_vector.svg", "蹲伏", true);
                AddKeyHint(keyHints, "Keyboard_V_vector.svg", "视角", true);

                // 2026-12-27（EXT-01 运行期提示）：手柄键位条，与 KeyHints 同位同锚；
                // 默认隐藏，HUDManager 按 GamepadHands.PadActive 与 KeyHints 二选一显示。
                // 四枚面键与 InputActions 默认手柄映射一致：A 跳、X 交互、B 蹲、Y 切视角。
                var keyHintsPad = new HBoxContainer
                {
                    Name = "KeyHintsPad",
                    Alignment = BoxContainer.AlignmentMode.End,
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                    Visible = false,
                };
                keyHintsPad.AddThemeConstantOverride("separation", 10);
                HudTheme.PlaceBottomRight(keyHintsPad, 18f, 26f, 300f, 24f);
                hud.AddChild(keyHintsPad);
                AddPadHint(keyHintsPad, "A", "跳跃");
                AddPadHint(keyHintsPad, "X", "交互");
                AddPadHint(keyHintsPad, "B", "蹲伏");
                AddPadHint(keyHintsPad, "Y", "视角");
            }


            // ── 任务卡（QuestPanel 380×78，左上、罗盘下方 170px；底黑 92%）──
            // 源仓 QuestPanel 脚本挂在带 Image 背景 + CanvasGroup 的面板根对象上，淡入淡出即整块
            // 面板（含底框与文字）。此处同构：QuestPanel 就是根，背景/标题/描述都是它的子节点；
            // 早期版本另建无子节点的 QuestPanelNode 只调它自己的 modulate，背景与文字是兄弟节点，
            // 淡出实际不生效——面板既清不掉、开局也会留一块空的黑色底框（试玩缺陷 2/3）。
            var questRoot = new QuestPanel { Name = "QuestPanel" };
            // 任务卡左缘与罗盘对齐；顶缘 208 = 罗盘顶 28 + 直径 180，避免压住罗盘下缘。
            HudTheme.PlaceTopLeft(questRoot, 120f, 208f, 380f, 78f);
            questRoot.MouseFilter = Control.MouseFilterEnum.Ignore;
            questRoot.Size = new Vector2(380f, 78f);
            hud.AddChild(questRoot);

            // 试玩缺陷 4：底板 α 与源仓同值 0.62，但夜间贴墙时世界的亮暗分界线会透过
            // 底板落成一块斜四边形压住描述行（A/B 实测：透射后仍保留 0.38× 世界对比度）。
            // 面板层修法——提高到 0.92（世界贡献 ≤8%，不再成块），不动世界光照与玩法。
            // P1-2：纯黑直角 ColorRect 换深海军蓝圆角玻璃窗（WindowBg@0.92 + 1px 冷灰描边，
            // 随高对比档自动提亮边/底）；节点名 Background 与 α≥0.9 口径不变。
            Panel questBack = HudTheme.MakeRoundedPanel("Background", new Vector2(380f, 78f), 10,
                new Color(HudTheme.WindowBg.R, HudTheme.WindowBg.G, HudTheme.WindowBg.B, 0.92f),
                borderAlpha: 0.36f);
            questBack.Visible = false;
            questRoot.AddChild(questBack);

            // P9-D1：左侧暖橙强调条（与路灯/黄昏同一色系），黑底不再是一块无源矩形。
            ColorRect questAccent = HudTheme.MakeColorRect("AccentLine",
                new Color(HudTheme.Accent.R, HudTheme.Accent.G, HudTheme.Accent.B, 0.9f));
            questAccent.Position = new Vector2(0f, 8f);
            questAccent.Size = new Vector2(4f, 62f);
            questAccent.Visible = false;
            questRoot.AddChild(questAccent);

            Label questTitle = HudTheme.MakeLabel("QuestTitle", 19, HorizontalAlignment.Left);
            questTitle.Position = new Vector2(2f, 4f);
            questTitle.Size = new Vector2(366f, 28f);
            // P1-2：标题取暖橙强调字 token（原 (1,0.78,0.34)，与 AccentText 同系但偏黄一档）
            questTitle.AddThemeColorOverride("font_color", HudTheme.AccentText);
            // 任务卡没有常驻底板（参考图是直接压在天上），深色建筑前靠细描边
            // 保住文字边缘；只加 4px 半透明黑边，不改字号/位置。
            questTitle.AddThemeConstantOverride("outline_size", 4);
            questTitle.AddThemeColorOverride("font_outline_color",
                new Color(0f, 0f, 0f, 0.55f));
            questRoot.AddChild(questTitle);

            Label questDesc = HudTheme.MakeLabel("QuestDesc", 14, HorizontalAlignment.Left);
            questDesc.Position = new Vector2(4f, 35f);
            questDesc.Size = new Vector2(360f, 38f);
            // 2026-12-29：长任务描述（>25 字）在 360px 内自动换行，高度由 HUDManager 按实测行数增长。
            questDesc.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            // P1-2：描述行取次级正文 token（原 (0.84,0.86,0.88) 直译色）
            questDesc.AddThemeColorOverride("font_color", HudTheme.BodyText);
            questDesc.AddThemeConstantOverride("outline_size", 3);
            questDesc.AddThemeColorOverride("font_outline_color",
                new Color(0f, 0f, 0f, 0.50f));
            questRoot.AddChild(questDesc);

            questRoot.Bind(questTitle, questDesc);
            hud.QuestPanel = questRoot;

            // ── 交互提示（屏中下 60px，320×28，15pt 居中）──
            var promptRoot = new Control { Name = "InteractionPrompt" };
            HudTheme.PlaceCenter(promptRoot, 60f, 320f, 28f);
            promptRoot.MouseFilter = Control.MouseFilterEnum.Ignore;
            hud.AddChild(promptRoot);

            // P9-D1：提示胶囊底（随 promptRoot.Modulate 一起淡入淡出）
            Panel promptBack = HudTheme.MakeGlassPanel("PromptBack", new Vector2(344f, 38f), 19, 0.46f);
            promptBack.Position = new Vector2(-12f, -5f);
            promptRoot.AddChild(promptBack);

            Label promptText = HudTheme.MakeLabel("PromptText", 16, HorizontalAlignment.Center);
            promptText.Position = Vector2.Zero;
            promptText.Size = new Vector2(320f, 28f);
            promptRoot.AddChild(promptText);

            // 2026-12-27（EXT-01 运行期提示）：手柄交互键图标（X），默认隐藏，键鼠态仍是 "[E] 文案"。
            var promptGlyph = new GamepadGlyphView
            {
                Name = "PromptGlyph",
                Token = InteractionPrompt.PadInteractToken,
                Visible = false,
            };
            promptGlyph.Size = GamepadGlyphView.MeasureGlyph(InteractionPrompt.PadInteractToken);
            promptRoot.AddChild(promptGlyph);

            var prompt = new InteractionPrompt { Name = "InteractionPromptNode" };
            promptRoot.AddChild(prompt);
            prompt.Bind(promptText, promptGlyph);
            hud.InteractionPrompt = prompt;

            // P9-D1：屏幕中心准星（纯视觉、无命中逻辑；4 条短刻线，避免实心点糊住目标）
            var crosshair = new Control { Name = "Crosshair" };
            HudTheme.PlaceCenter(crosshair, 0f, 14f, 14f);
            crosshair.MouseFilter = Control.MouseFilterEnum.Ignore;
            Color cr = new(0.94f, 0.94f, 0.92f, 0.62f);
            Color crShadow = new(0f, 0f, 0f, 0.55f);
            ColorRect crHShadow = HudTheme.MakeColorRect("HLineShadow", crShadow);
            crHShadow.Position = new Vector2(1f, 5f);
            crHShadow.Size = new Vector2(12f, 4f);
            crosshair.AddChild(crHShadow);
            ColorRect crVShadow = HudTheme.MakeColorRect("VLineShadow", crShadow);
            crVShadow.Position = new Vector2(5f, 1f);
            crVShadow.Size = new Vector2(4f, 12f);
            crosshair.AddChild(crVShadow);
            ColorRect crH = HudTheme.MakeColorRect("HLine", cr);
            crH.Position = new Vector2(1f, 6f);
            crH.Size = new Vector2(12f, 2f);
            crosshair.AddChild(crH);
            ColorRect crV = HudTheme.MakeColorRect("VLine", cr);
            crV.Position = new Vector2(6f, 1f);
            crV.Size = new Vector2(2f, 12f);
            crosshair.AddChild(crV);
            hud.AddChild(crosshair);

            parent.AddChild(hud);

            // ── NoticePanel：源仓建在 Panels 画布（HUD 禁用时背包提示必须能弹）──
            var panels = new CanvasLayer { Name = "PanelsCanvas", Layer = 10 };
            parent.AddChild(panels);
            BuildDialoguePanel(panels);

            var noticeRoot = new Control { Name = "NoticePanel" };
            HudTheme.PlaceBottomCenter(noticeRoot, 150f, 620f, 40f);
            noticeRoot.MouseFilter = Control.MouseFilterEnum.Ignore;
            panels.AddChild(noticeRoot);

            // P9-D2：提示条从直角黑条改为胶囊（620×40，半径 20）。
            // P1-2：底色由纯黑 62% 改深海军蓝玻璃 WindowBg@0.78 + 1px 冷灰描边，与任务卡/窗口同色系。
            Panel noticeBack = HudTheme.MakeRoundedPanel("Background", new Vector2(620f, 40f), 20,
                new Color(HudTheme.WindowBg.R, HudTheme.WindowBg.G, HudTheme.WindowBg.B, 0.78f),
                borderAlpha: 0.34f);
            noticeRoot.AddChild(noticeBack);

            Label noticeText = HudTheme.MakeLabel("NoticeText", 16, HorizontalAlignment.Center);
            noticeText.Position = Vector2.Zero;
            noticeText.Size = new Vector2(620f, 40f);
            noticeRoot.AddChild(noticeText);

            var notice = new NoticePanel { Name = "NoticePanelNode" };
            noticeRoot.AddChild(notice);
            // 源仓 CanvasGroup 在根物体上：淡入淡出必须作用于宿主根（背景+文本都在其下）
            notice.Bind(noticeText, noticeRoot);

            // ── 距离指示（任务卡下缘、与任务卡左缘对齐，随任务显隐）──
            // 2026-12-29（UI 审查）：旧值 (20, 282) 贴屏幕最左缘、与左上 120 对齐的
            // 时间/罗盘/任务卡错位；改为 x=120、y 留 288（任务卡 78 高 + 2px 间隙的初值，
            // 运行时由 HUDManager.ApplyFontScaleLayout 按任务卡实际高度跟随）。
            var distRoot = new Control { Name = "DistanceIndicator" };
            HudTheme.PlaceTopLeft(distRoot, 120f, 288f, 300f, 24f);
            distRoot.MouseFilter = Control.MouseFilterEnum.Ignore;
            hud.AddChild(distRoot);

            Label distText = HudTheme.MakeLabel("DistanceText", 14, HorizontalAlignment.Left);
            distText.Position = Vector2.Zero;
            distText.Size = new Vector2(300f, 24f);
            // P1-2：距离指示为次级读数，统一 HintColor token
            distText.AddThemeColorOverride("font_color", HudTheme.HintColor);
            distText.AddThemeConstantOverride("outline_size", 3);
            distText.AddThemeColorOverride("font_outline_color",
                new Color(0f, 0f, 0f, 0.50f));
            // 占位文案（源仓同款：出生点在门外约 81m，走近后由事件接管）
            distText.Text = "教学楼入口 81m";
            distRoot.AddChild(distText);

            var indicator = new DistanceIndicator { Name = "DistanceIndicatorNode" };
            distRoot.AddChild(indicator);
            indicator.Bind(distText, distRoot);

            // P11-2 按需显示 + QA-HUDFADE 修正：淡出清单由 HudFadeRules 派生，装配处不再手写。
            // 时刻/星期/时段是日程玩法的主读数，常驻不参与淡出（旧口径把六项全淡出、
            // watch 里却没有 time/day，静止 8s 后玩家读不出任何时间信息）；
            // 理智/体力/手电仍是次级读数，空闲淡出、自身一变即淡回。罗盘与四图标本就常驻。
            (HudFadeSlot Slot, CanvasItem Item)[] fadeSlots =
            {
                (HudFadeSlot.Time, time),
                (HudFadeSlot.Day, day),
                (HudFadeSlot.Period, period),
                (HudFadeSlot.Sanity, sanity),
                (HudFadeSlot.Stamina, staminaTop),
                (HudFadeSlot.Battery, battery),
            };
            var fadable = new System.Collections.Generic.List<CanvasItem>();
            foreach ((HudFadeSlot slot, CanvasItem item) in fadeSlots)
            {
                if (HudFadeRules.IsIdleFadable(slot))
                    fadable.Add(item);
            }
            HudAutoFade.Attach(hud, 8f, fadable, fadable);

            return hud;
        }

        /// <summary>
        /// 对话面板（源仓 CreateDialoguePanel 段逐值直译）：宿主全屏常活 +
        /// Box 底中上方 86px 1120×270 黑 78% 默认隐藏。
        /// </summary>
        private static void BuildDialoguePanel(CanvasLayer panels)
        {
            var host = new Control { Name = "DialoguePanel" };
            host.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            host.MouseFilter = Control.MouseFilterEnum.Ignore;
            panels.AddChild(host);

            // DLG-03：双人机位的 2.35:1 观感——上下各 5.5% 黑边，压在对话框之下，
            // 不挡正文/选项，只在对话面板显示时出现。鼠标穿透。
            // 2026-12-29（UI 审查 P0）：可见性交给 DialoguePanel.Bind 统一管理——默认隐藏，
            // 对话开始（OnStarted）显示、结束（OnEnded）隐藏；此前一直可见，把 HUD 顶/底 5.5%
            // 永久压暗 72%（左上时刻读数 57/255、左下体力条、安卓 move 标记都被吃掉）。
            var letterboxTop = new ColorRect
            {
                Name = "LetterboxTop",
                Color = new Color(0f, 0f, 0f, 0.72f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            letterboxTop.SetAnchorsPreset(Control.LayoutPreset.TopWide);
            letterboxTop.AnchorBottom = 0.055f;
            letterboxTop.OffsetBottom = 0f;
            host.AddChild(letterboxTop);

            var letterboxBottom = new ColorRect
            {
                Name = "LetterboxBottom",
                Color = new Color(0f, 0f, 0f, 0.72f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            letterboxBottom.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
            letterboxBottom.AnchorTop = 0.945f;
            letterboxBottom.OffsetTop = 0f;
            host.AddChild(letterboxBottom);

            // 2026-12-29（UI 审查 P1）：一律按 100% 设计稿建造（1120×370、底上 86），
            // 之后由 DialoguePanel.ApplyFontScaleLayout(HudTheme.FontScale) 按当前字号档重排
            // （宽 1120×s、高 370×s；AUD-262 在 100% 档逐值不变）。
            var box = new Control { Name = "Box" };
            HudTheme.PlaceBottomCenter(box, 86f, 1120f, 370f);
            // D3：面板 Box 保持 STOP，按钮才能在同一层拿到点击；宿主仍为 Ignore。
            box.MouseFilter = Control.MouseFilterEnum.Stop;
            host.AddChild(box);

            // P9-D2：圆角面板；2026-12-19 UI 主题化：深海军蓝玻璃窗（原纯黑 78%）+
            // 暖橙强调条 + 头部细分隔线。
            Panel bg = HudTheme.MakeRoundedPanel("Background", new Vector2(1120f, 370f), 16,
                new Color(0.050f, 0.070f, 0.098f, 0.88f), borderAlpha: 0.42f);
            bg.MouseFilter = Control.MouseFilterEnum.Ignore;
            box.AddChild(bg);
            HudTheme.MakeAccentBar(box, "AccentBar", 22f, 18f, 4f, 26f);
            HudTheme.MakeDivider(box, "HeaderDivider", 24f, 50f, 1072f, 1f);

            Label speaker = HudTheme.MakeLabel("Speaker", 24, HorizontalAlignment.Left);
            speaker.VerticalAlignment = VerticalAlignment.Top;
            speaker.Position = new Vector2(36f, 16f);
            speaker.Size = new Vector2(500f, 32f);
            speaker.MouseFilter = Control.MouseFilterEnum.Ignore;
            speaker.AddThemeColorOverride("font_color", HudTheme.AccentText);
            box.AddChild(speaker);

            Label body = HudTheme.MakeLabel("Body", 22, HorizontalAlignment.Left);
            body.VerticalAlignment = VerticalAlignment.Top;
            body.Position = new Vector2(24f, 54f);
            body.Size = new Vector2(1072f, 110f);
            body.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            body.ClipText = true;
            body.MouseFilter = Control.MouseFilterEnum.Ignore;
            body.AddThemeConstantOverride("line_spacing", 6);
            box.AddChild(body);

            // 6 行选项：DialogueSystem.MaxDisplayedChoices 与行数一致（跑腿选项也在其中）。
            // 序号富文本 → RichTextLabel BBCode（Label 无 BBCode 解析，上批实证）
            var choiceLabels = new RichTextLabel?[6];
            for (int i = 0; i < choiceLabels.Length; i++)
            {
                RichTextLabel choice = HudTheme.MakeRichLabel("Choice_" + i, 20, HorizontalAlignment.Left);
                choice.Position = new Vector2(40f, 170f + i * 27f);
                choice.Size = new Vector2(1040f, 24f);
                choice.MouseFilter = Control.MouseFilterEnum.Ignore;
                box.AddChild(choice);
                choiceLabels[i] = choice;
            }

            // 提示：右下角（源仓 anchor(1,0) pivot(1,0) offset(-16,10)）
            Label hint = HudTheme.MakeLabel("Hint", 16, HorizontalAlignment.Right);
            hint.AnchorLeft = 1f; hint.AnchorRight = 1f; hint.AnchorTop = 1f; hint.AnchorBottom = 1f;
            hint.OffsetLeft = -16f - 260f; hint.OffsetRight = -16f;
            hint.OffsetTop = -(10f + 24f); hint.OffsetBottom = -10f;
            hint.MouseFilter = Control.MouseFilterEnum.Ignore;
            hint.Text = DialoguePanel.HintText(false, false);
            hint.AddThemeColorOverride("font_color", HudTheme.HintColor);
            box.AddChild(hint);

            // D3 告辞：右上角，不压正文/选项；点击走 DialogueSystem.RequestFarewell → EndDialogue
            Button farewell = PanelFactory.MakeTopLeftButton(box, "FarewellButton", "告辞",
                996f, 10f, 96f, 30f);

            // DLG-04：历史/自动/已读跳过三键排在告辞左侧（同一行，不压说话人 500px 区）。
            Button historyButton = PanelFactory.MakeTopLeftButton(box, "HistoryButton", "历史",
                700f, 10f, 68f, 30f);
            Button autoButton = PanelFactory.MakeTopLeftButton(box, "AutoButton", "自动：关",
                776f, 10f, 76f, 30f);
            Button skipButton = PanelFactory.MakeTopLeftButton(box, "SkipButton", "跳过",
                860f, 10f, 68f, 30f);
            // 2026-12-19 UI 主题化：四键改幽灵按钮（透明底 + 细边，悬停暖橙描边）
            HudTheme.ApplyGhostButton(farewell, 15);
            HudTheme.ApplyGhostButton(historyButton, 15);
            HudTheme.ApplyGhostButton(autoButton, 15);
            HudTheme.ApplyGhostButton(skipButton, 15);
            skipButton.Disabled = true;

            // DLG-04 旁白条：贴在对话框上缘之上，只在有动作 beat 时出现。
            var narrationRoot = new Control { Name = "NarrationStrip" };
            narrationRoot.MouseFilter = Control.MouseFilterEnum.Ignore;
            narrationRoot.Visible = false;
            HudTheme.PlaceBottomCenter(narrationRoot, 86f + 370f + 8f, 1120f, 56f);
            host.AddChild(narrationRoot);

            Panel narrationBg = HudTheme.MakeRoundedPanel("Background",
                new Vector2(1120f, 56f), 12, new Color(0.050f, 0.070f, 0.098f, 0.78f));
            narrationBg.MouseFilter = Control.MouseFilterEnum.Ignore;
            narrationRoot.AddChild(narrationBg);

            Label narrationText = HudTheme.MakeLabel("NarrationText", 17, HorizontalAlignment.Left);
            narrationText.Position = new Vector2(24f, 8f);
            narrationText.Size = new Vector2(1072f, 40f);
            narrationText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            narrationText.ClipText = true;
            narrationText.MouseFilter = Control.MouseFilterEnum.Ignore;
            narrationText.AddThemeColorOverride("font_color", new Color(0.82f, 0.85f, 0.90f, 1f));
            narrationRoot.AddChild(narrationText);

            DialogueHistoryPanel historyPanel = BuildDialogueHistoryPanel(panels);

            var panel = new DialoguePanel { Name = "DialoguePanelNode" };
            host.AddChild(panel);
            panel.Bind(box, speaker, body, hint, choiceLabels, farewell,
                narrationRoot, narrationText, historyButton, autoButton, skipButton, historyPanel,
                letterboxTop, letterboxBottom);
            // 按当前字号档重排（100% 档与上面的基准逐值一致；持久化 125/150% 启动即生效）。
            panel.ApplyFontScaleLayout(HudTheme.FontScale);

            // 源仓建造段末行 box.SetActive(false) 的直译：默认隐藏（Bind 后设，
            // 因 Godot _Ready 早于 Bind 跑、Awake 的隐藏不生效——时序差异注记）
            box.Visible = false;
        }

        /// <summary>
        /// DLG-04 对话历史：900×620 不透明模态，只读滚动最近 50 条，
        /// H/Esc/关闭退出；打开时 DialoguePanel 会暂停自动推进。
        /// </summary>
        private static DialogueHistoryPanel BuildDialogueHistoryPanel(CanvasLayer panels)
        {
            var host = new Control { Name = "DialogueHistoryPanel" };
            host.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            host.MouseFilter = Control.MouseFilterEnum.Ignore;
            panels.AddChild(host);

            Control box = MakeWindowBox(host, "Box", 900f, 620f,
                new Color(0.050f, 0.070f, 0.098f, 1f), 16);

            PanelFactory.MakeCenteredLabel(box, "Title", "对话记录", 34, 0f, 255f, 600f, 50f);
            Label count = PanelFactory.MakeCenteredLabel(box, "CountLabel", "最近 0 / 50 条",
                15, 0f, 218f, 600f, 24f);
            count.AddThemeColorOverride("font_color", new Color(0.62f, 0.65f, 0.70f, 1f));

            RichTextLabel text = HudTheme.MakeRichLabel("HistoryText", 18, HorizontalAlignment.Left);
            text.AnchorLeft = 0f; text.AnchorTop = 0f;
            text.AnchorRight = 1f; text.AnchorBottom = 1f;
            text.OffsetLeft = 34f; text.OffsetRight = -34f;
            text.OffsetTop = 118f; text.OffsetBottom = -72f;
            text.ScrollActive = true;
            text.ScrollFollowing = true;
            text.MouseFilter = Control.MouseFilterEnum.Stop;
            text.AddThemeConstantOverride("line_separation", 4);
            box.AddChild(text);

            Button close = PanelFactory.MakeCenteredButton(box, "CloseButton", "关闭",
                0f, -272f, 180f, 44f);

            var panel = new DialogueHistoryPanel { Name = "DialogueHistoryPanelNode" };
            host.AddChild(panel);
            panel.Bind(box, text, count, close);
            box.Visible = false;
            return panel;
        }

        /// <summary>设置面板（源仓 CreateSettingsPanel 段逐值直译）：Box 760×620。</summary>
        public static SettingsPanel BuildSettingsPanel(CanvasLayer panels)
        {
            var host = new Control { Name = "SettingsPanel" };
            host.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            // 源仓语义：全屏宿主只是布局容器（Unity 无 Image/raycastTarget），不拦截输入；
            // 拦截只由打开时的 Box 承担。宿主默认 STOP 会在关闭态吞掉全屏点击。
            host.MouseFilter = Control.MouseFilterEnum.Ignore;
            panels.AddChild(host);
            AddScrim(host);

            // 缺陷 5：设置/存读档是叠在暂停层上的模态面板，源仓 96% 底板会让下层的
            // 「暂停」大字透出成重影（试玩 60/61/64、36/93）。模态底板改为不透明以遮住下层；
            // z 序仍由 EnsureSourcePanelOrder 归位（Pause 在下、模态在上），不另建层级。
            Control box = MakeWindowBox(host, "Box", 760f, 700f,
                new Color(0.050f, 0.070f, 0.098f, 1f), 16);

            PanelFactory.MakeCenteredLabel(box, "Title", "设置", 40, 0f, 240f, 600f, 60f);

            // 2026-12-29（UI 审查）：首两行改回 3×200 栅格——静音 / 全屏 / 改键 同一行（y=150），
            // 可访问性三键下行（y=90），视角三键再下行（y=30）。旧版「静音 320 独占一行 +
            // 全屏 320 & 改键 160 偏右」与下方三列栅格错位。
            Button mute = PanelFactory.MakeCenteredButton(box, "MuteButton", "静音：关", -215f, 150f, 200f, 50f);
            Button fullscreen = PanelFactory.MakeCenteredButton(box, "FullscreenButton", "全屏：开", 0f, 150f, 200f, 50f);
            Button keyBindButton = PanelFactory.MakeCenteredButton(box, "KeyBindButton", "改键", 215f, 150f, 200f, 50f);

            // P9-D3：可访问性三键（字号循环 / 高对比 / 动效），并排放在原音量行上方。
            Button fontScale = PanelFactory.MakeCenteredButton(box, "FontScaleButton",
                Core.UiAccessibilityRules.FontScaleLabel(UI.HudTheme.FontScale),
                -215f, 90f, 200f, 42f);
            Button contrast = PanelFactory.MakeCenteredButton(box, "ContrastButton",
                Core.UiAccessibilityRules.ContrastLabel(UI.HudTheme.HighContrast),
                0f, 90f, 200f, 42f);
            Button motion = PanelFactory.MakeCenteredButton(box, "MotionButton",
                Core.UiAccessibilityRules.MotionLabel(UI.HudTheme.MotionEnabled),
                215f, 90f, 200f, 42f);

            // CTL-04：视角三键（灵敏度 / 第一人称 FOV / 反转 Y）。
            Button sensitivity = PanelFactory.MakeCenteredButton(box, "SensitivityButton",
                Core.ViewSettings.SensitivityLabel(Core.ViewSettings.SensitivityScale),
                -215f, 30f, 200f, 42f);
            Button fov = PanelFactory.MakeCenteredButton(box, "FovButton",
                Core.ViewSettings.FovLabel(Core.ViewSettings.FirstPersonFov),
                0f, 30f, 200f, 42f);
            Button invert = PanelFactory.MakeCenteredButton(box, "InvertButton",
                Core.ViewSettings.InvertLabel(Core.ViewSettings.InvertY),
                215f, 30f, 200f, 42f);

            Label masterLabel = PanelFactory.MakeCenteredLabel(box, "MasterVolumeLabel",
                Core.AudioMix.Label("主音量", World.AudioSettings.Master),
                16, -220f, -72f, 220f, 24f, HorizontalAlignment.Left);
            HSlider master = PanelFactory.MakeCenteredSlider(box, "MasterVolumeSlider",
                120f, -72f, 300f, 24f, World.AudioSettings.Master);
            Label musicLabel = PanelFactory.MakeCenteredLabel(box, "MusicVolumeLabel",
                Core.AudioMix.Label("音乐", World.AudioSettings.Music),
                16, -220f, -108f, 220f, 24f, HorizontalAlignment.Left);
            HSlider music = PanelFactory.MakeCenteredSlider(box, "MusicVolumeSlider",
                120f, -108f, 300f, 24f, World.AudioSettings.Music);
            Label sfxLabel = PanelFactory.MakeCenteredLabel(box, "SfxVolumeLabel",
                Core.AudioMix.Label("音效", World.AudioSettings.Sfx),
                16, -220f, -144f, 220f, 24f, HorizontalAlignment.Left);
            HSlider sfx = PanelFactory.MakeCenteredSlider(box, "SfxVolumeSlider",
                120f, -144f, 300f, 24f, World.AudioSettings.Sfx);

            Button qualityButton = PanelFactory.MakeCenteredButton(box, "QualityButton",
                World.VisualQualitySettings.ButtonLabel(World.VisualQualitySettings.Current),
                0f, -192f, 420f, 42f);
            // 2026-12-29（UI 审查）：三条音量滑杆换深色主题皮肤（暗轨 + 暖橙已填段 + 描边圆点）。
            HudTheme.ApplySliderTheme(master);
            HudTheme.ApplySliderTheme(music);
            HudTheme.ApplySliderTheme(sfx);

            PanelFactory.MakeCenteredLabel(box, "Hint", "字号 / 对比 / 动效 / 视角 / 音量 / 画质 / 改键可调；Esc 或关闭按钮退出",
                14, 0f, -232f, 680f, 24f);

            Button close = PanelFactory.MakeCenteredButton(box, "CloseButton", "关闭", 0f, -300f, 200f, 46f);

            // CTL-04：二级模态先建、settings 后建，再把它抬到 panels 顶层，
            // 打开时压住设置页。默认隐藏，不参与命中。
            KeyBindPanel keyBindPanel = BuildKeyBindPanel(panels);

            var settings = new SettingsPanel { Name = "SettingsPanelNode" };
            host.AddChild(settings);
            settings.Bind(box, close, mute, fullscreen, fontScale, contrast, motion,
                sensitivity, fov, invert, master, music, sfx,
                masterLabel, musicLabel, sfxLabel, qualityButton,
                keyBindButton, keyBindPanel);

            Control? keyBindHost = keyBindPanel.GetParent() as Control;
            if (keyBindHost != null)
                panels.MoveChild(keyBindHost, panels.GetChildCount() - 1);

            box.Visible = false;
            return settings;
        }

        /// <summary>
        /// CTL-04 改键面板：760×640 不透明模态，10 行动作（移动/冲刺/跳跃/蹲/交互/
        /// 对话推进/切视角）。每行「动作名 + 当前键按钮」，另有恢复默认/关闭。
        /// </summary>
        public static KeyBindPanel BuildKeyBindPanel(CanvasLayer panels)
        {
            var host = new Control { Name = "KeyBindPanel" };
            host.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            host.MouseFilter = Control.MouseFilterEnum.Ignore; // 关闭态放行，与 Settings/Save 同口径
            panels.AddChild(host);
            AddScrim(host);

            Control box = MakeWindowBox(host, "Box", 760f, 640f,
                new Color(0.050f, 0.070f, 0.098f, 1f), 16);

            PanelFactory.MakeCenteredLabel(box, "Title", "改键", 40, 0f, 250f, 600f, 60f);
            PanelFactory.MakeCenteredLabel(box, "Hint", "点一行，再按新键；手柄键位保持默认",
                14, 0f, 205f, 680f, 24f);

            var rows = new System.Collections.Generic.Dictionary<string, Button>();
            float y = 158f;
            foreach (Core.KeyBindingDef def in Core.KeyBindingRules.Definitions)
            {
                PanelFactory.MakeCenteredLabel(box, "RowLabel_" + def.Action, def.Label,
                    18, -215f, y, 180f, 30f, HorizontalAlignment.Left);

                Button keyButton = PanelFactory.MakeCenteredButton(box, "Key_" + def.Action,
                    Core.KeyBindingRules.Describe(Core.KeyBindingRules.Get(def.Action)),
                    120f, y, 300f, 34f);
                rows[def.Action] = keyButton;

                y -= 40f;
            }

            Label status = PanelFactory.MakeCenteredLabel(box, "StatusLabel",
                "点动作行后按新键；Esc 取消", 15, 0f, -238f, 660f, 26f);
            status.AddThemeColorOverride("font_color", new Color(0.78f, 0.80f, 0.84f));

            Button reset = PanelFactory.MakeCenteredButton(box, "ResetButton", "恢复默认",
                -110f, -288f, 200f, 44f);
            Button close = PanelFactory.MakeCenteredButton(box, "CloseButton", "关闭",
                120f, -288f, 200f, 44f);

            var panel = new KeyBindPanel { Name = "KeyBindPanelNode" };
            host.AddChild(panel);
            panel.Bind(box, close, reset, status, rows);
            box.Visible = false;
            return panel;
        }

        /// <summary>存读档面板（源仓 CreateSavePanel 段逐值直译）：Box 1200×760。</summary>
        public static SavePanel BuildSavePanel(CanvasLayer panels)
        {
            var host = new Control { Name = "SavePanel" };
            host.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            host.MouseFilter = Control.MouseFilterEnum.Ignore; // 同 SettingsPanel：关闭态放行
            panels.AddChild(host);
            AddScrim(host);

            // 缺陷 5：同 SettingsPanel——模态底板不透明，遮住下层暂停菜单文字。
            Control box = MakeWindowBox(host, "Box", 1200f, 760f,
                new Color(0.050f, 0.070f, 0.098f, 1f), 16);

            PanelFactory.MakeCenteredLabel(box, "Title", "存读档", 40, 0f, 300f, 600f, 60f);

            Label autoSlot = PanelFactory.MakeCenteredLabel(box, "AutoSlotText", "自动存档：空",
                20, 0f, 225f, 1000f, 34f, HorizontalAlignment.Left);

            Label hint = PanelFactory.MakeCenteredLabel(box, "Hint", "仅宿舍可手动存档",
                14, 0f, 185f, 1000f, 26f, HorizontalAlignment.Left);

            const int slotCount = 3;
            var slotTexts = new Label?[slotCount];
            var saveButtons = new Button?[slotCount];
            var loadButtons = new Button?[slotCount];
            for (int i = 0; i < slotCount; i++)
            {
                float y = 120f - i * 100f;
                slotTexts[i] = PanelFactory.MakeCenteredLabel(box, "SlotText_" + i,
                    $"手动 {i + 1}：空", 19, -50f, y, 660f, 30f, HorizontalAlignment.Left);
                saveButtons[i] = PanelFactory.MakeCenteredButton(box, "SaveButton_" + i,
                    "存入", 360f, y, 140f, 44f);
                loadButtons[i] = PanelFactory.MakeCenteredButton(box, "LoadButton_" + i,
                    "读取", 520f, y, 140f, 44f);
            }

            Button close = PanelFactory.MakeCenteredButton(box, "CloseButton", "关闭", 0f, -300f, 200f, 46f);

            (Control confirmRoot, Label confirmText, Button yes, Button no) confirm =
                PanelFactory.MakeConfirmCard(box);

            var save = new SavePanel { Name = "SavePanelNode" };
            host.AddChild(save);
            save.Bind(box, autoSlot, slotTexts, saveButtons, loadButtons, hint, close,
                confirm.confirmRoot, confirm.confirmText, confirm.yes, confirm.no);

            confirm.confirmRoot.Visible = false;
            box.Visible = false;
            return save;
        }

        /// <summary>
        /// 结局面板（M7AM 页面重设计）：判定数值/文案/信号接线保持不变，只重排视觉。
        /// 1920×1080 基准：页眉—标题—编号签—正文—四格数值卡—线索脚注—主按钮。
        /// Basis 保留为隐藏的完整判定快照（自检/读屏兼容），视觉数值由四张卡承载。
        /// </summary>
        public static EndingPanel BuildEndingPanel(CanvasLayer panels)
        {
            var host = new Control { Name = "EndingPanel" };
            host.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            // 结局是模态收尾页：显示时拦住底层点击，隐藏时 Godot 自然不再命中。
            host.MouseFilter = Control.MouseFilterEnum.Stop;
            panels.AddChild(host);

            Control box = MakeBox(host, "Box", 1920f, 1080f,
                new Color(0.015f, 0.020f, 0.025f, 0.965f));

            // 氛围层：标题后的暖光 + 四周暗角。两层都是运行时渐变纹理，零外部资源。
            MakeGradientLayer(box, "TitleGlow",
                GradientTexture2D.FillEnum.Radial,
                new Color(0.91f, 0.64f, 0.29f, 0.10f),
                new Color(0.91f, 0.64f, 0.29f, 0f),
                new Vector2(0.5f, 0.26f), new Vector2(1.18f, 1.10f));
            MakeGradientLayer(box, "Vignette",
                GradientTexture2D.FillEnum.Radial,
                new Color(0f, 0f, 0f, 0f),
                new Color(0f, 0f, 0f, 0.62f),
                new Vector2(0.5f, 0.44f), new Vector2(1.18f, 1.18f));

            // 细线框：顶部/底部短横线 + 两侧极淡竖线，给大留白一个边界。
            ColorRect topRule = HudTheme.MakeColorRect("TopRule",
                new Color(0.91f, 0.64f, 0.29f, 0.24f));
            HudTheme.PlaceTopCenter(topRule, 54f, 120f, 1f);
            box.AddChild(topRule);
            ColorRect bottomRule = HudTheme.MakeColorRect("BottomRule",
                new Color(0.91f, 0.64f, 0.29f, 0.24f));
            // 2026-12-29（UI 审查）：旧值 1022 正好横穿页脚英文行（center 1024）呈删除线观感；
            // 下移到 1044，落在页脚下缘之外。
            HudTheme.PlaceTopCenter(bottomRule, 1044f, 120f, 1f);
            box.AddChild(bottomRule);
            foreach (float x in new[] { 118f, 1801f })
            {
                ColorRect sideRule = HudTheme.MakeColorRect("SideRule",
                    new Color(0.78f, 0.82f, 0.85f, 0.055f));
                HudTheme.PlaceTopLeft(sideRule, x, 150f, 1f, 760f);
                box.AddChild(sideRule);
            }

            Label header = PanelFactory.MakeCenteredLabel(box, "Header", "学期结束",
                18, 0f, 440f, 600f, 28f);
            header.AddThemeColorOverride("font_color", new Color(0.62f, 0.63f, 0.62f, 0.92f));

            Label title = PanelFactory.MakeCenteredLabel(box, "Title", "",
                80, 0f, 350f, 1200f, 150f);
            title.AddThemeFontOverride("font", HudTheme.CreateDisplayFont());
            title.AddThemeColorOverride("font_color", new Color(0.96f, 0.92f, 0.84f, 1f));
            title.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.36f));
            title.AddThemeConstantOverride("shadow_offset_x", 1);
            title.AddThemeConstantOverride("shadow_offset_y", 2);

            Label trackTag = PanelFactory.MakeCenteredLabel(box, "TrackTag", "",
                17, 0f, 256f, 700f, 26f);
            trackTag.AddThemeColorOverride("font_color", new Color(0.91f, 0.64f, 0.29f, 0.95f));

            ColorRect titleRule = HudTheme.MakeColorRect("TitleRule",
                new Color(0.91f, 0.64f, 0.29f, 0.55f));
            HudTheme.PlaceTopCenter(titleRule, 320f, 72f, 2f);
            box.AddChild(titleRule);

            Label basis = PanelFactory.MakeCenteredLabel(box, "Basis", "",
                20, 0f, 55f, 900f, 210f, HorizontalAlignment.Left);
            basis.Visible = false; // 完整判定快照保留，页面视觉由下方四张卡承担

            Label body = PanelFactory.MakeCenteredLabel(box, "Body", "",
                24, 0f, 55f, 880f, 250f, HorizontalAlignment.Left);
            body.AddThemeColorOverride("font_color", new Color(0.82f, 0.82f, 0.80f, 0.96f));
            body.AddThemeConstantOverride("line_spacing", 8);
            body.VerticalAlignment = VerticalAlignment.Top;
            basis.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            body.AutowrapMode = TextServer.AutowrapMode.WordSmart;

            ColorRect bodyAccent = HudTheme.MakeColorRect("BodyAccent",
                new Color(0.91f, 0.64f, 0.29f, 0.34f));
            HudTheme.PlaceTopLeft(bodyAccent, 498f, 360f, 3f, 220f);
            box.AddChild(bodyAccent);

            // 四格数值卡：值取 ShowEnding 的真实参数，标签/脚注只解释展示口径。
            Label pressureValue; Label pressureCaption;
            Label sanityValue; Label sanityCaption;
            Label rankValue; Label rankCaption;
            Label socialValue; Label socialCaption;
            AddEndingStatCard(box, "Pressure", "心里最沉", "最沉的时候",
                -351f, out pressureValue, out pressureCaption);
            AddEndingStatCard(box, "Sanity", "心里最清", "最清醒的时候",
                -117f, out sanityValue, out sanityCaption);
            AddEndingStatCard(box, "Rank", "最后一次大考", "名次",
                117f, out rankValue, out rankCaption);
            AddEndingStatCard(box, "Social", "说过的话", "和人说过话",
                351f, out socialValue, out socialCaption);

            Label clueText = PanelFactory.MakeCenteredLabel(box, "ClueText", "",
                14, 0f, -312f, 880f, 28f);
            clueText.AddThemeColorOverride("font_color", new Color(0.66f, 0.67f, 0.66f, 0.92f));

            Button continueButton = MakeEndingButton(box, "ContinueButton",
                "返回主菜单");
            HudTheme.PlaceCenter(continueButton, 392f, 340f, 64f);

            Label footer = PanelFactory.MakeCenteredLabel(box, "Footer",
                "DORMITORY NOTES  /  END OF SEMESTER", 12, 0f, -484f, 700f, 20f);
            footer.AddThemeColorOverride("font_color", new Color(0.50f, 0.52f, 0.52f, 0.55f));

            var ending = new EndingPanel { Name = "EndingPanelNode" };
            host.AddChild(ending);
            ending.Bind(new EndingPanelView
            {
                Host = host,
                PanelRoot = box,
                Title = title,
                Basis = basis,
                Body = body,
                TrackTag = trackTag,
                PressureValue = pressureValue,
                PressureCaption = pressureCaption,
                SanityValue = sanityValue,
                SanityCaption = sanityCaption,
                RankValue = rankValue,
                RankCaption = rankCaption,
                SocialValue = socialValue,
                SocialCaption = socialCaption,
                ClueText = clueText,
                ContinueButton = continueButton,
            });
            return ending;
        }

        /// <summary>结局面板的数值卡：暗玻璃底 + 上下两层标签，返回值与口径标签。</summary>
        private static void AddEndingStatCard(Control box, string name, string labelText,
            string captionPrefix, float xOffset, out Label value, out Label caption)
        {
            Panel card = MakeEndingStatCardBackground(name);
            HudTheme.PlaceCenter(card, 185f, 210f, 160f);
            card.OffsetLeft += xOffset;
            card.OffsetRight += xOffset;
            box.AddChild(card);

            Label label = HudTheme.MakeLabel(name + "Label", 12, HorizontalAlignment.Center);
            HudTheme.PlaceTopCenter(label, 12f, 190f, 20f);
            label.Text = labelText;
            label.AddThemeColorOverride("font_color", new Color(0.70f, 0.71f, 0.70f, 0.92f));
            card.AddChild(label);

            value = HudTheme.MakeLabel(name + "Value", 36, HorizontalAlignment.Center);
            value.AddThemeFontOverride("font", HudTheme.CreateDisplayFont());
            value.AddThemeColorOverride("font_color", new Color(0.96f, 0.86f, 0.68f, 1f));
            value.VerticalAlignment = VerticalAlignment.Center;
            HudTheme.PlaceTopCenter(value, 34f, 196f, 72f);
            card.AddChild(value);

            caption = HudTheme.MakeLabel(name + "Caption", 11, HorizontalAlignment.Center);
            caption.AddThemeColorOverride("font_color", new Color(0.62f, 0.64f, 0.64f, 0.88f));
            HudTheme.PlaceTopCenter(caption, 112f, 194f, 24f);
            caption.Text = captionPrefix;
            card.AddChild(caption);
        }

        /// <summary>
        /// 数值卡底板：固定深玻璃色，不挂 p9 可访问性底衬元数据——否则 150% 高对比档
        /// 会把透明白底抬成一整块浅灰，和结局面板的暗色语境脱节。
        /// </summary>
        private static Panel MakeEndingStatCardBackground(string name)
        {
            float bgAlpha = HudTheme.HighContrast ? 0.82f : 0.55f;
            float borderAlpha = HudTheme.HighContrast ? 0.52f : 0.22f;
            var style = new StyleBoxFlat
            {
                BgColor = new Color(HudTheme.PanelBg.R, HudTheme.PanelBg.G, HudTheme.PanelBg.B, bgAlpha),
                BorderColor = new Color(HudTheme.PanelBorder.R, HudTheme.PanelBorder.G,
                    HudTheme.PanelBorder.B, borderAlpha),
                BorderWidthLeft = 1,
                BorderWidthTop = 1,
                BorderWidthRight = 1,
                BorderWidthBottom = 1,
                CornerRadiusTopLeft = 10,
                CornerRadiusTopRight = 10,
                CornerRadiusBottomLeft = 10,
                CornerRadiusBottomRight = 10,
            };
            var panel = new Panel
            {
                Name = name,
                Size = new Vector2(210f, 160f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            panel.AddThemeStyleboxOverride("panel", style);
            return panel;
        }

        /// <summary>结局主按钮：暖色描边 + 深色半透明底，hover/pressed/focus 各有独立态。</summary>
        private static Button MakeEndingButton(Control parent, string name, string label)
        {
            var button = new Button
            {
                Name = name,
                Text = label,
                Flat = false,
                FocusMode = Control.FocusModeEnum.All,
            };
            button.AnchorLeft = 0.5f; button.AnchorTop = 0.5f;
            button.AnchorRight = 0.5f; button.AnchorBottom = 0.5f;
            button.AddThemeStyleboxOverride("normal",
                MakeEndingButtonStyle(new Color(0.91f, 0.64f, 0.29f, 0.10f), 0.42f));
            button.AddThemeStyleboxOverride("hover",
                MakeEndingButtonStyle(new Color(0.91f, 0.64f, 0.29f, 0.18f), 0.76f));
            button.AddThemeStyleboxOverride("pressed",
                MakeEndingButtonStyle(new Color(0.91f, 0.64f, 0.29f, 0.26f), 0.90f));
            button.AddThemeStyleboxOverride("focus",
                MakeEndingButtonStyle(new Color(0.91f, 0.64f, 0.29f, 0.14f), 0.90f, 2));
            button.AddThemeStyleboxOverride("disabled",
                MakeEndingButtonStyle(new Color(0.20f, 0.20f, 0.20f, 0.10f), 0.20f));
            button.AddThemeFontOverride("font", HudTheme.CreateUiFont());
            button.AddThemeFontSizeOverride("font_size", HudTheme.ScaledFontSize(20));
            button.SetMeta("p9_base_font", 20);
            foreach (string slot in new[] { "font_color", "font_hover_color", "font_pressed_color",
                "font_focus_color", "font_disabled_color" })
            {
                button.AddThemeColorOverride(slot, new Color(0.98f, 0.92f, 0.80f, 1f));
            }
            parent.AddChild(button);
            return button;
        }

        private static StyleBoxFlat MakeEndingButtonStyle(Color bg, float borderAlpha,
            int borderWidth = 1)
        {
            return new StyleBoxFlat
            {
                BgColor = bg,
                BorderColor = new Color(0.91f, 0.64f, 0.29f, borderAlpha),
                BorderWidthLeft = borderWidth,
                BorderWidthTop = borderWidth,
                BorderWidthRight = borderWidth,
                BorderWidthBottom = borderWidth,
                CornerRadiusTopLeft = 10,
                CornerRadiusTopRight = 10,
                CornerRadiusBottomLeft = 10,
                CornerRadiusBottomRight = 10,
            };
        }

        /// <summary>运行时渐变纹理层（标题暖光/暗角），铺满结局盒；不引入图片资产。</summary>
        private static TextureRect MakeGradientLayer(Control parent, string name,
            GradientTexture2D.FillEnum fill, Color inner, Color outer,
            Vector2 fillFrom, Vector2 fillTo)
        {
            var gradient = new Gradient
            {
                Colors = new[] { inner, outer },
                Offsets = new[] { 0f, 1f },
            };
            var texture = new GradientTexture2D
            {
                Gradient = gradient,
                Width = 512,
                Height = 512,
                Fill = fill,
                FillFrom = fillFrom,
                FillTo = fillTo,
                Repeat = GradientTexture2D.RepeatEnum.None,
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

        /// <summary>背包面板（源仓 CreateInventoryPanel 段逐值直译）：
        /// Box 880×580 黑 92%；标题 22pt 左上 (24,16)；6 格 3×2 网格（格 146×146 间距 158）；
        /// 格内 Icon 76×76 中心上浮 16 / 首字回退 44pt / 名字 15pt 底缘上 3 / 数量右下 (-6,-6)；
        /// 详情区左上 (540,64) 起；使用/丢弃 CreatePanelButton 白 12% (540,430)/(706,430)。</summary>
        public static InventoryPanel BuildInventoryPanel(CanvasLayer panels)
        {
            var host = new Control { Name = "InventoryPanel" };
            host.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            host.MouseFilter = Control.MouseFilterEnum.Ignore; // 同 SettingsPanel：关闭态放行
            panels.AddChild(host);
            AddScrim(host);

            Control box = MakeWindowBox(host, "Box", 880f, 580f,
                new Color(0.050f, 0.070f, 0.098f, 0.94f), 16, legacyBackground: false, topAccent: false);

            // 2026-12-19 UI 主题化：暖橙竖条 + 标题 24px + 头部分隔线 + 左右分栏线
            HudTheme.MakeAccentBar(box, "AccentBar", 24f, 20f, 4f, 24f);
            Label title = HudTheme.MakeLabel("Title", 24, HorizontalAlignment.Left);
            HudTheme.PlaceTopLeft(title, 38f, 14f, 200f, 34f);
            title.Text = "背包";
            box.AddChild(title);
            HudTheme.MakeDivider(box, "HeaderDivider", 24f, 56f, 832f, 1f);
            HudTheme.MakeDivider(box, "ColumnDivider", 516f, 68f, 1f, 318f);

            var slotsRoot = new Control { Name = "Slots" };
            HudTheme.PlaceTopLeft(slotsRoot, 24f, 64f, 470f, 320f);
            slotsRoot.MouseFilter = Control.MouseFilterEnum.Ignore;
            box.AddChild(slotsRoot);

            const int slotCount = 6;
            var buttons = new Button[slotCount];
            var names = new Label[slotCount];
            var counts = new Label[slotCount];
            var icons = new TextureRect[slotCount];
            var fallbacks = new Label[slotCount];

            for (int i = 0; i < slotCount; i++)
            {
                int col = i % 3;
                int row = i / 3;

                // 源仓 cell = Image + Button 同物体 → Godot Button 承载（底色三态经
                // StyleBox 换色；初始白 5% 为建造段色，运行期由 RefreshSlots 接管）
                var cell = new Button { Name = "Slot_" + i, Flat = false };
                HudTheme.PlaceTopLeft(cell, col * 158f, row * 158f, 146f, 146f);
                slotsRoot.AddChild(cell);
                buttons[i] = cell;

                // F-0010：图标层居中偏上（源仓 y+16 上浮）、缺图显示物品名首字回退
                var icon = new TextureRect { Name = "Icon" };
                HudTheme.PlaceCenter(icon, HudTheme.UnityY(16f), 76f, 76f);
                icon.MouseFilter = Control.MouseFilterEnum.Ignore;
                icon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
                icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
                icon.Visible = false;
                cell.AddChild(icon);
                icons[i] = icon;

                var fallback = HudTheme.MakeLabel("Fallback", 44, HorizontalAlignment.Center);
                HudTheme.PlaceCenter(fallback, HudTheme.UnityY(10f), 84f, 84f);
                fallback.Visible = false;
                cell.AddChild(fallback);
                fallbacks[i] = fallback;

                var name = HudTheme.MakeLabel("Name", 15, HorizontalAlignment.Center);
                HudTheme.PlaceBottomCenter(name, 3f, 146f, 26f);
                cell.AddChild(name);
                names[i] = name;

                var count = HudTheme.MakeLabel("Count", 15, HorizontalAlignment.Right);
                HudTheme.PlaceBottomRight(count, 6f, 6f, 60f, 24f);
                cell.AddChild(count);
                counts[i] = count;
            }

            Label hint = HudTheme.MakeLabel("Hint", 14, HorizontalAlignment.Left);
            HudTheme.PlaceBottomLeft(hint, 24f, 10f, 470f, 24f);
            hint.Text = "Tab 关闭 | 点击物品格选中 | Q 使用选中物品";
            hint.AddThemeColorOverride("font_color", HudTheme.HintColor);
            box.AddChild(hint);

            HudTheme.MakeAccentBar(box, "DetailAccent", 528f, 70f, 3f, 15f);
            Label detailTitle = HudTheme.MakeLabel("DetailTitle", 16, HorizontalAlignment.Left);
            HudTheme.PlaceTopLeft(detailTitle, 540f, 64f, 300f, 24f);
            detailTitle.Text = "物品说明";
            detailTitle.AddThemeColorOverride("font_color", HudTheme.AccentText);
            box.AddChild(detailTitle);

            // F-0010 AC1：选中格详情区同步图标（右上角 64×64，缺图禁用）
            var detailIcon = new TextureRect { Name = "DetailIcon" };
            HudTheme.PlaceTopLeft(detailIcon, 840f, 64f, 64f, 64f);
            detailIcon.MouseFilter = Control.MouseFilterEnum.Ignore;
            detailIcon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            detailIcon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
            detailIcon.Visible = false;
            box.AddChild(detailIcon);

            Label desc = HudTheme.MakeLabel("Description", 15, HorizontalAlignment.Left);
            HudTheme.PlaceTopLeft(desc, 540f, 94f, 316f, 300f);
            desc.AutowrapMode = TextServer.AutowrapMode.WordSmart; // 源仓 enableWordWrapping 直译
            desc.AddThemeColorOverride("font_color", new Color(0.88f, 0.90f, 0.94f, 1f));
            box.AddChild(desc);

            // 2026-12-19 UI 主题化：主操作「使用」= 暖橙实底主按钮；「丢弃/关闭」= 幽灵按钮
            Button useButton = PanelFactory.MakeTopLeftButton(box, "UseButton", "使用",
                540f, 430f, 146f, 44f);
            Button dropButton = PanelFactory.MakeTopLeftButton(box, "DropButton", "丢弃",
                706f, 430f, 146f, 44f);

            Button closeButton = PanelFactory.MakeTopLeftButton(box, "CloseButton", "关闭",
                706f, 500f, 146f, 44f);
            HudTheme.ApplyPrimaryButton(useButton, 20);
            HudTheme.ApplyGhostButton(dropButton, 20);
            HudTheme.ApplyGhostButton(closeButton, 20);

            var panel = new InventoryPanel { Name = "InventoryPanelNode" };
            host.AddChild(panel);
            panel.Bind(box, buttons, names, counts, icons, fallbacks,
                detailIcon, desc, useButton, dropButton, closeButton);
            box.Visible = false;
            return panel;
        }

        /// <summary>主菜单覆盖层（源仓 CreateMainMenuPanel 段逐值直译）：
        /// 全屏 Box 1920×1080 黑 94%；标题 52pt 顶缘下 120、副标题 18pt 下 196；
        /// 按钮×5 260×52 中心锚 y=80/12/-56/-124/-192；提示 14pt 底缘上 34；统一确认卡。
        /// 面板层级按源仓建造序（Inventory→MainMenu→Pause→Save→Settings→Ending）由调用方
        /// 的 AddChild 顺序承载（后建者画在上，读档/设置覆盖层压主菜单）。</summary>
        public static MainMenuPanel BuildMainMenuPanel(CanvasLayer panels,
            SavePanel savePanel, SettingsPanel settingsPanel, EndingPanel endingPanel)
        {
            var host = new Control { Name = "MainMenuPanel" };
            host.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            // 关闭后（进入 Playing）主菜单不得继续吞输入；打开态由 Box 的默认 STOP 拦截。
            host.MouseFilter = Control.MouseFilterEnum.Ignore;
            panels.AddChild(host);

            // 封面底衬：1920×1080 的 Box 在 aspect=expand 下会上下留出世界画面，
            // 主菜单必须是整屏的，先铺一层全屏黑底再放 Box。
            var backdrop = new ColorRect
            {
                Name = "Backdrop",
                Color = new Color(0.02f, 0.03f, 0.045f, 1f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            backdrop.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            host.AddChild(backdrop);

            Control box = MakeBox(host, "Box", 1920f, 1080f, new Color(0.04f, 0.04f, 0.05f, 0.96f));

            // P1e 之后的封面修补：不再是一整块黑底 + 五颗按钮。
            // 底图用当前版本的一张干净夜景取景（无 HUD），上面压暗保证标题可读。
            var cover = new TextureRect
            {
                Name = "Cover",
                Texture = GD.Load<Texture2D>("res://assets/boot/menu_bg.png"),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                Position = Vector2.Zero,
                Size = new Vector2(1920f, 1080f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            box.AddChild(cover);

            var tint = new ColorRect
            {
                Name = "CoverTint",
                Color = new Color(0.015f, 0.02f, 0.03f, 0.58f),
                Position = Vector2.Zero,
                Size = new Vector2(1920f, 1080f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            box.AddChild(tint);

            Label title = HudTheme.MakeLabel("Title", 52, HorizontalAlignment.Center);
            HudTheme.PlaceTopCenter(title, 120f, 900f, 80f);
            title.Text = "住校手记";
            title.AddThemeConstantOverride("outline_size", 10);
            title.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.62f));
            box.AddChild(title);

            Label subtitle = HudTheme.MakeLabel("Subtitle", 18, HorizontalAlignment.Center);
            HudTheme.PlaceTopCenter(subtitle, 196f, 900f, 32f);
            subtitle.Text = "一个学期，一点一点渗进来的日常";
            subtitle.AddThemeConstantOverride("outline_size", 6);
            subtitle.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.55f));
            box.AddChild(subtitle);

            // 按钮栈底衬：封面是亮窗教学楼，浅色按钮直接压上去文字发灰。
            // 加一块半透明深色圆角卡，把五个按钮从背景里“托”出来。
            Panel menuCard = HudTheme.MakeRoundedPanel("MenuCard",
                new Vector2(360f, 380f), 20, new Color(0.028f, 0.040f, 0.060f, 0.62f), borderAlpha: 0.38f);
            HudTheme.PlaceCenter(menuCard, 56f, 360f, 380f);
            box.AddChild(menuCard);

            Button newGame = PanelFactory.MakeCenteredButton(box, "NewGameButton", "新开局",
                0f, 80f, 260f, 52f);
            Button continueGame = PanelFactory.MakeCenteredButton(box, "ContinueButton", "继续",
                0f, 12f, 260f, 52f);
            Button loadGame = PanelFactory.MakeCenteredButton(box, "LoadButton", "读档",
                0f, -56f, 260f, 52f);
            Button settings = PanelFactory.MakeCenteredButton(box, "SettingsButton", "设置",
                0f, -124f, 260f, 52f);
            Button quit = PanelFactory.MakeCenteredButton(box, "QuitButton", "退出",
                0f, -192f, 260f, 52f);
            foreach (Button button in new[] { newGame, continueGame, loadGame, settings, quit })
                LightenMainMenuButton(button);

            Label hint = HudTheme.MakeLabel("Hint", 14, HorizontalAlignment.Center);
            HudTheme.PlaceBottomCenter(hint, 30f, 1540f, 24f);
            hint.Text = MobileUi
                ? "左侧摇杆移动 · 右侧拖动转视角 · 右下按钮 跑/蹲/视/用/跳 · 返回键 暂停"
                : "WASD 移动 · 鼠标转视角 · E 交互 · Tab 背包 · J 任务 · M 地图 · O 设置 · F1 操作说明 · Esc 暂停";
            hint.AddThemeConstantOverride("outline_size", 6);
            hint.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.6f));
            box.AddChild(hint);

            // 二次确认（覆盖自动档/退出）：源仓 Confirm 同款，PanelFactory 统一实现
            (Control confirmRoot, Label confirmText, Button yes, Button no) confirm =
                PanelFactory.MakeConfirmCard(box);

            var panel = new MainMenuPanel { Name = "MainMenuPanelNode" };
            host.AddChild(panel);
            panel.Bind(box, newGame, continueGame, loadGame, settings, quit,
                savePanel, settingsPanel, endingPanel,
                confirm.confirmRoot, confirm.confirmText, confirm.yes, confirm.no);

            confirm.confirmRoot.Visible = false; // Bind 后补（源仓建造段尾同款）
            // 源仓语义净效果 = CreatePanels 收起后 MainMenuPanel.Start「启动即 MainMenu 补开」。
            // Bind 尾的补开曾被无条件的收起行覆盖（P2g 块 5 实证）——归位为状态条件：
            // 开机 MainMenu 则开、其余状态收起。Continue 键可用性已由 Bind 尾补开的
            // RefreshContinue 刷新，此处只决定可见性。
            box.Visible = DormitoryNotes.Core.GameManager.Instance != null
                && DormitoryNotes.Core.GameManager.Instance.CurrentState
                   == DormitoryNotes.Core.GameState.MainMenu;
            return panel;
        }

        private static void LightenMainMenuButton(Button button)
        {
            button.AddThemeColorOverride("font_color", new Color(0.96f, 0.94f, 0.88f));
            button.AddThemeColorOverride("font_hover_color", new Color(1f, 0.86f, 0.56f));
            button.AddThemeColorOverride("font_pressed_color", new Color(1f, 0.78f, 0.42f));
            button.AddThemeColorOverride("font_focus_color", new Color(1f, 0.86f, 0.56f));
            button.AddThemeConstantOverride("outline_size", 3);
            button.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.72f));
        }

        /// <summary>暂停面板（源仓 CreatePausePanel 段逐值直译）：
        /// 全屏 Box 1920×1080 黑 90%；标题 46pt (0,180)；按钮×5 260×52 y=130/62/-6/-74/-142；
        /// 提示 14pt (0,-230)。</summary>
        public static PausePanel BuildPausePanel(CanvasLayer panels,
            SavePanel savePanel, SettingsPanel settingsPanel)
        {
            var host = new Control { Name = "PausePanel" };
            host.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            // 根因修复：PausePanel 宿主是最上层全屏 Control，默认 STOP 会在关闭态吞掉
            // 主菜单/游戏的全部鼠标点击（Box 隐藏不参与命中测试，宿主却仍参与）。
            host.MouseFilter = Control.MouseFilterEnum.Ignore;
            panels.AddChild(host);

            Control box = MakeBox(host, "Box", 1920f, 1080f, new Color(0.04f, 0.04f, 0.05f, 0.9f));

            Label title = PanelFactory.MakeCenteredLabel(box, "Title", "暂停", 46, 0f, 180f, 600f, 64f);

            Button resume = PanelFactory.MakeCenteredButton(box, "ResumeButton", "继续游戏",
                0f, 130f, 260f, 52f);
            Button save = PanelFactory.MakeCenteredButton(box, "SaveButton", "保存",
                0f, 62f, 260f, 52f);
            Button load = PanelFactory.MakeCenteredButton(box, "LoadButton", "读档",
                0f, -6f, 260f, 52f);
            Button settings = PanelFactory.MakeCenteredButton(box, "SettingsButton", "设置",
                0f, -74f, 260f, 52f);
            Button mainMenu = PanelFactory.MakeCenteredButton(box, "MainMenuButton", "回主菜单",
                0f, -142f, 260f, 52f);

            Label hint = PanelFactory.MakeCenteredLabel(box, "Hint",
                MobileUi ? "返回键 继续游戏 · 回主菜单不重置世界"
                    : "Esc 继续游戏 · 回主菜单不重置世界",
                14, 0f, -230f, 700f, 24f);

            var panel = new PausePanel { Name = "PausePanelNode" };
            host.AddChild(panel);
            panel.Bind(box, resume, save, load, settings, mainMenu, savePanel, settingsPanel);
            box.Visible = false;
            // Pause 是面板族最后一个构造点（Save/Settings 作为依赖先建），在此统一归位源仓 z 序。
            EnsureSourcePanelOrder(panels);
            return panel;
        }

        /// <summary>
        /// 源仓面板 z 序（CreateSceneSetup 建造序：Inventory→MainMenu→Pause→Save→Settings→Ending，
        /// 后建者画在上）。Godot 侧的构造依赖（Save/Settings 必须先于 Pause 存在）使实际
        /// AddChild 序与之相反——Pause 的 1920×1080 黑 90% Box 于是压在存读档面板上：
        /// 视觉上整体变暗，命中上由 STOP 的全屏背景吞掉「存入/读取/关闭」三个按钮
        /// （第三轮阻断）。这里只调整六个面板宿主的相对次序，HUD 先建的 Dialogue/Notice
        /// 仍保持最底层（与源仓 CreateHud 先于 CreatePanels 同序）。
        /// </summary>
        public static void EnsureSourcePanelOrder(CanvasLayer panels)
        {
            int earlyIndex = 0;
            foreach (string early in new[] { "DialoguePanel", "DialogueHistoryPanel", "NoticePanel" })
            {
                Control? node = panels.GetNodeOrNull<Control>(early);
                if (node != null)
                {
                    panels.MoveChild(node, earlyIndex);
                    earlyIndex++;
                }
            }

            string[] order =
            {
                "InventoryPanel", "MainMenuPanel", "PausePanel",
                "SavePanel", "SettingsPanel", "KeyBindPanel", "EndingPanel",
            };
            int present = 0;
            foreach (string name in order)
            {
                if (panels.GetNodeOrNull<Control>(name) != null)
                {
                    present++;
                }
            }

            int index = panels.GetChildCount() - present;
            foreach (string name in order)
            {
                Control? node = panels.GetNodeOrNull<Control>(name);
                if (node == null)
                {
                    continue;
                }
                panels.MoveChild(node, index);
                index++;
            }
        }

        private static Control MakeBox(Control parent, string name, float width, float height, Color bg)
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

        /// <summary>
        /// P9-D2 窗口盒：中心锚定 + 圆角面板（Window）。Settings/Save 保留 P1e 断言用的
        /// `Box/Background` ColorRect（alpha==1 口径不变），以 radius 内缩成内填矩形；
        /// 四角由 Window 面板的圆角形状露出下层，形成真正的圆角窗口。
        /// Inventory 等无该断言的窗口传 legacyBackground:false，避免 0.92 底色叠两次变深。
        /// </summary>
        private static Control MakeWindowBox(Control parent, string name, float width, float height,
            Color bg, int radius, bool legacyBackground = true, bool topAccent = true)
        {
            var box = new Control { Name = name };
            box.AnchorLeft = 0.5f; box.AnchorTop = 0.5f;
            box.AnchorRight = 0.5f; box.AnchorBottom = 0.5f;
            box.OffsetLeft = -width / 2f; box.OffsetRight = width / 2f;
            box.OffsetTop = -height / 2f; box.OffsetBottom = height / 2f;
            parent.AddChild(box);

            box.AddChild(HudTheme.MakeRoundedPanel("Window", new Vector2(width, height), radius, bg));

            // 2026-12-19 UI 主题化：窗口顶缘居中暖橙小拉条（背包有自己的标题竖条，传 topAccent:false）
            if (topAccent)
                HudTheme.MakeAccentBar(box, "WindowAccent", width / 2f - 28f, 0f, 56f, 3f);

            if (legacyBackground)
            {
                var bgRect = HudTheme.MakeColorRect("Background", bg);
                bgRect.Position = new Vector2(radius, radius);
                bgRect.Size = new Vector2(width - radius * 2f, height - radius * 2f);
                box.AddChild(bgRect);
            }

            return box;
        }

        /// <summary>Playful Inputs 暗色键帽 SVG 目录（docs/external-assets.md 首批 · CC0）。</summary>
        public const string InputIconDir = "res://assets/ui/input_icons/playful_keyboard_dark_svg/";

        /// <summary>模态遮罩节点名（Settings/Save/KeyBind/Inventory 宿主下的全屏压暗层）。</summary>
        public const string ScrimName = "Scrim";

        /// <summary>
        /// 2026-12-29（UI 审查）：模态窗口的全屏压暗层。挂在宿主最底层、MouseFilter=Ignore
        /// 不参与命中（拦截仍由各面板 Box 承担）；打开时显示、关闭时隐藏。
        /// 作用：压暗下层 HUD（Tab 背包时四周不再全亮）、主菜单标题（150% 下不再从设置窗上缘露出）。
        /// </summary>
        private static ColorRect AddScrim(Control host)
        {
            var scrim = new ColorRect
            {
                Name = ScrimName,
                Color = new Color(0.01f, 0.02f, 0.03f, 0.55f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Visible = false,
            };
            scrim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            host.AddChild(scrim);
            return scrim;
        }

        /// <summary>T44 右下键位提示的一枚键帽 + 动作名（EXT-01，2026-12-27）。</summary>
        private static void AddKeyHint(HBoxContainer bar, string iconFile, string text, bool withGap)
        {
            if (withGap)
            {
                bar.AddChild(new Control
                {
                    Name = "Gap",
                    CustomMinimumSize = new Vector2(10f, 1f),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                });
            }

            bar.AddChild(new TextureRect
            {
                Name = "KeyCap",
                Texture = GD.Load<Texture2D>(InputIconDir + iconFile),
                CustomMinimumSize = new Vector2(24f, 24f),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });

            Label label = HudTheme.MakeLabel("KeyHintLabel", 14, HorizontalAlignment.Left);
            label.Text = text;
            label.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            label.MouseFilter = Control.MouseFilterEnum.Ignore;
            // P1-2：键位提示统一走 HintColor token（原纯白 84%，与前景正文同亮度）
            label.AddThemeColorOverride("font_color", HudTheme.HintColor);
            label.AddThemeConstantOverride("outline_size", 4);
            label.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.65f));
            bar.AddChild(label);
        }

        /// <summary>EXT-01 运行期提示（2026-12-27）：手柄键位条的一枚按键图标 + 动作名。</summary>
        private static void AddPadHint(HBoxContainer bar, string token, string text)
        {
            var item = new HBoxContainer
            {
                Name = "PadHint_" + token,
                Alignment = BoxContainer.AlignmentMode.Begin,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            item.AddThemeConstantOverride("separation", 4);
            item.AddChild(new GamepadGlyphView
            {
                Name = "PadGlyph",
                Token = token,
                Cell = 2f,
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });

            Label label = HudTheme.MakeLabel("PadHintLabel", 14, HorizontalAlignment.Left);
            label.Text = text;
            label.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            label.MouseFilter = Control.MouseFilterEnum.Ignore;
            label.AddThemeColorOverride("font_color", HudTheme.HintColor);
            label.AddThemeConstantOverride("outline_size", 4);
            label.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.65f));
            item.AddChild(label);
            bar.AddChild(item);
        }
    }
}
