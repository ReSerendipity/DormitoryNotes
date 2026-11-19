using Xunit;
using DormitoryNotes.Core;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 高考结局五轨判定纯逻辑回归测试（P1e 第 11 批建；3e-1 五轨对齐改写，2026-11-18）。
    /// 语义对齐 GDD §12 五轨（先中先得：有人陪着 → 崩溃边缘 → 臆想回响 → 正常发挥 →
    /// 麻木收束）。常量线：60/60（E2 有人陪着）、90/10（E1）、80+3（E5）、30%+60（E3）。
    /// </summary>
    public class EndingRulesTests
    {
        // ── E2 有人陪着（社交救赎轨：先中先得第一位）──

        [Theory]
        [InlineData(60f, 60)]   // 双线恰好压线（≤/≥）
        [InlineData(30f, 80)]
        [InlineData(59.9f, 100)]
        public void Resolve_SocialSalvation_Companied(float pressureMax, int social)
        {
            Assert.Equal(EndingTrack.E2_Companied,
                EndingRules.Resolve(pressureMax, 50f, 50f, social, 0, 0));
        }

        [Theory]
        [InlineData(60.1f, 60)]  // 压抑超中段上沿
        [InlineData(60f, 59)]    // 社交差一次
        public void Resolve_CompaniedRequiresBoth_NotCompanied(float pressureMax, int social)
        {
            Assert.NotEqual(EndingTrack.E2_Companied,
                EndingRules.Resolve(pressureMax, 50f, 50f, social, 0, 0));
        }

        // ── E1 崩溃边缘（极值；被有人陪着压过时不触发）──

        [Theory]
        [InlineData(90f, 50f)]   // 压抑峰值恰在线上（≥）
        [InlineData(99f, 50f)]
        [InlineData(50f, 10f)]   // 理智谷值恰在线上（≤）
        [InlineData(50f, 3f)]
        public void Resolve_PsychLinesTriggerCollapse(float pressureMax, float sanityMin)
        {
            Assert.Equal(EndingTrack.E1_Collapse,
                EndingRules.Resolve(pressureMax, sanityMin, 50f, 0, 0, 0));
        }

        [Fact]
        public void Resolve_JustBelowCollapseLines_NotCollapse()
        {
            Assert.NotEqual(EndingTrack.E1_Collapse,
                EndingRules.Resolve(89.9f, 10.1f, 50f, 0, 0, 0));
        }

        // ── E2 有人陪着压过 E1 崩溃（社交救赎优先；先中先得首位语义）──

        [Fact]
        public void Resolve_CompaniedTakesPrecedenceOverCollapse()
        {
            // 社交 60+ / 压抑 60 以内，即使理智压到谷值线也先判有人陪着
            Assert.Equal(EndingTrack.E2_Companied,
                EndingRules.Resolve(60f, 10f, 50f, 60, 0, 4));
        }

        // ── E5 臆想回响（高压抑 + 高线索；被 E2/E1 先中时不可达）──

        [Fact]
        public void Resolve_HighPressureWithClues_Echo()
        {
            Assert.Equal(EndingTrack.E5_Echo,
                EndingRules.Resolve(85f, 50f, 50f, 30, 0, 3));
        }

        [Theory]
        [InlineData(80f, 2)]    // 真线索差一条
        [InlineData(79.9f, 4)]  // 压抑差一线
        public void Resolve_EchoGateRequiresBoth_NotEcho(float pressureMax, int trueClues)
        {
            Assert.NotEqual(EndingTrack.E5_Echo,
                EndingRules.Resolve(pressureMax, 50f, 50f, 30, 0, trueClues));
        }

        // ── E3 正常发挥（高成绩 + 心态尚可；被前三轨先中时不可达）──

        [Fact]
        public void Resolve_TopRankCalm_Normal()
        {
            Assert.Equal(EndingTrack.E3_Ordinary,
                EndingRules.Resolve(50f, 50f, 30f, 30, 0, 0));
        }

        // ── E4 麻木收束（兜底）──

        [Fact]
        public void Resolve_Fallback_Numb()
        {
            // 中排名 + 中高压抑 + 低社交 + 低线索：全部不中 → 麻木收束
            Assert.Equal(EndingTrack.E4_Numb,
                EndingRules.Resolve(70f, 50f, 50f, 30, 0, 0));
        }

        // ── 先中先得综合：E5 压过 E3（高线索时高成绩高压抑先判回响）──

        [Fact]
        public void Resolve_EchoTakesPrecedenceOverNormal()
        {
            // 排名前 30% + 压抑 85 + 真线索 3：先中 E5（回响），不落 E3
            Assert.Equal(EndingTrack.E5_Echo,
                EndingRules.Resolve(85f, 50f, 30f, 30, 0, 3));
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
