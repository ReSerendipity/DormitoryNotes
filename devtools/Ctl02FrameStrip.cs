using System.Collections.Generic;
using System.Threading.Tasks;
using DormitoryNotes.Core;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// CTL-02 验收取证：`--ctl02-frames`。在主路 (0,-30) 用 SelfTestDrive 真实驱动走/跑，
/// 自建一台取证相机分别拍正侧与正前各 12 帧，拼成 4×3 contact sheet。
/// 用独立相机而不是第三人称机位：机位在角色侧后方会被 PlayerAvatar 每帧按
/// 玩家朝向重写旋转，角色永远贴在画面角落，数不出支撑相。
/// </summary>
public partial class Ctl02FrameStrip : Node
{
    private const int Cols = 4;
    private const int Rows = 3;
    private const int Frames = Cols * Rows;
    private const float CellW = 391f;
    private const float CellH = 255f;

    public static bool IsRequested()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--ctl02-frames")
                return true;
        }
        return false;
    }

    public override void _Ready()
    {
        _ = Run();
    }

    private async Task Run()
    {
        var game = GetNodeOrNull<GameManager>("../GameManager");
        if (game == null)
        {
            game = new GameManager { Name = "StripGameManager" };
            AddChild(game);
        }
        var clock = GetNodeOrNull<TimeManager>("../TimeManager");
        if (clock == null)
        {
            clock = new TimeManager { Name = "StripClock" };
            AddChild(clock);
        }
        game.StartNewGame();
        if (GetNodeOrNull<World.DayNightLighting>("../DayNightLighting") == null)
            AddChild(new World.DayNightLighting { Name = "StripLighting" });
        if (GetNodeOrNull<World.EnvironmentManager>("../EnvironmentManager") == null)
            AddChild(new World.EnvironmentManager { Name = "StripEnvironment" });

        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        FirstPersonController player = GetNode<FirstPersonController>("../Player");
        PlayerAvatar? avatar = player.GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
        if (avatar == null)
        {
            GD.Print("CTL02_FRAMES avatar missing");
            GetTree().Quit(1);
            return;
        }

        var cam = new Camera3D { Name = "Ctl02StripCamera", Fov = 40f };
        AddChild(cam);
        cam.MakeCurrent();

        // 主路上有 22 名人群学生会横穿镜头（实测正侧机位被一名蓝校服挡满），
        // 步态取证只要主角一个人，临时候群 LOD 隐藏，不影响碰撞/玩法。
        if (GetTree().Root.FindChild("CrowdLod", true, false) is Node3D crowd)
            crowd.Visible = false;

        avatar.EnableThirdPerson(true);
        clock.ProcessMode = Node.ProcessModeEnum.Disabled;
        // 默认开局是夜里；步态取证要看得清腿，推到 10:00。
        clock.AdvanceMinutes(600 - clock.CurrentTime);

        await Strip(player, avatar, cam, "walk", sprint: false, sideView: true, "ctl02-walk-side.png");
        await Strip(player, avatar, cam, "walk", sprint: false, sideView: false, "ctl02-walk-front.png");
        await Strip(player, avatar, cam, "run", sprint: true, sideView: true, "ctl02-run-side.png");
        await Strip(player, avatar, cam, "run", sprint: true, sideView: false, "ctl02-run-front.png");

        player.SelfTestDrive = false;
        player.SelfTestMoveInput = Vector2.Zero;
        GD.Print("CTL02_FRAMES_PASS strips=4 frames=48");
        GetTree().Quit(0);
    }

    private async Task Strip(FirstPersonController player, PlayerAvatar avatar, Camera3D cam,
        string tag, bool sprint, bool sideView, string fileName)
    {
        // 每次换档回到同一站位（主路上，朝 -Z 走），四张图可比。
        player.ApplySave(new Vector3(0f, 0.85f, -26f), 0f);
        player.SelfTestSprint = sprint;
        player.SelfTestDrive = true;
        player.SelfTestMoveInput = new Vector2(0f, 1f);
        await ToSignal(GetTree().CreateTimer(0.30f), SceneTreeTimer.SignalName.Timeout);

        var shots = new List<Image>(Frames);
        Vector3 startPos = player.GlobalPosition;
        for (int i = 0; i < Frames; i++)
        {
            Vector3 basePos = player.GlobalPosition;
            // 机位相对角色固定：正侧 +X、正前 -Z，高 1.35m。
            // 不用 LookAt：相机 transform 在同一帧刚改过，LookAt 会读到上一帧的
            // 全局变换，角色被甩到画面角落（实测）。直接给 yaw/pitch 最稳。
            float yawDeg = sideView ? 90f : 180f;
            float pitchDeg = -Mathf.RadToDeg(Mathf.Atan2(1.35f, 3.10f));
            if (sideView)
                cam.GlobalPosition = basePos + new Vector3(3.10f, 1.35f, 0f);
            else
                cam.GlobalPosition = basePos + new Vector3(0f, 1.35f, -3.10f);
            cam.Rotation = new Vector3(Mathf.DegToRad(pitchDeg), Mathf.DegToRad(yawDeg), 0f);

            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            shots.Add(GetViewport().GetTexture().GetImage());
            await ToSignal(GetTree().CreateTimer(0.045f), SceneTreeTimer.SignalName.Timeout);
        }
        GD.Print($"CTL02_STRIP {tag} moved={startPos.DistanceTo(player.GlobalPosition):F2}m " +
                 $"cam={cam.GlobalPosition} player={player.GlobalPosition}");

        player.SelfTestDrive = false;
        player.SelfTestMoveInput = Vector2.Zero;

        int cw = (int)CellW;
        int ch = (int)CellH;
        var sheet = Image.CreateEmpty(cw * Cols, ch * Rows, false, Image.Format.Rgba8);
        for (int i = 0; i < shots.Count; i++)
        {
            Image frame = shots[i];
            frame.Convert(Image.Format.Rgba8);
            frame.Resize(cw, ch, Image.Interpolation.Bilinear);
            sheet.BlitRect(frame, new Rect2I(0, 0, cw, ch),
                new Vector2I((i % Cols) * cw, (i / Cols) * ch));
        }

        string path = ReportPaths.ShotFile(fileName);
        Error err = sheet.SavePng(path);
        GD.Print(err == Error.Ok
            ? $"CTL02_FRAMES_SAVED {path} size={sheet.GetWidth()}x{sheet.GetHeight()} {tag}"
            : $"CTL02_FRAMES_FAILED {fileName} {err}");
        await Settle();
    }

    private async Task Settle()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }
}
