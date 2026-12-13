using System.Collections.Generic;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using Xunit;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>DLG-04：混写句拆分、旁白口径、自动时长、50 条历史。</summary>
    public class DialoguePresentationTests
    {
        [Fact]
        public void SplitsActionBeatFromQuotedSpeech()
        {
            DialogueBeat beat = DialoguePresentation.Normalize("周远",
                "他揉了揉眼睛：「行，那我等着。过了早饭点我可不吃了。」");

            Assert.Equal("周远", beat.Speaker);
            Assert.Equal("他揉了揉眼睛。", beat.Narration);
            Assert.Equal("行，那我等着。过了早饭点我可不吃了。", beat.Text);
        }

        [Fact]
        public void SplitsLeadingParentheticalBeat()
        {
            DialogueBeat beat = DialoguePresentation.Normalize("李笑",
                "（他正把饭票数了一遍，又折起来塞进笔袋。）……你中午去食堂？");

            Assert.Equal("李笑", beat.Speaker);
            Assert.Equal("他正把饭票数了一遍，又折起来塞进笔袋。", beat.Narration);
            Assert.Equal("你中午去食堂？", beat.Text);
        }

        [Fact]
        public void PureThirdPersonActionBecomesNarration()
        {
            DialogueBeat beat = DialoguePresentation.Normalize("周远",
                "他把餐盘接过去，先喝了口粥，含混地说了句谢了，下回帮你占座。");

            Assert.Equal("", beat.Speaker);
            Assert.Equal("", beat.Narration);
            Assert.Contains("他把餐盘接过去", beat.Text);
        }

        [Fact]
        public void KeepsTailHintAfterQuote()
        {
            DialogueBeat beat = DialoguePresentation.Normalize("周远",
                "他点点头：「中午我走不开。」\n（跑腿：午餐时段内取便当）");

            Assert.Equal("他点点头。", beat.Narration);
            Assert.Equal("中午我走不开。\n（跑腿：午餐时段内取便当）", beat.Text);
        }

        [Fact]
        public void LeavesNormalSpeechUntouched()
        {
            DialogueBeat beat = DialoguePresentation.Normalize("周远",
                "昨晚熄灯以后，走廊里那串脚步声，你也听见了吧？");

            Assert.Equal("周远", beat.Speaker);
            Assert.Equal("", beat.Narration);
            Assert.Equal("昨晚熄灯以后，走廊里那串脚步声，你也听见了吧？", beat.Text);
        }

        [Fact]
        public void DoesNotTreatMentionOfThirdPersonAsPovLeak()
        {
            Assert.False(DialoguePresentation.IsPovLeak("周远", "他比我还睡不成，硬撑。"));
            Assert.False(DialoguePresentation.IsPovLeak("班主任",
                "他嘴松，但没说全。表我签发在后黑板角上。"));
            Assert.True(DialoguePresentation.IsPovLeak("周远", "他又翻了个身。"));
            Assert.True(DialoguePresentation.IsPovLeak("周远", "（他愣了一下）我……先不去了。"));
        }

        [Fact]
        public void AllDraftDialoguesHaveZeroPovLeaks()
        {
            foreach (ContentDrafts.DialogueRegistration reg in ContentDrafts.RegisteredDialogues())
            {
                List<DialogueLineData> lines = ContentDrafts.DialogueLines(reg.DialogueId);
                Assert.True(lines.Count > 0, $"{reg.DialogueId} 无台词");
                Assert.Equal(0, DialoguePresentation.CountPovLeaks(lines));
            }
        }

        [Fact]
        public void DraftLineSplitsBeatIntoNarrationField()
        {
            DialogueLineData line = ContentDrafts.Line("x", "课代表",
                "他把图钉盒往你那边推了推，忽然压低声音：「补考的榜，贴了没有？」");

            Assert.Equal("课代表", line.Speaker);
            Assert.Equal("他把图钉盒往你那边推了推，忽然压低声音。", line.Narration);
            Assert.Equal("补考的榜，贴了没有？", line.Text);
        }

        [Fact]
        public void AutoDelayClampsShortAndLongText()
        {
            Assert.Equal(1.6f, DialoguePresentation.AutoDelaySeconds("短句"));
            Assert.Equal(5.0f, DialoguePresentation.AutoDelaySeconds(new string('字', 100)));
            Assert.InRange(DialoguePresentation.AutoDelaySeconds("这是一句长度中等的台词。"), 1.6f, 5.0f);
        }

        [Fact]
        public void HistoryKeepsLastFiftyEntries()
        {
            DialogueHistory.Clear();

            for (int i = 0; i < 60; i++)
                DialogueHistory.Add("周远", $"第{i}句");

            Assert.Equal(50, DialogueHistory.Count);
            Assert.Equal("第10句", DialogueHistory.Snapshot()[0].Text);
            Assert.Equal("第59句", DialogueHistory.Snapshot()[^1].Text);
        }
    }
}
