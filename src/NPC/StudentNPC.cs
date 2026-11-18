using Godot;
using System.Collections.Generic;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.NPC
{
    /// <summary>
    /// 学生行为模式。由压抑值与日程时段共同决定，制造"日常逐渐走样"的恐怖感。
    /// </summary>
    public enum StudentBehavior
    {
        /// <summary>正常沿路径行走</summary>
        Walk,
        /// <summary>慌乱奔跑（路径不变，速度高，用于图一的逃散感）</summary>
        PanicRun,
        /// <summary>面壁伫立，不理人</summary>
        StandFacingWall,
        /// <summary>两点间来回死循环，走到就停一下再走</summary>
        FrozenLoop,
        /// <summary>被看着时消失，移开视线才出现</summary>
        VanishWhenWatched,
        /// <summary>缺席（整局隐藏）</summary>
        Absent,
        /// <summary>
        /// 原地静立（P7 批 3 续修，2026-11-18）：单点/空路径 = 源仓 BuildPopulation
        /// path=new Vector3[0]「原地」语义直译——不沿路径移动、待立态播 idle、面容保有
        /// （命名 NPC 是交互对象，不属异常表现）。此前单点路径沿用字段默认 Walk，
        /// 原地播 walk 循环致 P2 贴地断言时序敏感（抬腿相位模型底面 +0.18m 超容差，
        /// idle 底面振幅实测 0.0000，见同日探针）。
        /// </summary>
        Idle
    }

    /// <summary>
    /// 学生 NPC。占位模型由场景搭建生成（程序化几何即可），
    /// 本脚本负责移动、朝向与异常表现。
    ///
    /// Godot 迁移注记（P1d 第 10 批）：MonoBehaviour→Node3D；
    /// Update→_Process；Time.deltaTime→delta 参数；
    /// SetVisible→SetVisualsVisible（Node3D 内建同名方法避让重命名，语义不变）。
    /// 美术注记（M-5a → P7 批 1，2026-11-17）：命名 NPC 已接 Kenney Blocky 真模型
    /// （CampusSpike 主分支，12 款池轮转），可见性切换对 FBX 网格同样生效
    /// （CollectRenderers 收全部 MeshInstance3D）；头部材质换装（正常面容/无面容）
    /// 保留接口与判定，_head 为 null 时静默跳过——模型分支与源仓同构候黑影态对接批。
    /// Camera.main→玩家根节点子树查 Camera3D（缓存；找不到时等价源仓无主相机 false）；
    /// Quaternion.LookRotation/Slerp→Basis.LookingAt+Quaternion.Slerp（水平朝向）。
    /// </summary>
    public partial class StudentNPC : Node3D
    {
        [Export] private Godot.Vector3[] _path = new Godot.Vector3[0];
        [Export] private float _walkSpeed = 1.6f;
        [Export] private float _runSpeed = 4.5f;
        [Export] private float _groundY = 0f;
        [Export] private float _wallFacingYaw = 0f;
        [Export] private float _freezePause = 1.8f;

        /// <summary>出现异常的最低压抑值。低于此值一律正常行走。</summary>
        [Export] private float _anomalyPressureThreshold = GameConstants.PressureNormalMax + 1f;

        // 头部材质（正常面容 / 异常无面容）——两分支同传（proto.114 接口不变）；
        // 模型分支无 "Head" 节点（FBX 内部网格名为小写 head），换装静默跳过 =
        // 源仓模型分支同构，黑影态整模黑化候对接批（P7 批 1 注记）
        private Material? _headMaterialNormal;
        private Material? _headMaterialFaceless;

        private StudentBehavior _behavior = StudentBehavior.Walk;
        private readonly List<MeshInstance3D> _renderers = new();
        private MeshInstance3D? _head;
        private Camera3D? _playerCamera;

        private int _pathIndex;
        private int _pathStep = 1;
        private float _pauseTimer;
        private bool _witnessReported;

        /// <summary>当前行为，供种群调度器与调试查看。</summary>
        public StudentBehavior Behavior => _behavior;
        public bool HasPath => _path != null && _path.Length > 1;

        /// <summary>
        /// 在场且行为正常（Walk 沿路径行走 / Idle 原地静立；非异常表现、非缺席）——
        /// 交互开启口径（NpcDialogueInteractable 消费）。原 `== Walk` 编码在命名 NPC
        /// 意外常驻 Walk 态时恰好成立，Idle 态引入后按类头注释意图改为显式白名单
        /// （「异常状态的学生不可交谈」，2026-11-18 P2 语义修复随改）。
        /// </summary>
        public bool IsPresentNormal => _behavior is StudentBehavior.Walk or StudentBehavior.Idle;

        /// <summary>
        /// 由场景搭建工具写入（程序化占位批不传头材质）。
        /// </summary>
        public void Setup(Godot.Vector3[] path, float walkSpeed, float runSpeed, float groundY,
            float wallFacingYaw, Material? headNormal, Material? headFaceless)
        {
            _path = path;
            _walkSpeed = walkSpeed;
            _runSpeed = runSpeed;
            _groundY = groundY;
            _wallFacingYaw = wallFacingYaw;
            _headMaterialNormal = headNormal;
            _headMaterialFaceless = headFaceless;

            // 单点/空路径 = 源仓「原地」语义直译：原地静立，不进 Walk（字段默认 Walk 仅
            // 服务多段路径的行走者——命名 NPC/门卫等站桩由此归 Idle；2026-11-18 P2 语义修复）
            if (_path == null || _path.Length <= 1)
                _behavior = StudentBehavior.Idle;
        }

        public override void _Ready()
        {
            CollectRenderers(this);
            // 建造侧绑定时可能尚未入树（Play 在树外只登记不推进）——入树后按当前行为态
            // 补播入场动画（Walk→walk 循环、待立 Idle→idle、缺席停播，与 UpdateAnimation
            // 同口径；BindAnimation 先于 Setup 时其入口选择拿的是字段默认 Walk，此处纠偏）
            if (_anim != null)
                UpdateAnimation();
        }

        private void CollectRenderers(Node node)
        {
            if (node is MeshInstance3D mesh)
            {
                _renderers.Add(mesh);
                if (mesh.Name == "Head")
                    _head = mesh;
            }
            foreach (var child in node.GetChildren())
            {
                if (child is Node n)
                    CollectRenderers(n);
            }
        }

        /// <summary>
        /// 疏离观感层三表现（GDD §6.1b 收敛版，P7 批 3b）：
        /// Ignore=视而不见（走照走，头部调暗"记不清表情"）；Pause=突然顿一下；
        /// Detour=回头走（远远避开）。全部为玩家观感层，走近 2.5m/询问即恢复如常——
        /// 与旧版重诡异行为（面壁/死循环/被注视消失，枚举保留供既有测试）区分。
        /// </summary>
        public enum DissonanceKind { None, Ignore, Pause, Detour }

        private DissonanceKind _dissonance = DissonanceKind.None;
        private Vector3 _dissonanceHeadPos = Vector3.Zero;
        private static readonly Color DullTint = new(0.42f, 0.40f, 0.38f);

        /// <summary>由种群调度器派发疏离表现；走近恢复由 _Process 自查。</summary>
        public void ApplyDissonance(DissonanceKind kind)
        {
            if (_dissonance == kind)
                return;

            if (_dissonance == DissonanceKind.Ignore)
                RestoreVisuals();
            if (_dissonance == DissonanceKind.Detour && kind == DissonanceKind.None)
                ReversePath(); // 回正路径

            _dissonance = kind;
            _pauseTimer = kind == DissonanceKind.Pause ? 2.5f : 0f;

            switch (kind)
            {
                case DissonanceKind.Ignore:
                    TintVisuals(DullTint);
                    break;
                case DissonanceKind.Detour:
                    ReversePath();
                    break;
            }
        }

        private void ReversePath()
        {
            for (int i = 0, j = _path.Length - 1; i < j; i++, j--)
                (_path[i], _path[j]) = (_path[j], _path[i]);
            _pathIndex = 0;
        }

        private readonly Dictionary<MeshInstance3D, Material?> _tintedOriginal = new();

        private void TintVisuals(Color tint)
        {
            foreach (MeshInstance3D mesh in _renderers)
            {
                Material? original = mesh.MaterialOverride;
                _tintedOriginal[mesh] = original; // 还原 = 恢复原材质（可能是有名共享缓存）

                // 共享缓存材质不可改（AUD-541 合批口径）——实例化一份再调暗
                var clone = original is StandardMaterial3D mat
                    ? (StandardMaterial3D)mat.Duplicate()
                    : new StandardMaterial3D { AlbedoColor = tint };
                clone.ResourceName = ""; // 调暗材质无名（审计共享材质判据不误伤）
                clone.AlbedoColor *= tint;
                mesh.MaterialOverride = clone;
            }
        }

        private void RestoreVisuals()
        {
            foreach (var (mesh, original) in _tintedOriginal)
                mesh.MaterialOverride = original;
            _tintedOriginal.Clear();
        }

        public void ApplyBehavior(StudentBehavior behavior)
        {
            if (_behavior == behavior)
                return;

            _behavior = behavior;
            _witnessReported = false;

            switch (behavior)
            {
                case StudentBehavior.Absent:
                    SetVisualsVisible(false);
                    break;
                case StudentBehavior.StandFacingWall:
                    SetVisualsVisible(true);
                    RotationDegrees = new Vector3(0f, _wallFacingYaw, 0f);
                    break;
                default:
                    SetVisualsVisible(true);
                    break;
            }

            // 面容模糊：异常状态下头部换成无特征的暗色，模拟看不清脸
            // （F-0009 后与臆想面目模糊共用一处判定，见 ApplyFaceMaterial）
            ApplyFaceMaterial();
            UpdateAnimation();
        }

        /// <summary>行为态 → FBX 动画切换（Walk/PanicRun 走行、其余在场态待立；缺席停播）。</summary>
        private void UpdateAnimation()
        {
            if (_anim == null)
                return;

            switch (_behavior)
            {
                case StudentBehavior.Walk:
                    if (_anim.HasAnimation(AnimWalk))
                    {
                        _anim.SpeedScale = 1f;
                        _anim.Play(AnimWalk);
                    }
                    break;
                case StudentBehavior.PanicRun:
                    if (_anim.HasAnimation(AnimWalk))
                    {
                        _anim.SpeedScale = _walkSpeed > 0f ? _runSpeed / _walkSpeed : 1f;
                        _anim.Play(AnimWalk);
                    }
                    break;
                case StudentBehavior.Absent:
                    _anim.Stop();
                    break;
                default:
                    if (_anim.HasAnimation(AnimIdle))
                    {
                        _anim.SpeedScale = 1f;
                        _anim.Play(AnimIdle);
                    }
                    break;
            }
        }

        /// <summary>面目模糊窗口（F-0009 臆想）：为真时无论行为正常与否都换无特征头。</summary>
        private bool _faceBlurred;

        // FBX 自带动画库（P7 批 1 补遗，2026-11-17 用户放行解扣：迁移计划 §3 预留
        // 「walk 动画遗留候 Godot 原生 FBX」）。Kenney Blocky FBX 自带 27 clips，
        // 走行态播 walk、其余在场态播 idle、缺席停播；缺 clip 静默跳过。
        private AnimationPlayer? _anim;
        private const string AnimWalk = "walk";
        private const string AnimIdle = "idle";

        /// <summary>由建造侧绑定 FBX 自带动画库（模型分支专用；降级分支为 null）。</summary>
        public void BindAnimation(AnimationPlayer? anim)
        {
            _anim = anim;
            if (anim == null)
                return;

            foreach (string clipName in new[] { AnimWalk, AnimIdle })
            {
                Animation? clip = anim.GetAnimation(clipName);
                if (clip != null)
                    clip.LoopMode = Animation.LoopModeEnum.Linear;
            }

            string? entry = _behavior == StudentBehavior.Walk ? AnimWalk : AnimIdle;
            if (anim.HasAnimation(entry))
                anim.Play(entry);
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<DelusionFaceBlurEvent>(OnFaceBlur);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<DelusionFaceBlurEvent>(OnFaceBlur);
            _pauseTimer = 0f;
        }

        private void OnFaceBlur(DelusionFaceBlurEvent e)
        {
            if (_faceBlurred == e.Blur)
                return;

            _faceBlurred = e.Blur;
            ApplyFaceMaterial();
        }

        /// <summary>
        /// 头材质 = 臆想模糊 ∪ 行为异常（图一异常表现四态：恐慌/面壁/死循环/被注视消失；
        /// 疏离/回避的无脸是群体异常，不归臆想管）。Walk/Idle/Absent 为正常在场——
        /// Idle 原地静立保有面容（命名 NPC 是交互对象，P2 语义修复 2026-11-18 由
        /// 「非 Walk 即无脸」窄编码改为显式异常白名单）。
        /// </summary>
        private void ApplyFaceMaterial()
        {
            if (_head == null)
                return;

            bool faceless = _faceBlurred ||
                            (_behavior is StudentBehavior.PanicRun or StudentBehavior.StandFacingWall
                             or StudentBehavior.FrozenLoop or StudentBehavior.VanishWhenWatched);
            Material? swapTo = faceless ? _headMaterialFaceless : _headMaterialNormal;
            if (swapTo != null)
                _head.MaterialOverride = swapTo;
        }

        public override void _Process(double delta)
        {
            float dt = (float)delta;
            GameManager? gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing)
                return;

            // 疏离观感走近恢复（GDD："走近/询问即恢复如常"）
            if (_dissonance != DissonanceKind.None)
            {
                Node3D? player = SpawnAnchors.ResolvePlayerTransform();
                if (player != null
                    && GlobalPosition.DistanceTo(player.GlobalPosition) < 2.5f)
                    ApplyDissonance(DissonanceKind.None);
            }

            switch (_behavior)
            {
                case StudentBehavior.Walk:
                    FollowPath(dt, _walkSpeed, loop: true, pause: false);
                    break;
                case StudentBehavior.PanicRun:
                    FollowPath(dt, _runSpeed, loop: true, pause: false);
                    ReportAnomalyOnce(1.5f);
                    break;
                case StudentBehavior.FrozenLoop:
                    FollowPath(dt, _walkSpeed * 0.6f, loop: false, pause: true);
                    ReportAnomalyOnce(2f);
                    break;
                case StudentBehavior.StandFacingWall:
                    ReportAnomalyOnce(1f);
                    break;
                case StudentBehavior.VanishWhenWatched:
                    UpdateVanishWhenWatched();
                    break;
                case StudentBehavior.Idle:
                    break; // 原地静立：不移动、不上报异常（待立动画由 UpdateAnimation 驱动）
                case StudentBehavior.Absent:
                    break;
            }
        }

        /// <summary>
        /// loop=true 走完整条路径后从头开始；loop=false 时在两端间来回并短暂停顿。
        /// </summary>
        private void FollowPath(float dt, float speed, bool loop, bool pause)
        {
            if (!HasPath)
                return;

            if ((pause || _dissonance == DissonanceKind.Pause) && _pauseTimer > 0f)
            {
                _pauseTimer -= dt;
                return;
            }

            Vector3 target = _path[_pathIndex];
            Vector3 flat = GlobalPosition;
            flat.Y = 0f;
            Vector3 flatTarget = target;
            flatTarget.Y = 0f;

            Vector3 delta = flatTarget - flat;

            if (delta.LengthSquared() < 0.12f)
            {
                AdvanceIndex(loop, pause);
                return;
            }

            Vector3 next = flat + delta.Normalized() * Mathf.Min(speed * dt, delta.Length());
            next.Y = _groundY;
            GlobalPosition = next;

            LookFlatTowards(delta, dt * 8f);
        }

        /// <summary>水平朝向平滑转（Unity LookRotation(horizontal)+Slerp 的等价，注记见类头）。</summary>
        private void LookFlatTowards(Vector3 horizontalDelta, float weight)
        {
            if (horizontalDelta.LengthSquared() <= 0.0001f)
                return;

            Vector3 dir = horizontalDelta.Normalized();
            Quaternion look = Basis.LookingAt(dir, Vector3.Up).GetRotationQuaternion();
            Quaternion current = GlobalTransform.Basis.GetRotationQuaternion();
            GlobalTransform = new Transform3D(new Basis(current.Slerp(look, weight)), GlobalPosition);
        }

        private void AdvanceIndex(bool loop, bool pause)
        {
            if (loop)
            {
                _pathIndex = (_pathIndex + 1) % _path.Length;
                return;
            }

            // 死循环：到端点后停下再折返
            if (pause)
                _pauseTimer = _freezePause;

            int next = _pathIndex + _pathStep;
            if (next < 0 || next >= _path.Length)
            {
                _pathStep = -_pathStep;
                next = Mathf.Clamp(_pathIndex + _pathStep, 0, _path.Length - 1);
            }
            _pathIndex = next;
        }

        /// <summary>
        /// 被注视即消失：经典的"余光里有、直视就没有"手法。
        /// </summary>
        private void UpdateVanishWhenWatched()
        {
            bool watched = IsWatchedByPlayer();

            if (watched)
            {
                SetVisualsVisible(false);
                return;
            }

            SetVisualsVisible(true);
            ReportAnomalyOnce(2.5f);
        }

        private bool IsWatchedByPlayer()
        {
            if (_playerCamera == null)
            {
                _playerCamera = FindDescendantCamera(FindPlayerRoot());
                if (_playerCamera == null)
                    return false;
            }

            Vector3 toNpc = GlobalPosition - _playerCamera.GlobalPosition;
            float distance = toNpc.Length();
            if (distance < 0.5f || distance > 30f)
                return false;

            float dot = (-_playerCamera.GlobalTransform.Basis.Z).Dot(toNpc / distance);

            // 视锥内且大致朝向：约 25 度容差
            return dot > 0.906f;
        }

        private static Node3D? FindPlayerRoot()
        {
            return SpawnAnchors.ResolvePlayerTransform();
        }

        private static Camera3D? FindDescendantCamera(Node3D? root)
        {
            if (root == null)
                return null;
            if (root is Camera3D cam)
                return cam;
            foreach (var child in root.GetChildren())
            {
                if (child is Node n && FindDescendantCamera(n as Node3D) is Camera3D found)
                    return found;
            }
            return null;
        }

        private void SetVisualsVisible(bool visible)
        {
            foreach (GeometryInstance3D renderer in _renderers)
            {
                renderer.Visible = visible;
            }
        }

        /// <summary>
        /// 目击异常只在首次计入，避免持续刷数值。
        /// </summary>
        private void ReportAnomalyOnce(float pressureAmount)
        {
            if (_witnessReported)
                return;

            if (GameManager.Instance == null || GameManager.Instance.Pressure == null)
                return;

            // 压抑值尚未到异常门槛时不计（此时也不会被派发异常行为，双保险）
            if (GameManager.Instance.Pressure.PressureValue < _anomalyPressureThreshold)
                return;

            if (!IsWatchedByPlayer())
                return;

            _witnessReported = true;
            GameManager.Instance.Pressure.AddPressure(pressureAmount, "目击学生异常");
            GameManager.Instance.Sanity?.Drain(pressureAmount * 1.2f, "目击学生异常");
        }
    }
}
