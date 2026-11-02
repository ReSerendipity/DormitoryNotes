namespace DormitoryNotes.Core
{
    /// <summary>
    /// 用餐记账（C1 / F-0013-C）。每餐每日一次，跨天自动复位——
    /// 直接按"当前天 == 上次吃的天"判定，无需显式清零（与 WashState 同口径）。
    /// 不落档：吃饭是日常流水，读档后当天重吃不破坏任何进度。
    /// （P1c 第 9 批直迁；xUnit 见 tests/MealMenuTests.cs。）
    /// </summary>
    public static class MealState
    {
        public static int LastBreakfastDay { get; set; }
        public static int LastLunchDay { get; set; }
        public static int LastDinnerDay { get; set; }

        public static bool CanEat(MealType meal, int day)
        {
            return DayFor(meal) != day;
        }

        public static void MarkEaten(MealType meal, int day)
        {
            SetDayFor(meal, day);
        }

        private static int DayFor(MealType meal)
        {
            switch (meal)
            {
                case MealType.Breakfast: return LastBreakfastDay;
                case MealType.Lunch:     return LastLunchDay;
                case MealType.Dinner:    return LastDinnerDay;
                default:                return -1;
            }
        }

        private static void SetDayFor(MealType meal, int day)
        {
            switch (meal)
            {
                case MealType.Breakfast: LastBreakfastDay = day; break;
                case MealType.Lunch:     LastLunchDay = day; break;
                case MealType.Dinner:    LastDinnerDay = day; break;
            }
        }
    }
}
