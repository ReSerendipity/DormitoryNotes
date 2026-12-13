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

        // ── QA-NIGHTLABEL（八天人工通关补测第 4 节第 11 条）：深夜时段文案 ──
        // 天数在 00:00 递增，而 TimeRules.GetPeriod 的兜底分支把 23:30–05:30 全算 LightsOut，
        // 于是 HUD 会出现「第1周星期二 + 熄灯就寝 + 催我上床」——新的一天却被当成还没睡。
        // 实测窗口 01:41–04:57 持续如此（reports/qa-full-playthrough-2026-12-08/rollover-log.json）。
        // 口径（用户拍板）：只改显示文案，不动日程边界与任何按天结算的逻辑。
        [Theory]
        [InlineData(TimePeriod.LightsOut, 1410, "熄灯就寝")]   // 23:30 起仍是就寝提示
        [InlineData(TimePeriod.LightsOut, 1439, "熄灯就寝")]   // 23:59
        [InlineData(TimePeriod.LightsOut, 0, "深夜（未就寝）")]     // 跨日后 00:00
        [InlineData(TimePeriod.LightsOut, 120, "深夜（未就寝）")]   // 02:00
        [InlineData(TimePeriod.LightsOut, 329, "深夜（未就寝）")]   // 05:29 起床前最后一分钟
        public void PeriodDisplayName_LateNightUsesNightLabel(
            TimePeriod period, int minute, string expected)
        {
            Assert.Equal(expected, PeriodNames.PeriodDisplayName(period, minute));
        }

        [Theory]
        [InlineData(TimePeriod.Dawn, 335, "清晨洗漱")]
        [InlineData(TimePeriod.EveningStudy, 1200, "晚自习")]
        [InlineData(TimePeriod.FreeTime, 900, "自由活动")]
        public void PeriodDisplayName_MinuteOnlyAffectsLightsOut(
            TimePeriod period, int minute, string expected)
        {
            Assert.Equal(expected, PeriodNames.PeriodDisplayName(period, minute));
        }

        [Fact]
        public void PeriodDisplayName_SingleArgKeepsLegacyLightsOutText()
        {
            // 单参版本是对话/自检等既有调用点的契约，不随深夜文案改动
            Assert.Equal("熄灯就寝", PeriodNames.PeriodDisplayName(TimePeriod.LightsOut));
        }
    }
}
