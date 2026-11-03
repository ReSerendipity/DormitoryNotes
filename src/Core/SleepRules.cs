namespace DormitoryNotes.Core
{
    /// <summary>
    /// 就寝纯逻辑（F-0014 B 期，TestingStrategy §4.1：可测的部分留纯逻辑）。
    /// 睡觉 = 熄灯时段内把时钟推进到次日清晨（DayStartTime），推进走
    /// TimeManager.AdvanceMinutes 的逐分钟事件链（时段切换/跨天照发）；
    /// 这里只回答两件事：现在能不能睡、还要多少分钟到天亮。
    ///
    /// Godot 迁移注记（P4 阻塞补齐批）：Unity 源仓逐字直迁，无引擎依赖。
    /// </summary>
    public static class SleepRules
    {
        /// <summary>
        /// 只有熄灯时能上床（GDD §2.1：23:30-05:30 强制就寝）。
        /// 其余时段床仍可交互、由提示说明（不走 SetEnabled(false)——禁用后连
        /// 「这是床」的提示都不给，与食堂窗口同口径）。
        /// </summary>
        public static bool CanSleep(TimePeriod currentPeriod)
        {
            return currentPeriod == TimePeriod.LightsOut;
        }

        /// <summary>
        /// 从当前时刻推进到（次日或当日）清晨起的分钟数。熄灯横跨午夜：
        /// 23:30 起点 → 360；午夜 00:00 → 330；05:29 → 1；已是清晨起点 → 0。
        /// </summary>
        public static int MinutesUntilDawn(int currentTime, int dayStartMinute, int minutesPerDay)
        {
            int delta = dayStartMinute - currentTime;
            return delta < 0 ? delta + minutesPerDay : delta;
        }
    }
}
