using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Player
{
    /// <summary>
    /// 第一人称玩家控制器。处理移动、视角、奔跑、蹲下。
    ///
    /// Godot 迁移注记（P1b 第 8 批，CharacterController→CharacterBody3D）：
    /// ① 位移模型→速度模型：Unity `controller.Move(move*dt)` 按帧位移，
    ///   Godot `Velocity=…; MoveAndSlide()`（引擎按物理 delta 施加速度），位移语义等价；
    ///   isGrounded→IsOnFloor()（两者都是上一次移动后的着地状态，TryJump 用帧首值同源仓）。
    /// ② Update→_PhysicsProcess（MoveAndSlide 属物理帧 API；Unity 每渲染帧 Move 的帧率差异
    ///   属手感校准范围，P1b 口径不改数值）。
    /// ③ Unity Input.GetAxis 对键盘有引擎级平滑（Gravity/Sensitivity），Godot 物理键直读为
    ///   即时 -1/0/1——引擎差异注记，手感校准候 Play 批统一处理。
    /// ④ Unity 度制旋转（Quaternion.Euler/transform.Rotate）与 Godot 弧度制：
    ///   _xRotation 保持源仓度语义，仅在写相机/自身旋转时 DegToRad；
    ///   Unity transform.forward（+Z）与 Godot 前向（-Z）的跨手性换算：W 前进方向
    ///   = -Basis.Z（「按 W 往相机看的方向走」语义等价）。
    /// ⑤ GetKeyDown（C/Space 沿）→ 物理键读取 + 上帧状态对比；headless 自检走
    ///   SelfTest* 直驱属性（spike FirstPersonController 先例），沿注入消费后自清零。
    /// ⑥ 直改 transform.position→GlobalPosition（Player 为场景根级物体语义）。
    /// ⑦ 蹲下碰撞体：Unity CharacterController.height/center 直改 → CapsuleShape3D.Height +
    ///   CollisionShape3D.Position（center=(0,h/2,0) 等价）；胶囊半径取 Unity CharacterController
    ///   默认 0.5（源码未覆盖），由场景/自检配置；height 低于 2*radius 时两引擎同样钳到最小胶囊。
    /// ⑧ 源仓 _currentCameraLocalPos 只在 Awake 赋值从未读取（死字段），不迁。
    /// ⑨ 挂载约定（Unity 同物体多组件的节点树等价）：
    ///   PlayerController(CharacterBody3D 根) ⊃ CollisionShape3D / Camera3D /
    ///   PlayerStats / Flashlight / InteractionSystem。
    /// </summary>
    public partial class PlayerController : CharacterBody3D, ISaveTeleportTarget, IPlayerMovementState
    {
        [ExportGroup("移动")]
        [Export] private float _walkSpeed = 3f;
        [Export] private float _runSpeed = 6f;
        [Export] private float _crouchSpeed = 1.5f;
        [Export] private float _gravity = -9.81f;
        [Export] private float _rotationSpeed = 2f;

        [ExportGroup("视角")]
        [Export] private Camera3D? _playerCamera;
        [Export] private float _cameraHeight = 1.7f;
        [Export] private float _crouchHeight = 0.9f;
        [Export] private float _maxLookAngle = 85f;

        [ExportGroup("蹲下")]
        [Export] private float _crouchTransitionSpeed = 10f;

        [ExportGroup("跳跃")]
        [Export] private Key _jumpKey = Key.Space;
        /// <summary>跳跃能达到的最大高度（米），据此换算初速度。</summary>
        [Export] private float _jumpHeight = 1.1f;

        [ExportGroup("保底")]
        /// <summary>低于此高度判定为掉出世界，送回出生点。</summary>
        [Export] private float _voidYThreshold = -25f;

        // ── 自检直驱（headless 无真实输入，spike 先例）──
        public bool SelfTestDrive { get; set; }
        public Vector2 SelfTestMoveInput { get; set; }
        public bool SelfTestSprint { get; set; }
        public bool SelfTestJumpEdge { get; set; } // 消费后自清零（GetKeyDown 沿语义）
        public bool SelfTestCrouchEdge { get; set; }
        public Vector2 SelfTestLookDelta { get; set; } // 度（Unity 鼠标增量语义）

        private PlayerStats? _stats;
        private CollisionShape3D? _collisionShape;
        private CapsuleShape3D? _capsuleShape;
        private float _verticalVelocity;
        private float _jumpVelocity;
        private float _xRotation; // 度（源仓语义）
        private bool _isCrouching;
        private bool _isRunning;
        private bool _isAirborne;
        private float _currentHeight;
        private Vector3 _spawnPosition;
        private bool _restoredFromSave;
        private Vector2 _mouseDelta; // _UnhandledInput 累积，HandleLook 消费后清零
        private bool _jumpKeyWasPressed;
        private bool _crouchKeyWasPressed;

        public bool IsCrouching => _isCrouching;
        public bool IsRunning => _isRunning && !_isCrouching;
        public bool IsMoving => Velocity.LengthSquared() > 0.1f;
        public bool IsAirborne => _isAirborne;

        public override void _Ready()
        {
            _stats = FindDescendant<PlayerStats>(this);
            _collisionShape = FindDescendant<CollisionShape3D>(this);
            _capsuleShape = _collisionShape?.Shape as CapsuleShape3D;
            _playerCamera ??= FindDescendantCamera(this);
            _currentHeight = _cameraHeight;
            _spawnPosition = GlobalPosition;

            // v = sqrt(2*g*h)，_gravity 为负值故取绝对值（纯逻辑在 LocomotionRules，xUnit 直测）
            _jumpVelocity = LocomotionRules.JumpVelocityFor(_gravity, _jumpHeight);

            // 启动即 MainMenu：光标由主菜单接管；只有真正进入 Playing 才锁准星。
            // （MainMenuPanel/PausePanel 在状态切换时负责对应的光标恢复。headless 无光标，跳过。）
            if (DisplayServer.GetName() != "headless" &&
                GameManager.Instance != null &&
                GameFlowRules.PlayerInputEnabled(GameManager.Instance.CurrentState))
            {
                Input.MouseMode = Input.MouseModeEnum.Captured;
            }

            if (_restoredFromSave)
                return;

            // 新开局出生（F-0014 B 期）：未读档且床位锚点存在时，从床位起床——
            // 与开局时刻 05:30（DayStartTime）的「起床洗漱」语义对齐。
            // 读档不受影响：OnApplySave 已置位 _restoredFromSave，仍还原存档位置。
            if (SpawnAnchors.TryGet(SpawnAnchors.BedKey, out Node3D? bed) && bed != null)
            {
                ApplySave(bed.GlobalPosition, bed.RotationDegrees.Y);

                // 掉出世界的保底也随出生点走：不更新 _spawnPosition 的话，
                // 夜里在楼内穿模坠落会被瞬回楼前广场（_Ready 记的是场景摆放点）
                _spawnPosition = bed.GlobalPosition;
            }
        }

        public override void _EnterTree()
        {
            // TD-0003：登记玩家实时节点，供各系统经 SpawnAnchors 查询（避免全场景组遍历）
            SpawnAnchors.Register(SpawnAnchors.PlayerKey, this);

            EventBus.Subscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Subscribe<ApplySaveEvent>(OnApplySave);

            // 广播当前姿态：巡查员的发现距离要据此缩放，别让上一次的状态悬置
            EventBus.Publish(new PlayerPostureChangedEvent(_isCrouching));
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<CollectSaveEvent>(OnCollectSave);
            EventBus.Unsubscribe<ApplySaveEvent>(OnApplySave);

            SpawnAnchors.Unregister(SpawnAnchors.PlayerKey, this);

            // 本体失效时按站立上报，避免巡查员保留蹲下带来的隐蔽加成
            EventBus.Publish(new PlayerPostureChangedEvent(false));
        }

        // ──────────────────────────────────────────────
        // 存档（ADR-0004）
        // ──────────────────────────────────────────────

        private void OnCollectSave(CollectSaveEvent e)
        {
            if (e.Data == null)
                return;

            // Unity gameObject.scene.name → Godot 当前场景名；动态构造（自检）时可能为 null
            e.Data.CurrentScene = GetTree()?.CurrentScene?.Name.ToString();
            e.Data.PlayerPosition = SerializableVector3.FromVector3(GlobalPosition);
            e.Data.PlayerRotationY = RotationDegrees.Y;
            e.Data.HasPlayerPosition = true;
        }

        private void OnApplySave(ApplySaveEvent e)
        {
            _restoredFromSave = true;

            // 旧档缺 PlayerPosition 时保持当前位置（不传送到默认 (0,0,0)）
            if (e.Data != null && e.Data.HasPlayerPosition)
                ApplySave(e.Data.PlayerPosition.ToVector3(), e.Data.PlayerRotationY);
        }

        /// <summary>
        /// 读档用：把玩家放回存档位置与朝向。
        /// 禁用/恢复 CharacterController 的写法收敛在 Core/PlayerMover.Teleport
        /// （Godot 侧注记见 PlayerMover：CharacterBody3D 无旧碰撞缓存，直改位置即可）。
        /// </summary>
        public void ApplySave(Vector3 position, float rotationY)
        {
            // TD-0008 收敛：读档复位统一走 Core/PlayerMover.Teleport（朝向按要求置位）
            PlayerMover.Teleport(this, position, rotationY);

            _xRotation = 0f;
            _verticalVelocity = 0f;
            _isAirborne = false;
        }

        public override void _UnhandledInput(InputEvent e)
        {
            // 鼠标增量累积，_PhysicsProcess 的 HandleLook 消费（Unity Update 读 GetAxis 的帧内等价）
            if (e is InputEventMouseMotion mm && Input.MouseMode == Input.MouseModeEnum.Captured)
            {
                _mouseDelta += mm.Relative;
            }
            else if (e.IsActionPressed("ui_cancel"))
            {
                Input.MouseMode = Input.MouseModeEnum.Visible;
            }
        }

        public override void _PhysicsProcess(double delta)
        {
            float dt = (float)delta;

            if (GameManager.Instance == null ||
                !GameFlowRules.PlayerInputEnabled(GameManager.Instance.CurrentState))
                return;

            HandleLook();
            HandleMovement(dt);
            HandleCrouch(dt);
            HandleVoidSafety();
        }

        /// <summary>
        /// 掉出世界的保底处理：围墙与地面已封闭场景，
        /// 但若因碰撞穿透等异常坠落，仍应送回出生点而非永久卡死。
        /// </summary>
        private void HandleVoidSafety()
        {
            if (GlobalPosition.Y > _voidYThreshold)
                return;

            GlobalPosition = _spawnPosition;
            _verticalVelocity = 0f;
            _isAirborne = false;
        }

        private void HandleLook()
        {
            Vector2 look = SelfTestDrive ? SelfTestLookDelta : _mouseDelta;
            SelfTestLookDelta = Vector2.Zero;
            _mouseDelta = Vector2.Zero;

            float mouseX = look.X * _rotationSpeed; // 度（源仓 GetAxis*rotationSpeed 语义）
            float mouseY = look.Y * _rotationSpeed;

            _xRotation -= mouseY;
            _xRotation = Mathf.Clamp(_xRotation, -_maxLookAngle, _maxLookAngle);

            if (_playerCamera != null)
                _playerCamera.Rotation = new Vector3(Mathf.DegToRad(_xRotation), 0f, 0f);
            RotateY(Mathf.DegToRad(mouseX));
        }

        private void HandleMovement(float dt)
        {
            // 跳跃须在重力处理之前判定：此时 IsOnFloor 仍为 true，
            // 向上的速度不会被后续的落地归零逻辑覆盖
            TryJump(dt);

            float horizontal;
            float vertical;
            bool sprintHeld;
            if (SelfTestDrive)
            {
                horizontal = SelfTestMoveInput.X;
                vertical = SelfTestMoveInput.Y;
                sprintHeld = SelfTestSprint;
            }
            else
            {
                // Unity Input.GetAxis("Horizontal"/"Vertical")：D=+1/A=-1、W=+1/S=-1
                horizontal = (Input.IsPhysicalKeyPressed(Key.D) ? 1f : 0f)
                           - (Input.IsPhysicalKeyPressed(Key.A) ? 1f : 0f);
                vertical = (Input.IsPhysicalKeyPressed(Key.W) ? 1f : 0f)
                         - (Input.IsPhysicalKeyPressed(Key.S) ? 1f : 0f);
                sprintHeld = Input.IsPhysicalKeyPressed(Key.Shift);
            }

            // 力竭时无法奔跑，只能行走
            bool exhausted = _stats != null && _stats.IsExhausted;
            _isRunning = sprintHeld && !_isCrouching && !exhausted;

            float speed = LocomotionRules.SelectSpeed(
                _isCrouching, _isRunning, _walkSpeed, _runSpeed, _crouchSpeed);

            // Unity transform.right*h + transform.forward*v → Godot 右=Basis.X、前=-Basis.Z（跨手性注记④）
            Vector3 move = GlobalTransform.Basis.X * horizontal
                        - GlobalTransform.Basis.Z * vertical;
            move = move.Normalized() * speed;

            // 重力
            if (IsOnFloor() && _verticalVelocity < 0f)
                _verticalVelocity = -2f;
            _verticalVelocity += _gravity * dt;

            _isAirborne = !IsOnFloor();

            // Unity move.y=_verticalVelocity; controller.Move(move*dt)
            // → Godot 速度模型：水平速度 + 垂直速度交给 MoveAndSlide（注记①）
            Velocity = new Vector3(move.X, _verticalVelocity, move.Z);
            MoveAndSlide();
        }

        private void TryJump(float dt)
        {
            bool jumpPressed;
            if (SelfTestDrive)
            {
                jumpPressed = SelfTestJumpEdge;
                SelfTestJumpEdge = false;
            }
            else
            {
                bool pressed = Input.IsPhysicalKeyPressed(_jumpKey);
                jumpPressed = pressed && !_jumpKeyWasPressed;
                _jumpKeyWasPressed = pressed;
            }

            if (!jumpPressed)
                return;

            // 蹲下状态下不能跳（需先起身），力竭或体力不足也不能跳
            if (!IsOnFloor() || _isCrouching)
                return;

            if (_stats != null && !_stats.TryConsumeStamina(GameConstants.StaminaJumpCost))
                return;

            _verticalVelocity = _jumpVelocity;
        }

        private void HandleCrouch(float dt)
        {
            bool crouchPressed;
            if (SelfTestDrive)
            {
                crouchPressed = SelfTestCrouchEdge;
                SelfTestCrouchEdge = false;
            }
            else
            {
                bool pressed = Input.IsPhysicalKeyPressed(Key.C);
                crouchPressed = pressed && !_crouchKeyWasPressed;
                _crouchKeyWasPressed = pressed;
            }

            if (crouchPressed)
                SetCrouching(!_isCrouching);

            float targetHeight = _isCrouching ? _crouchHeight : _cameraHeight;
            // Unity Mathf.Lerp 的 factor 内部 clamp01；Godot Mathf.Lerp 不 clamp，显式补齐同语义
            float factor = Mathf.Clamp(_crouchTransitionSpeed * dt, 0f, 1f);
            _currentHeight = Mathf.Lerp(_currentHeight, targetHeight, factor);

            if (_playerCamera != null)
            {
                Vector3 pos = _playerCamera.Position;
                pos.Y = _currentHeight;
                _playerCamera.Position = pos;
            }

            // 调整碰撞体高度（Unity _controller.height/center 直改 → shape 资源 + shape 节点位置，注记⑦）
            float controllerHeight = _isCrouching ? _crouchHeight : 1.8f;
            if (_capsuleShape != null && _collisionShape != null)
            {
                _capsuleShape.Height = controllerHeight;
                _collisionShape.Position = new Vector3(0f, controllerHeight / 2f, 0f);
            }
        }

        /// <summary>
        /// 切换蹲下并广播姿态（F-0006 AC4：巡查员的发现距离据此缩短）。
        /// 走事件而不是让巡查员直接读 PlayerController，是为了让 NPC 程序集
        /// 无需引用 Player 程序集（与 ExternalStaminaDrainEvent 同一处理先例）。
        /// </summary>
        private void SetCrouching(bool crouching)
        {
            if (_isCrouching == crouching)
                return;

            _isCrouching = crouching;
            EventBus.Publish(new PlayerPostureChangedEvent(_isCrouching));
        }

        // ── 子树查找（Unity GetComponent/GetComponentInChildren 的节点树等价）──

        private static T? FindDescendant<T>(Node node) where T : class
        {
            if (node is T match)
                return match;
            foreach (var child in node.GetChildren())
            {
                if (child is Node n && FindDescendant<T>(n) is T found)
                    return found;
            }
            return null;
        }

        private static Camera3D? FindDescendantCamera(Node node)
        {
            if (node is Camera3D camera)
                return camera;
            foreach (var child in node.GetChildren())
            {
                if (child is Node n && FindDescendantCamera(n) is Camera3D found)
                    return found;
            }
            return null;
        }
    }
}
