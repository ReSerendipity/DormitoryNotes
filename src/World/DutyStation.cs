using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 值日工具角（B3 / F-0013-B3）：寝室里的扫帚与簸箕。仅内务时段（DormitoryDuty）可扫，
    /// 每日至多一次（DutySystem.TrySweep 记账）；检查日（周六）拒扫——检查是突击的，当天现扫不算数。
    /// 与 LaundryTub/CanteenWindow 同一口径：**可交互但拒绝并说明**，不走 SetEnabled(false)，
    /// 否则 InteractionSystem 连提示都不给，玩家只会觉得"这扫帚是死的"。
    /// 清洁度推进与检查结算都在 DutySystem（Core）里，本类只做交互入口与文案。
    ///
    /// Godot 迁移注记（P1c 第 9 批）：DutySystem.Instance 静态单例直用（P1a 迁移时保留）。
    /// </summary>
    public partial class DutyStation : InteractableObject
    {
        public override void Interact(Node interactor)
        {
            GameManager? gm = GameManager.Instance;
            TimeManager? time = gm != null ? gm.Time : null;
            DutySystem? duty = DutySystem.Instance;
            if (gm == null || time == null || duty == null)
                return;

            if (time.CurrentPeriod != TimePeriod.DormitoryDuty)
            {
                EventBus.Publish(new NoticeEvent(
                    "扫把靠在墙角——值日留到内务时段（21:30 后）再说吧。"));
                return;
            }

            if (duty.IsInspectionToday)
            {
                EventBus.Publish(new NoticeEvent(
                    "查寝刚过，这会儿再扫也进不了这周的分——下周早点动手。"));
                return;
            }

            if (duty.SweptToday)
            {
                EventBus.Publish(new NoticeEvent("今天已经扫过一遍了，地上还干净。"));
                return;
            }

            time.AdvanceMinutes(GameConstants.DutySweepMinutes);

            if (!duty.TrySweep())
                return;

            EventBus.Publish(new NoticeEvent(
                $"你把地扫了、角角落落擦了一遍，宿舍亮堂些。" +
                $"{TimeRules.FormatTime(time.CurrentTime)}，屋里清爽了。"));
        }
    }
}
