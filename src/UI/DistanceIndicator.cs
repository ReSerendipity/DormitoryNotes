using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 目标距离提示。任务进行中且距离小于显示范围时，
    /// 在左上任务卡下缘、与任务卡左缘对齐（x=120）显示「教学楼入口 13m」。
    /// Godot 迁移注记（P1e 第 12 批）：CanvasGroup.alpha → Modulate:A；
    /// 2026-12-29（UI 审查）：旧布局 (20, 282) 贴屏幕最左缘、与 120 对齐的左上簇错位；
    /// 现由 HudCanvasBuilder / HUDManager 按任务卡实际高度跟随定位（类头注记同步修正）。
    /// </summary>
    public partial class DistanceIndicator : Control
    {
        private Label? _distanceText;
        /// <summary>显隐作用对象。源仓 CanvasGroup 挂在「文本所在根」上；Godot 文本是兄弟节点，
        /// 必须对根（DistanceIndicator 容器）调 Modulate，否则显隐落在零尺寸的驱动件上等于空转。</summary>
        private CanvasItem? _visualRoot;

        /// <summary>低于此距离视为已到达，提示淡出。</summary>
        [Export] private float _arrivalDistance = 3f;

        public override void _Ready()
        {
            // 挂树即按源仓 CanvasGroup 初值 alpha=0 隐藏（占位文案不上屏）；
            // 显隐只落在文本根，驱动节点自身不动 Modulate——否则它作为根的子树
            // 会把 alpha=0 乘进最终渲染（第一次接线时踩过这个坑）。
            SetShown(false);
        }

        private void SetShown(bool show)
        {
            // 未绑定时没有可显示的文本（也无可作用对象），保持驱动节点本身为满 alpha
            if (_visualRoot != null)
                _visualRoot.Modulate = new Color(1, 1, 1, show ? 1f : 0f);
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<QuestProgressedEvent>(OnQuestProgressed);
            EventBus.Subscribe<QuestStartedEvent>(OnQuestStarted);
            EventBus.Subscribe<QuestClearedEvent>(OnQuestCleared);
            EventBus.Subscribe<QuestCompletedEvent>(OnQuestCompleted);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<QuestProgressedEvent>(OnQuestProgressed);
            EventBus.Unsubscribe<QuestStartedEvent>(OnQuestStarted);
            EventBus.Unsubscribe<QuestClearedEvent>(OnQuestCleared);
            EventBus.Unsubscribe<QuestCompletedEvent>(OnQuestCompleted);
        }

        public void Bind(Label distanceText, CanvasItem visualRoot)
        {
            _distanceText = distanceText;
            _visualRoot = visualRoot;
            SetShown(false); // 绑定即按源仓 CanvasGroup 初值 alpha=0 隐藏（占位文案不上屏）
        }

        private void OnQuestProgressed(QuestProgressedEvent e)
        {
            // 导航审查 2026-12-29 阶段 5：跨层（楼上/楼下）或隔墙（目标在楼内、人还在楼外）时，
            // 距离数字再小也不算"已到达"，距离行不淡出并带提示后缀；同层直达仍是 ≤3m 淡出。
            bool crossFloor = e.FloorDelta != 0;
            bool arrived = !crossFloor && !e.BlockedByWall && e.Distance <= _arrivalDistance;
            bool show = e.WithinDisplayRange && !arrived;

            if (show && _distanceText != null)
            {
                // 距离失真（F-0009，0-19 档）：HUD 读数乘 AtmosphereState 的失真倍率；
                // 真距离一旦近于恢复阈值就显示真值——"走近即揭穿"落在数字上，
                // 玩家亲眼看着 17m 缩水成 3m
                float display = e.Distance;
                float scale = AtmosphereState.DelusionDistanceScale;
                if (scale > 1.001f && e.Distance > GameConstants.DelusionWarpRecoverWithinMeters)
                    display = e.Distance * scale;

                string suffix = NavigationRules.DistanceHintSuffix(e.FloorDelta, e.BlockedByWall);
                _distanceText.Text = $"{e.TargetName}{suffix} {Mathf.RoundToInt(display)}m";
            }

            SetShown(show);
        }

        // 导航审查 2026-12-29 阶段 6：新任务上台（含臆想假任务）先清掉上一条的距离读数。
        // 假任务 Target=null、QuestManager 不发进度事件——旧文字曾在假任务期间挂满 20 游戏分钟；
        // 真任务在 ≤0.25s 内会收到新的 QuestProgressedEvent 自然恢复显示。
        private void OnQuestStarted(QuestStartedEvent e) => HidePanel();

        private void OnQuestCleared(QuestClearedEvent e) => HidePanel();

        private void OnQuestCompleted(QuestCompletedEvent e) => HidePanel();

        // Godot 注记：避让 CanvasItem 内建 Hide 同名，语义不变
        private void HidePanel()
        {
            SetShown(false);
        }
    }
}
