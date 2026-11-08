using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 食堂打饭窗口（C1 / F-0013-C）。三餐时段内交互 → 排队耗时（高峰）+ 用餐时长 +
    /// 当日菜单属性结算（理智恢复 / 压抑缓解）+ 通知。每餐每日一次（跨天可再吃）。
    ///
    /// 与洗手台 Washbasin 同口径：可交互但拒绝并说明，不走 SetEnabled(false)——禁用后
    /// InteractionSystem 连提示都不给，玩家只会觉得"这窗口是死的"。
    /// 直接喂给玩家，便于无头测试。
    ///
    /// Godot 迁移注记（P1c 第 9 批）：MealType/MealState/MealMenu/MoneyRules/MoneySystem
    /// 均为本批 Core 闭包，直用。
    /// </summary>
    public partial class CanteenWindow : InteractableObject
    {
        /// <summary>
        /// 三餐营业尾巴（游戏分钟）。口径变更（试玩节奏）：时段结束后再营业 20 分钟，
        /// 1 游戏分钟 = 1 真实秒 → 每餐多 20 秒取餐缓冲。作息表/任务判定一律不动。
        /// </summary>
        public const int MealTailMinutes = 20;

        public override void Interact(Node interactor)
        {
            GameManager? gm = GameManager.Instance;
            TimeManager? time = gm != null ? gm.Time : null;
            if (gm == null || time == null)
                return;

            MealType? meal = MealForTime(time.CurrentTime, gm.CurrentWeekday);
            if (meal == null)
            {
                EventBus.Publish(new NoticeEvent(
                    "食堂这会儿没开饭——饭点（早 / 午 / 晚）才营业。"));
                return;
            }

            MealType m = meal.Value;
            if (!MealState.CanEat(m, gm.CurrentDay))
            {
                EventBus.Publish(new NoticeEvent("这顿饭吃过了，别撑着。"));
                return;
            }

            // 饭卡扣款（C2）：余额不足 → 优雅拒绝（TrySpend 已发"余额不够"通知）——
            // 不推进时间、不标记吃过这餐，凑够钱同窗口内还能再打。MoneySystem 缺席时
            // （旧测试最小夹具）按免费兜底。
            int price = MoneyRules.MealPrice(m);
            MoneySystem? money = MoneySystem.Instance;
            if (money != null && !money.TrySpend(price, "食堂-" + m))
                return;

            // 高峰排队：与 WashMinutesDawn 同套路（GDD §3.6"高峰排队"）
            time.AdvanceMinutes(GameConstants.CanteenQueueMinutes);
            // 用餐时长
            time.AdvanceMinutes(GameConstants.MealEatMinutes);

            MealDef def = MealMenu.GetTodayMenu(gm.CurrentDay, m);
            if (def.SanityBonus > 0f && gm.Sanity != null)
                gm.Sanity.Restore(def.SanityBonus, "吃饭");
            if (def.PressureRelief > 0f && gm.Pressure != null)
                gm.Pressure.ReducePressure(def.PressureRelief, "吃饭");

            MealState.MarkEaten(m, gm.CurrentDay);

            EventBus.Publish(new NoticeEvent(
                $"在食堂吃了{MealName(m)}：{def.Label}。" +
                $"{TimeRules.FormatTime(time.CurrentTime)}，吃饱了，精神好些。"));
        }

        /// <summary>
        /// 当前分钟是否在开饭窗口内（时段 + 尾巴口径，试玩节奏口径变更）：
        /// 饭点时段全程营业；时段结束后再开 <see cref="MealTailMinutes"/> 分钟。
        /// 尾巴外返回 null → 交互走原来的「这会儿没开饭」拒绝文案（判定与文案同源）。
        /// </summary>
        private static MealType? MealForTime(int minuteOfDay, Weekday weekday)
        {
            MealType? onPeriod = MealForPeriod(TimeRules.GetPeriod(minuteOfDay, weekday));
            if (onPeriod != null)
                return onPeriod;

            int elapsed = TimeRules.MinutesSincePeriodStart(minuteOfDay, weekday);
            if (elapsed >= MealTailMinutes)
                return null;

            // 尾巴：上一时段是饭点则继续营业（如 07:30–07:49 仍卖早餐）。
            int previousMinute = minuteOfDay - elapsed - 1;
            if (previousMinute < 0)
                previousMinute += GameConstants.MinutesPerDay;
            return MealForPeriod(TimeRules.GetPeriod(previousMinute, weekday));
        }

        private static MealType? MealForPeriod(TimePeriod period)
        {
            switch (period)
            {
                case TimePeriod.Breakfast: return MealType.Breakfast;
                case TimePeriod.Lunch:     return MealType.Lunch;
                case TimePeriod.FreeTime:  return MealType.Dinner; // 17:30-18:30 晚餐/自由
                default:                   return null;
            }
        }

        private static string MealName(MealType meal)
        {
            switch (meal)
            {
                case MealType.Breakfast: return "早饭";
                case MealType.Lunch:     return "午饭";
                case MealType.Dinner:    return "晚饭";
                default:                 return "饭";
            }
        }
    }
}
