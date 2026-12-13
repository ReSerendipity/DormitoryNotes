using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;
using DormitoryNotes.Player;

namespace DormitoryNotes.Spike;

/// <summary>
/// 第一人称控制器（CharacterBody3D）—— Unity 仓 PlayerController 的 spike 等价物。
/// 语义保留：WASD/鼠标转向/Shift 跑/Space 跳/重力/C 蹲；手感候选 P1b 正式校准（数值不改原则照旧）。
/// 第三轮 B1：运行时角色此前只有走/跑/跳，蹲伏只存在于未挂载的 PlayerController（P1b 迁移件）；
/// 此处按源仓 HandleCrouch 逐值补齐（1.5 速度 / 0.9 蹲高 / 过渡 10 / 视点下降 0.8）。
/// </summary>
public partial class FirstPersonController : CharacterBody3D, ISaveTeleportTarget, IPlayerMovementState
{
    [Export] public float WalkSpeed { get; set; } = 1.15f;
    [Export] public float SprintSpeed { get; set; } = 3.2f;
    // CTL-03（2026-12-13）：蹲速 1.5 高于走速 1.15，蹲行成了最快无声移动；降到 0.9。
    [Export] public float CrouchSpeed { get; set; } = 0.9f;
    [Export] public float JumpVelocity { get; set; } = 4.5f;
    [Export] public float MouseSensitivity { get; set; } = 0.0025f;
    // CTL-04：右摇杆视角速度（弧度/秒）；与鼠标灵敏度分开，避免手柄被 0.0025 量级压死。
    [Export] public float GamepadLookSpeed { get; set; } = 2.4f;
    // CTL-03：起步/急停不再瞬间到速；收快放慢。
    [Export] public float Acceleration { get; set; } = 12f;
    [Export] public float Deceleration { get; set; } = 18f;
    [Export] public float CoyoteTime { get; set; } = 0.12f;
    [Export] public float JumpBufferTime { get; set; } = 0.12f;
    [Export] public float CrouchShapeHeight { get; set; } = 0.9f;
    [Export] public float CrouchEyeDrop { get; set; } = 0.8f;
    [Export] public float CrouchTransitionSpeed { get; set; } = 10f;

    /// <summary>低于此高度判定掉出世界，送回最后一次站稳的位置。</summary>
    [Export] public float VoidYThreshold { get; set; } = -20f;

    /// <summary>自检直驱入口：置 SelfTestDrive=true 时覆盖键盘输入。</summary>
    public Vector2 SelfTestMoveInput { get; set; }
    /// <summary>自检直驱：注入鼠标增量（像素），_PhysicsProcess 消费后清零（与移动沿同款语义）。</summary>
    public Vector2 SelfTestLookDelta { get; set; }
    public bool SelfTestDrive { get; set; }
    /// <summary>蹲伏沿（等价 keydown 单次触发；由 _PhysicsProcess 消费后清零）。</summary>
    public bool SelfTestCrouchEdge { get; set; }

    public bool IsCrouching { get; private set; }
    public bool IsRunning { get; private set; }
    public bool IsMoving => new Vector2(Velocity.X, Velocity.Z).LengthSquared() > 0.1f;

    private PlayerStats? _stats;

    /// <summary>
    /// 坐下等「锁移动」状态（WO-09c 长凳交互经 SetSeated 写入）：物理位移整段冻结
    /// （位置由交互件摆好），但视角仍可环顾。默认 false，正常玩法零影响。
    /// </summary>
    public bool MovementLocked { get; set; }

    /// <summary>坐姿标志：只影响视高（坐到骨盆高度）与物理冻结。</summary>
    public bool Seated { get; private set; }

    /// <summary>
    /// 坐姿视高下沉的默认档（长凳）：sit_bench 头骨 1.098 vs 站立 1.422（rig 原点口径），
    /// 眼在头骨上方 0.03，所以第一人称视点也要跟着下来，否则坐在凳上却是站着的高度。
    /// 坐地版更矮，由交互件按 clip 传值（见 SetSeated 的 eyeDrop）。
    /// </summary>
    private const float SeatedEyeDrop = 0.324f;

    /// <summary>当前坐姿的下沉量；起身后无所谓，坐下时由 SetSeated 写入。</summary>
    private float _seatedEyeDrop = SeatedEyeDrop;

    /// <summary>坐下前强制起身：蹲着坐下会叠成两截姿势（程序化蹲 + clip 蹲）。</summary>
    public void ForceStand()
    {
        SetCrouching(false);
    }

