using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 每日一事件播报（P0-19）：每天清晨（Dawn 时段）说一句"今天学校里有什么事"。
    ///
    /// 为什么挂在 Dawn 而不是 DayChanged：DayChanged 在午夜 0 点发，玩家多半已经睡了，
    /// 提示会白白漏掉；Dawn 是起床时间，正好是"今天"真正开始的地方。
    ///
    /// 不落档：内容由天数决定，读档重进最多再播一次，不会丢进度也不会重复记账。
    /// </summary>
    public partial class DailyEventDirector : Node
    {
        private int _lastShownDay = -1;

        public override void _Ready()
        {
            // 开局就停在 Dawn（05:30）：直接补播当天这条，不必等下一次时段切换。
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
                ShowIfNeeded(GameManager.Instance.CurrentDay);
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<TimePeriodChangedEvent>(OnPeriodChanged);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<TimePeriodChangedEvent>(OnPeriodChanged);
        }

        private void OnPeriodChanged(TimePeriodChangedEvent e)
        {
            if (e.NewPeriod != TimePeriod.Dawn)
                return;

            GameManager? gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing)
                return;

            ShowIfNeeded(gm.CurrentDay);
        }

        private void ShowIfNeeded(int day)
        {
            if (day == _lastShownDay)
                return;

            DailyEventDef? def = DailyEventRules.ForDay(day);
            if (def == null)
                return;

            _lastShownDay = day;
            GD.Print($"[DailyEvent] day {day} · {def.Title}");
            EventBus.Publish(new NoticeEvent($"今天：{def.Title}\n{def.Text}"));
        }
    }
}