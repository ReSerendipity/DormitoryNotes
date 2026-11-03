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

        public override void _Ready()
        {
            // 启动即 MainMenu 时不会收到 GameStateChangedEvent，这里补一次初始可见性；
            // 否则 HUD 会压在同场景主菜单覆盖层之上。
            if (GameManager.Instance != null)
                Visible = GameFlowRules.HudVisible(GameManager.Instance.CurrentState);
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
