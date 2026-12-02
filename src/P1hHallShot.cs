using System.Threading.Tasks;
using DormitoryNotes.Core;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// S07 水房 + 门厅走廊集成取证四机位（2026-11-29）：
/// H1 水房内向北/向南看水槽与龙头 / H2 2F 走廊西端公告栏 / H3 1F 门厅隔墙（信箱）/
/// H4 1F 门厅入口向内。
/// 触发：`godot --path . -- --p1h-hall`（同 --p1g/--p1d 门控；默认路径零变化，不推进玩法状态）。
/// 只移动玩家与相机、推进时钟，不改场景内容。
/// </summary>
public partial class P1hHallShot : Node
{
    public static bool IsRequested()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--p1h-hall")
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
        var game = new GameManager { Name = "P1hShotGameManager" };
        var clock = new TimeManager { Name = "P1hShotClock" };
        AddChild(game);
        AddChild(clock);
        game.StartNewGame();

        var lighting = new World.DayNightLighting { Name = "P1hShotLighting" };
        var environment = new World.EnvironmentManager { Name = "P1hShotEnvironment" };
        AddChild(lighting);
        AddChild(environment);

        FirstPersonController player = GetNode<FirstPersonController>("../Player");
        Camera3D playerCam = player.GetNode<Camera3D>("Camera3D");

        // H1：09:20 水房走廊侧门内，向南看盥洗台/水槽/洗衣盆（z 向南减小？水房在楼南侧，
        // 槽台贴南墙 z≈-79.6，故从北向南看 = yaw 180）
        await Shoot(clock, player, playerCam, 560, new Vector3(23.05f, 3.95f, -81.40f), 180f, 0.02f,
            "p1h-h1-waterroom-0920.png");

        // H2：09:22 2F 走廊西段，向西看西端公告栏（x=6.33）
        await Shoot(clock, player, playerCam, 562, new Vector3(12.00f, 3.95f, -83.00f), 90f, 0.01f,
            "p1h-h2-corridor-board-0922.png");

        // H3：15:00 2F 走廊东侧，向西俯视楼梯段与双侧扶手拼接（hall_stair_rail ×6）
        await Shoot(clock, player, playerCam, 900, new Vector3(14.80f, 3.95f, -83.30f), 90f,
            -0.12f, "p1h-h3-stair-rails-1500.png");

        // H4：09:28 1F 门厅南侧入口内，向北看隔墙——信箱墙（x=12）与消防栓箱（x=16）同框
        await Shoot(clock, player, playerCam, 568, new Vector3(14.20f, 2.00f, -79.50f), 0f,
            -0.18f, "p1h-h4-hall-props-0928.png");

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
            ? $"P1H_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()}"
            : $"P1H_SHOT_FAILED {err}");
    }
}
