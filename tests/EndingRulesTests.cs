using Xunit;
using DormitoryNotes.Core;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 高考结局五轨判定纯逻辑回归（P1e 第 11 批建；v0.2 二十一 Rip 程重设判定线，2026-12-15）。
    /// 先中先得：有人陪着 → 崩溃边缘 → 臆想回响 → 普通学期 → 麻木收束（兜底）。
    /// 断言一律读 EndingRules 的常量，不再写死 60/90/80/30 这些旧线——
    /// 改线只改一处，测试跟着走。
    /// T4（2026-12-16）：E2 补齐「至少 2 名室友信任 ≥70」门，Resolve 多一个 trustedRoommates 参数。
    /// </summary>
    public class EndingRulesTests
    {
        private static readonly int SocialMin = EndingRules.CompaniedSocialMin;
        private static readonly float CalmMax = EndingRules.CompaniedPressureMax;
        private static readonly int TrustedMin = EndingRules.CompaniedTrustedRoommatesMin;
        private static readonly float CollapseLine = EndingRules.CollapsePressureLine;
        private static readonly float SanityLine = EndingRules.CollapseSanityLine;
        private static readonly float EchoLine = EndingRules.EchoPressureLine;
        private static readonly int ClueMin = EndingRules.EchoTrueClueMin;
        private static readonly float RankLine = EndingRules.RankTopPercentLine;

        // ── E2 有人陪着（社交救赎轨：先中先得第一位；社交 + 压抑 + 室友信任三门）──

        [Theory]
        [InlineData(0f)]
        [InlineData(30f)]
        public void Resolve_SocialSalvation_Companied(float pressureMax)
        {
            Assert.Equal(EndingTrack.E2_Companied,
                EndingRules.Resolve(pressureMax, 50f, 50f, SocialMin, 0, 0, TrustedMin));
        }

        [Fact]
        public void Resolve_CompaniedBoundary_ExactlyCalmAndSocial()
        {
            // 恰好压线：压抑 = 上限、社交 = 下限、信任过线人数 = 下限，都算中
            Assert.Equal(EndingTrack.E2_Companied,
                EndingRules.Resolve(CalmMax, 50f, 50f, SocialMin, 0, 0, TrustedMin));
        }

        [Theory]
        [InlineData(0.1f, 12)]   // 压抑超一线
        [InlineData(0f, 11)]     // 社交差一次
        public void Resolve_CompaniedRequiresBoth_NotCompanied(float overCalm, int social)
        {
            Assert.NotEqual(EndingTrack.E2_Companied,
                EndingRules.Resolve(CalmMax + overCalm, 50f, 50f, social, 0, 0, TrustedMin));
        }

        [Theory]
        [InlineData(0)]   // 没人过信任线
        [InlineData(1)]   // 只有 1 名室友信任 ≥70
        public void Resolve_CompaniedRequiresTwoTrustedRoommates_NotCompanied(int trusted)
        {
            // 社交够、压抑稳，但室友信任过线的不足 2 人 → 不落 E2，让位给下一轨（此处正常发挥 E3）
            Assert.NotEqual(EndingTrack.E2_Companied,
                EndingRules.Resolve(CalmMax, 50f, 50f, SocialMin, 0, 0, trusted));
            Assert.Equal(EndingTrack.E3_Ordinary,
                EndingRules.Resolve(CalmMax, 50f, 50f, SocialMin, 0, 0, trusted));
        }

        [Fact]
        public void Resolve_CompaniedWithoutTrustFallsThroughToCollapse()
        {
            // 信任门不满足时不再被 E2 先中拦下：理智谷值到线就直接落 E1
            Assert.Equal(EndingTrack.E1_Collapse,
                EndingRules.Resolve(CalmMax, SanityLine, 50f, SocialMin, 0, 0, TrustedMin - 1));
        }

        [Theory]
        [InlineData(70, 70, 69, 2)]   // 压线 70 算过，69 不算
        [InlineData(69, 0, 100, 1)]
        [InlineData(70, 70, 70, 3)]
        [InlineData(0, 0, 0, 0)]
        public void CountTrustedRoommates_UsesSeventyLine(int a, int b, int c, int expected)
        {
            Assert.Equal(expected, EndingRules.CountTrustedRoommates(a, b, c));
        }

        // ── E1 崩溃边缘（极值；被有人陪着压过时不触发）──

        [Theory]
        [InlineData(85f, 50f)]   // 压抑峰值恰在线上（≥）
        [InlineData(99f, 50f)]
        [InlineData(50f, 15f)]   // 理智谷值恰在线上（≤）
        [InlineData(50f, 3f)]
        public void Resolve_PsychLinesTriggerCollapse(float pressureMax, float sanityMin)
        {
            Assert.Equal(EndingTrack.E1_Collapse,
                EndingRules.Resolve(pressureMax, sanityMin, 50f, 0, 0, 0, 0));
        }

        [Fact]
        public void Resolve_JustBelowCollapseLines_NotCollapse()
        {
            Assert.NotEqual(EndingTrack.E1_Collapse,
                EndingRules.Resolve(CollapseLine - 0.1f, SanityLine + 0.1f, 50f, 0, 0, 0, 0));
        }

        [Fact]
        public void Resolve_CompaniedTakesPrecedenceOverCollapse()
        {
            // 社交够、信任够、压抑没越线，即使理智压到谷值线也先判有人陪着
            Assert.Equal(EndingTrack.E2_Companied,
                EndingRules.Resolve(CalmMax, SanityLine, 50f, SocialMin, 0, ClueMin, TrustedMin));
        }

        // ── E5 臆想回响（高压抑 + 高线索；被 E2/E1 先中时不可达）──

        [Fact]
        public void Resolve_HighPressureWithClues_Echo()
        {
            // 压在 E5 线上、但还没到 E1 崩溃线（到了 85 会先被判崩溃）
            Assert.Equal(EndingTrack.E5_Echo,
                EndingRules.Resolve(EchoLine + 5f, 50f, 50f, 0, 0, ClueMin, 0));
        }

        [Theory]
        [InlineData(0f, 3)]      // 真线索差一条
        [InlineData(-0.1f, 4)]   // 压抑差一线
        public void Resolve_EchoGateRequiresBoth_NotEcho(float offset, int trueClues)
        {
            Assert.NotEqual(EndingTrack.E5_Echo,
                EndingRules.Resolve(EchoLine + offset, 50f, 50f, 0, 0, trueClues, 0));
        }

        // ── E3 普通学期（名次不靠后 + 心态尚可；被前三轨先中时不可达）──

        [Fact]
        public void Resolve_TopRankCalm_Normal()
        {
            Assert.Equal(EndingTrack.E3_Ordinary,
                EndingRules.Resolve(30f, 50f, RankLine, 0, 0, 0, 0));
        }

        [Fact]
        public void Resolve_GoodRankButTooTense_NotNormal()
        {
            // 名次够，但压抑已经越过"心态尚可"的上限 → 不落 E3
            Assert.NotEqual(EndingTrack.E3_Ordinary,
                EndingRules.Resolve(CalmMax + 1f, 50f, 10f, 0, 0, 0, 0));
        }

        // ── E4 麻木收束（兜底）──

        [Fact]
        public void Resolve_Fallback_Numb()
        {
            // 中排名 + 中高压抑 + 低社交 + 低线索：全部不中 → 麻木收束
            Assert.Equal(EndingTrack.E4_Numb,
                EndingRules.Resolve(EchoLine - 1f, 50f, 50f, 0, 0, 0, 0));
        }

        // ── 先中先得综合：E5 压过 E3 ──

        [Fact]
        public void Resolve_EchoTakesPrecedenceOverNormal()
        {
            Assert.Equal(EndingTrack.E5_Echo,
                EndingRules.Resolve(EchoLine + 5f, 50f, RankLine, 0, 0, ClueMin, 0));
        }

        // ── 排名百分位与学期末尾三日窗口 ──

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
        public void FinalWeekDayRange_LastThreeDaysOfTwentyOne()
        {
            // 二十一天学期："最后三天"正好是 6/7 高考三天（day19~21）
            EndingRules.FinalWeekDayRange(out int first, out int last);
            Assert.Equal(GameConstants.SemesterDays, last);
            Assert.Equal(GameConstants.FinalWeekDays, last - first + 1);
            Assert.Equal(GameConstants.GaokaoDay, first);
            Assert.Equal(19, first);
            Assert.Equal(21, last);
        }
    }
}