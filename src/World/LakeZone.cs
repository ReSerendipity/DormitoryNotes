using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 湖水区域。玩家涉水后持续消耗体力与理智（冬季 -10°C 的冰冷），
    /// 走到湖心深处会被冲回岸边并受到较重惩罚。
    /// 体力消耗通过事件交给 PlayerStats 结算，避免跨程序集直接引用。
    /// （M-3b 语义：冰湖深水物理阻挡——冲回岸边即"阻挡"的表现形态。）
    ///
    /// Godot 迁移注记（P1c 第 9 批）：Unity BoxCollider(isTrigger) 的
    /// OnTriggerStay/Exit → Area3D.BodyEntered/Exited 维护「玩家在区内」状态 +
    /// _PhysicsProcess 每帧对区内玩家执行 stay 语义（Unity 逐帧回调的等价形态，
    /// 且同帧节拍：物理帧）；玩家判定同 AreaVolume（SpawnAnchors 登记比对，
    /// 替代 Unity 的 CharacterController 根 tag 上溯）；
    /// Vector3.Distance/Mathf 语义一致；RecoverToShore 走 PlayerMover.Teleport
    /// 真源（保留玩家当前朝向——Unity eulerAngles.y → RotationDegrees.Y）。
    /// </summary>
    public partial class LakeZone : Node
    {
        /// <summary>湖心水平坐标。</summary>
        [Export] private Godot.Vector3 _lakeCenter;
        /// <summary>湖的可见半径。</summary>
        [Export] private float _lakeRadius = 13f;
        /// <summary>超过此距离判定为深水危险。</summary>
        [Export] private float _deepRadius = 8f;

        [ExportGroup("消耗")]
        [Export] private float _staminaPerSecond = 6f;
        [Export] private float _sanityPerSecond = 1.1f;
        [Export] private float _deepSanityPenalty = 15f;
        [Export] private float _deepPressurePenalty = 4f;

        private Area3D? _area;
        private CharacterBody3D? _player;
        private Godot.Vector3 _shorePosition;
        private bool _inside;
        private float _drainAccumulator;
        private float _secondsInside;

        /// <summary>由场景搭建工具配置湖心与半径。</summary>
        public void Configure(Godot.Vector3 lakeCenter, float lakeRadius)
        {
            _lakeCenter = lakeCenter;
            _lakeRadius = lakeRadius;
            _deepRadius = lakeRadius * 0.62f;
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
            if (_area != null && GodotObject.IsInstanceValid(_area))
            {
                _area.BodyEntered -= OnBodyEntered;
                _area.BodyExited -= OnBodyExited;
            }
            _inside = false;
            _player = null;
        }

        private void OnBodyEntered(Node3D body)
        {
            if (body is CharacterBody3D cb && IsPlayer(cb))
            {
                _player = cb;
                _inside = true;
                _shorePosition = cb.GlobalPosition;
                _secondsInside = 0f;
                _drainAccumulator = 0f;
                GameManager.Instance?.Pressure?.AddPressure(1.5f, "踏入冰湖");
            }
        }

        private void OnBodyExited(Node3D body)
        {
            if (!IsPlayer(body))
                return;

            _inside = false;
            _player = null;
        }

        public override void _PhysicsProcess(double delta)
        {
            float dt = (float)delta;
            CharacterBody3D? player = _inside ? _player : null;
            if (player == null || !GodotObject.IsInstanceValid(player))
                return;

            // OnTriggerStay 的等价节拍（物理帧 × 在区状态）
            _secondsInside += dt;

            Godot.Vector3 flat = player.GlobalPosition;
            flat.Y = _lakeCenter.Y;

            float distanceFromCenter = new Godot.Vector2(
                flat.X - _lakeCenter.X, flat.Z - _lakeCenter.Z).Length();

            if (distanceFromCenter > _deepRadius)
            {
                RecoverToShore(player);
                return;
            }

            DrainOverTime(dt);
        }

        private void DrainOverTime(float dt)
        {
            _drainAccumulator += dt;

            // 以 1 秒为节拍结算，避免每帧刷事件
            if (_drainAccumulator < 1f)
                return;

            float seconds = _drainAccumulator;
            _drainAccumulator = 0f;

            EventBus.Publish(new ExternalStaminaDrainEvent(_staminaPerSecond * seconds, "冰水失温"));
            GameManager.Instance?.Sanity?.Drain(_sanityPerSecond * seconds, "冰湖");
        }

        private void RecoverToShore(CharacterBody3D player)
        {
            // TD-0008 收敛：湖区冲回岸边统一走 Core/PlayerMover.Teleport，
            // 搬运写法只此一份真源；保留玩家当前朝向。
            PlayerMover.Teleport(player, _shorePosition + Godot.Vector3.Up * 0.2f,
                player.RotationDegrees.Y);

            _inside = false;
            _drainAccumulator = 0f;

            GameManager? gm = GameManager.Instance;
            gm?.Sanity?.Drain(_deepSanityPenalty, "坠入深水区");
            gm?.Pressure?.AddPressure(_deepPressurePenalty, "坠入深水区");
        }

        private static bool IsPlayer(Node3D body)
        {
            return SpawnAnchors.TryGet(SpawnAnchors.PlayerKey, out Node3D? player)
                && player == body;
        }
    }
}
