using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Player
{
    /// <summary>
    /// 玩家床位（F-0014 B 期）。熄灯时段 E 上床睡觉：时钟逐分钟推进到次日清晨
    /// （时段切换与跨天事件照发——睡觉时挂着的跑腿照常过期，与现实一致），人复位在床边站位。
    ///
    /// 床边站位（不是床体）经 Core/SpawnAnchors 全局登记：新开局出生、睡醒复位、
    /// DebugTool 传送三处共用一个真源，Core 因此不必引用 Player 程序集；
    /// 用站位而非床心，是怕物理体落进床垫碰撞体里出不来。
    /// 属性结算刻意不做（理智/体力恢复是 F-0013-B1/B2 的活，B 期只交「能回家睡觉」的地基）。
    ///
    /// Godot 迁移注记（P4 阻塞补齐批）：MonoBehaviour→Node3D（经 InteractableObject）；
    /// OnEnable/OnDisable→_EnterTree/_ExitTree（与 SpawnAnchors 注释约定一致）；
    /// GameObject interactor→Node interactor；transform.position/eulerAngles.y→GlobalPosition/
    /// RotationDegrees.Y。交互拒绝仍走 NoticeEvent（与 CanteenWindow/Washbasin 同口径）。
    /// </summary>
    public partial class DormBed : InteractableObject
    {
        [Export] private Node3D? _wakeSpot;

        public Node3D? WakeSpot => _wakeSpot;

        /// <summary>供搭建工具与测试接线（同 ErrandItemSource.Configure 的做法）。</summary>
        public void Configure(Node3D? wakeSpot)
        {
            _wakeSpot = wakeSpot;

            // 测试里 Configure 发生在入树之后，这里补登记；
            // 场景搭建阶段入树时由 _EnterTree 登记
            if (IsInsideTree() && _wakeSpot != null)
                SpawnAnchors.Register(SpawnAnchors.BedKey, _wakeSpot);
        }

        public override void _EnterTree()
        {
            if (_wakeSpot != null)
                SpawnAnchors.Register(SpawnAnchors.BedKey, _wakeSpot);
        }

        public override void _ExitTree()
        {
            if (_wakeSpot != null)
                SpawnAnchors.Unregister(SpawnAnchors.BedKey, _wakeSpot);
        }

        public override void Interact(Node interactor)
        {
            GameManager? gm = GameManager.Instance;
            TimeManager? time = gm != null ? gm.Time : null;
            if (gm == null || time == null)
                return;

            if (!SleepRules.CanSleep(time.CurrentPeriod))
            {
                EventBus.Publish(new NoticeEvent("还没熄灯。这个点躺下，查寝的老师会把你拎起来。"));
                return;
            }

            int minutes = SleepRules.MinutesUntilDawn(
                time.CurrentTime, GameConstants.DayStartTime, GameConstants.MinutesPerDay);

            // 就寝信号必须在快进**之前**发：睡觉会把时钟逐分钟推到清晨，途中要跨午夜、
            // 且全程仍在熄灯时段内，点名（次日 00:15）正是在这段快进里发生的。
            // 若等快进完再发，查寝系统会在点名那一刻误判"还没睡"（见 CurfewSystem 说明）。
            EventBus.Publish(new SleptEvent(gm.CurrentDay));

            time.AdvanceMinutes(minutes);

            ApplyWake(interactor);

            EventBus.Publish(new NoticeEvent(
                "一夜过去。第" + gm.CurrentDay + "天，" + TimeRules.FormatTime(time.CurrentTime) + "。"));
        }

        /// <summary>睡醒复位：站位与朝向取自唤醒锚点。站位缺席时只推进时间不复位（兜底）。</summary>
        private void ApplyWake(Node interactor)
        {
            if (_wakeSpot == null || interactor == null)
                return;

            // 交付前验收缺陷 1 同源补齐：运行时角色为 FirstPersonController，
            // 此前只认 P1b 的 PlayerController，导致床边 E 静默无效。按能力接口判定。
            if (interactor is ISaveTeleportTarget player)
                player.ApplySave(_wakeSpot.GlobalPosition, _wakeSpot.RotationDegrees.Y);
        }
    }
}
