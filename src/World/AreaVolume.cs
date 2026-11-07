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
        private int _priority;

        // IArea：Core 侧只通过这些读数认识区域，不认识本类型（§12.2）
        public AreaKind Kind => _kind;
        public int FloorIndex => _floorIndex;
        public string BuildingName => _buildingName;

        /// <summary>
        /// 重叠优先级（终版复验 #4）：按首个碰撞形状的 AABB 体积反比推算，
        /// 体积越小越具体（门厅的大盒 > 楼梯前室的小盒）。体积相同按进入顺序。
        /// </summary>
        public int Priority => _priority;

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
            _priority = ComputePriority(_area);
            if (_area != null)
            {
                _area.BodyEntered += OnBodyEntered;
                _area.BodyExited += OnBodyExited;
            }
        }

        /// <summary>
        /// 体积反比优先级：1e6 / 体积，钳到 1..999999；无碰撞形状返回 0（按进入顺序）。
        /// 只用首个 CollisionShape3D（spike 的区域体积都是单盒）。
        /// </summary>
        private static int ComputePriority(Area3D? area)
        {
            if (area == null)
                return 0;

            foreach (Node child in area.GetChildren())
            {
                if (child is CollisionShape3D cs && cs.Shape != null)
                {
                    float volume = ShapeVolume(cs.Shape);
                    if (volume > 0.001f)
                    {
                        return Mathf.Clamp(Mathf.RoundToInt(1_000_000f / volume), 1, 999_999);
                    }
                }
            }

            return 0;
        }

        private static float ShapeVolume(Shape3D shape)
        {
            switch (shape)
            {
                case BoxShape3D box:
                    return box.Size.X * box.Size.Y * box.Size.Z;
                case CylinderShape3D cyl:
                    return Mathf.Pi * cyl.Radius * cyl.Radius * cyl.Height;
                case SphereShape3D sphere:
                    return 4f / 3f * Mathf.Pi * sphere.Radius * sphere.Radius * sphere.Radius;
                case CapsuleShape3D capsule:
                    return Mathf.Pi * capsule.Radius * capsule.Radius * capsule.Height;
                default:
                    return 0f;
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
