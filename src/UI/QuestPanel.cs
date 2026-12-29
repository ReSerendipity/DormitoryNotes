using Godot;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 任务弹窗。黑色半透明背景，淡入显示。
    /// 臆想产生的假任务与完成提示会自动淡出，正式任务保持显示直到被清除。
    /// Godot 迁移注记（P1e 第 12 批）：协程淡入淡出/自动隐藏 → Tween+SceneTreeTimer；
    /// CanvasGroup → Modulate:A + MouseFilter.Ignore。
    /// </summary>
    public partial class QuestPanel : Control
    {
        private Label? _titleText;
        private Label? _descriptionText;

        [Export] private float _fadeInDuration = 0.3f;
        [Export] private float _fadeOutDuration = 0.2f;
        /// <summary>假任务停留时长（秒）。</summary>
        [Export] private float _fakeVisibleDuration = 6f;
        /// <summary>完成提示停留时长（秒）。</summary>
        [Export] private float _completedVisibleDuration = 2.5f;

        private Tween? _fadeTween;
        private Godot.Timer? _autoHideTimer;

        public override void _Ready()
        {
            // 对象必须保持激活（源仓同注释），隐藏只靠 alpha=0，且不挡交互
            Modulate = new Color(1, 1, 1, 0f);
            MouseFilter = MouseFilterEnum.Ignore;
        }

        public void Bind(Label title, Label description)
        {
            _titleText = title;
            _descriptionText = description;
        }

        /// <summary>
        /// 派发任务弹窗。假任务（臆想）会自动消失。
        /// </summary>
        public void Show(string title, string description, bool isFake)
        {
            SetText(title, description);
            // 2026-12-29：描述换行后卡片高度随实测行数增长（HUDManager 负责重排）。
            (GetParent() as IFontScaleAware)?.ApplyFontScaleLayout(HudTheme.FontScale);
            StartFadeIn();

            if (isFake)
                ScheduleAutoHide(_fakeVisibleDuration);
            else
                CancelAutoHide();
        }

        /// <summary>
        /// 显示完成提示，短暂停留后自动淡出。
        /// </summary>
        public void ShowCompleted(string title)
        {
            SetText(title, string.Empty);
            (GetParent() as IFontScaleAware)?.ApplyFontScaleLayout(HudTheme.FontScale);
            StartFadeIn();
            ScheduleAutoHide(_completedVisibleDuration);
        }

        /// <summary>隐藏（Godot 注记：避让 CanvasItem 内建 Hide 同名，语义不变）。</summary>
        public void HidePanel()
        {
            CancelAutoHide();
            StartFadeOut();
        }

        private void SetText(string title, string description)
        {
            if (_titleText != null)
                _titleText.Text = string.IsNullOrEmpty(title) ? title : "◆ " + title;
            if (_descriptionText != null)
                _descriptionText.Text = description;
        }

        private void StartFadeIn()
        {
            _fadeTween?.Kill();
            if (!HudTheme.MotionEnabled)
            {
                Modulate = new Color(1, 1, 1, 1);
                return;
            }
            _fadeTween = CreateTween();
            _fadeTween.TweenProperty(this, "modulate:a", 1f, _fadeInDuration);
        }

        private void StartFadeOut()
        {
            _fadeTween?.Kill();
            if (!HudTheme.MotionEnabled)
            {
                Modulate = new Color(1, 1, 1, 0);
                return;
            }
            _fadeTween = CreateTween();
            _fadeTween.TweenProperty(this, "modulate:a", 0f, _fadeOutDuration);
        }

        private void ScheduleAutoHide(float delay)
        {
            CancelAutoHide();
            _autoHideTimer = new Godot.Timer { WaitTime = delay, OneShot = true };
            AddChild(_autoHideTimer);
            _autoHideTimer.Timeout += StartFadeOut;
            _autoHideTimer.Start();
        }

        private void CancelAutoHide()
        {
            if (_autoHideTimer != null)
            {
                _autoHideTimer.Timeout -= StartFadeOut;
                _autoHideTimer.QueueFree();
                _autoHideTimer = null;
            }
        }
    }
}
