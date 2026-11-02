namespace DormitoryNotes.Core
{
    /// <summary>通话走向（E1 / F-0013-E1）：报喜=短暂安心，平常=关心，报忧=加压。</summary>
    public enum PhoneCallKind
    {
        Praise,    // 报喜：上次考试良好/优秀
        Neutral,   // 平常关心：尚无考试历史
        Worry,     // 报忧：上次考试及格/不及格
    }

    /// <summary>
    /// 打电话回家纯逻辑（E1 / F-0013-E1，GDD §3.6-E：报喜报忧双走向）。
    /// 与 ExamRules/RankRules 同族：确定性、零场景依赖
    /// （P1c 第 9 批直迁；xUnit 见 tests/PhoneRulesTests.cs）。
    /// 2026-10-08 拍板：走向由**最近一次考试的档位**决定（无随机）；
    /// 每日一次的判定同 MealState 口径（运行时状态不落档）。
    /// </summary>
    public static class PhoneRules
    {
        /// <summary>由最近一次考试的档位决定通话走向（无历史 = 学期初的平常关心）。</summary>
        public static PhoneCallKind OutcomeFor(GradeBand? lastExamBand)
        {
            if (lastExamBand == null)
                return PhoneCallKind.Neutral;
            if (lastExamBand == GradeBand.Good || lastExamBand == GradeBand.Excellent)
                return PhoneCallKind.Praise;
            return PhoneCallKind.Worry;
        }

        /// <summary>是否今天已经打过（按天判重，与 MealState 同口径的运行时状态）。</summary>
        public static bool AlreadyCalled(int lastCallDay, int day)
        {
            return lastCallDay == day;
        }

        /// <summary>报喜的理智回复（短暂安心）。</summary>
        public static float SanityForPraise()
        {
            return GameConstants.PhoneSanityPraise;
        }

        /// <summary>报忧的压抑代价（"考得怎么样"）。</summary>
        public static float PressureForWorry()
        {
            return GameConstants.PhonePressureWorry;
        }

        /// <summary>平常关心的理智回复。</summary>
        public static float SanityForNeutral()
        {
            return GameConstants.PhoneSanityNeutral;
        }
    }
}
