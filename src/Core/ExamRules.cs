using Godot;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 考试日程与成绩纯逻辑（A1 / F-0013-A1，GDD §3.4 考试制度 + §2.5 节律表 + §10.909 数值锁定口径）。
    /// 与 DutyRules / ErrandRules 同族：确定性、零场景依赖、纯逻辑测试直接断言。
    ///
    /// 日程（压缩试玩口径：18 周 → 8 个游戏日）：
    ///   周测 = 第 1 周周六（day 6，07:30 起算；长学期原为第 3 周起）
    ///   期末 = 学期最后一天（day 8，17:30 午课→自由活动时结算）
    ///   期中/月考 = 8 天内排不下，GetExamFor 不再排（学期外 day &gt; SemesterDays 一律 None，
    ///   防止日程越界）。Enum 里仍保留这两种 Kind 供旧存档历史记录解析。
    ///
    /// 成绩 = 当前学业分取整钳 0-100 直接定档（**无随机**——§10.909 数值口径；
    /// 学业分由时段驱动慢涨积累，见 NextGradeAfterClass / NextGradeAfterSelfStudyHalfHour）。
    /// 星期/周序号推导复用 DutyRules（同源公式，D3 教训：不造第二套）。
    /// Godot 迁移注记（P1a 第 5 批）：UnityEngine.Mathf → Godot Mathf，语义等价。
    /// </summary>
    public static class ExamRules
    {
        /// <summary>天号 → 考试种类。学期外（day &lt; 1 或 &gt; SemesterDays）一律 None。</summary>
        public static ExamKind GetExamFor(int day)
        {
            if (day < 1 || day > GameConstants.SemesterDays)
                return ExamKind.None;

            // 期末大考 = 学期最后一天（day 8 周一，有午课时段，17:30 结算）
            if (day == GameConstants.FinalExamDay)
                return ExamKind.FinalExam;

            int week = DutyRules.WeekIndexOf(day);                        // 0 基：第 1 周 = 0
            bool saturday = ((day - 1) % GameConstants.DaysPerWeek) == (int)Weekday.Saturday;

            if (saturday && week + 1 >= GameConstants.FirstWeeklyTestWeek)
                return ExamKind.WeeklyTest;

            return ExamKind.None;
        }

        /// <summary>是否考试日（GetExamFor != None 的语法糖）。</summary>
        public static bool IsExamDay(int day)
        {
            return GetExamFor(day) != ExamKind.None;
        }

        /// <summary>成绩档位（GDD §3.4：90 优秀 / 70 良好 / 50 及格 / &lt;50 不及格；下界含）。</summary>
        public static GradeBand GradeBandOf(float score)
        {
            if (score >= 90f) return GradeBand.Excellent;
            if (score >= 70f) return GradeBand.Good;
            if (score >= 50f) return GradeBand.Pass;
            return GradeBand.Fail;
        }

        /// <summary>考试得分 = 学业分取整钳 0-100（无随机；档位由 GradeBandOf 定）。</summary>
        public static int ExamScore(float gradeScore)
        {
            return Mathf.RoundToInt(Mathf.Clamp(gradeScore, 0f, GameConstants.GradeScoreMax));
        }

        /// <summary>完整上一个上课时段（早课/午课）后的学业分（封顶）。</summary>
        public static float NextGradeAfterClass(float grade)
        {
            return Mathf.Min(GameConstants.GradeScoreMax, grade + GameConstants.GradeGainPerClassPeriod);
        }

        /// <summary>晚自习每完整 30 分钟后的学业分（封顶）。</summary>
        public static float NextGradeAfterSelfStudyHalfHour(float grade)
        {
            return Mathf.Min(GameConstants.GradeScoreMax,
                grade + GameConstants.GradeGainPerSelfStudyHalfHour);
        }

        /// <summary>读档/迁移兜底：学业分钳 0-封顶。</summary>
        public static float ClampGrade(float value)
        {
            return Mathf.Clamp(value, 0f, GameConstants.GradeScoreMax);
        }

        /// <summary>
        /// 不及格的补课锁数量（A3 / GDD §3.4 后果链递进：周测 +1、大考 +2，2026-10-08 拍板）。
        /// 非考试日为 0（调用方已保证只在考试结算时问）。
        /// </summary>
        public static int FailLocksFor(ExamKind kind)
        {
            switch (kind)
            {
                case ExamKind.WeeklyTest:                    return GameConstants.FailLocksWeekly;
                case ExamKind.MonthlyExam:
                case ExamKind.Midterm:
                case ExamKind.FinalExam:                     return GameConstants.FailLocksMajor;
                default:                                     return 0;
            }
        }
    }
}
