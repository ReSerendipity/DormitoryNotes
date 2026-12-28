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
    public partial class HUDManager : CanvasLayer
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
