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
    // ── 判定线（v0.2 重设，2026-12-15：21 天日程 + 日常为主）──
    public const float CollapsePressureLine = 85f;      // E1：压抑峰值 ≥85
    public const float CollapseSanityLine = 15f;        // E1：理智谷值 ≤15
    public const int CompaniedSocialMin = 12;           // E2：和同学说过话 ≥12 次（21 天里每天最多 1 条）
    public const float CompaniedPressureMax = 60f;      // E2：压抑峰值 ≤60
    public const int CompaniedTrustMin = 70;            // E2：室友信任线（≥70 记一名，v0.2 设定）
    public const int CompaniedTrustedRoommatesMin = 2;  // E2：至少 2 名室友过信任线
    public const float EchoPressureLine = 75f;          // E5：压抑峰值 ≥75
    public const int EchoTrueClueMin = 4;               // E5：真线索 ≥4（共 6 条）
    public const float RankTopPercentLine = 55f;        // E3：排名不进后 45%（学业分满打满算约 34%，55% 让正常学也进）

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
        /// 学期末尾的日号闭区间：最后 FinalWeekDays=3 天（21 天口径下是 day19~21，
        /// 正好是高考三天）。翻墙账本仍按这个窗口统计。
        /// </summary>
        public static void FinalWeekDayRange(out int firstDay, out int lastDay)
        {
            lastDay = GameConstants.SemesterDays;
            firstDay = Mathf.Max(1, lastDay - GameConstants.FinalWeekDays + 1);
        }

        /// <summary>
        /// E2 信任门计数：三名室友（周晚/李笑/赵蕾）里信任 ≥ CompaniedTrustMin 的人数。
        /// 纯函数，账本由调用方从 DialogueSystem.GetTrust 取好再传（本类不反向依赖 NPC 层）。
        /// </summary>
        public static int CountTrustedRoommates(int trustA, int trustB, int trustC)
        {
            int count = 0;
            if (trustA >= CompaniedTrustMin)
                count++;
            if (trustB >= CompaniedTrustMin)
                count++;
            if (trustC >= CompaniedTrustMin)
                count++;
            return count;
        }

        /// <summary>
        /// 五轨判定（v0.2）：trueClues = 真线索收集数，wallClimbCountInFinalWeek 保留为
        /// E4 的佐证意象（不参与判定），trustedRoommates = 室友中信任 ≥70 的人数
        /// （EndingPanel 从 DialogueSystem.GetTrust 现取，用 CountTrustedRoommates 计数）。先中先得：
        /// 有人陪着 → 崩溃边缘 → 臆想回响 → 正常发挥 → 麻木收束（兜底）。
        /// E2 有人陪着 = 社交 ≥12 且 压抑峰值 ≤60 且 至少 2 名室友信任 ≥70（v0.2 设定，T4 补齐）。
        /// </summary>
        public static EndingTrack Resolve(float pressureMax, float sanityMin,
            float examRankPercent, int socialEventCount, int wallClimbCountInFinalWeek,
            int trueClues, int trustedRoommates)
        {
            // E2 有人陪着：这学期确实和人说过话，没有把自己逼到墙角，且至少两个室友愿意陪着
            if (socialEventCount >= CompaniedSocialMin && pressureMax <= CompaniedPressureMax
                && trustedRoommates >= CompaniedTrustedRoommatesMin)
                return EndingTrack.E2_Companied;

            // E1 崩溃边缘：心理指标越过临界线
            if (pressureMax >= CollapsePressureLine || sanityMin <= CollapseSanityLine)
                return EndingTrack.E1_Collapse;

            // E5 臆想回响：高压抑 + 真线索足够（画面留白，不做定性）
            if (pressureMax >= EchoPressureLine && trueClues >= EchoTrueClueMin)
                return EndingTrack.E5_Echo;

            // E3 普通学期：名次不靠后、心气还没散
            if (examRankPercent <= RankTopPercentLine && pressureMax <= CompaniedPressureMax)
                return EndingTrack.E3_Ordinary;

            // E4 麻木收束：兜底（交卷离场，好像什么都没发生）
            return EndingTrack.E4_Numb;
        }
    }
}
