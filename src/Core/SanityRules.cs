namespace DormitoryNotes.Core
{
    /// <summary>
    /// 理智扣减的纯逻辑口径（双轨直测见 tests/SanityRulesTests.cs）。
    /// 唯一入口是 SanityManager.Drain；本类只算数，不碰事件与节点。
    /// </summary>
    public static class SanityRules
    {
        /// <summary>
        /// 该天扣减后允许的最低理智。QA-SANITYFLOOR：只有学期首日起下限保护——
        /// 第 1 天错过清晨/早操窗口是新手常态，若直接跌进 Breaking 档，
        /// 「连续低理智 → 额外加压」的恶性循环会把一天的失误放大到整个学期。
        /// 第 2 天起不再兜底，保持既有难度曲线。
        /// </summary>
        public static float FloorForDay(int day) =>
            day == 1 ? GameConstants.FirstDaySanityFloor : 0f;

        /// <summary>
        /// 扣减后的理智值。三条约束：
        /// ① 下限只拦「往下穿」，不把已经低于下限的当前值反向抬起来
        ///    （读档/异常路径带来的低值必须原样保留，否则等于凭空回血）；
        /// ② 下限不得越过压抑压出来的理智上限；
        /// ③ 负数 amount 保持既有的回涨语义（SocialEventDirector 走这条路）。
        /// </summary>
        public static float DrainTo(float current, float amount, int day, float maxSanity)
        {
            float raw = current - amount;
            float floor = System.Math.Min(
                System.Math.Min(FloorForDay(day), maxSanity), current);
            return System.Math.Max(floor, raw);
        }
    }
}
