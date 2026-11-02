using Xunit;
using DormitoryNotes.Core;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 值日轮班与卫生检查纯逻辑回归（B3 / F-0013-B3）。
    /// 直迁自 Unity 仓 EditMode DutyRulesTests（逐用例语义等价）。
    /// </summary>
    public class DutyRulesTests
    {
        [Fact]
        public void OnDutyIndex_CyclesByRosterSize_FromDayOne()
        {
            int roster = GameConstants.DutyRosterSize;
            Assert.Equal(0, DutyRules.OnDutyIndex(1, roster));
            Assert.Equal(1, DutyRules.OnDutyIndex(2, roster));
            Assert.Equal(0, DutyRules.OnDutyIndex(1 + roster, roster)); // 一轮后回玩家
        }

        [Fact]
        public void OnDutyIndex_EmptyRoster_ReturnsNone()
        {
            Assert.Equal(-1, DutyRules.OnDutyIndex(5, 0));
            Assert.Equal(-1, DutyRules.OnDutyIndex(5, -1));
            // 非法天号钳到 1
            Assert.Equal(0, DutyRules.OnDutyIndex(0, 4));
        }

        [Fact]
        public void IsPlayerOnDuty_ExactlyWhenIndexZero()
        {
            Assert.True(DutyRules.IsPlayerOnDuty(1, 4));
            Assert.False(DutyRules.IsPlayerOnDuty(2, 4));
        }

        [Fact]
        public void IsInspectionDay_FallsOnSaturday()
        {
            Assert.True(DutyRules.IsInspectionDay(6));    // 第 1 周周六
            Assert.False(DutyRules.IsInspectionDay(5));   // 周五
            Assert.True(DutyRules.IsInspectionDay(13));   // 第 2 周周六
            Assert.False(DutyRules.IsInspectionDay(7));    // 周日
        }

        [Fact]
        public void WeekIndexOf_StepsEverySevenDays()
        {
            Assert.Equal(0, DutyRules.WeekIndexOf(1));
            Assert.Equal(0, DutyRules.WeekIndexOf(7));
            Assert.Equal(1, DutyRules.WeekIndexOf(8));
            Assert.Equal(2, DutyRules.WeekIndexOf(15));
        }

        [Fact]
        public void NeedsWeeklyReset_OnlyWhenWeekAdvances()
        {
            Assert.False(DutyRules.NeedsWeeklyReset(0, 1));    // 未锚定过（首次不算换周）
            Assert.False(DutyRules.NeedsWeeklyReset(3, 5));    // 同周内跨天
            Assert.True(DutyRules.NeedsWeeklyReset(7, 8));     // 跨周第一天
        }

        [Fact]
        public void NextCleanlinessAfterNight_DecaysWithFloor()
        {
            Assert.Equal(70f - GameConstants.DutyNightlyDecay, DutyRules.NextCleanlinessAfterNight(70f));
            // 下限兜底（室友日常维持）
            Assert.Equal(GameConstants.DutyCleanlinessMin,
                DutyRules.NextCleanlinessAfterNight(GameConstants.DutyCleanlinessMin));
        }

        [Fact]
        public void NextCleanlinessAfterSweep_RisesWithCap()
        {
            Assert.Equal(70f + GameConstants.DutyCleanPerSweep, DutyRules.NextCleanlinessAfterSweep(70f));
            Assert.Equal(100f, DutyRules.NextCleanlinessAfterSweep(99f)); // 封顶
        }

        [Fact]
        public void Grade_BelowGood_IsPoor()
        {
            Assert.Equal(DutyGrade.Poor, DutyRules.Grade(0f));
            Assert.Equal(DutyGrade.Poor, DutyRules.Grade(10f));
        }

        [Fact]
        public void Grade_UsesConstantBoundaries_Inclusive()
        {
            Assert.Equal(DutyGrade.Good, DutyRules.Grade(GameConstants.DutyGoodAt));
            Assert.Equal(DutyGrade.Excellent, DutyRules.Grade(GameConstants.DutyExcellentAt));
            Assert.Equal(DutyGrade.Poor, DutyRules.Grade(GameConstants.DutyGoodAt - 0.01f));
            Assert.Equal(DutyGrade.Good, DutyRules.Grade(GameConstants.DutyExcellentAt - 0.01f));
        }

        [Fact]
        public void Grade_ClampsOutOfRange()
        {
            Assert.Equal(DutyGrade.Excellent, DutyRules.Grade(120f));
            Assert.Equal(DutyGrade.Poor, DutyRules.Grade(-5f));
        }

        [Fact]
        public void SettlementDeltas_MatchConstants()
        {
            Assert.Equal(GameConstants.DutyExcellentTrustDelta, DutyRules.TrustDeltaFor(DutyGrade.Excellent));
            Assert.Equal(GameConstants.DutyGoodTrustDelta, DutyRules.TrustDeltaFor(DutyGrade.Good));
            Assert.Equal(GameConstants.DutyPoorTrustDelta, DutyRules.TrustDeltaFor(DutyGrade.Poor));
            Assert.Equal(-GameConstants.DutyExcellentPressureRelief, DutyRules.PressureDeltaFor(DutyGrade.Excellent));
            Assert.Equal(0f, DutyRules.PressureDeltaFor(DutyGrade.Good));
            Assert.Equal(GameConstants.DutyPoorPressureDelta, DutyRules.PressureDeltaFor(DutyGrade.Poor));
        }

        [Fact]
        public void WeekSimulation_StrategyGradient()
        {
            // 懒惰：每晚自然变脏不打扫 → 周六 Poor
            float lazy = GameConstants.DutyWeekStart;
            for (int day = 1; day < 6; day++) lazy = DutyRules.NextCleanlinessAfterNight(lazy);
            Assert.Equal(DutyGrade.Poor, DutyRules.Grade(lazy));

            // 勤快：每晚变脏 +（几乎）每天扫 → 周六 Excellent
            float diligent = GameConstants.DutyWeekStart;
            for (int day = 1; day < 6; day++)
            {
                diligent = DutyRules.NextCleanlinessAfterNight(diligent);
                diligent = DutyRules.NextCleanlinessAfterSweep(diligent);
            }
            Assert.Equal(DutyGrade.Excellent, DutyRules.Grade(diligent));
        }
    }
}