    /// <summary>
    /// 坐下/起身的状态切换。坐姿必须**摘掉胶囊碰撞**：落点让骨盆压在座面中心
    /// （髋 0.52 vs 座面 0.45），站立胶囊（半径 0.35、脚底 0）与长凳实体盒必然穿插，
    /// 物理会把人整体顶到座面上（实测胶囊中心被抬到 1.30，比坐姿高 0.45）。
    /// 冻结位置靠 _PhysicsProcess 在 MovementLocked 时提前返回；起身先移回站位再恢复碰撞。
    /// </summary>
    public void SetSeated(bool seated, float eyeDrop = SeatedEyeDrop)
    {
        Seated = seated;
        MovementLocked = seated;
        _seatedEyeDrop = eyeDrop;
        Velocity = Vector3.Zero;
        if (_collisionShape != null)
        {
            _collisionShape.Disabled = seated;
        }
    }

    /// <summary>移动端触屏输入：由 MobileControls 写入；桌面端保持零值。</summary>
    public Vector2 MobileMoveInput { get; set; }
    public bool MobileSprintHeld { get; set; }
    /// <summary>移动端跳跃沿，_PhysicsProcess 消费后清零。</summary>
    public bool MobileJumpEdge { get; set; }
    /// <summary>取证/自检用跳跃沿；与移动端沿同义，消费后清零。</summary>
    public bool SelfTestJumpEdge { get; set; }
    /// <summary>自检驱动时是否按冲刺处理；默认 true，走姿取证可关。</summary>
    public bool SelfTestSprint { get; set; } = true;

    private bool _mobileInput;
    private bool _thirdPerson;

    private float _yaw;
    private float _pitch;
    private Camera3D _camera = null!;
    private CollisionShape3D? _collisionShape;
    private CapsuleShape3D? _capsuleShape;
    private float _standCapsuleHeight;
    private float _standShapeY;
    private float _standCameraY;
    private float _currentCameraY;
    private bool _jumpWasPressed;
    private float _coyoteTimer;
    private float _jumpBufferTimer;
    // M7AM：第三人称机位的固定俯仰偏移；移动端/第一人称归零。
    private float _cameraPitchOffset;

    // 最后一次脚踩实地的位置（掉出地图时回退）。只在 IsOnFloor 时更新，
    // 不写坐姿/空中位置，避免把半空落点记成安全点。
    private Vector3 _lastSafePosition;
    private float _lastVoidRescueAt = -100f;

    public void SetCameraPitchOffset(float offset)
    {
        _cameraPitchOffset = offset;
    }

    public override void _Ready()
    {
        InputActions.EnsureRegistered();
        _mobileInput = DisplayServer.GetName() == "android" || OS.HasFeature("mobile");
        _camera = GetNode<Camera3D>("Camera3D");
        _stats = GetNodeOrNull<PlayerStats>("PlayerStats");
        _yaw = Rotation.Y;
        _standCameraY = _camera.Position.Y;
        _currentCameraY = _standCameraY;
        _lastSafePosition = GlobalPosition;

        foreach (Node child in GetChildren())
        {
            if (child is CollisionShape3D shape)
            {
                _collisionShape = shape;
                _capsuleShape = shape.Shape as CapsuleShape3D;
                _standShapeY = shape.Position.Y;
                if (_capsuleShape != null)
                    _standCapsuleHeight = _capsuleShape.Height;
                break;
            }
        }

        // 区体识别链（第 4 条修复）：源仓 AreaVolume 用 CompareTag("Player") 认人；
        // Godot 侧改为组 "Player" + SpawnAnchors.PlayerKey 登记——
        // AreaVolume/DormitoryZone/LakeZone/AreaRegistry/SaveSystem 都从这里取玩家。
        AddToGroup("Player");
        SpawnAnchors.Register(SpawnAnchors.PlayerKey, this);
        // 源仓 PlayerController._EnterTree 同步广播当前姿态（巡查员的发现距离据此缩放）
        EventBus.Publish(new PlayerPostureChangedEvent(IsCrouching));
        if (DisplayServer.GetName() != "headless")
        {
            // 移动端只隐藏光标、不请求系统指针捕获；触控由 MobileControls 的
            // ScreenTouch/ScreenDrag 处理，桌面端仍保持 Captured。
            Input.MouseMode = _mobileInput
                ? Input.MouseModeEnum.Hidden
                : Input.MouseModeEnum.Captured;
        }

        if (_mobileInput)
            CallDeferred(nameof(ApplyMobileDefaultView));
        else if (DisplayServer.GetName() != "headless")
            // WO-01：PC 默认越肩第三人称，与参考图构图一致；V 键可切回第一人称。
            CallDeferred(nameof(ApplyDesktopDefaultView));
    }

