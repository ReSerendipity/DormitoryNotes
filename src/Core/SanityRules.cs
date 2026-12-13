namespace DormitoryNotes.Core
{
    /// <summary>
    /// 理智扣减的纯逻辑口径（双轨直测见 tests/SanityRulesTests.cs）。
    /// 骨架阶段：复刻现状——任何一天扣到底都是 0。
    /// </summary>
    public static class SanityRules
    {
        /// <summary>该天扣减后允许的最低理智。</summary>
        public static float FloorForDay(int day) => 0f;

        /// <summary>扣减后的理智值。</summary>
        public static float DrainTo(float current, float amount, int day, float maxSanity)
        {
            return System.Math.Max(0f, current - amount);
        }
    }
}
