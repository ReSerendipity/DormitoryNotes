using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.Spike;

/// <summary>
/// 第一人称控制器（CharacterBody3D）—— Unity 仓 PlayerController 的 spike 等价物。
/// 语义保留：WASD/鼠标转向/Shift 跑/Space 跳/重力；手感候选 P1b 正式校准（数值不改原则照旧）。
/// </summary>
public partial class FirstPersonController : CharacterBody3D
{
    [Export] public float WalkSpeed { get; set; } = 4.0f;
    [Export] public float SprintSpeed { get; set; } = 6.5f;
    [Export] public float JumpVelocity { get; set; } = 4.5f;
    [Export] public float MouseSensitivity { get; set; } = 0.0025f;

    /// <summary>自检直驱入口：置 SelfTestDrive=true 时覆盖键盘输入。</summary>
    public Vector2 SelfTestMoveInput { get; set; }
    public bool SelfTestDrive { get; set; }

    private float _yaw;
    private float _pitch;
    private Camera3D _camera = null!;

    public override void _Ready()
    {
        _camera = GetNode<Camera3D>("Camera3D");
        _yaw = Rotation.Y;
        // 区体识别链（第 4 条修复）：源仓 AreaVolume 用 CompareTag("Player") 认人；
        // Godot 侧改为组 "Player" + SpawnAnchors.PlayerKey 登记——
        // AreaVolume/DormitoryZone/LakeZone/AreaRegistry/SaveSystem 都从这里取玩家。
        AddToGroup("Player");
        SpawnAnchors.Register(SpawnAnchors.PlayerKey, this);
        if (DisplayServer.GetName() != "headless")
        {
            Input.MouseMode = Input.MouseModeEnum.Captured;
        }
    }

    public override void _ExitTree()
    {
        SpawnAnchors.Unregister(SpawnAnchors.PlayerKey, this);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseMotion mm && Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            _yaw -= mm.Relative.X * MouseSensitivity;
            _pitch = Mathf.Clamp(_pitch - mm.Relative.Y * MouseSensitivity, -1.4f, 1.4f);
            Rotation = new Vector3(0, _yaw, 0);
            _camera.Rotation = new Vector3(_pitch, 0, 0);
        }
        // Esc/光标解锁归暂停状态机（PausePanel）：本类不再直接改 MouseMode，
        // 否则会出现「状态仍 Playing 但指针已解锁」的半态（源仓光标由状态驱动）。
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

        Vector2 input;
        bool sprint;
        bool jump;
        if (SelfTestDrive)
        {
            input = SelfTestMoveInput;
            sprint = true; // 自检走点用跑速压缩 headless 帧数
            jump = false;
        }
        else
        {
            input = new Vector2(
                (Input.IsPhysicalKeyPressed(Key.D) ? 1f : 0f) - (Input.IsPhysicalKeyPressed(Key.A) ? 1f : 0f),
                (Input.IsPhysicalKeyPressed(Key.W) ? 1f : 0f) - (Input.IsPhysicalKeyPressed(Key.S) ? 1f : 0f));
            sprint = Input.IsPhysicalKeyPressed(Key.Shift);
            jump = Input.IsPhysicalKeyPressed(Key.Space);
        }

        if (input.LengthSquared() > 1f)
        {
            input = input.Normalized();
        }
        Vector3 dir = Transform.Basis * new Vector3(input.X, 0, -input.Y);

        float speed = sprint ? SprintSpeed : WalkSpeed;
        Vector3 v = Velocity;
        v.X = dir.X * speed;
        v.Z = dir.Z * speed;

        if (IsOnFloor())
        {
            if (jump)
            {
                v.Y = JumpVelocity;
            }
        }
        else
        {
            v.Y -= 9.8f * dt;
        }

        Velocity = v;
        MoveAndSlide();
    }
}
