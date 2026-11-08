namespace DormitoryNotes.Core
{
    /// <summary>
    /// 时间纯逻辑（P1a 自 Unity TimeManager 剥离的静态部分，方法体逐字等价）。
    /// 落点说明：沿用源仓「XxxRules=纯逻辑 / XxxManager=引擎件」分层惯例
    /// （先例：CurfewRules/DutyRules/ExamRules/MoneyRules…）；
    /// TimeManager 的 Godot Node 化（Update 驱动 / 事件发布）在后续批次接入本类。
    /// </summary>
    public static class TimeRules
    {
        /// <summary>
        /// 纯逻辑：从给定分钟起，到时段发生变化还需要多少分钟（至少 1）。
        /// 刻意逐步试探而非硬编码各时段边界——边界表已在 GetPeriod 一处维护，
        /// 这里再抄一份必然漂移（周日还会按传入星期近似，跨天的星期推进由调用方负责）。
        /// </summary>
        public static int MinutesUntilNextPeriod(int time, Weekday weekday)
        {
            int start = ((time % GameConstants.MinutesPerDay) + GameConstants.MinutesPerDay)
                        % GameConstants.MinutesPerDay;
            TimePeriod current = GetPeriod(start, weekday);

            for (int step = 1; step <= GameConstants.MinutesPerDay; step++)
            {
                int probe = (start + step) % GameConstants.MinutesPerDay;
                if (GetPeriod(probe, weekday) != current)
                    return step;
            }

            return GameConstants.MinutesPerDay;
        }

        /// <summary>
        /// 纯逻辑：给定分钟距**当前时段起点**已过多少分钟（时段起点=0）。
        /// 只经 GetPeriod 反查边界，不在第二处抄时段表（边界表仍只维护在 GetPeriod）。
        /// 供「时段 + 尾巴」口径使用（食堂营业尾巴 / 取物窗同口径）。
        /// </summary>
        public static int MinutesSincePeriodStart(int time, Weekday weekday)
        {
            TimePeriod current = GetPeriod(time, weekday);

            for (int back = 1; back <= GameConstants.MinutesPerDay; back++)
            {
                int probe = time - back;
                if (probe < 0)
                    probe += GameConstants.MinutesPerDay;

                if (GetPeriod(probe, weekday) != current)
                    return back - 1;
            }

            return 0;
        }

        /// <summary>
        /// 根据分钟数获取对应时段。
        /// </summary>
        public static TimePeriod GetPeriod(int time)
        {
            return time switch
            {
                >= 330 and < 360   => TimePeriod.Dawn,            // 05:30-06:00 起床洗漱
                >= 360 and < 390   => TimePeriod.MorningExercise, // 06:00-06:30
                >= 390 and < 420   => TimePeriod.MorningStudy,   // 06:30-07:00
                >= 420 and < 450   => TimePeriod.Breakfast,      // 07:00-07:30
                >= 450 and < 720   => TimePeriod.MorningClass,   // 07:30-12:00
                >= 720 and < 750   => TimePeriod.Lunch,          // 12:00-12:30
                >= 750 and < 840   => TimePeriod.NoonBreak,     // 12:30-14:00
                >= 840 and < 1050  => TimePeriod.AfternoonClass,  // 14:00-17:30
                >= 1050 and < 1110 => TimePeriod.FreeTime,       // 17:30-18:30
                >= 1110 and < 1290 => TimePeriod.EveningStudy,   // 18:30-21:30
                >= 1290 and < 1350 => TimePeriod.DormitoryDuty, // 21:30-22:30 宿舍内务
                >= 1350 and < 1410 => TimePeriod.DormStudy,     // 22:30-23:30 宿舍自习
                _                  => TimePeriod.LightsOut       // 23:30-05:30
            };
        }

        /// <summary>
        /// 根据分钟数与星期获取对应时段。周一至周六为标准作息；
        /// 周日为半休日，下午 14:00-17:30（840-1049 分钟）不上课，改为自由活动（F-0005，GDD §2.2）。
        /// </summary>
        public static TimePeriod GetPeriod(int time, Weekday weekday)
        {
            if (weekday == Weekday.Sunday && time >= 840 && time < 1050)
                return TimePeriod.FreeTime;
            return GetPeriod(time);
        }

        /// <summary>
        /// 格式化时间为 HH:MM 字符串。
        /// </summary>
        public static string FormatTime(int minutes)
        {
            int hours = minutes / 60;
            int mins = minutes % 60;
            return $"{hours:D2}:{mins:D2}";
        }
    }
}
