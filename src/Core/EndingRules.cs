using Godot;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 高考结局五轨道判定（SYS-01a / GDD §12，设计稿 _sys01_design.md §2 定稿）。
    /// 与 ExamRules / RankRules 同族：确定性、零场景依赖、xUnit 直接断言。
    ///
    /// 判定表按**先中先得**执行：
    ///   E1 崩溃 = 压抑峰值 ≥90 或 理智谷值 ≤10；
    ///   E2 逃离 = 期末周翻墙 ≥3 次 且 成绩排名后 30%；
    ///   E4 破茧 = 成绩前 30% 且 压抑 ≤40 且 社交事件参与 ≥60；
    ///   E3 平凡 = 其余默认（表内 E3 行写的是"其余默认"，故虽排在 E4 之前，实际最后兜底）；
    ///   E5 真相 = 预留，本版不判定——剧情线永久搁置，不为 E5 编造判据。
    /// E5 分支不返回枚举值：某天剧情解冻时只在表顶加一行判定，框架不动。
    ///
    /// 注意：E2 的"期末周翻墙计数"与 E4 的"社交事件参与次数"账本已随 ACCOUNTS-01 补齐
    /// （ViolationManager.RecordWallClimb / CountClimbsInDays 与
    /// SocialEventDirector.TriggeredCount 候各自批次接入，均为会话级运行期账本，不入存档）。
    /// 运行期走完整版 Resolve；ResolveWithDegradedEscape 保留作账本回归时的兜底。
    /// 本类只做纯判定，不读 Manager、不改任何玩法数值。
    /// （P1e 第 11 批直迁；UnityEngine.Mathf→Godot Mathf 纯托管；xUnit 见 tests/EndingRulesTests.cs。）
    /// </summary>
    public static class EndingRules
    {
        // ── 判定线（设计稿 §2 初版权重，数值候调；改这里必须同步测试）──
        public const float CollapsePressureLine = 90f;      // E1：压抑峰值 ≥90
        public const float CollapseSanityLine = 10f;        // E1：理智谷值 ≤10
        public const int EscapeWallClimbMin = 3;            // E2：期末周翻墙 ≥3 次
        public const float RankTopPercentLine = 30f;        // E4：成绩前 30%
        public const float RankBottomPercentLine = 70f;     // E2：成绩后 30%（即排名百分位 ≥70）
        public const float BreakthroughPressureMax = 40f;   // E4：压抑 ≤40
        public const int BreakthroughSocialMin = 60;        // E4：社交事件参与 ≥60 次

        // ── E2 降级判据（账本回归时的兜底口径，运行期不再使用）──
        public const float DegradedEscapePressureMin = 40f; // 压抑中段下沿（Unease 上限）
        public const float DegradedEscapePressureMax = 60f; // 压抑中段上沿（Distortion 上限）

        /// <summary>
        /// 班级排名 → 百分位（1 名 = 最小百分位，41 名 = 100%）。
        /// 分母沿用 GameConstants.ClassSize + 1（名册 40 人 + 玩家），
        /// 与 RankRules.RankOf 的 1..41 名次口径同源。
        /// </summary>
        public static float ExamRankPercent(int rank)
        {
            int total = GameConstants.ClassSize + 1;
            int clamped = Mathf.Clamp(rank, 1, total);
            return clamped * 100f / total;
        }

        /// <summary>
        /// 压缩学期"期末周"的日号闭区间：学期最后 FinalWeekDays=3 天（第 6~8 天）。
        /// 18 周长学期原为第 16 周（第 106~112 天）；8 天试玩按 7 天 × 8/18 ≈ 3 天同比缩，
        /// 与 DutyRules.WeekIndexOf 的 7 天/周、日号累计口径不冲突（只取学期末尾窗口）。
        /// </summary>
        public static void FinalWeekDayRange(out int firstDay, out int lastDay)
        {
            lastDay = GameConstants.SemesterDays;
            firstDay = Mathf.Max(1, lastDay - GameConstants.FinalWeekDays + 1);
        }

        /// <summary>
        /// 设计稿 §2 原表判定（五参数完整版，ACCOUNTS-01 起为运行期主路径）。
        /// E5 不返回：预留轨候剧情拍板，落到默认分支即 E3。
        /// </summary>
        public static EndingTrack Resolve(float pressureMax, float sanityMin,
            float examRankPercent, int socialEventCount, int wallClimbCountInFinalWeek)
        {
            // E1 崩溃：心理指标越过临界线，优先级最高（先中先得）
            if (pressureMax >= CollapsePressureLine || sanityMin <= CollapseSanityLine)
                return EndingTrack.E1_Collapse;

            // E2 逃离：期末周反复翻墙 + 成绩靠后
            if (wallClimbCountInFinalWeek >= EscapeWallClimbMin
                && examRankPercent >= RankBottomPercentLine)
                return EndingTrack.E2_Escape;

            // E4 破茧：成绩靠前 + 压抑尚可 + 社交参与充足
            if (examRankPercent <= RankTopPercentLine
                && pressureMax <= BreakthroughPressureMax
                && socialEventCount >= BreakthroughSocialMin)
                return EndingTrack.E4_Breakthrough;

            // E5 真相：本版不判定（剧情线搁置，候剧情拍板）——不编造判定，直接落到默认。
            return EndingTrack.E3_Ordinary;
        }

        /// <summary>
        /// 降级兜底判定（SYS-01a 账本缺口期的运行期口径）：账本已补，运行期走完整版
        /// Resolve；降级版留作账本回归时的兜底。E2 = 成绩后 30% 且压抑中段（40~60）。
        /// E1/E4 判据与完整版一致。
        /// </summary>
        public static EndingTrack ResolveWithDegradedEscape(float pressureMax, float sanityMin,
            float examRankPercent, int socialEventCount)
        {
            if (pressureMax >= CollapsePressureLine || sanityMin <= CollapseSanityLine)
                return EndingTrack.E1_Collapse;

            if (examRankPercent >= RankBottomPercentLine
                && pressureMax >= DegradedEscapePressureMin
                && pressureMax <= DegradedEscapePressureMax)
                return EndingTrack.E2_Escape;

            if (examRankPercent <= RankTopPercentLine
                && pressureMax <= BreakthroughPressureMax
                && socialEventCount >= BreakthroughSocialMin)
                return EndingTrack.E4_Breakthrough;

            return EndingTrack.E3_Ordinary;
        }
    }
}
