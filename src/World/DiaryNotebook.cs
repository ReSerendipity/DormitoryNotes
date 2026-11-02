using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 日记本交互（E3 / F-0013-E3，GDD §3.6-E：写日记——既是存档情感线索，也是自我调节手段）。
    /// 每日一篇（DiarySystem 按 Day 幂等）；写完回理智 +1 并落档情感快照。
    ///
    /// 与 CanteenWindow 同口径：可交互但拒绝并说明（今天已写），不走 SetEnabled(false)。
    /// 任意时段可写（GDD 未限时段；睡前写日记是日常的一部分）。
    ///
    /// Godot 迁移注记（P1c 第 9 批）：DiarySystem.Instance 静态单例直用（本批 Core 闭包）。
    /// </summary>
    public partial class DiaryNotebook : InteractableObject
    {
        public override void Interact(Node interactor)
        {
            DiarySystem? diary = DiarySystem.Instance;
            if (diary == null)
                return;

            bool written = diary.WriteDiary();
            if (!written)
                EventBus.Publish(new NoticeEvent("今天的日记已经写过了，纸就那么多，别把心事写秃噜了。"));
        }
    }
}
