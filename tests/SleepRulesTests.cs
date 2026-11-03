using Xunit;
using DormitoryNotes.Core;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 就寝纯逻辑（F-0014 B 期）：只有熄灯能睡、跨午夜到清晨的分钟数换算。
    /// 直迁自 Unity 仓 Assets/Tests/EditMode/Core/SleepRulesTests.cs（6 + 5 + 1 例逐条等价）。
    /// </summary>
    public class SleepRulesTests
    {
        private const int DayStart = 330;        // 05:30（GameConstants.DayStartTime 同值）
        private const int MinutesPerDay = 1440;

        [Theory]
        [InlineData(TimePeriod.Dawn, false)]
        [InlineData(TimePeriod.MorningStudy, false)]
        [InlineData(TimePeriod.EveningStudy, false)]
        [InlineData(TimePeriod.DormitoryDuty, false)]
        [InlineData(TimePeriod.DormStudy, false)]
        [InlineData(TimePeriod.LightsOut, true)]
        public void CanSleep_OnlyDuringLightsOut(TimePeriod period, bool expected)
        {
            Assert.Equal(expected, SleepRules.CanSleep(period));
        }

        [Theory]
        [InlineData(1410, 360)] // 23:30 熄灯起点 → 360 分钟到 05:30（30 到午夜 + 330 到清晨）
        [InlineData(0, 330)]    // 午夜 00:00 → 330 分钟
        [InlineData(329, 1)]    // 05:29 → 1 分钟
        [InlineData(330, 0)]    // 已是清晨起点 → 0 分钟
        [InlineData(100, 230)]  // 01:40（臆想时段中段）→ 230 分钟
        public void MinutesUntilDawn_CrossesMidnightCorrectly(int currentTime, int expected)
        {
            Assert.Equal(expected,
                SleepRules.MinutesUntilDawn(currentTime, DayStart, MinutesPerDay));
        }

        [Fact]
        public void MinutesUntilDawn_ZeroWhenAlreadyAtDawn()
        {
            Assert.Equal(0, SleepRules.MinutesUntilDawn(DayStart, DayStart, MinutesPerDay));
        }
    }
}
