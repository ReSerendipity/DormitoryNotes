using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 对话面板：底部黑条 + 说话人 + 正文 + 预建 6 行选项 + 操作提示。
    /// 只订阅事件做渲染，输入归 DialogueSystem；节点全部由建造器预建。
    /// 组件挂在常活宿主上，视觉根 Box 默认隐藏。
    ///
    /// Godot 迁移注记（P1e 第 13 批）：GameObject.SetActive → Control.Visible；
    /// TMP &lt;color=#8B0000&gt; 选项序号富文本 → Label BBCode（[color=#8B0000]）；
    /// 布局直译（源仓 CreateDialoguePanel 段）：Box 底中上方 86px 1120×270 黑 78%；
    /// 说话人 18pt 红 (0.85,0.3,0.3) 顶左 24/14；正文 16pt 顶左 24/46 1072×92；
    /// 选项 4 行 15pt 自 140 起每行 +24；提示 14pt 右下角（右缘内 16、底缘上 10）。
    /// </summary>
    public partial class DialoguePanel : Control, IFontScaleAware
    {
        private Control? _panelRoot;
        private Label? _speakerText;
        private Label? _bodyText;
        private Label? _hintText;
        // 2026-12-29（UI 审查 P0）：上下黑边此前挂在常活宿主上、从未随对话显隐，
        // 导致游戏内永远压暗 HUD 顶/底 5.5%（时刻读数被压到 28% 亮度）。现在随对话开关。
        private Control? _letterboxTop;
        private Control? _letterboxBottom;
        private readonly RichTextLabel?[] _choiceTexts = new RichTextLabel?[6];
        private readonly Button?[] _choiceButtons = new Button?[6];
        private Button? _farewellButton;
        private Control? _narrationRoot;
        private Label? _narrationText;
        private Button? _historyButton;
        private Button? _autoButton;
        private Button? _skipButton;
        private DialogueHistoryPanel? _historyPanel;
        private bool _historyWasOpen;
        private bool _hintHasChoices;
        private bool _hintNormal = true;

        /// <summary>
        /// EXT-01（2026-12-27 运行期提示）：对话底部提示文案。键鼠原样；手柄时推进键改手柄面键名
        /// （GamepadHands.DisplayLabel("A")：Xbox「A」/ PlayStation「Cross」/ Switch「B」），选项提示改方向键。
        /// </summary>
        public static string HintText(bool hasChoices, bool pad)
        {
            if (!pad)
            {
                return hasChoices
                    ? "点击选项 / 数字键  ·  [H] 历史"
                    : "点击 / [E] 继续  ·  [H] 历史  ·  [J] 自动";
            }
            return hasChoices
                ? "点击选项 / 方向键选择"
                : "点击 / " + GamepadHands.DisplayLabel("A") + " 继续";
        }

        // 2026-12-19 UI 主题化：说话人改暖橙强调字（原源仓暗红 0.85,0.3,0.3 在深蓝玻璃底上偏闷）
        private static readonly Color SpeakerColor = new Color(0.96f, 0.70f, 0.36f, 1f);
        private static readonly Color NarratorColor = new Color(0.72f, 0.75f, 0.80f, 1f);
        private static readonly Color BodyColor = new Color(0.93f, 0.93f, 0.93f, 1f);
        private static readonly Color NarratorBodyColor = new Color(0.78f, 0.81f, 0.86f, 1f);

        /// <summary>
        /// 对话期间光标是否已解除捕获（与 PausePanel.CursorReleased 同语义位）：
        /// 面板含鼠标按钮，捕获态下指针事件落在窗口中心，第一次点击必然落空。
        /// headless 的 DisplayServer 忽略 MouseMode 赋值，断言语义位而非读回。
        /// </summary>
        public bool CursorReleased { get; private set; }

        public override void _Ready()
        {
            if (_panelRoot != null)
                _panelRoot.Visible = false;
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<DialogueStartedEvent>(OnStarted);
            EventBus.Subscribe<DialogueLineEvent>(OnLine);
            EventBus.Subscribe<DialogueChoiceOfferEvent>(OnChoices);
            EventBus.Subscribe<DialogueEndedEvent>(OnEnded);
            GamepadHands.Changed += RefreshHint;
        }

        public override void _ExitTree()
        {
            GamepadHands.Changed -= RefreshHint;
            EventBus.Unsubscribe<DialogueStartedEvent>(OnStarted);
            EventBus.Unsubscribe<DialogueLineEvent>(OnLine);
            EventBus.Unsubscribe<DialogueChoiceOfferEvent>(OnChoices);
            EventBus.Unsubscribe<DialogueEndedEvent>(OnEnded);
        }

        /// <summary>EXT-01：按当前是谁在玩 + 最后一句是否有选项，重写底部提示（「未读对话不能跳过」提示优先）。</summary>
        private void RefreshHint()
        {
            if (_hintText == null)
                return;
            _hintText.Text = _hintNormal
                ? HintText(_hintHasChoices, GamepadHands.PadActive)
                : "未读对话不能跳过（读完一遍后可用）";
        }

        /// <summary>建造器接线（源仓 SerializedObject 写引用的等价）。</summary>
        public void Bind(Control panelRoot, Label speaker, Label body, Label hint,
            RichTextLabel?[] choices, Button farewell,
            Control narrationRoot, Label narrationText,
            Button history, Button auto, Button skip, DialogueHistoryPanel historyPanel,
            Control? letterboxTop = null, Control? letterboxBottom = null)
        {
            _panelRoot = panelRoot;
            _speakerText = speaker;
            _bodyText = body;
            _hintText = hint;
            _narrationRoot = narrationRoot;
            _narrationText = narrationText;
            _historyButton = history;
            _autoButton = auto;
            _skipButton = skip;
            _historyPanel = historyPanel;
            _letterboxTop = letterboxTop;
            _letterboxBottom = letterboxBottom;
            SetLetterboxVisible(false);

            // DLG-02：点击对话框空白/正文继续；选项按钮与告辞按钮会先吃掉自己的点击。
            _panelRoot.GuiInput += OnPanelGuiInput;
            _panelRoot.MouseDefaultCursorShape = Control.CursorShape.PointingHand;

            for (int i = 0; i < _choiceTexts.Length && i < choices.Length; i++)
            {
                RichTextLabel? choice = choices[i];
                if (choice == null)
                    continue;

                _choiceTexts[i] = choice;
                choice.MouseFilter = Control.MouseFilterEnum.Ignore;

                // RichTextLabel 默认忽略鼠标；在同位置放透明按钮承接点击，
                // 让“1/2/3/4”既可用键盘，也可直接用鼠标选择任务分支。
                int index = i;
                var hit = new Button
                {
                    Name = "ChoiceButton_" + i,
                    Flat = true,
                    Position = choice.Position,
                    Size = choice.Size,
                    FocusMode = Control.FocusModeEnum.None,
                    MouseDefaultCursorShape = Control.CursorShape.PointingHand,
                    TooltipText = "点击选择",
                };
                hit.Pressed += () => NPC.DialogueSystem.Instance?.DebugSelectChoice(index);
                hit.MouseEntered += () => choice.Modulate = new Color(1.0f, 0.92f, 0.72f, 1f);
                hit.MouseExited += () => choice.Modulate = Colors.White;
                choice.GetParent()?.AddChild(hit);
                _choiceButtons[i] = hit;
            }

            _farewellButton = farewell;
            _farewellButton.Pressed += OnFarewellPressed;

            if (_historyButton != null)
                _historyButton.Pressed += OnHistoryPressed;
            if (_autoButton != null)
                _autoButton.Pressed += OnAutoPressed;
            if (_skipButton != null)
                _skipButton.Pressed += OnSkipPressed;
        }

        /// <summary>DLG-04：H 历史 / J 自动 / K 已读跳过；历史打开时 H/Esc 由历史面板自己收。</summary>
        public override void _Input(InputEvent e)
        {
            var dialogue = NPC.DialogueSystem.Instance;
            if (dialogue == null || !dialogue.IsActive)
                return;
            if (e is not InputEventKey key || !key.Pressed || key.Echo)
                return;
            if (_historyPanel is { IsOpen: true })
                return;

            switch (key.PhysicalKeycode)
            {
                case Key.H:
                    OnHistoryPressed();
                    GetViewport().SetInputAsHandled();
                    break;
                case Key.J:
                    OnAutoPressed();
                    GetViewport().SetInputAsHandled();
                    break;
                case Key.K:
                    OnSkipPressed();
                    GetViewport().SetInputAsHandled();
                    break;
            }
        }

        public override void _Process(double delta)
        {
            // 历史面板关闭后恢复自动推进（面板本身不反向依赖 DialogueSystem）。
            if (_historyWasOpen && _historyPanel is { IsOpen: false })
            {
                _historyWasOpen = false;
                if (NPC.DialogueSystem.Instance != null)
                    NPC.DialogueSystem.Instance.AutoPaused = false;
            }
        }

        private void OnHistoryPressed()
        {
            var dialogue = NPC.DialogueSystem.Instance;
            if (dialogue == null || !dialogue.IsActive || _historyPanel == null)
                return;

            dialogue.AutoPaused = true;
            _historyWasOpen = true;
            _historyPanel.Open(DialogueHistory.Snapshot());
        }

        private void OnAutoPressed()
        {
            var dialogue = NPC.DialogueSystem.Instance;
            if (dialogue == null || !dialogue.IsActive)
                return;

            dialogue.ToggleAuto();
            RefreshControls();
        }

        private void OnSkipPressed()
        {
            var dialogue = NPC.DialogueSystem.Instance;
            if (dialogue == null || !dialogue.IsActive)
                return;

            if (!dialogue.SkipToChoice())
            {
                _hintNormal = false;
                RefreshHint();
            }
        }

        private void RefreshControls()
        {
            var dialogue = NPC.DialogueSystem.Instance;

            if (_autoButton != null)
            {
                bool auto = dialogue != null && dialogue.AutoEnabled;
                _autoButton.Text = auto ? "自动：开" : "自动：关";
                PanelFactory.SetSelected(_autoButton, auto);
            }

            if (_skipButton != null)
            {
                bool canSkip = dialogue != null && dialogue.CanSkip;
                _skipButton.Disabled = !canSkip;
                _skipButton.TooltipText = canSkip ? "跳到下一个选项/结尾（已读）" : "读完一遍后才能跳过";
            }
        }

        private void OnPanelGuiInput(InputEvent e)
        {
            bool clicked = e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
                           || e is InputEventScreenTouch { Pressed: true };
            if (!clicked)
                return;

            ClickAdvance();
            _panelRoot?.AcceptEvent();
        }

        /// <summary>点击推进的公开入口（P1A 直测；与 GuiInput 共用同一真源）。</summary>
        public void ClickAdvance()
        {
            var dialogue = NPC.DialogueSystem.Instance;
            if (dialogue == null || !dialogue.IsActive || dialogue.IsAwaitingChoice)
                return;

            dialogue.RequestAdvance();
        }

        private void OnFarewellPressed()
        {
            NPC.DialogueSystem.Instance?.RequestFarewell();
        }

        private void OnStarted(DialogueStartedEvent e)
        {
            if (_panelRoot != null)
                _panelRoot.Visible = true;
            SetLetterboxVisible(true);

            // 对话面板带「告辞」鼠标按钮：与 PausePanel 同口径解除捕获，
            // 否则捕获态下第一次点击落在窗口中心、按钮不触发（需再点一次）。
            CursorReleased = true;
            Input.MouseMode = Input.MouseModeEnum.Visible;

            if (_speakerText != null)
                _speakerText.Text = e.NpcName;

            if (_bodyText != null)
                _bodyText.Text = string.Empty;

            if (_narrationRoot != null)
                _narrationRoot.Visible = false;

            _historyPanel?.Close();
            ClearChoices();
            RefreshControls();
        }

        private void OnLine(DialogueLineEvent e)
        {
            bool narration = string.IsNullOrEmpty(e.Speaker);

            if (_speakerText != null)
            {
                _speakerText.Text = narration ? DialoguePresentation.NarratorLabel : e.Speaker;
                _speakerText.AddThemeColorOverride("font_color",
                    narration ? NarratorColor : SpeakerColor);
            }

            if (_bodyText != null)
            {
                _bodyText.Text = e.Text;
                _bodyText.AddThemeColorOverride("font_color",
                    narration ? NarratorBodyColor : BodyColor);
            }

            if (_narrationRoot != null)
                _narrationRoot.Visible = !string.IsNullOrEmpty(e.Narration);

            if (_narrationText != null)
                _narrationText.Text = e.Narration;

            ClearChoices();

            _hintHasChoices = e.HasChoices;
            _hintNormal = true;
            RefreshHint();

            RefreshControls();
        }

        private void OnChoices(DialogueChoiceOfferEvent e)
        {
            if (e.Labels == null)
                return;

            for (int i = 0; i < _choiceTexts.Length; i++)
            {
                RichTextLabel? choice = _choiceTexts[i];
                if (choice == null)
                    continue;

                if (i < e.Labels.Length)
                {
                    choice.Visible = true;
                    choice.Text = $"[color=#F5B041]{i + 1}.[/color] {e.Labels[i]}";
                    SetChoiceButtonVisible(i, true);
                }
                else
                {
                    choice.Visible = false;
                    SetChoiceButtonVisible(i, false);
                }
            }
        }

        private void OnEnded(DialogueEndedEvent e)
        {
            if (_panelRoot != null)
                _panelRoot.Visible = false;
            SetLetterboxVisible(false);

            if (_narrationRoot != null)
                _narrationRoot.Visible = false;

            _historyPanel?.Close();
            _historyWasOpen = false;

            // 收尾统一回到 Playing（EndDialogue 固定出口），恢复第一人称捕获。
            CursorReleased = false;
            Input.MouseMode = Input.MouseModeEnum.Captured;

            ClearChoices();
        }

        private void SetChoiceButtonVisible(int index, bool visible)
        {
            if (index >= 0 && index < _choiceButtons.Length && _choiceButtons[index] != null)
                _choiceButtons[index]!.Visible = visible;
        }

        private void ClearChoices()
        {
            for (int i = 0; i < _choiceButtons.Length; i++)
                SetChoiceButtonVisible(i, false);

            foreach (RichTextLabel? label in _choiceTexts)
            {
                if (label == null)
                    continue;

                label.Text = string.Empty;
                label.Visible = false;
            }
        }

        /// <summary>上下黑边（2.35:1 观感）只在对话期间出现；非对话态必须完全隐藏。</summary>
        private void SetLetterboxVisible(bool visible)
        {
            if (_letterboxTop != null)
                _letterboxTop.Visible = visible;
            if (_letterboxBottom != null)
                _letterboxBottom.Visible = visible;
        }

        /// <summary>供自检/审计读取黑边可见态（非对话态必须为 false）。</summary>
        public bool LetterboxVisible =>
            (_letterboxTop != null && _letterboxTop.Visible)
            || (_letterboxBottom != null && _letterboxBottom.Visible);

        /// <summary>
        /// 字号档布局重排（2026-12-29）：对话框宽高、正文区、6 行选项行距、右上四键与提示
        /// 随 100/125/150 档重算，保证 150% 下选项不叠行、按钮文字不出框、第六行不越下缘。
        /// 100% 档逐值与旧布局一致（AUD-262 几何钉 1120×370、底上 86）。
        /// </summary>
        public void ApplyFontScaleLayout(float scale)
        {
            float s = Mathf.Max(1f, scale);
            if (_panelRoot == null)
                return;

            float boxW = 1120f * s;
            float boxH = 370f * s;
            HudTheme.PlaceBottomCenter(_panelRoot, 86f, boxW, boxH);

            if (_panelRoot.GetNodeOrNull<Control>("Background") is Control bg)
                bg.Size = new Vector2(boxW, boxH);
            if (_panelRoot.GetNodeOrNull<Control>("AccentBar") is Control accent)
            {
                accent.Position = new Vector2(22f * s, 18f * s);
                accent.Size = new Vector2(4f * s, 26f * s);
            }
            if (_panelRoot.GetNodeOrNull<Control>("HeaderDivider") is Control divider)
            {
                divider.Position = new Vector2(24f * s, 50f * s);
                divider.Size = new Vector2(1072f * s, 1f);
            }

            if (_speakerText != null)
            {
                _speakerText.Position = new Vector2(36f * s, 16f * s);
                _speakerText.Size = new Vector2(500f * s, 32f * s);
            }
            if (_bodyText != null)
            {
                _bodyText.Position = new Vector2(24f * s, 54f * s);
                _bodyText.Size = new Vector2(1072f * s, 110f * s);
            }

            // 6 行选项：150% 时 30pt 行高约 44px，行距必须大于行高；起始行相应上收，
            // 保证第六行底缘仍高于右下角操作提示（370×s 框高内）。
            float choicesTop = 170f * s - 16f * (s - 1f);
            float pitch = 27f * s + 4f * (s - 1f);
            float choiceH = 24f * s + 4f * (s - 1f);
            for (int i = 0; i < _choiceTexts.Length; i++)
            {
                RichTextLabel? choice = _choiceTexts[i];
                if (choice == null)
                    continue;

                choice.Position = new Vector2(40f * s, choicesTop + i * pitch);
                choice.Size = new Vector2(1040f * s, choiceH);
                if (_choiceButtons[i] != null)
                {
                    _choiceButtons[i]!.Position = choice.Position;
                    _choiceButtons[i]!.Size = choice.Size;
                }
            }

            // 右上四键：以右缘为基准缩放宽度与间距（150% 下「自动：关」22.5pt 需要更宽按钮）。
            ScaleTopRightButton(_historyButton, 700f, 68f, boxW, s);
            ScaleTopRightButton(_autoButton, 776f, 76f, boxW, s);
            ScaleTopRightButton(_skipButton, 860f, 68f, boxW, s);
            ScaleTopRightButton(_farewellButton, 996f, 96f, boxW, s);

            if (_hintText != null)
            {
                _hintText.OffsetLeft = -16f - 260f * s;
                _hintText.OffsetRight = -16f;
                _hintText.OffsetTop = -(10f + 24f) * s;
                _hintText.OffsetBottom = -10f * s;
            }

            if (_narrationRoot != null)
            {
                float narrH = 56f * s;
                HudTheme.PlaceBottomCenter(_narrationRoot, 86f + boxH + 8f, boxW, narrH);
                if (_narrationRoot.GetNodeOrNull<Control>("Background") is Control narrBg)
                    narrBg.Size = new Vector2(boxW, narrH);
                if (_narrationText != null)
                {
                    _narrationText.Position = new Vector2(24f * s, 8f * s);
                    _narrationText.Size = new Vector2(boxW - 48f * s, 40f * s);
                }
            }
        }

        private static void ScaleTopRightButton(Button? button, float baseX,
            float baseWidth, float boxWidth, float s)
        {
            if (button == null)
                return;

            float rightDistance = 1120f - (baseX + baseWidth);
            float width = baseWidth * s;
            float x = boxWidth - rightDistance * s - width;
            button.Position = new Vector2(x, 10f * s);
            button.Size = new Vector2(width, 30f * s);
        }
    }
}
