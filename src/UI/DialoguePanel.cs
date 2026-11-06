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
        private Button? _farewellButton;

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
            for (int i = 0; i < _choiceTexts.Length && i < choices.Length; i++)
                _choiceTexts[i] = choices[i];

            _farewellButton = farewell;
            _farewellButton.Pressed += OnFarewellPressed;
        }

        private void OnFarewellPressed()
        {
            NPC.DialogueSystem.Instance?.RequestFarewell();
        }

        private void OnStarted(DialogueStartedEvent e)
        {
            if (_panelRoot != null)
                _panelRoot.Visible = true;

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
                _hintText.Text = e.HasChoices ? "按数字键选择" : "[E] 继续";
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
                }
                else
                {
                    choice.Visible = false;
                }
            }
        }

        private void OnEnded(DialogueEndedEvent e)
        {
            if (_panelRoot != null)
                _panelRoot.Visible = false;

            ClearChoices();
        }

        private void ClearChoices()
        {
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
