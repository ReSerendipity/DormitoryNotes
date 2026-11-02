using Xunit;
using DormitoryNotes.Core;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 三餐菜单轮换与用餐/洗漱记账纯逻辑回归测试（P1c 第 9 批）。
    /// 语义逐字对齐 Unity 仓 Core/MealMenu.cs（含 MealType/MealDef）与
    /// MealState.cs / WashState.cs（按天判重、跨天自动复位、不落档）。
    /// </summary>
    public class MealMenuTests
    {
        [Fact]
        public void GetTodayMenu_SameDayAndMeal_AlwaysSameDish()
        {
            var first = MealMenu.GetTodayMenu(5, MealType.Lunch);
            var second = MealMenu.GetTodayMenu(5, MealType.Lunch);
            Assert.Equal(first.Label, second.Label);
            Assert.Equal(first.SanityBonus, second.SanityBonus, 4);
            Assert.Equal(first.PressureRelief, second.PressureRelief, 4);
        }

        [Fact]
        public void GetTodayMenu_DaysRotateAcrossPool()
        {
            // 4 道池子，公式 (day-1 + (int)meal*7) % 4：连续四天必走完整个池子
            var labels = new System.Collections.Generic.HashSet<string>();
            for (int day = 1; day <= 4; day++)
                labels.Add(MealMenu.GetTodayMenu(day, MealType.Breakfast).Label);
            Assert.Equal(4, labels.Count);
        }

        [Fact]
        public void GetTodayMenu_InvalidDay_ClampsToOne()
        {
            Assert.Equal(
                MealMenu.GetTodayMenu(1, MealType.Dinner).Label,
                MealMenu.GetTodayMenu(0, MealType.Dinner).Label);
            Assert.Equal(
                MealMenu.GetTodayMenu(1, MealType.Dinner).Label,
                MealMenu.GetTodayMenu(-3, MealType.Dinner).Label);
        }

        [Fact]
        public void GetTodayMenu_PoolsAreIndependentPerMeal()
        {
            // 同一天三餐不同菜（(int)meal*7 错位保证）
            Assert.NotEqual(
                MealMenu.GetTodayMenu(1, MealType.Breakfast).Label,
                MealMenu.GetTodayMenu(1, MealType.Lunch).Label);
        }

        [Theory]
        [InlineData(MealType.Breakfast, new[] { 4f, 8f, 9f, 2f })]                      // offset 0
        [InlineData(MealType.Lunch, new[] { 5f, 4f, 8f, 9f })]                          // offset 7%4=3 → 从 index3 起转
        [InlineData(MealType.Dinner, new[] { 10f, 4f, 3f, 8f })]                         // offset 14%4=2 → 从 index2 起转
        public void GetTodayMenu_SanityBonusWithinPoolRange(
            MealType meal, float[] expectedSanity)
        {
            for (int day = 1; day <= 4; day++)
            {
                MealDef def = MealMenu.GetTodayMenu(day, meal);
                Assert.Equal(expectedSanity[day - 1], def.SanityBonus, 4);
            }
        }

        [Theory]
        [InlineData(MealType.Breakfast)]
        [InlineData(MealType.Lunch)]
        [InlineData(MealType.Dinner)]
        public void GetTodayMenu_AllDishesHaveNonNegativeEffects(MealType meal)
        {
            for (int day = 1; day <= 4; day++)
            {
                MealDef def = MealMenu.GetTodayMenu(day, meal);
                Assert.True(def.SanityBonus >= 0f && def.PressureRelief >= 0f,
                    $"{def.Label} 的属性影响必须非负（GDD §3.6-C 口径）");
            }
        }
    }

    /// <summary>用餐记账（每餐每日一次、跨天复位、不落档）。</summary>
    public class MealStateTests
    {
        [Fact]
        public void CanEat_FirstTimeToday_True()
        {
            MealState.LastBreakfastDay = MealState.LastLunchDay = MealState.LastDinnerDay = 0;
            Assert.True(MealState.CanEat(MealType.Breakfast, 1));
            Assert.True(MealState.CanEat(MealType.Lunch, 1));
            Assert.True(MealState.CanEat(MealType.Dinner, 1));
        }

        [Fact]
        public void CanEat_AlreadyEatenToday_FalsePerMeal()
        {
            MealState.LastBreakfastDay = MealState.LastLunchDay = MealState.LastDinnerDay = 0;
            MealState.MarkEaten(MealType.Breakfast, 3);
            Assert.False(MealState.CanEat(MealType.Breakfast, 3));
            Assert.True(MealState.CanEat(MealType.Lunch, 3));   // 各餐独立
            MealState.MarkEaten(MealType.Lunch, 3);
            Assert.False(MealState.CanEat(MealType.Lunch, 3));
        }

        [Fact]
        public void CanEat_NextDay_ResetsAutomatically()
        {
            MealState.LastBreakfastDay = MealState.LastLunchDay = MealState.LastDinnerDay = 0;
            MealState.MarkEaten(MealType.Breakfast, 3);
            Assert.True(MealState.CanEat(MealType.Breakfast, 4)); // 跨天自动复位，无需清零
        }
    }

    /// <summary>洗漱记账（清晨/内务各每日一次、跨天复位）。</summary>
    public class WashStateTests
    {
        [Fact]
        public void WashState_RecordsLastWashDayPerPeriod()
        {
            WashState.LastDawnWashDay = 0;
            WashState.LastDutyWashDay = 0;
            WashState.LastDawnWashDay = 5;
            WashState.LastDutyWashDay = 6;
            Assert.Equal(5, WashState.LastDawnWashDay);
            Assert.Equal(6, WashState.LastDutyWashDay);
        }
    }
}
