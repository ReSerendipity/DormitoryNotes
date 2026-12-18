using Godot;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 游戏内时钟管理器。驱动日程切换，是所有时间相关事件的源头。
    ///
    /// Godot 迁移注记（P1a 第 3 批）：MonoBehaviour → Node；Awake/Update → _Ready/_Process；
    /// UnityEngine.Time.deltaTime → _Process(delta)；SerializeField → Export。
    /// 纯静态四方法（GetPeriod×2/MinutesUntilNextPeriod/FormatTime）已在 TimeRules（第 1 批）落地，
    /// 本类调用点相应改用 TimeRules.*，其余方法体语义逐字等价。
    /// </summary>
    public partial class TimeManager : Node
    {
        // 当前游戏内时间（分钟，起始 05:30 = 330，见 GameConstants.DayStartTime）
        public int CurrentTime { get; private set; } = GameConstants.DayStartTime;
        public TimePeriod CurrentPeriod { get; private set; }

        [Export] private float _realSecondsPerGameMinute = 1f;

        private float _accumulatedTime;

        public override void _Ready()
        {
            // 时段只在变化时发布事件，故按初始时间算好，避免 HUD 显示与时刻不符
            CurrentPeriod = TimeRules.GetPeriod(CurrentTime, GetCurrentWeekday());
        }

        /// <summary>
        /// 当前星期。TimeManager 与 GameManager 的初始化先后不确定，
        /// 取不到实例时按周一（新开局第 1 天即周一；读档路径先还原进度再拨时钟，不受此影响）。
        /// </summary>
        private static Weekday GetCurrentWeekday()
        {
            return GameManager.Instance != null
                ? GameManager.Instance.CurrentWeekday
                : Weekday.Monday;
        }

        public override void _Process(double delta)
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState != GameState.Playing)
                return;

            _accumulatedTime += (float)delta;
            if (_accumulatedTime >= _realSecondsPerGameMinute)
            {
                _accumulatedTime -= _realSecondsPerGameMinute;
                AdvanceMinute();
            }
        }

        private void AdvanceMinute()
        {
            int oldTime = CurrentTime;
            CurrentTime = (CurrentTime + 1) % GameConstants.MinutesPerDay;
            EventBus.Publish(new TimeChangedEvent(CurrentTime));

            TimePeriod newPeriod = TimeRules.GetPeriod(CurrentTime, GetCurrentWeekday());
            if (newPeriod != CurrentPeriod)
            {
                TimePeriod oldPeriod = CurrentPeriod;
                CurrentPeriod = newPeriod;
                EventBus.Publish(new TimePeriodChangedEvent(oldPeriod, newPeriod));
            }

            // 跨天（午夜 0 点）
            if (CurrentTime == 0)
            {
                // nullable 适配：源仓为 Instance?. 后紧跟解引用（Unity 无可空注解不报警）。
                // 运行时由 _Process 的 Instance/Playing 门禁保证非空，! 为忠实断言。
                // 学期最后一天封顶：AdvanceDay 返回 false 时不发 DayChangedEvent，
                // 避免把最后一天当成"新的一天"重复触发日常结算。
                if (GameManager.Instance!.AdvanceDay())
                {
                    EventBus.Publish(new DayChangedEvent(
                        GameManager.Instance.CurrentDay,
                        GameManager.Instance.CurrentWeekday,
                        GameManager.Instance.CurrentWeek));

                    // v0.2 章节过场：章首日给一句"上一章怎么收的 + 这一章从哪开始"，
                    // 章内不跳时间，过场只交代季节与事件节点。
                    int day = GameManager.Instance.CurrentDay;
                    if (ChapterRules.IsChapterStart(day))
                    {
                        int chapter = ChapterRules.ChapterOf(day);
                        string lead = chapter > 1
                            ? ChapterRules.TransitionFor(chapter - 1) + "\n"
                            : string.Empty;
                        EventBus.Publish(new NoticeEvent(
                            $"{lead}第 {chapter} 章 · {ChapterRules.TitleOf(chapter)}\n" +
                            ChapterRules.OpeningFor(chapter)));
                    }
                }
            }
        }

        /// <summary>
        /// 快进指定分钟数（调试工具使用）。会正常触发时段与跨天事件。
        /// </summary>
        public void AdvanceMinutes(int minutes)
        {
            for (int i = 0; i < minutes; i++)
                AdvanceMinute();
        }

        /// <summary>
        /// 推进到下一时段的起点（巡查抓捕的时间损失后果，F-0006 AC3）。
        /// 逐分钟推进以照常发布时段切换与跨天事件——熄灯后被抓会跨过午夜，
        /// 日期与压抑值都按正常路径结算，不走任何后门。
        /// 调用方若需豁免"跨 FreeTime 结尾吞禁足配额"，
        /// 要用 PunishmentSystem.BeginForcedAdvance/EndForcedAdvance 括住本调用
        /// （PunishmentSystem 候 P1a 后续批次接入，注记：源仓接口语义见此）。
        /// </summary>
        public void AdvanceToNextPeriod()
        {
            AdvanceMinutes(TimeRules.MinutesUntilNextPeriod(CurrentTime, GetCurrentWeekday()));
        }

        /// <summary>
        /// 快进到下一个 00:00，即推进一整天（调试工具使用）。
        /// </summary>
        public void AdvanceOneDay()
        {
            int minutesToMidnight = GameConstants.MinutesPerDay - CurrentTime;
            if (minutesToMidnight <= 0)
                minutesToMidnight = GameConstants.MinutesPerDay;
            AdvanceMinutes(minutesToMidnight);
        }

        /// <summary>
        /// 快进到目标星期几的指定分钟（调试工具使用，如跳到周六清晨验收周末日程）。
        /// 逐分钟推进以照常触发时段切换与跨天事件；任何（星期，分钟）组合七天内必然到达。
        /// </summary>
        public void AdvanceToWeekday(Weekday target, int targetMinute)
        {
            int minute = Mathf.Clamp(targetMinute, 0, GameConstants.MinutesPerDay - 1);
            int safety = GameConstants.MinutesPerDay * GameConstants.DaysPerWeek;
            while (safety-- > 0)
            {
                if (CurrentTime == minute && GetCurrentWeekday() == target)
                    return;
                AdvanceMinute();
            }
        }

        /// <summary>
        /// 读档用：把时钟拨到存档时刻。时段确实变了才发 TimePeriodChangedEvent，
        /// 让任务派发、处分结算等监听者按正常路径复位；跨天不在此处触发。
        /// </summary>
        public void RestoreTime(int minutes)
        {
            int clamped = Mathf.Clamp(minutes, 0, GameConstants.MinutesPerDay - 1);
            _accumulatedTime = 0f;
            CurrentTime = clamped;

            TimePeriod restored = TimeRules.GetPeriod(clamped, GetCurrentWeekday());
            if (restored != CurrentPeriod)
            {
                TimePeriod oldPeriod = CurrentPeriod;
                CurrentPeriod = restored;
                EventBus.Publish(new TimePeriodChangedEvent(oldPeriod, restored));
            }

            EventBus.Publish(new TimeChangedEvent(CurrentTime));
        }
    }
}
