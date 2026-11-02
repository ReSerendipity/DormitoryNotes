using Xunit;
using DormitoryNotes.Core;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// 生活费纯逻辑回归测试（P1c 第 9 批）。语义逐字对齐 Unity 仓 Core/MoneyRules.cs
    /// （2026-10-08 拍板口径：月 600、30 天月、三餐早 2/午 6/晚 5、流水封顶 50）。
    /// </summary>
    public class MoneyRulesTests
    {
        [Theory]
        [InlineData(1, 0)]    // 开局第 1 天 → 当月（0 月）
        [InlineData(30, 0)]   // 月内最后一天
        [InlineData(31, 1)]   // 跨月第一天
        [InlineData(60, 1)]
        [InlineData(61, 2)]
        [InlineData(0, 0)]    // 非法天号兜底为 1
        [InlineData(-5, 0)]
        public void MonthIndexOf_MapsDayToMonth(int day, int expected)
        {
            Assert.Equal(expected, MoneyRules.MonthIndexOf(day));
        }

        [Fact]
        public void NeedsGrant_NewMonth_ReturnsTrue()
        {
            Assert.True(MoneyRules.NeedsGrant(0, 31)); // 上月发过，今天已进新月
        }

        [Fact]
        public void NeedsGrant_SameMonth_ReturnsFalse_Idempotent()
        {
            Assert.False(MoneyRules.NeedsGrant(0, 15)); // 同月重复判定不重复发
            Assert.False(MoneyRules.NeedsGrant(1, 45));
        }

        [Theory]
        [InlineData(600, 6, true)]
        [InlineData(5, 6, false)]
        [InlineData(6, 6, true)]    // 恰好够也算够
        [InlineData(0, 0, true)]   // 0 元消费任意余额都可
        public void CanAfford_BoundaryCases(int balance, int price, bool expected)
        {
            Assert.Equal(expected, MoneyRules.CanAfford(balance, price));
        }

        [Theory]
        [InlineData(600, 6, 594)]
        [InlineData(5, 6, 0)]    // 防御性下限 0（正常调用前应先过 CanAfford）
        [InlineData(0, 3, 0)]
        public void NextBalanceAfterSpend_DefensiveFloor(int balance, int price, int expected)
        {
            Assert.Equal(expected, MoneyRules.NextBalanceAfterSpend(balance, price));
        }

        [Theory]
        [InlineData(-1, 0)]
        [InlineData(-100, 0)]
        [InlineData(50, 50)]
        public void ClampBalance_NeverNegative(int value, int expected)
        {
            Assert.Equal(expected, MoneyRules.ClampBalance(value));
        }

        [Theory]
        [InlineData(MealType.Breakfast, 2)]
        [InlineData(MealType.Lunch, 6)]
        [InlineData(MealType.Dinner, 5)]
        public void MealPrice_UsesLockedConstants(MealType meal, int expected)
        {
            Assert.Equal(expected, MoneyRules.MealPrice(meal));
        }

        [Theory]
        [InlineData(50, false)]
        [InlineData(51, true)] // 超上限才裁（>max，非 >=）
        public void ShouldTrimLedger_OnlyAboveCap(int count, bool expected)
        {
            Assert.Equal(expected, MoneyRules.ShouldTrimLedger(count));
        }
    }
}
