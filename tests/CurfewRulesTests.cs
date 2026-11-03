using Xunit;
using DormitoryNotes.Core;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 熄灯后查寝纯逻辑（B4 / F-0013-B4）：Unity EditMode CurfewRulesTests 五用例等价直迁。
    /// 期望值一律从 GameConstants 现算（B3 起立的规矩，杜绝"断言写死数字、改常量后断言失真"）。
    /// </summary>
    public class CurfewRulesTests
    {
        [Fact]
        public void IsCurfewPeriod_OnlyLightsOut()
        {
            Assert.True(CurfewRules.IsCurfewPeriod(TimePeriod.LightsOut));
            Assert.False(CurfewRules.IsCurfewPeriod(TimePeriod.DormStudy),
                "宿舍自习（22:30-23:30）还没熄灯——GDD §2.1 是 23:30 起强制就寝");
            Assert.False(CurfewRules.IsCurfewPeriod(TimePeriod.DormitoryDuty));
            Assert.False(CurfewRules.IsCurfewPeriod(TimePeriod.MorningExercise));
        }

        [Fact]
        public void IsRollCallMinute_ExactlyTheConfiguredMinute()
        {
            Assert.True(CurfewRules.IsRollCallMinute(GameConstants.RollCallMinute));
            Assert.False(CurfewRules.IsRollCallMinute(GameConstants.RollCallMinute + 1));
            Assert.False(CurfewRules.IsRollCallMinute(0), "午夜整点不是点名时刻（点名在 00:15）");
        }

        [Fact]
        public void ShouldRecordAbsence_OnlyWhenAwakeAndNotYetRecorded()
        {
            Assert.True(CurfewRules.ShouldRecordAbsence(false, false), "没睡过、没记过 → 该记");
            Assert.False(CurfewRules.ShouldRecordAbsence(true, false), "已就寝 → 不记");
            Assert.False(CurfewRules.ShouldRecordAbsence(false, true), "这一夜已记过 → 不重复记");
            Assert.False(CurfewRules.ShouldRecordAbsence(true, true));
        }

        [Fact]
        public void NextDormScore_SubtractsPenalty_WithFloorAtZero()
        {
            int start = GameConstants.DormScoreStart;
            Assert.Equal(start - GameConstants.DormScorePenalty, CurfewRules.NextDormScore(start));
            Assert.Equal(0, CurfewRules.NextDormScore(GameConstants.DormScorePenalty - 1));
        }

        [Fact]
        public void ClampScore_ClampsIntoLegalRange()
        {
            Assert.Equal(GameConstants.DormScoreStart, CurfewRules.ClampScore(GameConstants.DormScoreStart + 50));
            Assert.Equal(0, CurfewRules.ClampScore(-10));
            Assert.Equal(60, CurfewRules.ClampScore(60));
        }
    }
}
