using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 宿舍区。划定"学生应该在的地方"，是校纪执行的两块共同地基：
    /// - 熄灯后不在区内 = 违规状态，巡查员发现即抓捕（F-0006 AC2）；
    /// - 禁足生效的自由时段不在区内持续超时 = 记违规（F-0006 AC5）。
    ///
    /// A 期升级（docs/BuildingInteriors.md §4 + §7 A）：
    /// 判定口径从「单一触发盒」升级为「自身触发盒 OR AreaRegistry 宿舍语义区」。
    /// - 自身触发盒覆盖：楼前广场（AreaVolume 没语义化的 Outside 地带）
    /// - AreaRegistry 覆盖：宿舍楼门厅/走廊/寝室/楼梯间（玩家走进楼里后，AreaVolume 精确接管）
    /// - 两者取 OR：任一为真即视为在区内。
    /// 消费者仍只订阅 DormitoryZoneChangedEvent，本期无需改 PatrolRules。
    ///
    /// Godot 迁移注记（P1c 第 9 批）：Unity BoxCollider(isTrigger) → Area3D
    /// （本类挂 Area3D 下，同 AreaVolume 的父子形态）；OnEnable 立刻同步注册表
    /// 现有状态 → _Ready 等价；玩家判定同 AreaVolume（SpawnAnchors 登记比对）。
    /// </summary>
    public partial class DormitoryZone : Node
    {
        private Area3D? _area;
        private bool _insideByTrigger;
        private bool _insideByRegistry;
        private bool _insideCombined;

        public override void _Ready()
        {
            _area = GetParent() as Area3D;
            if (_area != null)
            {
                _area.BodyEntered += OnBodyEntered;
                _area.BodyExited += OnBodyExited;
            }

            EventBus.Subscribe<AreaChangedEvent>(OnAreaChanged);
            // 启用时立刻同步 AreaRegistry 现有状态（场景加载顺序可能先于玩家 Spawn）
            SyncFromRegistry();
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<AreaChangedEvent>(OnAreaChanged);
            SetState(false);

            if (_area != null && GodotObject.IsInstanceValid(_area))
            {
                _area.BodyEntered -= OnBodyEntered;
                _area.BodyExited -= OnBodyExited;
            }
        }

        private void OnAreaChanged(AreaChangedEvent e)
        {
            SyncFromRegistry();
        }

        private void SyncFromRegistry()
        {
            AreaRegistry? r = AreaRegistry.Instance;
            bool byReg = r != null && r.IsInsideDormitory();
            if (byReg != _insideByRegistry)
            {
                _insideByRegistry = byReg;
                RecomputeCombined();
            }
        }

        private void OnBodyEntered(Node3D body)
        {
            if (IsPlayer(body))
            {
                _insideByTrigger = true;
                RecomputeCombined();
            }
        }

        private void OnBodyExited(Node3D body)
        {
            if (IsPlayer(body))
            {
                _insideByTrigger = false;
                RecomputeCombined();
            }
        }

        private void RecomputeCombined()
        {
            bool combined = _insideByTrigger || _insideByRegistry;
            SetState(combined);
        }

        private void SetState(bool inside)
        {
            if (_insideCombined == inside)
                return;

            _insideCombined = inside;
            EventBus.Publish(new DormitoryZoneChangedEvent(inside));
        }

        private static bool IsPlayer(Node3D body)
        {
            return SpawnAnchors.TryGet(SpawnAnchors.PlayerKey, out Node3D? player)
                && player == body;
        }
    }
}
