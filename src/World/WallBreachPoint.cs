using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 围墙翻越点。交互后把玩家送到配对的另一侧落点。
    /// 翻出校外会计入违规值并小幅增加压抑值（校规与探索欲望的张力）。
    ///
    /// Godot 迁移注记（P1c 第 9 批）：[SerializeField] Transform _destination →
    /// [Export] Node3D?（节点引用导出）；Interact(interactor GameObject) 的玩家根
    /// 由 InteractionSystem 传入（P1b 口径 GetParent()）；MovePlayer 走 PlayerMover.Teleport
    /// 真源（保留玩家当前朝向：Unity eulerAngles.y → RotationDegrees.Y）。
    /// </summary>
    public partial class WallBreachPoint : InteractableObject
    {
        [Export] private Node3D? _destination;
        [Export] private bool _leadsOutside;
        [Export] private int _violationAmount = 3;
        [Export] private float _pressureAmount = 2f;

        /// <summary>
        /// 由场景搭建工具直接配置，避免依赖 Inspector 手工接线。
        /// </summary>
        public void Configure(string promptText, Node3D destination, bool leadsOutside)
        {
            SetPromptText(promptText);
            _destination = destination;
            _leadsOutside = leadsOutside;
        }

        public override void OnFocusEnter()
        {
            Scale = Vector3.One * 1.2f;
        }

        public override void OnFocusExit()
        {
            Scale = Vector3.One;
        }

        public override void Interact(Node interactor)
        {
            if (_destination == null || interactor == null)
                return;

            // 处分封锁：自由时段被禁足时不得离校（只拦出校方向，翻回来不受限）
            if (_leadsOutside && IsConfinedNow(out string confinementLabel))
            {
                EventBus.Publish(new PunishmentBlockedEvent(
                    $"{confinementLabel}期间，自由时段禁止离校。"));
                return;
            }

            MovePlayer(interactor, _destination.GlobalPosition);

            if (_leadsOutside)
            {
                GameManager.Instance?.Violation?.AddViolation(_violationAmount, "翻墙出校");
                GameManager.Instance?.Violation?.RecordWallClimb(GameManager.Instance.CurrentDay);
                GameManager.Instance?.Pressure?.AddPressure(_pressureAmount, "夜间翻墙");
            }
        }

        private static bool IsConfinedNow(out string label)
        {
            label = string.Empty;
            GameManager? gm = GameManager.Instance;
            if (gm == null || gm.Punishment == null || gm.Time == null)
                return false;

            if (!gm.Punishment.IsPeriodLocked(gm.Time.CurrentPeriod))
                return false;

            label = gm.Punishment.ConfinementLabel;
            return true;
        }

        /// <summary>
        /// 翻墙落点搬运。TD-0008 收敛：统一走 Core/PlayerMover.Teleport，
        /// 搬运写法只此一份真源，保留玩家当前朝向。
        /// </summary>
        private static void MovePlayer(Node player, Vector3 target)
        {
            if (player is not Node3D playerNode3D)
                return;

            PlayerMover.Teleport(playerNode3D, target, playerNode3D.RotationDegrees.Y);
        }
    }
}
