using Xunit;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 跑腿窗口纯逻辑回归（F-0011）。
    /// 直迁自 Unity 仓 EditMode ErrandRulesTests（逐用例语义等价；
    /// CatalogTryResolve 用例候 ErrandCatalog 落地（P2 内容管线），本批不含）。
    /// </summary>
    public class ErrandRulesTests
    {
        /// <summary>标准夹具：Dawn..MorningStudy 接单、Breakfast 截止（源仓测试同款）。</summary>
        private static ErrandDef Canonical() => new()
        {
            Id = "errand_test",
            RequesterNpcId = "roommate_a",
            ItemId = "item_food",
            ItemCount = 1,
            AcceptFrom = TimePeriod.Dawn,
            AcceptTo = TimePeriod.MorningStudy,
            DeadlinePeriod = TimePeriod.Breakfast,
        };

        [Fact]
        public void TimePeriodOrdinal_FollowsDailySchedule()
        {
            // TimePeriod 枚举序即校历作息顺序——跑腿窗口比较的地基
            Assert.True((int)TimePeriod.Dawn < (int)TimePeriod.Breakfast);
            Assert.True((int)TimePeriod.Breakfast < (int)TimePeriod.Lunch);
            Assert.True((int)TimePeriod.Lunch < (int)TimePeriod.FreeTime);
            Assert.True((int)TimePeriod.FreeTime < (int)TimePeriod.LightsOut);
        }

        [Fact]
        public void InWindow_EitherEdgeIsInclusive()
        {
            Assert.True(ErrandRules.InWindow(TimePeriod.Dawn, TimePeriod.Dawn, TimePeriod.Breakfast));
            Assert.True(ErrandRules.InWindow(TimePeriod.Breakfast, TimePeriod.Dawn, TimePeriod.Breakfast));
            Assert.False(ErrandRules.InWindow(TimePeriod.Lunch, TimePeriod.Dawn, TimePeriod.Breakfast));
        }

        [Theory]
        [InlineData(TimePeriod.Dawn, true)]
        [InlineData(TimePeriod.MorningExercise, true)]
        [InlineData(TimePeriod.MorningStudy, true)]
        [InlineData(TimePeriod.Breakfast, false)]
        [InlineData(TimePeriod.MorningClass, false)]
        [InlineData(TimePeriod.LightsOut, false)]
        public void CanAccept_OnlyInsideAcceptWindow(TimePeriod period, bool expected)
        {
            Assert.Equal(expected, ErrandRules.CanAccept(Canonical(), period));
        }

        [Fact]
        public void CanAccept_NullDefinition_IsFalse()
        {
            Assert.False(ErrandRules.CanAccept(null!, TimePeriod.Dawn));
        }

        [Theory]
        [InlineData(TimePeriod.Dawn, 330, false)]
        [InlineData(TimePeriod.Breakfast, 440, false)]
        [InlineData(TimePeriod.MorningClass, 471, true)]
        [InlineData(TimePeriod.NoonBreak, 760, true)]
        [InlineData(TimePeriod.LightsOut, 1430, true)]
        public void IsExpired_SameDay_AfterDeadlineOnly(TimePeriod period, int time, bool expected)
        {
            // 截止 Breakfast：同日 Breakfast 内可交，其后作废（07:51 已过取物窗尾巴）
            Assert.Equal(expected, ErrandRules.IsExpired(Canonical(), 5, 5, period, time));
        }

        [Theory]
        [InlineData(455, false)] // 07:35 尾巴内仍可交（与取物窗同口径）
        [InlineData(469, false)] // 07:49 尾巴末刻仍可交
        [InlineData(470, true)]  // 07:50 尾巴结束即作废
        [InlineData(471, true)]  // 07:51 已作废
        public void IsExpired_BreakfastDeadline_KeepsMealTail(int time, bool expected)
        {
            Assert.Equal(expected,
                ErrandRules.IsExpired(Canonical(), 5, 5, TimePeriod.MorningClass, time));
        }

        [Fact]
        public void IsExpired_NonBreakfastDeadline_HasNoTail()
        {
            // 只放宽早餐：午餐截止的跑腿在换段后立刻作废（不因尾巴延迟）
            var lunch = Canonical();
            lunch.DeadlinePeriod = TimePeriod.Lunch;
            Assert.False(ErrandRules.IsExpired(lunch, 5, 5, TimePeriod.Lunch, 749));
            Assert.True(ErrandRules.IsExpired(lunch, 5, 5, TimePeriod.NoonBreak, 750));
        }

        [Theory]
        [InlineData(TimePeriod.Dawn)]
        [InlineData(TimePeriod.LightsOut)]
        public void IsExpired_AnyLaterDay_DropsTheErrand(TimePeriod period)
        {
            // 跨天一律作废——不靠枚举回绕
            Assert.True(ErrandRules.IsExpired(Canonical(), 5, 6, period, 440));
        }

        [Theory]
        [InlineData(TimePeriod.Dawn)]
        [InlineData(TimePeriod.LightsOut)]
        public void IsExpired_NullDefinition_IsTrue(TimePeriod period)
        {
            Assert.True(ErrandRules.IsExpired(null!, 5, 5, period, 440));
        }

        [Fact]
        public void DescribeProblem_CanonicalErrand_IsClean()
        {
            Assert.Null(ErrandRules.DescribeProblem(Canonical()));
        }

        [Fact]
        public void DescribeProblem_NullDefinition_Reports()
        {
            Assert.NotNull(ErrandRules.DescribeProblem(null!));
        }

        [Fact]
        public void DescribeProblem_MissingFields_Report()
        {
            var def = new ErrandDef(); // 全默认：Id/RequesterNpcId/ItemId 为 null
            Assert.NotNull(ErrandRules.DescribeProblem(def));
            def.Id = "e1";
            Assert.Contains("RequesterNpcId", ErrandRules.DescribeProblem(def));
            def.RequesterNpcId = "roommate_a";
            Assert.Contains("ItemId", ErrandRules.DescribeProblem(def));
            def.ItemId = "item";
            def.ItemCount = 0;
            Assert.Contains("ItemCount", ErrandRules.DescribeProblem(def));
        }

        [Fact]
        public void DescribeProblem_InvertedWindows_Report()
        {
            var def = Canonical();
            def.AcceptFrom = TimePeriod.Breakfast; // 3 > 0：接单窗口倒挂
            def.AcceptTo = TimePeriod.Dawn;
            Assert.Contains("倒挂", ErrandRules.DescribeProblem(def) ?? "");

            var def2 = Canonical();
            def2.DeadlinePeriod = TimePeriod.Dawn;  // 截止早于接单起点结束
            Assert.Contains("接下即过期", ErrandRules.DescribeProblem(def2) ?? "");
        }
    }

    /// <summary>
    /// 班级排名与社交/压抑联动纯逻辑回归（A2 / F-0013-A2）。
    /// 直迁自 Unity 仓 EditMode RankRulesTests（逐用例语义等价）。
    /// </summary>
    public class RankRulesTests
    {
        [Fact]
        public void ClassmateScore_Deterministic_AndBounded()
        {
            float a = RankRules.ClassmateScore(20, 3);
            float b = RankRules.ClassmateScore(20, 3);
            Assert.Equal(a, b); // 同 (day, index) 恒同分
            Assert.NotEqual(RankRules.ClassmateScore(20, 3), RankRules.ClassmateScore(21, 3));
            // 有界
            for (int i = 0; i < GameConstants.ClassSize; i++)
            {
                float s = RankRules.ClassmateScore(50, i);
                Assert.InRange(s, 0f, 100f);
            }
            // 能力铺开：首弱尾强
            Assert.True(RankRules.ClassmateAbility(0) < RankRules.ClassmateAbility(GameConstants.ClassSize - 1));
        }

        [Fact]
        public void RankOf_PerfectScore_IsFirst()
        {
            Assert.Equal(1, RankRules.RankOf(100f, 55));
        }

        [Fact]
        public void RankOf_ZeroScore_IsLast()
        {
            Assert.Equal(GameConstants.ClassSize + 1, RankRules.RankOf(0f, 55));
        }

        [Fact]
        public void RankOf_MidScore_LandsInMiddle()
        {
            int rank = RankRules.RankOf(60f, 55);
            Assert.InRange(rank, 2, GameConstants.ClassSize);
        }

        [Fact]
        public void PressureDeltaFor_BigExamReveal_AndRankDrop()
        {
            // 大考揭晓 +4
            Assert.Equal(GameConstants.PressureExamReveal,
                RankRules.PressureDeltaFor(ExamKind.MonthlyExam, false));
            // 大考 + 倒退 = +4 +3
            Assert.Equal(GameConstants.PressureExamReveal + GameConstants.PressureRankDrop,
                RankRules.PressureDeltaFor(ExamKind.Midterm, true));
            // 周测不压
            Assert.Equal(0, RankRules.PressureDeltaFor(ExamKind.WeeklyTest, false));
            Assert.Equal(GameConstants.PressureRankDrop, RankRules.PressureDeltaFor(ExamKind.WeeklyTest, true));
        }

        [Fact]
        public void TrustDeltaFor_BandMapping()
        {
            Assert.Equal(GameConstants.TrustDeltaExcellent, RankRules.TrustDeltaFor(GradeBand.Excellent));
            Assert.Equal(GameConstants.TrustDeltaGood, RankRules.TrustDeltaFor(GradeBand.Good));
            Assert.Equal(GameConstants.TrustDeltaPass, RankRules.TrustDeltaFor(GradeBand.Pass));
            Assert.Equal(GameConstants.TrustDeltaFail, RankRules.TrustDeltaFor(GradeBand.Fail));
        }
    }
}
