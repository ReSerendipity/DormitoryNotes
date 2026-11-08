using DormitoryNotes.Core.Data;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 跑腿时段窗口的纯逻辑（TestingStrategy §4.1：可测的部分不留引擎节点）。
    /// 时段先后一律用 TimePeriod 的枚举序——它就是校历作息的顺序，
    /// 跨天与跨午夜由 currentDay != acceptedDay 单独拦住，不靠枚举回绕。
    /// Godot 迁移注记（P1a 第 5 批）：零引擎依赖，逐字直迁。
    /// </summary>
    public static class ErrandRules
    {
        /// <summary>时段是否落在 [from, to] 闭区间内（含端点）。</summary>
        public static bool InWindow(TimePeriod period, TimePeriod from, TimePeriod to)
        {
            int value = (int)period;
            return value >= (int)from && value <= (int)to;
        }

        /// <summary>
        /// 此刻能否接下这趟跑腿。定义不完整一律不接受——
        /// 宁可不派任务，也不要派出一趟永远交付不掉的跑腿。
        /// </summary>
        public static bool CanAccept(ErrandDef def, TimePeriod period)
        {
            if (def == null)
                return false;

            return InWindow(period, def.AcceptFrom, def.AcceptTo);
        }

        /// <summary>
        /// 已接下的跑腿在此刻是否已作废。跨天（含跨过午夜被 AdvanceToNextPeriod 推过去）一律作废：
        /// 枚举序回绕会让「今天的 LightsOut」看起来比「昨天的 Breakfast」更早，
        /// 只比大小会让过期任务在午夜后复活。
        ///
        /// 时段口径的唯一例外是早餐跑腿：截止 = Breakfast 的跑腿与食堂取物窗共用同一个
        /// <see cref="GameConstants.MealTailMinutes"/> 尾巴——07:30–07:49 取到的早餐仍可交，
        /// 07:50 尾巴结束即作废（判定与取物窗同源，不各写一个 20）。
        /// 其它跑腿的截止时段一律不变（换段即作废）。
        /// currentTime 为当日分钟数；负值表示没有时钟读数，退化为严格按时段判。
        /// </summary>
        public static bool IsExpired(ErrandDef def, int acceptedDay,
            int currentDay, TimePeriod currentPeriod, int currentTime)
        {
            if (def == null)
                return true;

            if (currentDay != acceptedDay)
                return true;

            if ((int)currentPeriod <= (int)def.DeadlinePeriod)
                return false;

            // 只放宽早餐跑腿；其余跑腿换段即作废，与改动前逐字等价。
            if (def.DeadlinePeriod != TimePeriod.Breakfast || currentTime < 0)
                return true;

            Weekday weekday = (Weekday)((currentDay - 1) % GameConstants.DaysPerWeek);
            int elapsed = TimeRules.MinutesSincePeriodStart(currentTime, weekday);
            if (elapsed >= GameConstants.MealTailMinutes)
                return true;

            // 尾巴只在「紧邻的上一时段正是早餐」时成立（与取物窗同口径，不跨段误放）。
            int previousMinute = currentTime - elapsed - 1;
            if (previousMinute < 0)
                previousMinute += GameConstants.MinutesPerDay;

            return TimeRules.GetPeriod(previousMinute, weekday) != TimePeriod.Breakfast;
        }

        /// <summary>
        /// 定义自检查题：返回可读问题描述，配置正确时返回 null。
        /// 存在理由：时段窗口写反（截止早于接单起点）不会报错，只会表现为
        /// 「刚接下的跑腿下一秒就作废」，玩家与验收者都无从归因，故必须在启动时吵出来。
        /// </summary>
        public static string? DescribeProblem(ErrandDef def)
        {
            if (def == null)
                return "定义为空";

            if (string.IsNullOrEmpty(def.Id))
                return "缺少 Id";

            if (string.IsNullOrEmpty(def.RequesterNpcId))
                return $"{def.Id}：缺少 RequesterNpcId";

            if (string.IsNullOrEmpty(def.ItemId))
                return $"{def.Id}：缺少 ItemId";

            if (def.ItemCount <= 0)
                return $"{def.Id}：ItemCount 必须为正，当前 {def.ItemCount}";

            if ((int)def.AcceptTo < (int)def.AcceptFrom)
                return $"{def.Id}：接单窗口倒挂（{def.AcceptFrom} → {def.AcceptTo}）";

            if ((int)def.DeadlinePeriod < (int)def.AcceptTo)
                return $"{def.Id}：截止时段({def.DeadlinePeriod}) 早于接单起点结束({def.AcceptTo})，接下即过期";

            return null;
        }
    }
}
