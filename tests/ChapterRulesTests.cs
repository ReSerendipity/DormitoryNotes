using Xunit;
using DormitoryNotes.Core;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 章节表回归（v0.2：7 章 / 21 天）。章节是日程、结局窗口、过场的共同真源，
    /// 这里钉住三件事：每章天数均等、章首日与考试日对得上、过场文案不留空。
    /// </summary>
    public class ChapterRulesTests
    {
        [Fact]
        public void SevenChapters_CoverTwentyOneDays_Exactly()
        {
            Assert.Equal(7, ChapterRules.ChapterCount);
            Assert.Equal(3, ChapterRules.DaysPerChapter);
            Assert.Equal(21, ChapterRules.ChapterCount * ChapterRules.DaysPerChapter);
            Assert.Equal(GameConstants.SemesterDays, ChapterRules.ChapterCount * ChapterRules.DaysPerChapter);
        }

        [Theory]
        [InlineData(1, 1)]
        [InlineData(3, 1)]
        [InlineData(4, 2)]
        [InlineData(7, 3)]
        [InlineData(10, 4)]
        [InlineData(13, 5)]
        [InlineData(16, 6)]
        [InlineData(19, 7)]
        [InlineData(21, 7)]
        public void ChapterOf_MapsDayToChapter(int day, int chapter)
        {
            Assert.Equal(chapter, ChapterRules.ChapterOf(day));
        }

        [Fact]
        public void ChapterOf_OutOfRange_ClampsToFirstOrLast()
        {
            Assert.Equal(1, ChapterRules.ChapterOf(-3));
            Assert.Equal(1, ChapterRules.ChapterOf(0));
            Assert.Equal(7, ChapterRules.ChapterOf(99));
        }

        [Fact]
        public void IsChapterStart_OnlyFirstDayOfEachChapter()
        {
            for (int day = 1; day <= GameConstants.SemesterDays; day++)
            {
                bool expected = (day - 1) % ChapterRules.DaysPerChapter == 0;
                Assert.Equal(expected, ChapterRules.IsChapterStart(day));
            }

            Assert.False(ChapterRules.IsChapterStart(0));
            Assert.False(ChapterRules.IsChapterStart(22));
        }

        [Fact]
        public void FirstAndLastDay_RoundTrip()
        {
            for (int c = 1; c <= ChapterRules.ChapterCount; c++)
            {
                Assert.Equal(c, ChapterRules.ChapterOf(ChapterRules.FirstDayOf(c)));
                Assert.Equal(c, ChapterRules.ChapterOf(ChapterRules.LastDayOf(c)));
                Assert.Equal(ChapterRules.DaysPerChapter,
                    ChapterRules.LastDayOf(c) - ChapterRules.FirstDayOf(c) + 1);
            }
        }

        [Fact]
        public void ExamDays_LandInsideTheirChapters()
        {
            // 日程与章节同源：摸底在第 1 章、期中第 2 章、期末第 3 章、一模第 5 章、高考第 7 章
            Assert.Equal(1, ChapterRules.ChapterOf(GameConstants.MockExamDay));
            Assert.Equal(2, ChapterRules.ChapterOf(GameConstants.MidtermExamDay));
            Assert.Equal(3, ChapterRules.ChapterOf(GameConstants.TermFinalExamDay));
            Assert.Equal(5, ChapterRules.ChapterOf(GameConstants.FirstMockModelDay));
            Assert.Equal(7, ChapterRules.ChapterOf(GameConstants.GaokaoDay));
        }

        [Fact]
        public void TitlesAndDates_AreNonEmptyForEveryChapter()
        {
            for (int c = 1; c <= ChapterRules.ChapterCount; c++)
            {
                Assert.False(string.IsNullOrWhiteSpace(ChapterRules.TitleOf(c)));
                Assert.False(string.IsNullOrWhiteSpace(ChapterRules.DateLabelOf(c)));
                Assert.False(string.IsNullOrWhiteSpace(ChapterRules.OpeningFor(c)));
            }
        }

        [Fact]
        public void LastChapter_HasNoTransition_OthersDo()
        {
            for (int c = 1; c < ChapterRules.ChapterCount; c++)
                Assert.False(string.IsNullOrWhiteSpace(ChapterRules.TransitionFor(c)));

            Assert.Equal(string.Empty, ChapterRules.TransitionFor(ChapterRules.ChapterCount));
        }

        [Fact]
        public void DateLabels_FollowTheSchoolYear()
        {
            // 七章的日历标签按学期顺序钉死：九月开学 → 次年六月高考。
            // 不比较字符串大小（"9 月"和"11 月"按码位排会反过来），直接对表。
            string[] expected =
            {
                "2005 年 9 月",
                "2005 年 9 月末",
                "2005 年 11 月",
                "2006 年 1 月",
                "2006 年 3 月",
                "2006 年 4 月",
                "2006 年 6 月",
            };

            for (int c = 1; c <= ChapterRules.ChapterCount; c++)
                Assert.Equal(expected[c - 1], ChapterRules.DateLabelOf(c));
        }
    }
}