using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 对话面板：底部黑条 + 说话人 + 正文 + 预建 4 行选项 + 操作提示。
    /// 只订阅事件做渲染，输入归 DialogueSystem；节点全部由建造器预建。
    /// 组件挂在常活宿主上，视觉根 Box 默认隐藏。
    ///
    /// Godot 迁移注记（P1e 第 13 批）：GameObject.SetActive → Control.Visible；
    /// TMP &lt;color=#8B0000&gt; 选项序号富文本 → Label BBCode（[color=#8B0000]）；
    /// 布局直译（源仓 CreateDialoguePanel 段）：Box 底中上方 86px 1120×270 黑 78%；
    /// 说话人 18pt 红 (0.85,0.3,0.3) 顶左 24/14；正文 16pt 顶左 24/46 1072×92；
    /// 选项 4 行 15pt 自 140 起每行 +24；提示 14pt 右下角（右缘内 16、底缘上 10）。
    /// </summary>
    public partial class DialoguePanel : Control
    {
        private Control? _panelRoot;
        private Label? _speakerText;
        private Label? _bodyText;
        private Label? _hintText;
        private readonly RichTextLabel?[] _choiceTexts = new RichTextLabel?[4];
        private readonly Button?[] _choiceButtons = new Button?[4];
        private Button? _farewellButton;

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
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<DialogueStartedEvent>(OnStarted);
            EventBus.Unsubscribe<DialogueLineEvent>(OnLine);
            EventBus.Unsubscribe<DialogueChoiceOfferEvent>(OnChoices);
            EventBus.Unsubscribe<DialogueEndedEvent>(OnEnded);
        }

        /// <summary>建造器接线（源仓 SerializedObject 写引用的等价）。</summary>
        public void Bind(Control panelRoot, Label speaker, Label body, Label hint,
            RichTextLabel?[] choices, Button farewell)
        {
            _panelRoot = panelRoot;
            _speakerText = speaker;
            _bodyText = body;
            _hintText = hint;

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

            // 对话面板带「告辞」鼠标按钮：与 PausePanel 同口径解除捕获，
            // 否则捕获态下第一次点击落在窗口中心、按钮不触发（需再点一次）。
            CursorReleased = true;
            Input.MouseMode = Input.MouseModeEnum.Visible;

            if (_speakerText != null)
                _speakerText.Text = e.NpcName;

            if (_bodyText != null)
                _bodyText.Text = string.Empty;

            ClearChoices();
        }

        private void OnLine(DialogueLineEvent e)
        {
            if (_speakerText != null && !string.IsNullOrEmpty(e.Speaker))
                _speakerText.Text = e.Speaker;

            if (_bodyText != null)
                _bodyText.Text = e.Text;

            ClearChoices();

            if (_hintText != null)
                _hintText.Text = e.HasChoices ? "点击选项 / 数字键" : "点击 / [E] 继续";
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
                    choice.Text = $"[color=#8B0000]{i + 1}.[/color] {e.Labels[i]}";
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
    }
}