    /// <summary>PC 默认视角：越肩第三人称（第一人称仍可用 V 键切回）。</summary>
    private void ApplyDesktopDefaultView()
    {
        SetThirdPerson(true);
    }

    public override void _EnterTree()
    {
        // 交付前验收缺陷 1：运行时角色是 spike 的 FirstPersonController（未挂 P1b 的
        // PlayerController），此前存档事件无人填写 PlayerPosition，读档自然回不到存档点。
        // 此处按 PlayerController 同一口径补齐 Collect/ApplySave 订阅。
        EventBus.Subscribe<CollectSaveEvent>(OnCollectSave);
        EventBus.Subscribe<ApplySaveEvent>(OnApplySave);
    }

    public override void _ExitTree()
    {
        EventBus.Unsubscribe<CollectSaveEvent>(OnCollectSave);
        EventBus.Unsubscribe<ApplySaveEvent>(OnApplySave);

        SpawnAnchors.Unregister(SpawnAnchors.PlayerKey, this);
        EventBus.Publish(new PlayerPostureChangedEvent(false));
    }

    private void OnCollectSave(CollectSaveEvent e)
    {
        if (e.Data == null)
            return;

        // 与 PlayerController.OnCollectSave 同口径（ADR-0004）
        e.Data.CurrentScene = GetTree()?.CurrentScene?.Name.ToString();
        e.Data.PlayerPosition = SerializableVector3.FromVector3(GlobalPosition);
        e.Data.PlayerRotationY = RotationDegrees.Y;
        e.Data.HasPlayerPosition = true;
    }

    private void OnApplySave(ApplySaveEvent e)
    {
        // 旧档缺 PlayerPosition 时保持当前位置（不传送到默认 (0,0,0)）
        if (e.Data != null && e.Data.HasPlayerPosition)
            ApplySave(e.Data.PlayerPosition.ToVector3(), e.Data.PlayerRotationY);
    }

    /// <summary>
    /// 读档/睡醒复位：位置与朝向走 PlayerMover.Teleport（与 PlayerController.ApplySave 同源），
    /// 并把内部视角状态同步到目标朝向，避免下一次鼠标移动把视角拽回旧值。
    /// </summary>
    public void ApplySave(Vector3 position, float rotationY)
    {
        // 旧档/坏档可能把坠落中的坐标写进存档（y 已经在虚空里）：
        // 这种点不能当读档落点，退回最后一次站稳的位置。
        if (position.Y <= VoidYThreshold)
            position = SafeRescuePoint();

        PlayerMover.Teleport(this, position, rotationY);
        _yaw = Mathf.DegToRad(rotationY);
        _pitch = 0f;
        _camera.Rotation = new Vector3(_cameraPitchOffset, 0f, 0f);
        Velocity = Vector3.Zero;
    }

    /// <summary>
    /// WO-00 探针专用：直接改 body 位置，绕过 PlayerMover.Teleport 的碰撞路径。
    /// 室内机位从立面瞬移进房间时，Teleport 会被墙挡住，导致相机停在上一机位。
    /// </summary>
    public void ProbeTeleport(Vector3 position, float rotationY)
    {
        GlobalPosition = position;
        _yaw = Mathf.DegToRad(rotationY);
        _pitch = 0f;
        Rotation = new Vector3(0f, _yaw, 0f);
        _camera.Rotation = new Vector3(_cameraPitchOffset, 0f, 0f);
        Velocity = Vector3.Zero;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        bool playing = GameManager.Instance != null &&
                       GameManager.Instance.CurrentState == GameState.Playing;
        if (!playing)
            return;

        if (e is InputEventMouseMotion mm && !_mobileInput && Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            float sens = MouseSensitivity * ViewSettings.SensitivityScale;
            float invert = ViewSettings.InvertY ? -1f : 1f;
            AddLookRadians(-mm.Relative.X * sens, -mm.Relative.Y * sens * invert);
        }
        else if (e is InputEventKey key && key.Pressed && !key.Echo
                 && e.IsActionPressed(InputActions.ToggleView))
        {
            // WO-01：PC 第一/第三人称切换（移动端走屏幕按钮，不抢 V）。
            if (!_mobileInput)
                SetThirdPerson(!_thirdPerson);
        }
        else if (!MovementLocked && e is InputEventKey crouchKey && crouchKey.Pressed && !crouchKey.Echo
                 && e.IsActionPressed(InputActions.Crouch))
        {
            // 源仓 Input.GetKeyDown(KeyCode.C)：按沿切换（键盘/真实注入都走事件，不轮询）
            SetCrouching(!IsCrouching);
        }
        // Esc/光标解锁归暂停状态机（PausePanel）：本类不再直接改 MouseMode，
        // 否则会出现「状态仍 Playing 但指针已解锁」的半态（源仓光标由状态驱动）。
    }

