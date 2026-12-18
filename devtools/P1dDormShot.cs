using System.Threading.Tasks;
using DormitoryNotes.Core;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// S06 宿舍 203 集成取证四机位（2026-11-28）：
/// G1 门内向北看整间 / G2 床侧向西 / G3 桌侧向东 / G4 21:00 东南角总览。
/// 触发：`godot --path . -- --p1d-dorm`（同 --p1g-shot 门控；默认路径零变化，不推进玩法状态）。
/// 只移动玩家与相机、推进时钟，不改场景内容。
/// </summary>
public partial class P1dDormShot : Node
{
    public static bool IsRequested()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--p1d-dorm")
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
        var game = new GameManager { Name = "P1dShotGameManager" };
        var clock = new TimeManager { Name = "P1dShotClock" };
        AddChild(game);
        AddChild(clock);
        game.StartNewGame();

        var lighting = new World.DayNightLighting { Name = "P1dShotLighting" };
        var environment = new World.EnvironmentManager { Name = "P1dShotEnvironment" };
        AddChild(lighting);
        AddChild(environment);

        FirstPersonController player = GetNode<FirstPersonController>("../Player");
        Camera3D playerCam = player.GetNode<Camera3D>("Camera3D");

        // 203 内空：x∈[20.55,25.85]、z∈[-88.10,-84.70]、地面 y=3.00
        // G1：09:00 门内（门在 x=23.20 / z=-84.70 南墙），向北看整间
        await Shoot(clock, player, playerCam, 540, new Vector3(23.20f, 3.85f, -85.10f), 0f, 0.02f,
            "p1d-g1-door-0900.png");

        // G2：09:02 床侧，向西看床/床头柜/西墙
        await Shoot(clock, player, playerCam, 542, new Vector3(22.70f, 3.85f, -86.30f), 90f, -0.05f,
            "p1d-g2-bed-0902.png");

        // G3：09:04 桌侧，向东看书桌/凳/东墙
        await Shoot(clock, player, playerCam, 544, new Vector3(23.10f, 3.85f, -86.60f), -90f, -0.02f,
            "p1d-g3-desk-0904.png");

        // G4：21:00 东南角总览，看西北（床 + 门套 + 顶灯）
        await Shoot(clock, player, playerCam, 1260, new Vector3(24.60f, 3.85f, -85.30f), 35f, 0.01f,
            "p1d-g4-night-2100.png");

        GetTree().Quit(0);
    }

    private async Task Shoot(TimeManager clock, FirstPersonController player, Camera3D camera,
        int minute, Vector3 position, float yaw, float pitch, string fileName)
    {
        AdvanceTo(clock, minute);
        player.ApplySave(position, yaw);
        camera.Rotation = new Vector3(pitch, 0f, 0f);
        await Settle();
        SaveShot(fileName);
    }

    private static void AdvanceTo(TimeManager clock, int targetMinute)
    {
        int step = targetMinute - clock.CurrentTime;
        if (step > 0)
            clock.AdvanceMinutes(step);
    }

    private async Task Settle()
    {
        await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    private void SaveShot(string fileName)
    {
        string path = ReportPaths.ShotFile(fileName);
        Image image = GetViewport().GetTexture().GetImage();
        Error err = image.SavePng(path);
        GD.Print(err == Error.Ok
            ? $"P1D_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()}"
            : $"P1D_SHOT_FAILED {err}");
    }
}
