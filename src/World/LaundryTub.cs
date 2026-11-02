using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 水房洗衣盆（F-0013-B2）。仅内务时段（DormitoryDuty，21:30-22:30）可手洗：
    /// 交互 → 推进 20 游戏分钟（手洗+拧干+晾晒一串，走 TimeManager 正常事件链）→
    /// 脏衣度归零（DirtSystem.Washed）。不脏（&lt;15）时善意劝阻，防无脑连点。
    /// 时段外"可交互但拒绝并说明"——与水房洗手台、床位、食堂窗口同一口径。
    ///
    /// Godot 迁移注记（P1c 第 9 批）：DirtSystem.Instance 静态单例直用（P1c Core 闭包）。
    /// </summary>
    public partial class LaundryTub : InteractableObject
    {
        public override void Interact(Node interactor)
        {
            GameManager? gm = GameManager.Instance;
            TimeManager? time = gm != null ? gm.Time : null;
            DirtSystem? dirt = DirtSystem.Instance;
            if (gm == null || time == null || dirt == null)
                return;

            if (time.CurrentPeriod != TimePeriod.DormitoryDuty)
            {
                EventBus.Publish(new NoticeEvent(
                    "手洗得费好一大截工夫——留着内务时段（21:30 后）再洗吧。"));
                return;
            }

            if (dirt.Dirt < GameConstants.LaundryMinDirt)
            {
                EventBus.Publish(new NoticeEvent("看了看换洗的衣裳，还不算脏，不必弄这一盆水。"));
                return;
            }

            time.AdvanceMinutes(GameConstants.LaundryMinutes);
            dirt.Washed();

            EventBus.Publish(new NoticeEvent(
                $"搓洗、拧干、搭上衣绳，水盆里浑得像浆糊。{TimeRules.FormatTime(time.CurrentTime)}，清爽了。"));
        }
    }
}
