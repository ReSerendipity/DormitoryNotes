using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 水房洗手台（F-0013-B1）。清晨（Dawn）与内务（DormitoryDuty）时段可洗漱：
    /// E 交互 → 时间按 GDD"高峰更久"推进（清晨 8 分钟含排队、内务 5 分钟）→
    /// 每时段每日首次理智 +1（SanityManager.Restore，上限 100 内部截断）。
    /// 其余时段可交互但拒绝并说明（与食堂窗口/床位同一口径，不走 SetEnabled(false)）。
    /// 同时段重复洗漱被拒（"别浪费水"）——记账在 Core/WashState，跨台共享（三台一体）。
    ///
    /// Godot 迁移注记（P1c 第 9 批）：InteractableObject 子类直迁；SceneSetupProbe
    /// 场景探针不迁移（P1a 注记先例）。
    /// </summary>
    public partial class Washbasin : InteractableObject
    {
        public override void Interact(Node interactor)
        {
            GameManager? gm = GameManager.Instance;
            TimeManager? time = gm != null ? gm.Time : null;
            if (gm == null || time == null)
                return;

            TimePeriod period = time.CurrentPeriod;
            bool isDawn = period == TimePeriod.Dawn;
            bool isDuty = period == TimePeriod.DormitoryDuty;

            if (!isDawn && !isDuty)
            {
                EventBus.Publish(new NoticeEvent(
                    "现在不是洗漱的时候——清晨和熄灯前的内务时段才有热水。"));
                return;
            }

            bool alreadyWashed = isDawn
                ? WashState.LastDawnWashDay == gm.CurrentDay
                : WashState.LastDutyWashDay == gm.CurrentDay;

            if (alreadyWashed)
            {
                EventBus.Publish(new NoticeEvent("这个时段已经洗过了，别浪费水。"));
                return;
            }

            // 高峰更久（GDD §3.6）：清晨人人抢水龙头，内务时段宽松
            int minutes = isDawn
                ? GameConstants.WashMinutesDawn
                : GameConstants.WashMinutesDuty;
            time.AdvanceMinutes(minutes);

            if (isDawn)
                WashState.LastDawnWashDay = gm.CurrentDay;
            else
                WashState.LastDutyWashDay = gm.CurrentDay;

            gm.Sanity?.Restore(GameConstants.WashSanityBonus, "洗漱");

            EventBus.Publish(new NoticeEvent(
                $"洗漱完毕。{TimeRules.FormatTime(time.CurrentTime)}，精神多了。"));
        }
    }
}
