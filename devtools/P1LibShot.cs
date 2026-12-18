using System.Threading.Tasks;
using DormitoryNotes.Core;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// S12 图书馆集成取证固定机位（三张）：
/// L1 东立面 09:00（草坪看正门 + 门廊 + 高窗 + 女儿墙 + 楼名匾）/
/// L2 室内 09:00（进门后向西看：双面书架列 + 阅览桌椅 + 借阅台）/
/// L3 室内反向 09:00（西端向东看：书架夹道 + 高窗逆光）。
/// 触发：`godot --path . -- --p1lib-shot`（dev-only；默认路径零变化）。
/// 机位用 ProbeTeleport（绕过碰撞）；落位后压回第一人称并隐藏玩家子树（同 S11 机位口径）。
/// 图书馆 S12 落位 (-50.5, 0, -54)：局部 (0,0,0) = 基座中心，门在局部 +x。
/// </summary>
public partial class P1LibShot : Node
{
    public static bool IsRequested()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--p1lib-shot")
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
        var game = new GameManager { Name = "P1LibShotGameManager" };
        var clock = new TimeManager { Name = "P1LibShotClock" };
        AddChild(game);
        AddChild(clock);
        game.StartNewGame();

        var lighting = new World.DayNightLighting { Name = "P1LibShotLighting" };
        var environment = new World.EnvironmentManager { Name = "P1LibShotEnvironment" };
        AddChild(lighting);
        AddChild(environment);

        FirstPersonController player = GetNode<FirstPersonController>("../Player");
        Camera3D playerCam = player.GetNode<Camera3D>("Camera3D");

        // L1：东立面 3/4（门洞世界 x=-45.0、z=-54；机位退到东北草坪 18m，略仰收全楼）
        await Shoot(clock, player, playerCam, 540, new Vector3(-30.0f, 0.2f, -44.0f), 56f, 0.12f,
            "s12-lib-front-0900.png");

        // L2：室内主通道向西看（局部 x=0 净空 1.9m：西/东两列双面书架 + 北半间阅览区）
        await Shoot(clock, player, playerCam, 540, new Vector3(-50.5f, 0.62f, -50.6f), 0f, 0.02f,
            "s12-lib-interior-0900.png");

        // L3：室内反向（南端通道口回望书架夹道与南墙高窗）
        await Shoot(clock, player, playerCam, 540, new Vector3(-50.5f, 0.62f, -58.8f), 180f, 0.03f,
            "s12-lib-interior-back-0900.png");

        GetTree().Quit(0);
    }

    private async Task Shoot(TimeManager clock, FirstPersonController player, Camera3D camera,
        int minute, Vector3 position, float yaw, float pitch, string fileName)
    {
        AdvanceTo(clock, minute);
        player.ProbeTeleport(position, yaw);
        // WO-01 起 PC 默认越肩第三人称（CallDeferred 生效）会把固定机位挂到相机臂上，
        // 本组机位沿用第一人称口径：落位后压回第一人称并隐藏玩家可视子树（同 S11 机位）。
        if (player.ThirdPerson)
            player.SetThirdPerson(false);
        foreach (Node c in player.GetChildren())
            if (c is Node3D n3 && c != camera && c is not Light3D)
                n3.Visible = false;
        camera.Rotation = new Vector3(pitch, 0f, 0f);
        await Settle();
        if (player.ThirdPerson)
            player.SetThirdPerson(false);
        foreach (Node c in player.GetChildren())
            if (c is Node3D n3 && c != camera && c is not Light3D)
                n3.Visible = false;
        camera.Rotation = new Vector3(pitch, 0f, 0f);
        // 隐藏要等一帧才进渲染（SaveShot 取当前帧画面）。
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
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
                GD.Print($"P1LIB_SHOT_BACKUP {backup}");
            }
        }
        Image image = GetViewport().GetTexture().GetImage();
        Error err = image.SavePng(path);
        int drawCalls = (int)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
        GD.Print(err == Error.Ok
            ? $"P1LIB_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()} dc={drawCalls}"
            : $"P1LIB_SHOT_FAILED {err}");
    }
}
