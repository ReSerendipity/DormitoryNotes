using Godot;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 卫生检查评分档位（B3 / F-0013-B3，GDD §2.5"检查评分影响宿舍关系与评优"）。
    /// 差档会被全班连累（人际压力），优档给一点喘息——与 §4.3.2 压抑驱动口径一致。
    /// </summary>
    public enum DutyGrade
    {
        /// <summary>不合格：房间脏，检查扣分、全班受累（压抑上升）。</summary>
        Poor = 0,
        /// <summary>合格：维持得住或打扫过，无奖无罚。</summary>
        Good = 1,
        /// <summary>优秀：当值者认真打扫，检查加分（一点信任/压抑缓解）。</summary>
        Excellent = 2
    }

    /// <summary>
    /// 值日轮班与卫生检查的纯逻辑（B3，TestingStrategy §4.1：可测的部分不留引擎节点）。
    /// 确定性、零场景依赖、纯逻辑测试直接断言。
    ///
    /// 清洁度模型（路线丙拍板，2026-10-06）：<b>周内累积、按周复位、不进存档</b>——
    /// 每天过夜自然变脏（下限兜底，室友日常维持）、值日交互回升；周六检查评分后，
    /// 下周一复位到本周起始值。"不落档"指不进 SaveData（v5 不变），读档回到本周起点即可。
    /// 刻意不做"每日复位到固定锚点"——那会让周六检查日永远刚复位、恒判不合格，检查失去意义
    /// （批1 初稿踩过，重写时抓出）。
    ///
    /// 名册规模 <see cref="GameConstants.DutyRosterSize"/> 集中一处常量；轮转用绝对天号
    /// （与 ErrandRules 读 weekday 的算法同口径），不用随机数——
    /// 排期必须"同一游戏日重算必得同一结果"，可确定性回归。
    /// Godot 迁移注记（P1a 第 5 批）：UnityEngine.Mathf → Godot Mathf，语义等价。
    /// </summary>
    public static class DutyRules
    {
        /// <summary>
        /// 某天值日者在名册中的索引：从第1天起按 rosterSize 循环（玩家排第一格，
        /// 与室友同池轮转）。rosterSize &lt;= 0 视为无名册，返回 -1（无人值日，交由上层判"没人做"）。
        /// </summary>
        public static int OnDutyIndex(int day, int rosterSize)
        {
            if (rosterSize <= 0)
                return -1;

            if (day < 1)
                day = 1;

            return (day - 1) % rosterSize;
        }

        /// <summary>今天是否轮到玩家值日（约定玩家名册索引恒为 0）。</summary>
        public static bool IsPlayerOnDuty(int day, int rosterSize)
        {
            return OnDutyIndex(day, rosterSize) == 0;
        }

        /// <summary>
        /// 检查日＝周六（GDD §2.5：每周六大扫除+寝室检查）。
        /// (day-1)%7==5 即周六——与 GameManager/ErrandRules 读 weekday 的算法一致，
        /// 枚举序 Monday=0 绑定，改作息序需同步（审计与测试都钉这条）。
        /// </summary>
        public static bool IsInspectionDay(int day)
        {
            if (day < 1)
                day = 1;

            return (day - 1) % GameConstants.DaysPerWeek == (int)Weekday.Saturday;
        }

        /// <summary>周序号（从 0 起），与 GameManager.CurrentWeek 的换算同口径（只是 0 基）。</summary>
        public static int WeekIndexOf(int day)
        {
            if (day < 1)
                day = 1;

            return (day - 1) / GameConstants.DaysPerWeek;
        }

        /// <summary>
        /// 是否进入新的一周（需把清洁度复位到 <see cref="GameConstants.DutyWeekStart"/>）——
        /// 仿 MealState 的"上次记录天≠今天"手法：记下复位发生时的天号，跨周第一天触发。
        /// </summary>
        public static bool NeedsWeeklyReset(int lastResetDay, int day)
        {
            return lastResetDay > 0 && WeekIndexOf(day) != WeekIndexOf(lastResetDay);
        }

        /// <summary>
        /// 过夜自然变脏：-日衰减、下限钳位（室友日常维持，不至于猪窝），上限不动
        /// （回升只走值日清扫，见 <see cref="NextCleanlinessAfterSweep"/>）。
        /// </summary>
        public static float NextCleanlinessAfterNight(float current)
        {
            return Mathf.Max(GameConstants.DutyCleanlinessMin, current - GameConstants.DutyNightlyDecay);
        }

        /// <summary>值日扫一次：+回升量、封顶 100、下限不动。</summary>
        public static float NextCleanlinessAfterSweep(float current)
        {
            return Mathf.Min(100f, current + GameConstants.DutyCleanPerSweep);
        }

        /// <summary>
        /// 房间清洁度（0-100）→ 检查评分档位。阈值取自 GameConstants，边界含"达到即算该档"。
        /// 越界清洁度先夹到 [0,100]，防止运行时状态漂移把档位算飞。
        /// </summary>
        public static DutyGrade Grade(float cleanliness)
        {
            cleanliness = Clamp(cleanliness);

            if (cleanliness >= GameConstants.DutyExcellentAt)
                return DutyGrade.Excellent;
            if (cleanliness >= GameConstants.DutyGoodAt)
                return DutyGrade.Good;
            return DutyGrade.Poor;
        }

        /// <summary>
        /// 检查档位 → 宿舍关系（信任）增量。与 <see cref="PressureDeltaFor"/> 一起把结算数学
        /// 收在纯函数里——上层系统只搬运数值、不再各自写分支（避免公式与断言分两处、各算一套）。
        /// </summary>
        public static int TrustDeltaFor(DutyGrade grade)
        {
            switch (grade)
            {
                case DutyGrade.Excellent: return GameConstants.DutyExcellentTrustDelta;
                case DutyGrade.Poor:      return GameConstants.DutyPoorTrustDelta;
                default:                  return GameConstants.DutyGoodTrustDelta;
            }
        }

        /// <summary>检查档位 → 压抑增量（正=加压抑，负=缓解。合格为 0）。</summary>
        public static float PressureDeltaFor(DutyGrade grade)
        {
            switch (grade)
            {
                case DutyGrade.Excellent: return -GameConstants.DutyExcellentPressureRelief;
                case DutyGrade.Poor:      return GameConstants.DutyPoorPressureDelta;
                default:                  return 0f;
            }
        }

        private static float Clamp(float value)
        {
            return value < 0f ? 0f : (value > 100f ? 100f : value);
        }
    }
}