    /// <summary>移动端右半屏拖动视角；与鼠标增量同一条 yaw/pitch 路径。</summary>
    public void AddMobileLook(Vector2 relative)
    {
        float sens = MouseSensitivity * ViewSettings.SensitivityScale;
        float invert = ViewSettings.InvertY ? -1f : 1f;
        AddLookRadians(-relative.X * sens, -relative.Y * sens * invert);
    }

    /// <summary>CTL-04：手柄右摇杆持续视角（_Process 轮询，桌面端）。</summary>
    public override void _Process(double delta)
    {
        if (_mobileInput || MovementLocked)
            return;

        var gm = GameManager.Instance;
        if (gm == null || gm.CurrentState != GameState.Playing)
            return;

        float x = Input.GetAxis(InputActions.LookLeft, InputActions.LookRight);
        float y = Input.GetAxis(InputActions.LookUp, InputActions.LookDown);
        if (x * x + y * y < 0.01f)
            return;

        float dt = (float)delta;
        float invert = ViewSettings.InvertY ? -1f : 1f;
        AddLookRadians(-x * GamepadLookSpeed * dt,
            -y * GamepadLookSpeed * dt * invert);
    }

    /// <summary>鼠标/触屏/手柄共用的视角增量入口（弧度）。</summary>
    private void AddLookRadians(float yawDelta, float pitchDelta)
    {
        _yaw += yawDelta;
        _pitch = Mathf.Clamp(_pitch + pitchDelta, -1.4f, 1.4f);
        Rotation = new Vector3(0, _yaw, 0);
        _camera.Rotation = new Vector3(_pitch + _cameraPitchOffset, 0, 0);
    }

    /// <summary>设置面板改完灵敏度/FOV/反转后调用；第一人称立即换 FOV，第三人称保持构图。</summary>
    public void ApplyViewSettings()
    {
        if (!_thirdPerson)
            _camera.Fov = ViewSettings.FirstPersonFov;
    }

    public void ToggleCrouchMobile()
    {
        SetCrouching(!IsCrouching);
    }

    /// <summary>移动端默认进入第三人称：与参考构图一致，也避免新开局被误认为“角色不见了”。</summary>
    private void ApplyMobileDefaultView()
    {
        PlayerAvatar? avatar = GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
        if (avatar == null)
            return;
        _thirdPerson = true;
        avatar.SetMobileThirdPerson(true);
    }

    /// <summary>移动端视角切换：点「视」在第一人称与第三人称越肩之间切换。</summary>
    public void ToggleMobileThirdPerson()
    {
        PlayerAvatar? avatar = GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
        if (avatar == null)
            return;
        _thirdPerson = !avatar.ThirdPerson;
        // 移动端单独一套 60°/4m 机位；不再沿用参考图的 34° 贴背长焦。
        avatar.SetMobileThirdPerson(_thirdPerson);
    }

    public bool ThirdPerson => _thirdPerson;

    /// <summary>
    /// WO-01：统一的视角切换入口。桌面走参考图同款 34° 越肩，移动端走 60°/4m；
    /// 切回第一人称时把相机位置复位到站立视高（不能沿用越肩的 1.72m 偏移）。
    /// </summary>
    public void SetThirdPerson(bool on)
    {
        PlayerAvatar? avatar = GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
        if (avatar == null)
            return;
        _thirdPerson = on;
        if (_mobileInput)
        {
            avatar.SetMobileThirdPerson(on);
        }
        else
        {
            avatar.EnableThirdPerson(on);
            if (!on)
                ResetFirstPersonCamera();
        }
    }

    /// <summary>第一人称相机复位：站立视高 + 零俯仰 + 68° 视野。</summary>
    public void ResetFirstPersonCamera()
    {
        _camera.Position = new Vector3(0f, _standCameraY, 0f);
        _camera.Rotation = Vector3.Zero;
        _camera.Fov = ViewSettings.FirstPersonFov;
    }

