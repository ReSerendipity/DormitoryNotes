using Godot;
using System.Collections.Generic;
using DormitoryNotes.Core;

namespace DormitoryNotes.NPC
{
    /// <summary>
    /// 巡查员（保安）。沿固定路线巡逻，夜巡时发现处于违规状态的玩家就送回宿舍并记违规。
    ///
    /// 与黑影（MonsterAI）的分工：黑影负责压迫感（掉理智/涨压抑），
    /// 保安负责规则执行（记违规/推时间/弹处分），两条后果链互不介入。
    ///
    /// 感知两段式：先几何视锥粗筛（便宜，判定口径在 PatrolRules 里可 xUnit 穷举），
    /// 命中后再做一次射线复核遮挡——不算遮挡会隔着教学楼抓人，玩家无从辩解。
    /// 本脚本不订阅 EventBus：在岗与否、玩家姿态与违规状态都向 PatrolDirector 取，
    /// 五个守卫各订一份只会让退订时机变成新的坑。
    ///
    /// Godot 迁移注记（P1d 第 10 批）：MonoBehaviour→Node3D；Update→_Process；
    /// Time.time→Time.GetTicksMsec()/1000f（Flashlight 先例）；
    /// Physics.Raycast(忽略触发体)→DirectSpaceState.IntersectRay（P1b InteractionSystem
    /// 先例；Area3D 天然不参与 body 射线即 QueryTriggerInteraction.Ignore 等价）；
    /// Renderer/Collider 开关→MeshInstance3D.Visible + CollisionShape3D.SetDeferred
    /// （物理空间内直改 shape 属性有竞态，官方口径走 deferred）；
    /// SetVisible→SetVisualsVisible（Node3D 内建同名方法避让重命名，语义不变）；
    /// Quaternion.LookRotation/Slerp→Basis.LookingAt+Quaternion.Slerp（水平朝向）。
    /// </summary>
    public partial class SecurityGuardNPC : Node3D
    {
        public enum GuardState
        {
            /// <summary>本时段不在岗：隐藏且关闭碰撞体，不参与感知。</summary>
            OffDuty,
            /// <summary>在岗：沿路线巡逻并按需感知玩家。</summary>
            Patrol
        }

        // 视线端点：守卫取眼高，玩家取胸口高；两者都高于地面碰撞体，不会被草地截断
        private const float EyeHeight = 1.5f;
        private const float PlayerChestHeight = 1.2f;
        // 射线终点要提前于玩家：胶囊半径 0.5，不留余量会命中玩家自身，
        // 反而把"没有遮挡"判成"被遮挡"
        private const float SightStopShort = 0.75f;

        [ExportGroup("路线")]
        [Export] private Godot.Vector3[] _path = new Godot.Vector3[0];
        [Export] private float _groundY = 0.85f;
        [ExportGroup("室内门卫（C.5）：绕过室外密度闸门，仅夜巡在岗")]
        [Export] private bool _indoorGuard;

        [ExportGroup("移动")]
        [Export] private float _patrolSpeed = GameConstants.GuardPatrolSpeed;
        [Export] private float _waypointTolerance = 1.2f;
        [Export] private float _turnSpeed = 6f;

        [ExportGroup("感知")]
        [Export] private float _halfAngleDegrees = GameConstants.GuardHalfAngleDay;
        [Export] private float _detectRange = GameConstants.GuardDetectRangeDay;
        [Export] private float _detectInterval = GameConstants.GuardDetectInterval;
        [Export] private float _captureCooldown = GameConstants.GuardCaptureCooldown;
        /// <summary>视线复核使用的层掩码。默认不排除任何层。</summary>
        [Export] private uint _sightLayerMask = 0xFFFFFFFF;

        private GuardState _state = GuardState.OffDuty;
        private PatrolDirector? _director;
        private Node3D? _player;
        private readonly List<MeshInstance3D> _renderers = new();
        private readonly List<CollisionShape3D> _shapes = new();
        private readonly List<AnimationPlayer> _animators = new();
        private int _pathIndex;
        private float _speedMultiplier = 1f;
        private float _nextDetectTime;
        private float _lastCaptureTime = -999f;

        public GuardState CurrentState => _state;
        public bool HasPath => _path != null && _path.Length > 0;
        /// <summary>是否室内专用门卫（C.5）：绕过室外密度闸门，仅夜巡在岗。</summary>
        public bool IsIndoorGuard => _indoorGuard;
        /// <summary>巡逻路径（世界坐标，C.5 审计/测试用只读视图）。</summary>
        public Godot.Vector3[] Path => _path;

        /// <summary>由搭建工具写入路线。indoorGuard 标记室内专用门卫（C.5）。</summary>
        public void Setup(Godot.Vector3[] path, float groundY, bool indoorGuard = false)
        {
            _path = path != null ? path : new Godot.Vector3[0];
            _groundY = groundY;
            _indoorGuard = indoorGuard;
            _pathIndex = 0;
        }

        /// <summary>由 PatrolDirector 按时段档位下发移动与感知参数。</summary>
        public void Configure(float speedMultiplier, float halfAngleDegrees, float detectRange)
        {
            _speedMultiplier = speedMultiplier;
            _halfAngleDegrees = halfAngleDegrees;
            _detectRange = detectRange;
        }

        public void AttachDirector(PatrolDirector director)
        {
            _director = director;
        }

        public override void _Ready()
        {
            CollectVisualParts(this);

            // 默认不在岗，等 Director 按时段档位启用；不这样处理会让全部守卫在开局同时抓人
            SetVisualsVisible(false);
        }

