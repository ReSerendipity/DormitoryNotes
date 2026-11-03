using Xunit;
using DormitoryNotes.Core;
using DormitoryNotes.UI;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// HUD 时段/星期显示名纯函数回归测试（P1e 第 12 批）。
    /// 语义逐字对齐 Unity 仓 UI/TimeDisplay.cs 的两张静态映射表（EditMode 同口径）；
    /// 测纯类 PeriodNames（TimeDisplay 是 Control 子类，引擎外宿主碰其静态成员
    /// 即触发 Node 类型初始化 Fatal——双轨定式抽纯类）。
    /// </summary>
    public class TimeDisplayRulesTests
    {
        [Theory]
        [InlineData(TimePeriod.Dawn, "清晨洗漱")]
        [InlineData(TimePeriod.MorningExercise, "早操")]
        [InlineData(TimePeriod.MorningStudy, "早自习")]
        [InlineData(TimePeriod.Breakfast, "早餐")]
        [InlineData(TimePeriod.MorningClass, "上午课程")]
        [InlineData(TimePeriod.Lunch, "午餐")]
        [InlineData(TimePeriod.NoonBreak, "午休")]
        [InlineData(TimePeriod.AfternoonClass, "下午课程")]
        [InlineData(TimePeriod.FreeTime, "自由活动")]
        [InlineData(TimePeriod.EveningStudy, "晚自习")]
        [InlineData(TimePeriod.DormitoryDuty, "宿舍内务")]
        [InlineData(TimePeriod.DormStudy, "宿舍自习")]
        [InlineData(TimePeriod.LightsOut, "熄灯就寝")]
        public void PeriodDisplayName_AllThirteenPeriods(TimePeriod period, string expected)
        {
            Assert.Equal(expected, PeriodNames.PeriodDisplayName(period));
        }

        [Theory]
        [InlineData(Weekday.Monday, "星期一")]
        [InlineData(Weekday.Tuesday, "星期二")]
        [InlineData(Weekday.Wednesday, "星期三")]
        [InlineData(Weekday.Thursday, "星期四")]
        [InlineData(Weekday.Friday, "星期五")]
        [InlineData(Weekday.Saturday, "星期六")]
        [InlineData(Weekday.Sunday, "星期日")]
        public void WeekdayDisplayName_AllSevenDays(Weekday day, string expected)
        {
            Assert.Equal(expected, PeriodNames.WeekdayDisplayName(day));
        }
    }
}
