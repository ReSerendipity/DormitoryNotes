using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// HUD 总控。管理所有 UI 子组件的生命周期。
    /// Godot 迁移注记（P1e 第 12 批）：Unity 侧挂在 Canvas 物体上的 MonoBehaviour →
    /// CanvasLayer 子类；canvas.enabled → CanvasLayer.Visible（同样不禁用物体，
    /// 避免退订后收不到恢复事件——源仓注释语义）。
    /// </summary>
    public partial class HUDManager : CanvasLayer, IFontScaleAware
    {
        public TimeDisplay? TimeDisplay { get; set; }
        public StatsBar? StatsBar { get; set; }
        public QuestPanel? QuestPanel { get; set; }
        public InteractionPrompt? InteractionPrompt { get; set; }

        private Control? _keyHints;
        private Control? _keyHintsPad;

        public override void _Ready()
        {
            // 启动即 MainMenu 时不会收到 GameStateChangedEvent，这里补一次初始可见性；
            // 否则 HUD 会压在同场景主菜单覆盖层之上。
            if (GameManager.Instance != null)
                Visible = GameFlowRules.HudVisible(GameManager.Instance.CurrentState);

            // EXT-01（2026-12-27 运行期提示）：右下键位提示按「谁在玩」二选一——
            // 键鼠 KeyHints（Playful 键帽）↔ 手柄 KeyHintsPad（Gamepad Glyphs 图标）。
            _keyHints = GetNodeOrNull<Control>("KeyHints");
            _keyHintsPad = GetNodeOrNull<Control>("KeyHintsPad");
            ApplyPromptDevice(GamepadHands.PadActive);
            GamepadHands.Changed += OnHandsChanged;
            SetProcessInput(true);
            // 2026-12-29：按当前字号档（100/125/150%，持久化档位在建树前已读入）重排 HUD 簇。
            ApplyFontScaleLayout(HudTheme.FontScale);
        }

        /// <summary>
        /// 字号档布局重排（2026-12-29 UI 审查 P1）：HUD 六簇按字号档重排关键坐标，
        /// 消除 125%/150% 下时间/星期/时段三行叠字、任务卡描述挤压、右上图标标签互压、
        /// 体力读数压条等问题。100% 档与既有坐标逐值一致（P1a 断言口径不变）。
        /// </summary>
        public void ApplyFontScaleLayout(float scale)
        {
            float s = Mathf.Max(1f, scale);

            // ── 左上：罗盘保持 180×180；时刻/星期/时段三行按字号档重算行位 ──
            if (GetNodeOrNull<Label>("TopLeft/TimeDisplay") is Label time)
            {
                time.Position = new Vector2(196f, -2f);
                time.Size = new Vector2(196f, 38f * s);
            }
            float dayTop = -2f + 42f * s; // 100%: 40
            if (GetNodeOrNull<Label>("TopLeft/DayDisplay") is Label day)
            {
                day.Position = new Vector2(196f, dayTop);
                day.Size = new Vector2(220f, 22f * s);
            }
            if (GetNodeOrNull<RichTextLabel>("TopLeft/PeriodDisplay") is RichTextLabel period)
            {
                period.Position = new Vector2(196f, dayTop + 23.5f * s); // 100%: 63.5 ≈ 63
                period.Size = new Vector2(240f, 24f * s);
            }

            // ── 任务卡：标题/描述随字号重排，卡片高度按描述实测行数增长 ──
            float questTop = 208f;
            float questH = 78f;
            if (GetNodeOrNull<Control>("QuestPanel") is Control quest)
            {
                float titleTop = 4f;
                float titleH = 28f * s;
                float descTop = titleTop + 31f * s; // 100%: 35
                float descH = 38f * s;
                Label? qDesc = quest.GetNodeOrNull<Label>("QuestDesc");
                Label? qTitle = quest.GetNodeOrNull<Label>("QuestTitle");
                if (qDesc != null && !string.IsNullOrEmpty(qDesc.Text))
                {
                    Font? font = qDesc.GetThemeFont("font");
                    int fontPx = qDesc.GetThemeFontSize("font_size");
                    float measured = font != null
                        ? font.GetMultilineStringSize(qDesc.Text, HorizontalAlignment.Left,
                            360f, fontPx).Y
                        : fontPx * 1.5f;
                    descH = Mathf.Max(descH, measured + 4f);
                }

                questH = Mathf.Max(78f, descTop + descH + 3f);
                HudTheme.PlaceTopLeft(quest, 120f, questTop, 380f, questH);
                quest.Size = new Vector2(380f, questH);
                if (quest.GetNodeOrNull<Control>("Background") is Control qBg)
                    qBg.Size = new Vector2(380f, questH);
                if (quest.GetNodeOrNull<Control>("AccentLine") is Control qAccent)
                {
                    qAccent.Position = new Vector2(0f, 8f);
                    qAccent.Size = new Vector2(4f, Mathf.Max(4f, questH - 16f));
                }
                if (qTitle != null)
                {
                    qTitle.Position = new Vector2(2f, titleTop);
                    qTitle.Size = new Vector2(366f, titleH);
                }
                if (qDesc != null)
                {
                    qDesc.Position = new Vector2(4f, descTop);
                    qDesc.Size = new Vector2(360f, descH);
                }
            }

            // ── 距离指示：与任务卡左缘对齐（x=120），置于任务卡下缘 2px ──
            if (GetNodeOrNull<Control>("DistanceIndicator") is Control dist)
            {
                HudTheme.PlaceTopLeft(dist, 120f, questTop + questH + 2f, 300f, 24f * s);
                if (dist.GetNodeOrNull<Control>("DistanceText") is Control distText)
                {
                    distText.Position = Vector2.Zero;
                    distText.Size = new Vector2(300f, 24f * s);
                }
            }

            // ── 右上四图标块：整块按字号档等比缩放（右/上边距 120/28 不变）──
            if (GetNodeOrNull<Control>("TopRight") is Control topRight)
            {
                float w = 320f * s;
                float h = 118f * s;
                HudTheme.PlaceTopRight(topRight, 120f, 28f, w, h);
                if (topRight.GetNodeOrNull<Control>("StatusBack") is Control statusBack)
                    statusBack.Size = new Vector2(w, h);

                for (int i = 0; i < 4; i++)
                {
                    float x = (2f + i * 78f) * s;
                    if (topRight.GetNodeOrNull<Control>("Icon" + (i + 1)) is Control glyph)
                    {
                        glyph.Position = new Vector2(x + 14f * s, 6f * s);
                        glyph.Size = new Vector2(38f * s, 38f * s);
                    }
                    if (topRight.GetNodeOrNull<Control>("IconLabel" + (i + 1)) is Control label)
                    {
                        label.Position = new Vector2(x, 45f * s);
                        label.Size = new Vector2(66f * s, 20f * s);
                    }
                    if (topRight.GetNodeOrNull<Control>("IconButton" + (i + 1)) is Control hit)
                    {
                        hit.Position = new Vector2(x, 4f * s);
                        hit.Size = new Vector2(66f * s, 64f * s);
                    }
                }

                (string Name, float X, float W)[] status =
                {
                    ("SanityText", 6f, 92f),
                    ("StaminaTextTop", 102f, 92f),
                    ("BatteryText", 198f, 96f),
                };
                foreach ((string name, float x, float width) in status)
                {
                    if (topRight.GetNodeOrNull<Control>(name) is Control label)
                    {
                        label.Position = new Vector2(x * s, 86f * s);
                        label.Size = new Vector2(width * s, 20f * s);
                    }
                }
            }

            // ── 左下体力读数：150% 时上移，避免 22.5pt 行高压到体力条 ──
            if (GetNodeOrNull<Label>("StaminaValue") is Label staminaValue)
            {
                bool mobile = DisplayServer.GetName() == "android" || OS.HasFeature("mobile");
                float left = mobile ? 330f : 132f;
                HudTheme.PlaceBottomLeft(staminaValue, left, 54f + 8f * (s - 1f), 220f, 22f * s);
            }

            // ── 交互提示胶囊 ──
            if (GetNodeOrNull<Control>("InteractionPrompt") is Control prompt)
            {
                float w = 320f * s;
                float h = 28f * s;
                HudTheme.PlaceCenter(prompt, 60f, w, h);
                if (prompt.GetNodeOrNull<Control>("PromptBack") is Control back)
                {
                    back.Position = new Vector2(-12f * s, -5f * s);
                    back.Size = new Vector2(344f * s, 38f * s);
                }
                if (prompt.GetNodeOrNull<Control>("PromptText") is Control text)
                {
                    text.Position = Vector2.Zero;
                    text.Size = new Vector2(w, h);
                }
            }
        }

        /// <summary>EXT-01：把每个输入事件转给 GamepadKind.note（经 GamepadHands），
        /// 由它判断玩家是否已切到手柄；提示控件据 Changed 切换。</summary>
        public override void _Input(InputEvent @event)
        {
            GamepadHands.Note(@event);
        }

        private void OnHandsChanged()
        {
            ApplyPromptDevice(GamepadHands.PadActive);
        }

        private void ApplyPromptDevice(bool pad)
        {
            // 2026-12-28：桌面键鼠不再常驻右下角键位条（默认隐藏，不占画面）；
            // 仅检测到手柄输入时显示手柄键位条 KeyHintsPad，复位键鼠再隐藏。
            if (_keyHints != null)
                _keyHints.Visible = false;
            if (_keyHintsPad != null)
                _keyHintsPad.Visible = pad;
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Subscribe<QuestStartedEvent>(OnQuestStarted);
            EventBus.Subscribe<QuestClearedEvent>(OnQuestCleared);
            EventBus.Subscribe<QuestCompletedEvent>(OnQuestCompleted);
            EventBus.Subscribe<InteractionPromptChangedEvent>(OnPromptChanged);
        }

        public override void _ExitTree()
        {
            GamepadHands.Changed -= OnHandsChanged;
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Unsubscribe<QuestStartedEvent>(OnQuestStarted);
            EventBus.Unsubscribe<QuestClearedEvent>(OnQuestCleared);
            EventBus.Unsubscribe<QuestCompletedEvent>(OnQuestCompleted);
            EventBus.Unsubscribe<InteractionPromptChangedEvent>(OnPromptChanged);
        }

        private void OnPromptChanged(InteractionPromptChangedEvent e)
        {
            InteractionPrompt?.UpdatePrompt(e.Text, e.Visible);
        }

        private void OnGameStateChanged(GameStateChangedEvent e)
        {
            // 只切换可见性，不禁用物体（源仓注释语义直译）
            Visible = GameFlowRules.HudVisible(e.NewState);
        }

        private void OnQuestStarted(QuestStartedEvent e)
        {
            QuestPanel?.Show(e.Title, e.Description, e.IsFake);
        }

        private void OnQuestCleared(QuestClearedEvent e)
        {
            QuestPanel?.HidePanel();
        }

        private void OnQuestCompleted(QuestCompletedEvent e)
        {
            QuestPanel?.ShowCompleted($"{e.Title} 已完成");
        }

        /// <summary>
        /// 更新交互提示。
        /// </summary>
        public void UpdateInteractionPrompt(string text, bool visible)
        {
            InteractionPrompt?.UpdatePrompt(text, visible);
        }
    }
}
