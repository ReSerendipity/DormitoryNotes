namespace DormitoryNotes.Core
{
    /// <summary>
    /// 三餐类型（C1 / F-0013-C）。与 TimePeriod 解耦：Breakfast/Lunch 直接对应时段，
    /// Dinner 对应 FreeTime（GDD §2.1：17:30-18:30 晚餐/自由），时段→餐的映射在 CanteenWindow 内完成。
    /// </summary>
    public enum MealType
    {
        Breakfast,  // 07:00-07:30
        Lunch,      // 12:00-12:30
        Dinner,     // 17:30-18:30（GDD：晚餐/自由）
    }

    /// <summary>
    /// 一道菜的属性影响（GDD §3.6-C：食物选择影响属性）。
    /// 吃饭主要回理智、顺带缓解压抑（吃饱了心里踏实）；体力恢复留待后续系统，C1 不越界。
    /// </summary>
    public readonly struct MealDef
    {
        public readonly string Label;
        public readonly float SanityBonus;     // 理智恢复量（>=0）
        public readonly float PressureRelief;  // 压抑缓解量（>=0，走 PressureManager.ReducePressure）

        public MealDef(string label, float sanityBonus, float pressureRelief)
        {
            Label = label;
            SanityBonus = sanityBonus;
            PressureRelief = pressureRelief;
        }
    }

    /// <summary>
    /// 三餐菜单表（C1）：常量表 + 当日轮换。
    /// 纯逻辑、零引擎依赖，便于 xUnit 直接断言轮换确定性（不依赖场景/存档）。
    /// 池子刻意做小——"今天又是土豆"的匮乏感来自池子小且轮换可见（GDD §3.6-C）。
    /// （P1c 第 9 批直迁；xUnit 见 tests/MealMenuTests.cs。）
    /// </summary>
    public static class MealMenu
    {
        private static readonly MealDef[] BreakfastPool =
        {
            new MealDef("白粥配咸菜", 4f, 1f),
            new MealDef("茶叶蛋和馒头", 8f, 2f),
            new MealDef("豆浆油条", 9f, 2f),
            new MealDef("剩馒头就开水", 2f, 0f),
        };

        private static readonly MealDef[] LunchPool =
        {
            new MealDef("土豆烧土豆", 4f, 1f),     // "今天又是土豆"
            new MealDef("番茄炒蛋", 8f, 2f),
            new MealDef("青椒肉丝", 9f, 3f),
            new MealDef("清汤挂面", 5f, 1f),
        };

        private static readonly MealDef[] DinnerPool =
        {
            new MealDef("冷馒头就咸菜", 3f, 1f),
            new MealDef("白菜炖粉条", 8f, 2f),
            new MealDef("红烧排骨", 10f, 3f),
            new MealDef("剩饭热一热", 4f, 1f),
        };

        /// <summary>
        /// 取某天某餐的菜单。确定性：同 (day, meal) 永远同菜；跨天轮换；各餐池独立。
        /// 轮换公式 (day-1 + (int)meal*7) % pool.Length 让三天内不同餐不同菜、且每日都有变化。
        /// </summary>
        public static MealDef GetTodayMenu(int day, MealType meal)
        {
            if (day < 1)
                day = 1;

            MealDef[] pool = PoolFor(meal);
            int index = (day - 1 + (int)meal * 7) % pool.Length;
            return pool[index];
        }

        private static MealDef[] PoolFor(MealType meal)
        {
            switch (meal)
            {
                case MealType.Breakfast: return BreakfastPool;
                case MealType.Lunch:     return LunchPool;
                case MealType.Dinner:    return DinnerPool;
                default:                 return BreakfastPool;
            }
        }
    }
}
