using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 区域体积触发器。挂在 Area3D（含 CollisionShape3D）上，
    /// 玩家进入/离开时向 AreaRegistry 注册与注销。
    ///
    /// 与 DormitoryZone 的关系：
    /// - DormitoryZone 是旧版单一触发盒，只回答"在不在宿舍"；
    /// - AreaVolume 是新版有语义层级的区域单元，带 Kind + FloorIndex + BuildingName，
    ///   能回答"在宿舍楼第几层走廊/寝室/楼梯间"；
    /// - A 期保留 DormitoryZone 作为兼容层（它转发 AreaRegistry.IsInsideDormitory()
    ///   的结果到 DormitoryZoneChangedEvent），后续期别逐步迁移消费者。
    ///
    /// 使用方式：
    ///   var go = new Area3D { Name = "Area_Dorm1F_Corridor" };
    ///   go.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = ... } });
    ///   var av = new AreaVolume(); go.AddChild(av);
    ///   av.Configure(AreaKind.DormitoryCorridor, floorIndex: 0, buildingName: "宿舍楼");
    ///
    /// Godot 迁移注记（P1c 第 9 批）：Unity BoxCollider(isTrigger)+MonoBehaviour →
    /// Area3D 子节点（Area3D 天然不阻挡 CharacterBody3D，即 Unity isTrigger 语义）；
    /// OnTriggerEnter/Exit → Area3D.BodyEntered/BodyExited 信号；
    /// OnDisable 主动 Deactivate → _ExitTree 等价；
    /// 玩家判定 Unity CompareTag("Player")（根物体 tag）→ SpawnAnchors 登记的玩家
    /// 根节点身份比对（PlayerController._EnterTree 登记；生产路径必登记，语义等价
    /// 且更严——未登记的游离 CharacterBody3D 不算玩家，与 Unity 侧没打 tag
    /// 就不触发的口径一致）。
    /// </summary>
    public partial class AreaVolume : Node, IArea
    {
        [Export] private AreaKind _kind;
        [Export] private int _floorIndex;
        [Export] private string _buildingName = "";

        private Area3D? _area;

        // IArea：Core 侧只通过这三个读数认识区域，不认识本类型（§12.2）
        public AreaKind Kind => _kind;
        public int FloorIndex => _floorIndex;
        public string BuildingName => _buildingName;

        /// <summary>
        /// 程序化配置。编辑器阶段直接赋值也行。
        /// </summary>
        public void Configure(AreaKind kind, int floorIndex, string buildingName)
        {
            _kind = kind;
            _floorIndex = floorIndex;
            _buildingName = buildingName;
        }

        public override void _Ready()
        {
            _area = GetParent() as Area3D;
            if (_area != null)
            {
                _area.BodyEntered += OnBodyEntered;
                _area.BodyExited += OnBodyExited;
            }
        }

        public override void _ExitTree()
        {
            // Unity OnDisable：失效即注销本区域（AreaRegistry.Deactivate 幂等，未登记也安静）
            AreaRegistry.Instance?.Deactivate(this);

            if (_area != null && GodotObject.IsInstanceValid(_area))
            {
                _area.BodyEntered -= OnBodyEntered;
                _area.BodyExited -= OnBodyExited;
            }
        }

        private void OnBodyEntered(Node3D body)
        {
            if (!IsPlayer(body))
                return;

            AreaRegistry.Instance?.Activate(this);
        }

        private void OnBodyExited(Node3D body)
        {
            if (!IsPlayer(body))
                return;

            AreaRegistry.Instance?.Deactivate(this);
        }

        private static bool IsPlayer(Node3D body)
        {
            return SpawnAnchors.TryGet(SpawnAnchors.PlayerKey, out Node3D? player)
                && player == body;
        }
    }
}
