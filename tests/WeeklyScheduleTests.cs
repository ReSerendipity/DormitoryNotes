using Xunit;
using DormitoryNotes.Core;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 周结构时段映射（F-0005）纯逻辑测试：周一至周六全天照常课程，
    /// 周日为半休日（14:00-17:30 改为自由活动）。
    /// 直迁自 Unity 仓 Assets/Tests/EditMode/Core/WeeklyScheduleTests.cs（逐用例语义等价）：
    /// 逐分钟全扫 + 边界抽查，Godot 侧落点为 TimeRules.GetPeriod(minute, weekday)。
    /// </summary>
    public class WeeklyScheduleTests
    {
        [Theory]
        [InlineData(Weekday.Monday)]
        [InlineData(Weekday.Tuesday)]
        [InlineData(Weekday.Wednesday)]
        [InlineData(Weekday.Thursday)]
        [InlineData(Weekday.Friday)]
        [InlineData(Weekday.Saturday)]
        public void GetPeriod_MondayToSaturday_AllDayMatchesBaseSchedule(Weekday weekday)
        {
            // 周一~周六全天与基准作息一致：周六照常上课（含下午课程时段的周测）
            for (int minute = 0; minute < GameConstants.MinutesPerDay; minute++)
            {
                Assert.Equal(TimeRules.GetPeriod(minute),
                    TimeRules.GetPeriod(minute, weekday));
            }
        }

        [Theory]
        [InlineData(839, TimePeriod.NoonBreak)]       // 13:59 午休最后一分钟
        [InlineData(840, TimePeriod.AfternoonClass)]  // 14:00 下午课程（周测时段）照常
        [InlineData(1049, TimePeriod.AfternoonClass)]
        [InlineData(1050, TimePeriod.FreeTime)]       // 17:30 常规自由活动窗口
        public void GetPeriod_OnSaturday_KeepsFullClassDay(int minute, TimePeriod expected)
        {
            Assert.Equal(expected, TimeRules.GetPeriod(minute, Weekday.Saturday));
        }

        [Theory]
        [InlineData(0, TimePeriod.LightsOut)]         // 周日凌晨仍属熄灯
        [InlineData(331, TimePeriod.Dawn)]            // 05:31 清晨洗漱照常
        [InlineData(450, TimePeriod.MorningClass)]    // 07:30 上午课程照常（半休日上午上课）
        [InlineData(720, TimePeriod.Lunch)]
        [InlineData(839, TimePeriod.NoonBreak)]       // 13:59 午休最后一分钟
        [InlineData(840, TimePeriod.FreeTime)]        // 14:00 半休日开始，不进下午课程
        [InlineData(1049, TimePeriod.FreeTime)]       // 17:29
        [InlineData(1050, TimePeriod.FreeTime)]       // 17:30 常规自由窗口衔接
        [InlineData(1110, TimePeriod.EveningStudy)]   // 18:30 晚自习照常
        [InlineData(1290, TimePeriod.DormitoryDuty)]  // 21:30 宿舍内务照常
        [InlineData(1410, TimePeriod.LightsOut)]      // 23:30 熄灯照常
        public void GetPeriod_OnSunday_MapsHalfHolidayAfternoon(int minute, TimePeriod expected)
        {
            Assert.Equal(expected, TimeRules.GetPeriod(minute, Weekday.Sunday));
        }

        [Fact]
        public void GetPeriod_OnSunday_NeverEntersAfternoonClass()
        {
            // 半休日全天不应出现「下午课程」时段
            for (int minute = 0; minute < GameConstants.MinutesPerDay; minute++)
                Assert.NotEqual(TimePeriod.AfternoonClass,
                    TimeRules.GetPeriod(minute, Weekday.Sunday));
        }
    }
}