        private void CollectVisualParts(Node node)
        {
            if (node is MeshInstance3D mesh)
                _renderers.Add(mesh);
            if (node is CollisionShape3D shape)
                _shapes.Add(shape);
            if (node is AnimationPlayer animator)
                _animators.Add(animator);
            foreach (var child in node.GetChildren())
            {
                if (child is Node n)
                    CollectVisualParts(n);
            }
        }

        /// <summary>
        /// 在岗切换。刻意不用节点开关：本体会在进出树之间丢状态，
        /// 且黑影那边已写明"禁用即退订、再也回不来"的教训（MonsterAI.SetVisualsVisible）。
        /// 这里连碰撞体一起关，否则隐形守卫会成为一堵会走路的墙。
        /// </summary>
        public void SetOnDuty(bool onDuty)
        {
            _state = onDuty ? GuardState.Patrol : GuardState.OffDuty;
            SetVisualsVisible(onDuty);
        }

        public override void _Process(double delta)
        {
            float dt = (float)delta;
            if (_state != GuardState.Patrol)
                return;

            GameManager? gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing)
                return;

            FollowPath(dt);

            Node3D? player = ResolvePlayer();
            if (player == null)
                return;

            TryDetect(player);
        }

        /// <summary>
        /// 环线路径：走到路点即切换下一个。与 StudentNPC.FollowPath 同一套展平 y + 贴地写法。
        /// </summary>
        private void FollowPath(float dt)
        {
            if (!HasPath)
                return;

            Vector3 target = _path[_pathIndex];
            Vector3 flat = GlobalPosition;
            flat.Y = 0f;
            Vector3 flatTarget = target;
            flatTarget.Y = 0f;

            Vector3 delta = flatTarget - flat;
            if (delta.LengthSquared() < 0.12f)
            {
                _pathIndex = (_pathIndex + 1) % _path.Length;
                return;
            }

            float speed = _patrolSpeed * _speedMultiplier;
            Vector3 next = flat + delta.Normalized() * Mathf.Min(speed * dt, delta.Length());
            next.Y = _groundY;
            GlobalPosition = next;

            Vector3 dir = delta.Normalized();
            Quaternion look = Basis.LookingAt(dir, Vector3.Up).GetRotationQuaternion();
            Quaternion current = GlobalTransform.Basis.GetRotationQuaternion();
            GlobalTransform = new Transform3D(new Basis(current.Slerp(look, dt * _turnSpeed)), GlobalPosition);
        }

        private void TryDetect(Node3D player)
        {
            float now = Time.GetTicksMsec() / 1000f;
            if (now < _nextDetectTime)
                return;

            // 节流：射线复核只在窗口内跑一次，五个守卫不至于每帧各发一条射线
            _nextDetectTime = now + _detectInterval;

            if (now - _lastCaptureTime < _captureCooldown)
                return;

            // 室内/室外门卫走不同处罚闸门：前者只在教学楼内夜巡，后者不跨窗抓楼内玩家
            bool punish = _director != null && (_indoorGuard
                ? _director.ShouldPunishPlayerIndoor()
                : _director.ShouldPunishPlayer());
            if (!punish)
                return;

            float range = PatrolRules.DetectRange(_detectRange, _director!.PlayerCrouching);

            if (!PatrolRules.IsInFrustum(GlobalPosition, -GlobalTransform.Basis.Z,
                    player.GlobalPosition, _halfAngleDegrees, range, GameConstants.GuardBlindRange))
                return;

            if (!HasLineOfSight(player))
                return;

            _lastCaptureTime = Time.GetTicksMsec() / 1000f;
            _director.CapturePlayer(player);
        }

        /// <summary>
        /// 视线遮挡复核。Area3D 触发体不参与 body 射线（即源仓 QueryTriggerInteraction.Ignore
        /// 的等价——湖禁区/宿舍区等体积遍布场景，若参与遮挡判定，守卫将永远"看不见"玩家）。
        /// </summary>
        private bool HasLineOfSight(Node3D player)
        {
            Vector3 from = GlobalPosition + Vector3.Up * EyeHeight;
            Vector3 to = player.GlobalPosition + Vector3.Up * PlayerChestHeight;

            Vector3 delta = to - from;
            float length = delta.Length();
            float probe = length - SightStopShort;

            if (probe <= 0f)
                return true;

            var query = PhysicsRayQueryParameters3D.Create(from, from + delta / length * probe,
                _sightLayerMask);
            Godot.Collections.Dictionary result = GetWorld3D().DirectSpaceState.IntersectRay(query);
            return result.Count == 0;
        }

        private void SetVisualsVisible(bool visible)
        {
            foreach (MeshInstance3D renderer in _renderers)
            {
                renderer.Visible = visible;
            }

            foreach (CollisionShape3D shape in _shapes)
            {
                shape.SetDeferred(CollisionShape3D.PropertyName.Disabled, !visible);
            }

            // B3a：真模门卫带 AnimationPlayer（idle）。不在岗隐藏时暂停，2F 不可见门卫不白耗
            // 骨骼动画更新；在岗显示时播循环 idle（NpcGuardVisual.ConfigureIdleLoop 准备的
            // "guard_idle" 副本，缺失时退回原 "idle"）。不碰巡逻/显隐/碰撞逻辑。
            foreach (AnimationPlayer animator in _animators)
            {
                if (!IsInstanceValid(animator))
                    continue;
                if (visible)
                {
                    if (animator.IsPlaying())
                        continue;
                    string clip = animator.HasAnimation("guard_idle") ? "guard_idle"
                        : animator.HasAnimation("idle") ? "idle" : string.Empty;
                    if (clip.Length > 0)
                        animator.Play(clip);
                }
                else if (animator.IsPlaying())
                {
                    animator.Pause();
                }
            }
        }

        private Node3D? ResolvePlayer()
        {
            _player ??= SpawnAnchors.ResolvePlayerTransform();
            return _player;
        }
    }
}
