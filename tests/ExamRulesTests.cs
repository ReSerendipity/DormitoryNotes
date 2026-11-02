using Xunit;
using DormitoryNotes.Core;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 考试日程与成绩纯逻辑回归（A1 / F-0013-A1）。
    /// 直迁自 Unity 仓 EditMode ExamRulesTests（逐用例语义等价）。
    /// </summary>
    public class ExamRulesTests
    {
        [Fact]
        public void GetExamFor_WeeklyTest_FromWeek3EverySaturday()
        {
            // 第 3 周起每周六：day 20（第 3 周）、day 27（第 4 周）
            Assert.Equal(ExamKind.WeeklyTest, ExamRules.GetExamFor(20));
            Assert.Equal(ExamKind.WeeklyTest, ExamRules.GetExamFor(27));
            // 第 2 周周六（day 13）尚无周测
            Assert.Equal(ExamKind.None, ExamRules.GetExamFor(13));
        }

        [Fact]
        public void GetExamFor_Monthly_OnMonthEnd()
        {
            // 30 天月对齐：每月最后一天
            Assert.Equal(ExamKind.MonthlyExam, ExamRules.GetExamFor(30));
            Assert.Equal(ExamKind.MonthlyExam, ExamRules.GetExamFor(60));
        }

        [Fact]
        public void GetExamFor_Priority_MonthlyBeatsWeekly_WhenMonthEndIsSaturday()
        {
            // day 90 既是周六又是月末 → 月考优先于周测
            Assert.Equal(ExamKind.MonthlyExam, ExamRules.GetExamFor(90));
        }

        [Fact]
        public void GetExamFor_MidtermAndFinal_OnTheirWeekSaturdays()
        {
            // 期中第 8 周周六 = day 55；期末第 16 周周六 = day 111
            Assert.Equal(ExamKind.Midterm, ExamRules.GetExamFor(55));
            Assert.Equal(ExamKind.FinalExam, ExamRules.GetExamFor(111));
        }

        [Fact]
        public void GradeBandOf_FourBands_InclusiveLowerBounds()
        {
            Assert.Equal(GradeBand.Fail, ExamRules.GradeBandOf(49.9f));
            Assert.Equal(GradeBand.Pass, ExamRules.GradeBandOf(50f));
            Assert.Equal(GradeBand.Good, ExamRules.GradeBandOf(70f));
            Assert.Equal(GradeBand.Excellent, ExamRules.GradeBandOf(90f));
            Assert.Equal(GradeBand.Excellent, ExamRules.GradeBandOf(100f));
        }

        [Fact]
        public void ExamScore_RoundsToNearest_AndClamps()
        {
            Assert.Equal(50, ExamRules.ExamScore(50.4f));
            // .5 取偶（Unity/Godot Mathf.Round 同为 banker's rounding——源语义）
            Assert.Equal(50, ExamRules.ExamScore(50.5f));
            Assert.Equal(52, ExamRules.ExamScore(51.5f));
            Assert.Equal(51, ExamRules.ExamScore(50.6f));
            Assert.Equal(0, ExamRules.ExamScore(-5f));
            Assert.Equal(100, ExamRules.ExamScore(120f));
        }

        [Fact]
        public void NextGrade_Accumulates_WithCapAtMax()
        {
            Assert.Equal(50.2f, ExamRules.NextGradeAfterClass(50f));
            Assert.Equal(50.1f, ExamRules.NextGradeAfterSelfStudyHalfHour(50f));
            // 封顶
            Assert.Equal(GameConstants.GradeScoreMax, ExamRules.NextGradeAfterClass(100f));
            Assert.Equal(GameConstants.GradeScoreMax, ExamRules.NextGradeAfterSelfStudyHalfHour(99.95f));
            // 钳位兜底
            Assert.Equal(0f, ExamRules.ClampGrade(-3f));
            Assert.Equal(GameConstants.GradeScoreMax, ExamRules.ClampGrade(150f));
        }

        [Fact]
        public void FailLocksFor_ProgressesWithExamWeight()
        {
            Assert.Equal(0, ExamRules.FailLocksFor(ExamKind.None));
            Assert.Equal(GameConstants.FailLocksWeekly, ExamRules.FailLocksFor(ExamKind.WeeklyTest));
            Assert.Equal(GameConstants.FailLocksMajor, ExamRules.FailLocksFor(ExamKind.MonthlyExam));
            Assert.Equal(GameConstants.FailLocksMajor, ExamRules.FailLocksFor(ExamKind.Midterm));
            Assert.Equal(GameConstants.FailLocksMajor, ExamRules.FailLocksFor(ExamKind.FinalExam));
        }
    }
}
