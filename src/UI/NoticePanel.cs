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
    public partial class NoticePanel : Control
    {
        private Label? _noticeText;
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

        private readonly Queue<string> _queue = new();
        private bool _displaying;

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
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<PunishmentAppliedEvent>(OnPunishmentApplied);
            EventBus.Unsubscribe<PunishmentBlockedEvent>(OnPunishmentBlocked);
            EventBus.Unsubscribe<NoticeEvent>(OnNotice);
            EventBus.Unsubscribe<ItemPickedUpEvent>(OnItemPickedUp);
        }

        public void Bind(Label noticeText, Control? fadeRoot = null)
        {
            _noticeText = noticeText;
            _fadeRoot = fadeRoot ?? this;
            // 绑定即隐藏（源仓 CanvasGroup 初值 alpha=0，占位/背景不上屏）
            _fadeRoot.Modulate = new Color(1, 1, 1, 0f);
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

        private void Enqueue(string message)
        {
            if (string.IsNullOrEmpty(message))
                return;

            while (_queue.Count >= _maxQueue)
                _queue.Dequeue();

            _queue.Enqueue(message);

            if (!_displaying)
                _ = DrainQueue();
        }

        private async System.Threading.Tasks.Task DrainQueue()
        {
            _displaying = true;

            while (_queue.Count > 0)
            {
                if (_noticeText != null)
                    _noticeText.Text = _queue.Dequeue();

                await FadeTo(1f, _fadeInDuration);
                await ToSignal(GetTree().CreateTimer(_visibleDuration), SceneTreeTimer.SignalName.Timeout);
                await FadeTo(0f, _fadeOutDuration);
            }

            _displaying = false;
        }

        private async System.Threading.Tasks.Task FadeTo(float target, float duration)
        {
            Control root = _fadeRoot ?? this;
            if (duration <= 0f)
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
