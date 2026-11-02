using Godot;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 生活费纯逻辑（C2 / F-0013-C2，TestingStrategy §4.1：可测的部分留纯逻辑）。
    /// 与 DutyRules 同族：确定性、零场景依赖、xUnit 直接断言
    /// （tests/MoneyRulesTests.cs）。
    ///
    /// 口径（2026-10-08 拍板）：月 600 元按月发（游戏历 30 天一个月）；三餐 单价 早 2 / 午 6 / 晚 5；
    /// 余额不足时**优雅拒绝**（不欠款、不耗时）——与"可交互但拒绝并说明"的既有口径一致。
    /// 小卖部/澡堂补给交互件本任务不做，流水表用通用 Reason 字段预留补给类目。
    /// （P1c 第 9 批直迁；UnityEngine.Mathf.Max→Godot Mathf.Max，纯托管可进引擎外宿主。）
    /// </summary>
    public static class MoneyRules
    {
        /// <summary>天号 → 月序号（1..30 → 0，31..60 → 1 ...）。游戏历 30 天一个月。</summary>
        public static int MonthIndexOf(int day)
        {
            int d = day < 1 ? 1 : day;
            return (d - 1) / GameConstants.DaysPerMonth;
        }

        /// <summary>
        /// 今天是否该发生活费：所在月与上次发放月不同（每月第一天发，幂等——
        /// 同月内重复判定不会重复发）。与 DirtRules.ShouldPenalizeToday 同款"按绝对值记账"。
        /// </summary>
        public static bool NeedsGrant(int lastGrantMonth, int day)
        {
            return MonthIndexOf(day) != lastGrantMonth;
        }

        /// <summary>余额是否够花。</summary>
        public static bool CanAfford(int balance, int price)
        {
            return balance >= price;
        }

        /// <summary>花钱后的余额（防御性下限 0；正常调用前应先过 CanAfford）。</summary>
        public static int NextBalanceAfterSpend(int balance, int price)
        {
            return Mathf.Max(0, balance - price);
        }

        /// <summary>读档/迁移兜底：余额不得为负。</summary>
        public static int ClampBalance(int value)
        {
            return Mathf.Max(0, value);
        }

        /// <summary>三餐单价映射（§10.909：单价锁常量，这里只做查表）。</summary>
        public static int MealPrice(MealType meal)
        {
            switch (meal)
            {
                case MealType.Breakfast: return GameConstants.MealPriceBreakfast;
                case MealType.Lunch:     return GameConstants.MealPriceLunch;
                default:                 return GameConstants.MealPriceDinner;
            }
        }

        /// <summary>流水是否超过保留上限（超出即从最旧的开始丢）。</summary>
        public static bool ShouldTrimLedger(int count)
        {
            return count > GameConstants.MoneyLedgerMax;
        }
    }
}
