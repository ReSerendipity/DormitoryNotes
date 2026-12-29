using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;
using DormitoryNotes.Quest;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 任务面板（J 键）。显示当前任务槽的真实文本：跑腿 &gt; 假任务 &gt; 时段任务。
    /// 只读 QuestManager 的公开读数，不改任务状态。
    /// </summary>
    public partial class QuestLogPanel : InfoOverlayPanel
    {
        public static QuestLogPanel? Instance { get; private set; }

        private QuestManager? _quests;
        private Label? _body;

        public override void _Ready()
        {
            Instance = this;
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<QuestStartedEvent>(OnQuestChanged);
            EventBus.Subscribe<QuestClearedEvent>(OnQuestCleared);
            EventBus.Subscribe<QuestCompletedEvent>(OnQuestChanged);
            EventBus.Subscribe<ErrandChangedEvent>(OnErrandChanged);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<QuestStartedEvent>(OnQuestChanged);
            EventBus.Unsubscribe<QuestClearedEvent>(OnQuestCleared);
            EventBus.Unsubscribe<QuestCompletedEvent>(OnQuestChanged);
            EventBus.Unsubscribe<ErrandChangedEvent>(OnErrandChanged);
            if (Instance == this)
                Instance = null;
        }

        private void OnQuestChanged(QuestStartedEvent e)
        {
            if (IsOpen) Refresh();
        }

        private void OnQuestChanged(QuestCompletedEvent e)
        {
            if (IsOpen) Refresh();
        }

        private void OnQuestCleared(QuestClearedEvent e)
        {
            if (IsOpen) Refresh();
        }

        private void OnErrandChanged(ErrandChangedEvent e)
        {
            // 事件先于 QuestManager 更新 _errand 发布；延迟到本帧末尾读取，避免旧文本。
            if (IsOpen) CallDeferred(nameof(Refresh));
        }

        public void Build(CanvasLayer panels, QuestManager quests)
        {
            BuildShell(panels, "QuestLogPanel", "本子上记着的事", new Vector2(900f, 620f));
            HintLabel!.Text = HudCanvasBuilder.QuestLogHintText(HudCanvasBuilder.MobileUi);
            _quests = quests;
            _body = AddBodyLabel(string.Empty, 22);
            _body.CustomMinimumSize = new Vector2(820f, 300f);
        }

        public override void Open(bool resumeOnClose = true)
        {
            Refresh();
            base.Open(resumeOnClose);
        }

        private void Refresh()
        {
            if (_body == null)
                return;

            if (_quests == null)
            {
                _body.Text = "本子还没翻开。";
                return;
            }

            if (!_quests.HasDisplayedQuest)
            {
                _body.Text = "眼下没有要做的事。\n\n" +
                             "一天里该做的事会随时段自己出现在左上角；" +
                             "有人托你带东西、捎句话，得在对的时候跟人说上话，答应下来才算接下来。";
                return;
            }

            string target = string.IsNullOrEmpty(_quests.DisplayedTargetName)
                ? ""
                : $"\n\n去哪儿：{_quests.DisplayedTargetName}";
            _body.Text = $"◆ {_quests.DisplayedTitle}\n\n{_quests.DisplayedDescription}{target}";
        }
    }
}