    /// <summary>自检走点用：把朝向直接对准 dir（绕过鼠标，等价鼠标转向的语义终态）。</summary>
    public void LookTowards(Vector3 dir)
    {
        _yaw = Mathf.Atan2(-dir.X, -dir.Z);
        Rotation = new Vector3(0, _yaw, 0);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;

        if (!SelfTestDrive && (GameManager.Instance == null ||
            GameManager.Instance.CurrentState != GameState.Playing))
        {
            Velocity = Vector3.Zero;
            IsRunning = false;
            _jumpWasPressed = Input.IsActionPressed(InputActions.Jump);
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
            return;
        }

        HandleCrouch(dt);

        // 自检视角注入：与鼠标走同一条 AddMobileLook 路径，测的是真实 yaw/pitch 语义。
        if (SelfTestDrive && SelfTestLookDelta != Vector2.Zero)
        {
            AddMobileLook(SelfTestLookDelta);
            SelfTestLookDelta = Vector2.Zero;
        }

        if (MovementLocked)
        {
            // 坐姿：位置由交互件摆好并冻结（胶囊碰撞已摘除），不能再跑重力/移动，
            // 否则没有碰撞的身体会直接落穿地面。视角仍由 HandleCrouch 负责下沉。
            Velocity = Vector3.Zero;
            _jumpWasPressed = Input.IsActionPressed(InputActions.Jump);
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
            return;
        }

        Vector2 input;
        bool sprint;
        bool jump;
        if (SelfTestDrive)
        {
            input = SelfTestMoveInput;
            sprint = SelfTestSprint; // 自检走点用跑速压缩 headless 帧数
            jump = false;
        }
        else if (_mobileInput)
        {
            input = MobileMoveInput;
            sprint = MobileSprintHeld;
            bool spaceHeld = Input.IsActionPressed(InputActions.Jump);
            jump = MobileJumpEdge || (spaceHeld && !_jumpWasPressed);
            _jumpWasPressed = spaceHeld;
            MobileJumpEdge = false;
        }
        else
        {
            input = new Vector2(
                Input.GetAxis(InputActions.MoveLeft, InputActions.MoveRight),
                Input.GetAxis(InputActions.MoveBack, InputActions.MoveForward));
            sprint = Input.IsActionPressed(InputActions.Sprint);
            bool spaceHeld = Input.IsActionPressed(InputActions.Jump);
            jump = spaceHeld && !_jumpWasPressed;
            _jumpWasPressed = spaceHeld;
        }

        if (input.LengthSquared() > 1f)
        {
            input = input.Normalized();
        }
        if (SelfTestJumpEdge)
        {
            jump = true;
            SelfTestJumpEdge = false;
        }

        bool movingInput = input.LengthSquared() > 0.0001f;
        Vector3 dir = Transform.Basis * new Vector3(input.X, 0, -input.Y);

        // 源仓 GetCurrentSpeed：蹲下优先（蹲时不跑）；力竭时只能步行。
        sprint = sprint && !IsCrouching && (_stats == null || !_stats.IsExhausted) && movingInput;
        IsRunning = sprint;
        float speed = LocomotionRules.SelectSpeed(
            IsCrouching, sprint, WalkSpeed, SprintSpeed, CrouchSpeed);
        Vector3 v = Velocity;

        // CTL-03：生产路径按加速度收敛；SelfTestDrive 保留“一帧到速”的旧夹具语义，
        // 否则 P1b 的速度档断言会被加速时间污染（测的是速度选择，不是手感）。
        if (SelfTestDrive)
        {
            v.X = dir.X * speed;
            v.Z = dir.Z * speed;
        }
        else
        {
            float accel = movingInput ? Acceleration : Deceleration;
            v.X = LocomotionRules.MoveTowards(v.X, dir.X * speed, accel, dt);
            v.Z = LocomotionRules.MoveTowards(v.Z, dir.Z * speed, accel, dt);
        }

        // CTL-03：coyote + 跳跃缓冲。按下沿只写缓冲；着地时刷新 coyote。
        _jumpBufferTimer = jump
            ? JumpBufferTime
            : Mathf.Max(0f, _jumpBufferTimer - dt);
        _coyoteTimer = IsOnFloor()
            ? CoyoteTime
            : Mathf.Max(0f, _coyoteTimer - dt);

        if (IsOnFloor())
        {
            // 源仓跳跃前置：着地且未蹲下；缓冲/coyote 都有效才起跳。
            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f && !IsCrouching
                && (_stats == null || _stats.TryConsumeStamina(GameConstants.StaminaJumpCost)))
            {
                v.Y = JumpVelocity;
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
            }
        }
        else
        {
            v.Y -= 9.8f * dt;
        }

