namespace DormitoryNotes.Core
{
    /// <summary>课外活动种类（E2 / F-0013-E2，GDD §3.6-E：篮球/跑步/图书馆/小卖部）。</summary>
    public enum RecreationKind
    {
        Basketball, // 操场篮球架
        Running,    // 操场跑道
        Reading,    // 图书馆门前阅读
        Store,      // 小卖部买零食（走 C2 饭卡）
    }

    /// <summary>
    /// 课外减压活动纯逻辑（E2 / F-0013-E2，GDD §3.6-E：减压与"喘息"的主要途径）。
    /// 2026-10-08 拍板：仅自由时段可用、每次耗时 30 分钟、每处每日一次（运行时状态不落档）；
    /// 小卖部走钱（C2 饭卡，余额不足优雅拒绝——同打饭口径）。数值全部锁 GameConstants。
    /// （P1c 第 9 批直迁；xUnit 见 tests/RecreationRulesTests.cs。）
    /// </summary>
    public static class RecreationRules
    {
        /// <summary>活动后的理智增量（小卖部为吃零食的即时回理智）。</summary>
        public static float SanityFor(RecreationKind kind)
        {
            switch (kind)
            {
                case RecreationKind.Basketball: return GameConstants.BasketballSanityGain;
                case RecreationKind.Running:    return GameConstants.RunningSanityGain;
                case RecreationKind.Reading:    return GameConstants.ReadingSanityGain;
                default:                        return GameConstants.StoreSanityGain;
            }
        }

        /// <summary>活动后的压抑缓解量（正数，调用方以 ReducePressure 消化）。</summary>
        public static float PressureReliefFor(RecreationKind kind)
        {
            switch (kind)
            {
                case RecreationKind.Basketball: return GameConstants.BasketballPressureRelief;
                case RecreationKind.Running:   return GameConstants.RunningPressureRelief;
                case RecreationKind.Reading:   return GameConstants.ReadingPressureRelief;
                default:                        return GameConstants.StorePressureRelief;
            }
        }

        /// <summary>活动耗时（分钟，全部同价：一次 30 分钟）。</summary>
        public static int MinutesCost()
        {
            return GameConstants.RecreationMinutes;
        }

        /// <summary>小卖部零食单价（元；只有 Store 需要花钱）。</summary>
        public static int CostFor(RecreationKind kind)
        {
            return kind == RecreationKind.Store ? GameConstants.StoreSnackCost : 0;
        }
    }
}
