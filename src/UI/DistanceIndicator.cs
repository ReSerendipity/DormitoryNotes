using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 目标距离提示。任务进行中且距离小于显示范围时，
    /// 在屏幕右侧显示「教学楼入口 13m」。
    /// Godot 迁移注记（P1e 第 12 批）：CanvasGroup.alpha → Modulate:A；
    /// 布局直译：右缘内 15px、垂直中部上移 70px、250×30、18pt 右对齐。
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
            EventBus.Subscribe<QuestClearedEvent>(OnQuestCleared);
            EventBus.Subscribe<QuestCompletedEvent>(OnQuestCompleted);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<QuestProgressedEvent>(OnQuestProgressed);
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
            bool show = e.WithinDisplayRange && e.Distance > _arrivalDistance;

            if (show && _distanceText != null)
            {
                // 距离失真（F-0009，0-19 档）：HUD 读数乘 AtmosphereState 的失真倍率；
                // 真距离一旦近于恢复阈值就显示真值——"走近即揭穿"落在数字上，
                // 玩家亲眼看着 17m 缩水成 3m
                float display = e.Distance;
                float scale = AtmosphereState.DelusionDistanceScale;
                if (scale > 1.001f && e.Distance > GameConstants.DelusionWarpRecoverWithinMeters)
                    display = e.Distance * scale;

                _distanceText.Text = $"{e.TargetName} {Mathf.RoundToInt(display)}m";
            }

            SetShown(show);
        }

        private void OnQuestCleared(QuestClearedEvent e) => HidePanel();

        private void OnQuestCompleted(QuestCompletedEvent e) => HidePanel();

        // Godot 注记：避让 CanvasItem 内建 Hide 同名，语义不变
        private void HidePanel()
        {
            SetShown(false);
        }
    }
}
