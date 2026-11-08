using Xunit;
using DormitoryNotes.Core;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 高考结局五轨道判定纯逻辑回归测试（P1e 第 11 批）。
    /// 语义逐字对齐 Unity 仓 Core/EndingRules.cs（设计稿 §2 先中先得判定表；
    /// 源仓 EditMode 同语义）。常量线：90/10（E1）、3+70%（E2）、30%+40+60（E4）。
    /// </summary>
    public class EndingRulesTests
    {
        // ── E1 崩溃（最高优先级：先中先得）──

        [Theory]
        [InlineData(90f, 50f)]   // 压抑峰值恰在线上（≥）
        [InlineData(99f, 50f)]
        [InlineData(50f, 10f)]   // 理智谷值恰在线上（≤）
        [InlineData(50f, 3f)]
        public void Resolve_PsychLinesTriggerCollapse(float pressureMax, float sanityMin)
        {
            Assert.Equal(EndingTrack.E1_Collapse,
                EndingRules.Resolve(pressureMax, sanityMin, 50f, 0, 0));
        }

        [Fact]
        public void Resolve_JustBelowCollapseLines_NotCollapse()
        {
            Assert.NotEqual(EndingTrack.E1_Collapse,
                EndingRules.Resolve(89.9f, 10.1f, 50f, 100, 0));
        }

        // ── E2 逃离（期末周翻墙 ≥3 且成绩后 30%）──

        [Theory]
        [InlineData(3, 70f)]    // 恰好 3 次 + 恰好 70% 分位
        [InlineData(5, 95f)]
        public void Resolve_WallClimbAndLowRank_Escape(int climbs, float rankPercent)
        {
            Assert.Equal(EndingTrack.E2_Escape,
                EndingRules.Resolve(50f, 50f, rankPercent, 0, climbs));
        }

        [Theory]
        [InlineData(2, 95f)]   // 翻墙不足 3 次
        [InlineData(5, 69.9f)] // 成绩不够靠后
        public void Resolve_EscapeConditionsNotBothMet_NotEscape(int climbs, float rankPercent)
        {
            Assert.NotEqual(EndingTrack.E2_Escape,
                EndingRules.Resolve(50f, 50f, rankPercent, 0, climbs));
        }

        // ── E4 破茧（前 30% + 压抑 ≤40 + 社交 ≥60）──

        [Fact]
        public void Resolve_TopRankLowPressureActiveSocial_Breakthrough()
        {
            Assert.Equal(EndingTrack.E4_Breakthrough,
                EndingRules.Resolve(40f, 50f, 30f, 60, 0)); // 三线全部恰好压线
        }

        [Theory]
        [InlineData(30.1f, 40f, 60)]  // 排名差一线
        [InlineData(30f, 40.1f, 60)]  // 压抑超一线
        [InlineData(30f, 40f, 59)]   // 社交差一次
        public void Resolve_BreakthroughRequiresAllThree(float rank, float pressure, int social)
        {
            Assert.NotEqual(EndingTrack.E4_Breakthrough,
                EndingRules.Resolve(pressure, 50f, rank, social, 0));
        }

        // ── E3 平凡兜底 / E5 不判定 ──

        [Fact]
        public void Resolve_OrdinaryDefaultAndE5NeverReturned()
        {
            Assert.Equal(EndingTrack.E3_Ordinary,
                EndingRules.Resolve(50f, 50f, 50f, 30, 0));

            // E2 与 E4 均差条件的边缘组合仍落 E3
            Assert.Equal(EndingTrack.E3_Ordinary,
                EndingRules.Resolve(50f, 50f, 69.9f, 0, 2));
        }

        // ── E1 优先于 E2/E4（先中先得）──

        [Theory]
        [InlineData(3, 95f, 0)]      // E1 压过 E2
        [InlineData(0, 30f, 100)]    // E1 压过 E4
        public void Resolve_CollapseTakesPrecedence(int climbs, float rank, int social)
        {
            Assert.Equal(EndingTrack.E1_Collapse,
                EndingRules.Resolve(95f, 5f, rank, social, climbs));
        }

        // ── 降级兜底（E2 = 后 30% + 压抑 40~60 中段）──

        [Fact]
        public void ResolveWithDegradedEscape_MidBandPressureAndLowRank()
        {
            Assert.Equal(EndingTrack.E2_Escape,
                EndingRules.ResolveWithDegradedEscape(50f, 50f, 80f, 0));
        }

        [Theory]
        [InlineData(39.9f)]  // 中段下沿之外
        [InlineData(60.1f)]  // 中段上沿之外
        public void ResolveWithDegradedEscape_OutsidePressureBand_NotEscape(float pressureMax)
        {
            Assert.NotEqual(EndingTrack.E2_Escape,
                EndingRules.ResolveWithDegradedEscape(pressureMax, 50f, 80f, 0));
        }

        // ── 排名百分位与期末周日号区间 ──

        [Theory]
        [InlineData(1, 100f / 41f)]      // 第 1 名 ≈ 2.44%
        [InlineData(41, 100f)]            // 第 41 名（名册 40 + 玩家）= 100%
        [InlineData(0, 100f / 41f)]      // 越界钳到 1
        [InlineData(99, 100f)]           // 越界钳到 41
        public void ExamRankPercent_Boundaries(int rank, float expected)
        {
            Assert.Equal(expected, EndingRules.ExamRankPercent(rank), 4);
        }

        [Fact]
        public void FinalWeekDayRange_CompressedToLastThreeDays()
        {
            // 8 天学期："期末周"按 7 天 × 8/18 ≈ 3 天同比缩到第 6~8 天
            EndingRules.FinalWeekDayRange(out int first, out int last);
            Assert.Equal(GameConstants.SemesterDays - GameConstants.FinalWeekDays + 1, first);
            Assert.Equal(GameConstants.SemesterDays, last);
            Assert.Equal(GameConstants.FinalWeekDays, last - first + 1);
            Assert.Equal(6, first);
            Assert.Equal(8, last);
        }
    }
}
