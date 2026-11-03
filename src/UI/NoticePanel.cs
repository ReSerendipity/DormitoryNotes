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
        }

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

        public void Bind(Label noticeText)
        {
            _noticeText = noticeText;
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
            if (duration <= 0f)
            {
                Modulate = new Color(1, 1, 1, target);
                return;
            }

            var tween = CreateTween();
            tween.TweenProperty(this, "modulate:a", target, duration);
            await ToSignal(tween, Tween.SignalName.Finished);
            Modulate = new Color(1, 1, 1, target);
        }
    }
}