        Velocity = v;
        MoveAndSlide();

        // 掉出世界保底：Ground_Collider 只覆盖 x∈[-60,60]、z∈[-135,35]，
        // 校门外的路肩/地图边缘没有碰撞，一脚踩空就会无限下坠。这里每帧兜底。
        if (GlobalPosition.Y <= VoidYThreshold)
        {
            RescueFromVoid();
            return;
        }

        if (IsOnFloor() && !MovementLocked)
            _lastSafePosition = GlobalPosition;
    }

    /// <summary>可回退的安全点：最后站稳点 → 床位 → 南门出生点。</summary>
    private Vector3 SafeRescuePoint()
    {
        if (_lastSafePosition.Y > VoidYThreshold + 1f)
            return _lastSafePosition;

        if (SpawnAnchors.TryGet(SpawnAnchors.BedKey, out Node3D? bed) && bed != null
            && bed.GlobalPosition.Y > VoidYThreshold + 1f)
        {
            return bed.GlobalPosition;
        }

        return new Vector3(0f, 1.0f, 4f);
    }

    /// <summary>
    /// 掉到 VoidYThreshold 以下时送回安全点。用 PlayerMover.Teleport 而不是直改
    /// GlobalPosition，保证 CharacterBody3D 的碰撞查询/速度一起复位。
    /// </summary>
    private void RescueFromVoid()
    {
        float now = Time.GetTicksMsec() / 1000f;
        Vector3 target = SafeRescuePoint();

        PlayerMover.Teleport(this, target, RotationDegrees.Y);
        Velocity = Vector3.Zero;
        _lastSafePosition = target;

        // 下坠中每帧都会触发，加 1.5s 冷却，避免刷屏与反复传送。
        if (now - _lastVoidRescueAt >= 1.5f)
        {
            _lastVoidRescueAt = now;
            EventBus.Publish(new NoticeEvent("你掉出了地图，已送回安全位置。"));
            GD.Print($"[VoidRescue] from below {VoidYThreshold:F0}m -> {target}");
        }
    }

    /// <summary>
    /// 蹲伏（源仓 PlayerController.HandleCrouch 逐值直译）：C 键沿切换 →
    /// 视点按 crouchTransitionSpeed lerp、碰撞胶囊高度 1.7↔0.9。
    /// spike 的 CharacterBody3D 原点在胶囊中心（源仓在脚底），故 shape 节点
    /// 随高度变化下移 (h-stdH)/2，保持脚底贴地。
    /// </summary>
    private void HandleCrouch(float dt)
    {
        if (MovementLocked)
        {
            // 坐着不能蹲。仍要跑完下面的高度 lerp，让起身后的胶囊/视点回落到位；
            // 顺手把 C 的按键沿吃掉，避免起身那一帧被残留状态触发。
            SelfTestCrouchEdge = false;
        }
        else if (SelfTestDrive)
        {
            if (SelfTestCrouchEdge)
            {
                SelfTestCrouchEdge = false;
                SetCrouching(!IsCrouching);
            }
        }

        float targetCameraY = Seated
            ? _standCameraY - _seatedEyeDrop
            : (IsCrouching ? _standCameraY - CrouchEyeDrop : _standCameraY);
        float factor = Mathf.Clamp(CrouchTransitionSpeed * dt, 0f, 1f);
        _currentCameraY = Mathf.Lerp(_currentCameraY, targetCameraY, factor);
        if (!_thirdPerson)
        {
            Vector3 cameraPosition = _camera.Position;
            cameraPosition.Y = _currentCameraY;
            _camera.Position = cameraPosition;
        }

        if (_capsuleShape != null && _collisionShape != null)
        {
            float height = IsCrouching ? CrouchShapeHeight : _standCapsuleHeight;
            _capsuleShape.Height = height;
            Vector3 shapePosition = _collisionShape.Position;
            shapePosition.Y = _standShapeY + (height - _standCapsuleHeight) / 2f;
            _collisionShape.Position = shapePosition;
        }
    }

    private void SetCrouching(bool crouching)
    {
        if (IsCrouching == crouching)
            return;
        IsCrouching = crouching;
        // 源仓 SetCrouching：巡查员发现距离据此缩放
        EventBus.Publish(new PlayerPostureChangedEvent(IsCrouching));
    }
}

