using System.Threading.Tasks;
using DormitoryNotes.Core;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// M7CG 教室样板间验收固定机位（2026-11-28，质量样板间 §2 五张验收图）：
/// G1 东门口向西 / G2 讲台回看 / G3 最后一排向北 / G4 南立窗外看内 / G5 21:00 夜景。
/// 触发：`godot --path . -- --p1g-shot`（同 --p9-shot 门控；默认路径零变化，不推进玩法状态）。
/// 前四机位用玩家本体（HUD 区域标签/温度跟着真实站位走），G4 用独立相机——玩家会被重力
/// 拽到地面，抬到窗高看内必须用不落地的取证相机。
/// </summary>
public partial class P1gClassroomShot : Node
{
    public static bool IsRequested()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--p1g-shot")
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
        var game = new GameManager { Name = "P1gShotGameManager" };
        var clock = new TimeManager { Name = "P1gShotClock" };
        AddChild(game);
        AddChild(clock);
        game.StartNewGame();

        var lighting = new World.DayNightLighting { Name = "P1gShotLighting" };
        var environment = new World.EnvironmentManager { Name = "P1gShotEnvironment" };
        AddChild(lighting);
        AddChild(environment);

        FirstPersonController player = GetNode<FirstPersonController>("../Player");
        Camera3D playerCam = player.GetNode<Camera3D>("Camera3D");

        // G1：09:10 东门口（门内 2.0m、离南墙 2.9m），向西看整间教室
        await Shoot(clock, player, playerCam, 550, new Vector3(-19.2f, 0.85f, -57.20f), 90f, -0.02f,
            "p1g-g1-door-0910.png");

        // G2：09:12 讲台后（后排看回南墙两窗与桌椅阵列）
        await Shoot(clock, player, playerCam, 552, new Vector3(-22.4f, 0.85f, -64.30f), 180f, -0.04f,
            "p1g-g2-podium-0912.png");

        // G3：09:14 最后一排南廊，向北看黑板/投影幕/24 座
        await Shoot(clock, player, playerCam, 554, new Vector3(-22.4f, 0.85f, -55.10f), 0f, 0.02f,
            "p1g-g3-backrow-0914.png");

        // G4：12:00 南立窗外看内（独立相机，从东南 20° 斜看两扇窗；
        //     教室两格已是清玻，画面要同时给出"两扇窗 + 窗内黑板/桌椅"。
        //     斜角是为了把院内路灯杆甩到画面外——正对着拍时杆子正好劈开两窗）。
        await ShootExteriorWindow(clock, playerCam, 720, new Vector3(-19.3f, 3.45f, -49.1f), 20f, 0.17f,
            "p1g-g4-window-1200.png");

        // G5：21:00 夜景（两盏教室灯 + 南廊壁灯亮，桌椅/黑板在灯下）
        await Shoot(clock, player, playerCam, 1260, new Vector3(-22.4f, 0.85f, -57.05f), 0f, 0.03f,
            "p1g-g5-night-2100.png");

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

    private async Task ShootExteriorWindow(TimeManager clock, Camera3D playerCam, int minute,
        Vector3 position, float yaw, float pitch, string fileName)
    {
        AdvanceTo(clock, minute);
        var probe = new Camera3D
        {
            Name = "P1gExteriorProbeCam",
            Position = position,
            RotationDegrees = new Vector3(Mathf.RadToDeg(pitch), yaw, 0f),
            Fov = 68f,
            Current = true,
        };
        AddChild(probe);
        await Settle();
        SaveShot(fileName);
        probe.QueueFree();
        playerCam.Current = true;
        await Settle();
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
            ? $"P1G_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()}"
            : $"P1G_SHOT_FAILED {err}");
    }
}
