using System.Collections.Generic;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 底部通用通知条。处分落地/交互被拒/拾取提示等系统消息统一在此呈现。
    /// 消息排队显示：忙时进入队列，当前条淡出后接下一条，避免互相覆盖。
    /// 挂在独立 Panels 画布上——HUD 画布在 Paused/Dialogue 状态会被整体禁用，
    /// 而"背包已满"这类提示恰恰要在打开背包时出现。
    ///
    /// Godot 迁移注记（P1e 第 12 批）：StartCoroutine/FadeTo → async/await +
    /// CreateTween().TweenProperty(modulate:a)（帧驱动等价）；WaitForSeconds →
    /// GetTree().CreateTimer；CanvasGroup → Modulate:A + MouseFilter.Ignore（不挡射线）。
    /// </summary>
    public partial class NoticePanel : Control, IFontScaleAware
    {
        private Label? _noticeText;
        /// <summary>通知条根控件（用于对话时上移，避免压住对话框选项）。</summary>
        private Control? _panelRoot;
        private float _baseBottom = 150f;
        /// <summary>2026-12-29 字号档：通知条当前尺寸（100% 为 620×40），随字号档一起放大。</summary>
        private float _noticeWidth = 620f;
        private float _noticeHeight = 40f;
        /// <summary>对话进行中（通知条抬到顶部 110px）；字号档变化时据此重算位置。</summary>
        private bool _atTop;
        /// <summary>淡入淡出的实际作用节点。源仓 CanvasGroup 挂在通知条根物体（背景+文本是其子），
        /// 故这里由 Bind 传入根控件；Godot 迁移初版把驱动节点建成了背景/文本的兄弟，
        /// 其 Modulate 只影响自身（空壳），背景与文案永远全亮——第三轮「自动存档提示常驻」根因。</summary>
        private Control _fadeRoot = null!;

        [Export] private float _fadeInDuration = 0.2f;
        [Export] private float _fadeOutDuration = 0.25f;
        /// <summary>单条消息停留时长（秒）。</summary>
        [Export] private float _visibleDuration = 3.5f;
        /// <summary>队列积压超过此数直接丢弃最旧消息，防止事件风暴刷屏。</summary>
        [Export] private int _maxQueue = 5;

        private readonly Queue<(string Text, bool AutoSave, int Day, int Time)> _queue = new();
        private bool _displaying;
        /// <summary>当前正在显示的条目是否为自动存档（用于就地刷新，不重复排队）。</summary>
        private bool _displayingAutoSave;

        public override void _Ready()
        {
            // 与 QuestPanel 同理：保持激活，隐藏只用 alpha，不挡射线
            Modulate = new Color(1, 1, 1, 0f);
            MouseFilter = MouseFilterEnum.Ignore;
            _fadeRoot ??= this;
        }

        /// <summary>供自检读取「视觉上是否可见」的 alpha（作用节点而非驱动空壳）。</summary>
        public float FadeAlpha => (_fadeRoot ?? this).Modulate.A;

        public override void _EnterTree()
        {
            EventBus.Subscribe<PunishmentAppliedEvent>(OnPunishmentApplied);
            EventBus.Subscribe<PunishmentBlockedEvent>(OnPunishmentBlocked);
            EventBus.Subscribe<NoticeEvent>(OnNotice);
            EventBus.Subscribe<ItemPickedUpEvent>(OnItemPickedUp);
            EventBus.Subscribe<SaveCompletedEvent>(OnSaveCompleted);
            EventBus.Subscribe<DialogueStartedEvent>(OnDialogueStarted);
            EventBus.Subscribe<DialogueEndedEvent>(OnDialogueEnded);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<PunishmentAppliedEvent>(OnPunishmentApplied);
            EventBus.Unsubscribe<PunishmentBlockedEvent>(OnPunishmentBlocked);
            EventBus.Unsubscribe<NoticeEvent>(OnNotice);
            EventBus.Unsubscribe<ItemPickedUpEvent>(OnItemPickedUp);
            EventBus.Unsubscribe<SaveCompletedEvent>(OnSaveCompleted);
            EventBus.Unsubscribe<DialogueStartedEvent>(OnDialogueStarted);
            EventBus.Unsubscribe<DialogueEndedEvent>(OnDialogueEnded);
        }

        public void Bind(Label noticeText, Control? fadeRoot = null, float baseBottom = 150f)
        {
            _noticeText = noticeText;
            _fadeRoot = fadeRoot ?? this;
            _panelRoot = fadeRoot;
            _baseBottom = baseBottom;
            // 绑定即隐藏（源仓 CanvasGroup 初值 alpha=0，占位/背景不上屏）
            _fadeRoot.Modulate = new Color(1, 1, 1, 0f);
            ApplyFontScaleLayout(HudTheme.FontScale);
        }

        /// <summary>
        /// 字号档布局（2026-12-29）：通知条 620×40 随字号等比放大（150% → 930×60），
        /// 长消息（如 26 字的"不在宿舍范围内…"）不会顶出胶囊底；对话抬顶态按新高度重算。
        /// </summary>
        public void ApplyFontScaleLayout(float scale)
        {
            float s = Mathf.Max(1f, scale);
            _noticeWidth = 620f * s;
            _noticeHeight = 40f * s;
            if (_panelRoot == null)
                return;

            if (_panelRoot.GetNodeOrNull<Control>("Background") is Control bg)
                bg.Size = new Vector2(_noticeWidth, _noticeHeight);
            if (_noticeText != null)
                _noticeText.Size = new Vector2(_noticeWidth, _noticeHeight);

            if (_atTop)
                SetTop(110f * s);
            else
                SetBottom(_baseBottom);
        }

        /// <summary>对话时把通知条抬到屏幕上方，避免盖住对话框选项；结束后回原位。</summary>
        private void OnDialogueStarted(DialogueStartedEvent e)
        {
            // 顶部中央比“对话框正上方”更不挡人物/场景；对话框在底部 86–426px。
            _atTop = true;
            SetTop(110f * Mathf.Max(1f, HudTheme.FontScale));
        }

        private void OnDialogueEnded(DialogueEndedEvent e)
        {
            _atTop = false;
            SetBottom(_baseBottom);
        }

        private void SetTop(float top)
        {
            if (_panelRoot == null)
                return;

            float viewportHeight = _panelRoot.GetViewportRect().Size.Y;
            SetBottom(Mathf.Max(0f, viewportHeight - top - _noticeHeight));
        }

        private void SetBottom(float bottom)
        {
            if (_panelRoot == null)
                return;

            _panelRoot.OffsetTop = -(bottom + _noticeHeight);
            _panelRoot.OffsetBottom = -bottom;
            _panelRoot.OffsetLeft = -_noticeWidth / 2f;
            _panelRoot.OffsetRight = _noticeWidth / 2f;
        }

        private void OnItemPickedUp(ItemPickedUpEvent e)
        {
            Enqueue($"已拾取 {e.DisplayName} ×{e.Count}");
        }

        private void OnPunishmentApplied(PunishmentAppliedEvent e)
        {
            Enqueue($"处分【{e.PunishmentName}】{e.EffectText}");
        }

        private void OnPunishmentBlocked(PunishmentBlockedEvent e)
        {
            Enqueue(e.Message);
        }

        private void OnNotice(NoticeEvent e)
        {
            Enqueue(e.Message);
        }

        /// <summary>
        /// 自动存档 toast（复测缺陷 5）：文案不在写档时定格，而是「显示时」按当前游戏时间
        /// 格式化；若已有自动存档条正在显示则就地刷新、不再排队。这样 F6 一次跨过多小时
        /// 时不会先播出 12:30 的旧条，标签也不会停在存档瞬间的旧时刻。
        /// （手动存档仍走 NoticeEvent 文案，见 SaveSystem.SaveToSlot。）
        /// </summary>
        private void OnSaveCompleted(SaveCompletedEvent e)
        {
            if (!e.IsAuto)
                return;

            string text = FormatAutoSaveNow(e.Day, e.Time);
            if (_displayingAutoSave)
            {
                if (_noticeText != null)
                    _noticeText.Text = text;

                return;
            }

            if (HasPendingAutoSave())
                return;

            EnqueueInternal(string.Empty, autoSave: true, e.Day, e.Time);
        }

        /// <summary>显示时取当前游戏时间；取不到 GameManager 时退回事件载荷。</summary>
        private static string FormatAutoSaveNow(int fallbackDay, int fallbackTime)
        {
            GameManager? gm = GameManager.Instance;
            int day = gm?.CurrentDay ?? fallbackDay;
            int time = gm?.Time?.CurrentTime ?? fallbackTime;
            return $"已自动存档（第{day}天 {TimeRules.FormatTime(time)}）";
        }

        private void Enqueue(string message)
        {
            if (string.IsNullOrEmpty(message))
                return;

            EnqueueInternal(message, autoSave: false, 0, 0);
        }

        private void EnqueueInternal(string message, bool autoSave, int day, int time)
        {
            while (_queue.Count >= _maxQueue)
                _queue.Dequeue();

            _queue.Enqueue((message, autoSave, day, time));

            if (!_displaying)
                _ = DrainQueue();
        }

        private bool HasPendingAutoSave()
        {
            foreach ((string _, bool autoSave, int _, int _) in _queue)
            {
                if (autoSave)
                    return true;
            }

            return false;
        }

        private async System.Threading.Tasks.Task DrainQueue()
        {
            _displaying = true;

            while (_queue.Count > 0)
            {
                (string text, bool autoSave, int day, int time) = _queue.Dequeue();
                _displayingAutoSave = autoSave;
                if (autoSave)
                    text = FormatAutoSaveNow(day, time);

                if (_noticeText != null)
                    _noticeText.Text = text;

                await FadeTo(1f, _fadeInDuration);
                await ToSignal(GetTree().CreateTimer(_visibleDuration), SceneTreeTimer.SignalName.Timeout);
                await FadeTo(0f, _fadeOutDuration);
            }

            _displayingAutoSave = false;
            _displaying = false;
        }

        private async System.Threading.Tasks.Task FadeTo(float target, float duration)
        {
            Control root = _fadeRoot ?? this;
            if (duration <= 0f || !HudTheme.MotionEnabled)
            {
                root.Modulate = new Color(1, 1, 1, target);
                return;
            }

            var tween = CreateTween();
            tween.TweenProperty(root, "modulate:a", target, duration);
            await ToSignal(tween, Tween.SignalName.Finished);
            root.Modulate = new Color(1, 1, 1, target);
        }
    }
}
