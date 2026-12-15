using System.Collections.Generic;
using DormitoryNotes.Core;
using Xunit;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 每日一事件表回归（P0-19）：21 天一天一条，章章对得上，
    /// 且不许出现 2006 年不存在的东西——这张表是玩家每天第一眼看到的话，
    /// 一条写错就把整个年代感带跑。
    /// </summary>
    public class DailyEventRulesTests
    {
        /// <summary>年代红线：2010 年以后才有的物件/说法一律不许出现（含旧稿的饭票口径）。</summary>
        private static readonly string[] BannedWords =
        {
            "微信", "朋友圈", "外卖", "奶茶", "便利店", "智能手机", "手机", "扫码",
            "直播", "网购", "抖音", "快手", "内卷", "emo", "PUA", "饭票", "饭卡", "空调",
        };

        [Fact]
        public void Table_CoversEveryDay_ExactlyOnce()
        {
            Assert.Equal(GameConstants.SemesterDays, DailyEventRules.All.Count);

            var seen = new HashSet<int>();
            foreach (DailyEventDef def in DailyEventRules.All)
            {
                Assert.True(seen.Add(def.Day), $"第 {def.Day} 天重复");
                Assert.InRange(def.Day, 1, GameConstants.SemesterDays);
            }
        }

        [Fact]
        public void ForDay_ReturnsSameEntryAsTable()
        {
            for (int day = 1; day <= GameConstants.SemesterDays; day++)
            {
                DailyEventDef? def = DailyEventRules.ForDay(day);
                Assert.NotNull(def);
                Assert.Equal(day, def!.Day);
            }

            Assert.Null(DailyEventRules.ForDay(0));
            Assert.Null(DailyEventRules.ForDay(GameConstants.SemesterDays + 1));
        }

        [Fact]
        public void EveryEntry_HasShortTitleAndOneSentence()
        {
            foreach (DailyEventDef def in DailyEventRules.All)
            {
                Assert.False(string.IsNullOrWhiteSpace(def.Title));
                Assert.False(string.IsNullOrWhiteSpace(def.Text));
                Assert.True(def.Title.Length <= 8, $"第 {def.Day} 天标题太长：{def.Title}");
                // 一句话说清：不超过两句（句号/问号/叹号计数）
                int sentences = 0;
                foreach (char c in def.Text)
                {
                    if (c == '。' || c == '？' || c == '！') sentences++;
                }
                Assert.InRange(sentences, 1, 2);
            }
        }

        [Fact]
        public void NoEntry_UsesPost2006ObjectsOrOldPropWords()
        {
            foreach (DailyEventDef def in DailyEventRules.All)
            {
                foreach (string banned in BannedWords)
                {
                    Assert.False(def.Text.Contains(banned) || def.Title.Contains(banned),
                        $"第 {def.Day} 天出现禁用词「{banned}」：{def.Title} / {def.Text}");
                }
            }
        }

        [Fact]
        public void EveryEntry_FallsInItsChapter()
        {
            // 章节与事件必须同源：开学 1~3、摸底 4~6、入冬 7~9、寒假 10~12、
            // 倒计时 13~15、最后一百天 16~18、高考 19~21
            for (int day = 1; day <= GameConstants.SemesterDays; day++)
            {
                DailyEventDef def = DailyEventRules.ForDay(day)!;
                int chapter = ChapterRules.ChapterOf(day);
                Assert.InRange(def.Day, ChapterRules.FirstDayOf(chapter), ChapterRules.LastDayOf(chapter));
            }
        }

        [Fact]
        public void ExamDays_CarryExamEvents()
        {
            // 考试当天那条必须真的在说这场考试，不能写成普通日子
            Assert.Contains("摸底", DailyEventRules.ForDay(GameConstants.MockExamDay)!.Title);
            Assert.Contains("期中", DailyEventRules.ForDay(GameConstants.MidtermExamDay)!.Title);
            Assert.Contains("期末", DailyEventRules.ForDay(GameConstants.TermFinalExamDay)!.Title);
            Assert.Contains("一模", DailyEventRules.ForDay(GameConstants.FirstMockModelDay)!.Title);
            Assert.Contains("高考", DailyEventRules.ForDay(GameConstants.GaokaoDay)!.Title);
            Assert.Contains("估分", DailyEventRules.ForDay(GameConstants.SemesterDays)!.Title);
        }

        [Fact]
        public void Titles_AreUnique()
        {
            var titles = new HashSet<string>();
            foreach (DailyEventDef def in DailyEventRules.All)
            {
                Assert.True(titles.Add(def.Title), $"标题重复：{def.Title}");
            }
        }
    }
}