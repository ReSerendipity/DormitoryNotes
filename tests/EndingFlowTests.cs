using DormitoryNotes.Core;
using Xunit;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>EndingFlowRules 判据直测（P1e 第 15 批；纯类，引擎外可宿主）。</summary>
    public class EndingFlowRulesTests
    {
        [Fact]
        public void ShouldOpen_FinalExam_WhenNotReached_IsTrue()
        {
            Assert.True(EndingFlowRules.ShouldOpen(false, ExamKind.FinalExam));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ShouldOpen_NonFinalExam_Never(bool alreadyReached)
        {
            // 期中/小测不触发结局面板，无论是否已达成过
            Assert.False(EndingFlowRules.ShouldOpen(alreadyReached, ExamKind.Midterm));
        }

        [Fact]
        public void ShouldOpen_AlreadyReached_FinalExam_IsFalse()
        {
            // 本会话已达成过结局：不重复触发（重演走 ShouldReplay）
            Assert.False(EndingFlowRules.ShouldOpen(true, ExamKind.FinalExam));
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
            // D9 初稿口径：每轨正文 80~150 字（按字符计，含标点）；
            // 3e-1 五轨对齐：E2《有人陪着》/E4《收场》/E5《回响》为新文案初稿候审改（P8-7）。
            int length = EndingContent.BodyFor(track).Length;
            Assert.InRange(length, 80, 150);
        }

        [Fact]
        public void BasisText_ContainsFourSnapshotLines()
        {
            string text = EndingContent.BasisText(91.5f, 8.2f, 3, 61);
            Assert.StartsWith("判定依据", text);
            Assert.Contains("压抑峰值：91.5（崩溃线 90）", text);
            Assert.Contains("理智谷值：8.2（崩溃线 10）", text);
            Assert.Contains("期末排名：第 3 名 / 41 人（百分位 7.3%）", text);
            Assert.Contains("社交参与：61 次", text);
        }

        [Fact]
        public void BasisText_RankIsClampedToRosterRange()
        {
            // 越界名次钳到 1..41（名册 40 人 + 玩家）
            string text = EndingContent.BasisText(50f, 50f, 999, 0);
            Assert.Contains("第 41 名 / 41 人（百分位 100%）", text);
        }
    }
}
