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
        public void GetExamFor_FiveExams_OnTheirDays()
        {
            // v0.2 二十一天：摸底 day1 / 期中 day4 / 期末 day7 / 一模 day13 / 高考 day19
            Assert.Equal(ExamKind.MockExam, ExamRules.GetExamFor(GameConstants.MockExamDay));
            Assert.Equal(ExamKind.Midterm, ExamRules.GetExamFor(GameConstants.MidtermExamDay));
            Assert.Equal(ExamKind.FinalExam, ExamRules.GetExamFor(GameConstants.TermFinalExamDay));
            Assert.Equal(ExamKind.MonthlyExam, ExamRules.GetExamFor(GameConstants.FirstMockModelDay));
            Assert.Equal(ExamKind.Gaokao, ExamRules.GetExamFor(GameConstants.GaokaoDay));
        }

        [Fact]
        public void GetExamFor_WeeklyTest_Cancelled()
        {
            // 周测取消：全学期任何一天都不再是 WeeklyTest（和期中挤在同一天的源头已删）
            for (int day = 1; day <= GameConstants.SemesterDays; day++)
                Assert.NotEqual(ExamKind.WeeklyTest, ExamRules.GetExamFor(day));
        }

        [Theory]
        [InlineData(22)]
        [InlineData(30)]
        [InlineData(55)]
        [InlineData(111)]
        public void GetExamFor_OutsideSemester_None(int day)
        {
            // 学期外一律不排考：日程表只认 1..21，越界不产生第 22 天考试
            Assert.Equal(ExamKind.None, ExamRules.GetExamFor(day));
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
            Assert.Equal(0, ExamRules.FailLocksFor(ExamKind.MockExam));
            Assert.Equal(GameConstants.FailLocksMajor, ExamRules.FailLocksFor(ExamKind.MonthlyExam));
            Assert.Equal(GameConstants.FailLocksMajor, ExamRules.FailLocksFor(ExamKind.Midterm));
            Assert.Equal(GameConstants.FailLocksMajor, ExamRules.FailLocksFor(ExamKind.FinalExam));
            Assert.Equal(GameConstants.FailLocksMajor, ExamRules.FailLocksFor(ExamKind.Gaokao));
        }
    }
}
