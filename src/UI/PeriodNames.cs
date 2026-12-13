using DormitoryNotes.Core;

namespace DormitoryNotes.UI
{
    /// <summary>
    /// 时段/星期显示名纯映射表（P1e 第 12 批）。源仓定义在 TimeDisplay（MonoBehaviour）
    /// 的两张静态表——按双轨定式抽为纯 C#（xUnit 直测；TimeDisplay/Control 子类的
    /// 静态成员同样会触发 Node 类型初始化，引擎外宿主一碰即 Fatal，P1e 子批 1 同款教训），
    /// TimeDisplay 保留同名转发维持源仓 API。
    /// </summary>
    public static class PeriodNames
    {
        /// <summary>
        /// 时刻感知的时段显示名（QA-NIGHTLABEL）。LightsOut 覆盖 23:30–05:30 这一跨午夜区间，
        /// 而天数在 00:00 就递增，于是跨日后的 00:00–05:29 会显示成「第 N 天 + 熄灯就寝」，
        /// 读起来像新的一天还在催人就寝。这里只把这段凌晨改标为「深夜（未就寝）」，
        /// 时段枚举、日程边界与所有按天结算逻辑一律不动。
        /// </summary>
        public static string PeriodDisplayName(TimePeriod period, int minuteOfDay)
        {
            if (period == TimePeriod.LightsOut && minuteOfDay < GameConstants.DayStartTime)
                return "深夜（未就寝）";
            return PeriodDisplayName(period);
        }

        public static string PeriodDisplayName(TimePeriod period)
        {
            return period switch
            {
                TimePeriod.Dawn            => "清晨洗漱",
                TimePeriod.MorningExercise => "早操",
                TimePeriod.MorningStudy    => "早自习",
                TimePeriod.Breakfast       => "早餐",
                TimePeriod.MorningClass    => "上午课程",
                TimePeriod.Lunch           => "午餐",
                TimePeriod.NoonBreak       => "午休",
                TimePeriod.AfternoonClass  => "下午课程",
                TimePeriod.FreeTime        => "自由活动",
                TimePeriod.EveningStudy    => "晚自习",
                TimePeriod.DormitoryDuty   => "宿舍内务",
                TimePeriod.DormStudy       => "宿舍自习",
                TimePeriod.LightsOut       => "熄灯就寝",
                _                          => "—"
            };
        }

        public static string WeekdayDisplayName(Weekday day)
        {
            return day switch
            {
                Weekday.Monday    => "星期一",
                Weekday.Tuesday   => "星期二",
                Weekday.Wednesday => "星期三",
                Weekday.Thursday  => "星期四",
                Weekday.Friday    => "星期五",
                Weekday.Saturday  => "星期六",
                Weekday.Sunday    => "星期日",
                _                 => "—"
            };
        }
    }
}
