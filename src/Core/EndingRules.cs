using Godot;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// <summary>
    /// 高考结局五轨判定（SYS-01a / GDD §12 定稿对齐，P7 批 3e-1，2026-11-18 拍板执行）。
    /// 与 ExamRules / RankRules 同族：确定性、零场景依赖、xUnit 直接断言。
    ///
    /// GDD §12 五轨（先中先得，顺序=3e 大纲 §1 拍板方案）：
    ///   E2 有人陪着 = 社交参与 ≥60 且 压抑峰值 ≤60（救赎轨：考完有人在校门口等你）；
    ///   E1 崩溃边缘 = 压抑峰值 ≥90 或 理智谷值 ≤10（临床级极值）；
    ///   E5 臆想回响 = 压抑峰值 ≥80 且 真线索 ≥3（账本现成，画面留白不做定性）；
    ///   E3 正常发挥 = 排名前 30% 且 压抑峰值 ≤60（平稳过线，夏天照常）；
    ///   E4 麻木收束 = 其余默认兜底。
    /// E2（旧·逃离）降级为佐证因素：翻墙史/排名后段并入 E4 文案意象与判定依据行，
    /// 翻墙玩法/账本/交互全保留（P8-5a 拍板）。
    /// 注意：翻墙账本（ViolationManager.RecordWallClimb / CountClimbsInDays）与
    /// 社交账本（SocialEventDirector.TriggeredCount）为会话级运行期账本，不入存档。
    /// 本类只做纯判定，不读 Manager、不改任何玩法数值。
    /// （P1e 第 11 批直迁；3e-1 五轨对齐；xUnit 见 tests/EndingRulesTests.cs。）
    /// </summary>
    public static class EndingRules
    {
    // ── 判定线（GDD §12 五轨对齐；改这里必须同步测试）──
    public const float CollapsePressureLine = 90f;      // E1：压抑峰值 ≥90
    public const float CollapseSanityLine = 10f;        // E1：理智谷值 ≤10
    public const int CompaniedSocialMin = 60;           // E2：社交事件参与 ≥60
    public const float CompaniedPressureMax = 60f;      // E2：压抑峰值 ≤60（中压抑上沿）
    public const float EchoPressureLine = 80f;          // E5：压抑峰值 ≥80
    public const int EchoTrueClueMin = 3;               // E5：真线索 ≥3（ClueSystem 账本）
    public const float RankTopPercentLine = 30f;        // E3：成绩前 30%

    // ── E2 旧·逃离判定线（降级保留：P8-5a 拍板，翻墙史并入 E4 麻木收束意象/佐证）──
    public const int EscapeWallClimbMin = 3;            // 期末周翻墙 ≥3 次（账本口径保留）
    public const float RankBottomPercentLine = 70f;     // 成绩后 30%（即排名百分位 ≥70）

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
        /// GDD §12 五轨判定（六参数完整版，3e-1 起为运行期主路径）：
        /// trueClues = ClueSystem 真线索收集数（对话/环境/文档等通道累计）。
        /// 先中先得：有人陪着 → 崩溃边缘 → 臆想回响 → 正常发挥 → 麻木收束（兜底）。
        /// </summary>
        public static EndingTrack Resolve(float pressureMax, float sanityMin,
            float examRankPercent, int socialEventCount, int wallClimbCountInFinalWeek,
            int trueClues)
        {
            // E2 有人陪着：社交救赎轨（GDD §12.2「考完有人在校门口等你」）——最优先
            if (socialEventCount >= CompaniedSocialMin && pressureMax <= CompaniedPressureMax)
                return EndingTrack.E2_Companied;

            // E1 崩溃边缘：心理指标越过临界线
            if (pressureMax >= CollapsePressureLine || sanityMin <= CollapseSanityLine)
                return EndingTrack.E1_Collapse;

            // E5 臆想回响：高压抑 + 真线索足够（画面留白，不做定性）
            if (pressureMax >= EchoPressureLine && trueClues >= EchoTrueClueMin)
                return EndingTrack.E5_Echo;

            // E3 正常发挥：成绩靠前 + 心态尚可（平稳过线，夏天照常）
            if (examRankPercent <= RankTopPercentLine && pressureMax <= CompaniedPressureMax)
                return EndingTrack.E3_Ordinary;

            // E4 麻木收束：兜底（交卷离场，好像什么都没发生）
            return EndingTrack.E4_Numb;
        }

        /// <summary>
        /// 降级兜底判定（账本缺口期的运行期口径）：与五轨同序；trueClues 缺省 0
        /// （E5 在账本缺口期不可达，落 E3/E4）。
        /// </summary>
        public static EndingTrack ResolveWithDegradedEscape(float pressureMax, float sanityMin,
            float examRankPercent, int socialEventCount, int trueClues = 0)
        {
            if (socialEventCount >= CompaniedSocialMin && pressureMax <= CompaniedPressureMax)
                return EndingTrack.E2_Companied;

            if (pressureMax >= CollapsePressureLine || sanityMin <= CollapseSanityLine)
                return EndingTrack.E1_Collapse;

            if (pressureMax >= EchoPressureLine && trueClues >= EchoTrueClueMin)
                return EndingTrack.E5_Echo;

            if (examRankPercent <= RankTopPercentLine && pressureMax <= CompaniedPressureMax)
                return EndingTrack.E3_Ordinary;

            return EndingTrack.E4_Numb;
        }
    }
}
