using System.Threading.Tasks;
using DormitoryNotes.Core;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// S10 教学楼外壳 B + 集成验收固定机位（三张）：
/// T1 南立面 09:00（校前广场看南立面，含雨棚/台阶/窗阵/钟面）/
/// T2 门厅内 09:00（门厅看内隔墙 + 主楼梯 + 门厅吊顶）/
/// T3 走廊内 09:00（门厅隔墙后走廊，沿长轴看侧窗采光）。
/// 触发：`godot --path . -- --p1t-teach`（同 --p1g-shot 门控；默认路径零变化）。
/// 坐标全部为撤 1.25× 后的真实坐标；出图前把同名旧图备份到 reports/_before/。
/// </summary>
public partial class P1tTeachShot : Node
{
    public static bool IsRequested()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--p1t-teach")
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
        var game = new GameManager { Name = "P1tShotGameManager" };
        var clock = new TimeManager { Name = "P1tShotClock" };
        AddChild(game);
        AddChild(clock);
        game.StartNewGame();

        var lighting = new World.DayNightLighting { Name = "P1tShotLighting" };
        var environment = new World.EnvironmentManager { Name = "P1tShotEnvironment" };
        AddChild(lighting);
        AddChild(environment);

        FirstPersonController player = GetNode<FirstPersonController>("../Player");
        Camera3D playerCam = player.GetNode<Camera3D>("Camera3D");

        // T1：09:00 南立面（楼前 20m、正中略仰）
        await Shoot(clock, player, playerCam, 540, new Vector3(-14.0f, 0.85f, -34.0f), 0f, 0.12f,
            "s10-south-facade-0900.png");

        // T2：09:00 门厅内（门厅东南角地面向西看：主楼梯/内隔墙/门厅吊顶/风管）
        await Shoot(clock, player, playerCam, 540, new Vector3(-3.5f, 0.95f, -54.9f), 90f, 0.10f,
            "s10-hall-interior-0900.png");

        // T3：09:00 走廊内（隔墙后走廊中段向西看：长轴 + 西山墙窗）
        await Shoot(clock, player, playerCam, 540, new Vector3(-6.0f, 0.85f, -58.8f), 90f, 0.02f,
            "s10-corridor-interior-0900.png");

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
        // 旧图备份：同名文件先原样拷进 reports/_before/（只增不改，便于对照）。
        if (System.IO.File.Exists(path))
        {
            string backupDir = ReportPaths.ShotDir("_before");
            System.IO.Directory.CreateDirectory(backupDir);
            string backup = System.IO.Path.Combine(backupDir, fileName);
            if (!System.IO.File.Exists(backup))
            {
                System.IO.File.Copy(path, backup);
                GD.Print($"P1T_SHOT_BACKUP {backup}");
            }
        }
        Image image = GetViewport().GetTexture().GetImage();
        Error err = image.SavePng(path);
        int drawCalls = (int)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
        GD.Print(err == Error.Ok
            ? $"P1T_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()} dc={drawCalls}"
            : $"P1T_SHOT_FAILED {err}");
    }
}
