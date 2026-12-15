using DormitoryNotes.Core;
using Xunit;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>EndingFlowRules 判据直测（P1e 第 15 批；纯类，引擎外可宿主）。</summary>
    public class EndingFlowRulesTests
    {
        [Fact]
        public void ShouldOpen_Gaokao_WhenNotReached_IsTrue()
        {
            Assert.True(EndingFlowRules.ShouldOpen(false, ExamKind.Gaokao));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ShouldOpen_NonGaokao_Never(bool alreadyReached)
        {
            // 期中/期末/一模只出分，不触发结局面板
            Assert.False(EndingFlowRules.ShouldOpen(alreadyReached, ExamKind.Midterm));
            Assert.False(EndingFlowRules.ShouldOpen(alreadyReached, ExamKind.FinalExam));
            Assert.False(EndingFlowRules.ShouldOpen(alreadyReached, ExamKind.MonthlyExam));
            Assert.False(EndingFlowRules.ShouldOpen(alreadyReached, ExamKind.MockExam));
        }

        [Fact]
        public void ShouldOpen_AlreadyReached_Gaokao_IsFalse()
        {
            // 本会话已达成过结局：不重复触发（重演走 ShouldReplay）
            Assert.False(EndingFlowRules.ShouldOpen(true, ExamKind.Gaokao));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ShouldReplay_MirrorsReachedFlag(bool endingReached)
        {
            Assert.Equal(endingReached, EndingFlowRules.ShouldReplay(endingReached));
        }

        [Fact]
        public void PrefsKeys_AreStableStrings()
        {
            // 键名是 user://ending_state.cfg 的持久化契约，直译照搬不得漂移
            Assert.Equal("DormitoryNotes.Ending.Reached", EndingFlowRules.ReachedKey);
            Assert.Equal("DormitoryNotes.Ending.Track", EndingFlowRules.TrackKey);
            Assert.Equal("DormitoryNotes.Ending.PressurePeak", EndingFlowRules.PressurePeakKey);
            Assert.Equal("DormitoryNotes.Ending.SanityMin", EndingFlowRules.SanityMinKey);
            Assert.Equal("DormitoryNotes.Ending.Rank", EndingFlowRules.RankKey);
            Assert.Equal("DormitoryNotes.Ending.SocialCount", EndingFlowRules.SocialCountKey);
        }
    }

    /// <summary>EndingContent 文案表直测（标题直译零改动；正文为 D9 初稿，长度口径 80~150 字）。</summary>
    public class EndingContentTests
    {
        [Theory]
        [InlineData(EndingTrack.E1_Collapse, "《长夜》")]
        [InlineData(EndingTrack.E2_Companied, "《有人陪着》")]   // 3e-1 五轨对齐（GDD §12.2 基调）
        [InlineData(EndingTrack.E3_Ordinary, "《又是普通的一学期》")]
        [InlineData(EndingTrack.E4_Numb, "《收场》")]
        [InlineData(EndingTrack.E5_Echo, "《回响》")]            // 3e-4：臆想回响正式轨
        public void TitleFor_FiveTracks_MatchSource(EndingTrack track, string expected)
        {
            Assert.Equal(expected, EndingContent.TitleFor(track));
        }

        [Theory]
        [InlineData(EndingTrack.E1_Collapse)]
        [InlineData(EndingTrack.E2_Companied)]
        [InlineData(EndingTrack.E3_Ordinary)]
        [InlineData(EndingTrack.E4_Numb)]
        [InlineData(EndingTrack.E5_Echo)]   // 3e-4：回响轨正文在位
        public void BodyFor_FiveTracks_NonEmpty(EndingTrack track)
        {
            Assert.False(string.IsNullOrEmpty(EndingContent.BodyFor(track)));
        }

        [Theory]
        [InlineData(EndingTrack.E1_Collapse)]
        [InlineData(EndingTrack.E2_Companied)]
        [InlineData(EndingTrack.E3_Ordinary)]
        [InlineData(EndingTrack.E4_Numb)]
        [InlineData(EndingTrack.E5_Echo)]   // 3e-4：回响轨同口径
        public void BodyFor_FiveTracks_LengthWithinDraftRange(EndingTrack track)
        {
            // v0.2 重写口径：每轨正文 80~220 字（含标点）。上限放宽是因为 2006 年
            // 具体物象（中巴、饭卡、估分）比旧稿多一层细节，但仍不允许写成长段落。
            int length = EndingContent.BodyFor(track).Length;
            Assert.InRange(length, 80, 220);
        }

        [Fact]
        public void BasisText_ContainsFourSnapshotLines()
        {
            string text = EndingContent.BasisText(91.5f, 8.2f, 3, 61);
            Assert.StartsWith("这一学期，账是这样的", text);
            // 判定线跟着常量走：改线不该让测试变成一串要手改的数字
            Assert.Contains($"心里最沉的时候：91.5（到 {EndingRules.CollapsePressureLine:0} 就撑不住了）", text);
            Assert.Contains($"最清醒的时候：8.2（低到 {EndingRules.CollapseSanityLine:0} 就乱了）", text);
            Assert.Contains("最后一次大考：第 3 名，全班 41 人", text);
            Assert.Contains("和人说过话：61 次", text);
        }

        [Fact]
        public void BasisText_RankIsClampedToRosterRange()
        {
            // 越界名次钳到 1..41（名册 40 人 + 玩家）
            string text = EndingContent.BasisText(50f, 50f, 999, 0);
            Assert.Contains("第 41 名，全班 41 人", text);
        }
    }
}
