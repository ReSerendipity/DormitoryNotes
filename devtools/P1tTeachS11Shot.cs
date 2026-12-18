using System.Threading.Tasks;
using DormitoryNotes.Core;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// S11 教学楼立面窗阵 + 装饰验收固定机位（四张，09:00）：
/// S1 南立面正视（楼前广场看窗阵/腰线/壁柱/钟/雨棚）/
/// S2 东南 45°（看南立面 + 东山墙转角）/
/// S3 低角度仰视（检查窗台板/滴水槽/洞口倒角的近景层次）/
/// S4 窗模块近景（单樘窗的框/中挺/玻璃/窗台板）。
/// 触发：`godot --path . -- --p1t-teach-s11`（同 --p1t-teach 门控；默认路径零变化）。
/// 坐标全部为撤 1.25× 后的真实坐标；出图前把同名旧图备份到 reports/_before/。
/// </summary>
public partial class P1tTeachS11Shot : Node
{
    public static bool IsRequested()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--p1t-teach-s11")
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
        var game = new GameManager { Name = "P1tS11GameManager" };
        var clock = new TimeManager { Name = "P1tS11Clock" };
        AddChild(game);
        AddChild(clock);
        game.StartNewGame();

        var lighting = new World.DayNightLighting { Name = "P1tS11Lighting" };
        var environment = new World.EnvironmentManager { Name = "P1tS11Environment" };
        AddChild(lighting);
        AddChild(environment);

        FirstPersonController player = GetNode<FirstPersonController>("../Player");
        Camera3D playerCam = player.GetNode<Camera3D>("Camera3D");

        // S1：南立面 09:00（楼前 20m 正中略仰）
        await Shoot(clock, player, playerCam, 540, new Vector3(-14.0f, 0.85f, -34.0f), 0f, 0.12f,
            "s11-south-facade-0900.png");

        // S2：东南 45°（南立面 + 东山墙转角）
        await Shoot(clock, player, playerCam, 540, new Vector3(3.0f, 2.0f, -43.0f), 45f, 0.06f,
            "s11-south-east-45-0900.png");

        // S3：低角度仰视南立面（窗台板/滴水槽/洞口倒角近景）
        await Shoot(clock, player, playerCam, 540, new Vector3(-14.0f, 0.5f, -42.0f), 0f, 0.30f,
            "s11-low-angle-0900.png");

        // S4：窗模块近景（一层西南角窗，地面仰看整樘）
        await Shoot(clock, player, playerCam, 540, new Vector3(-24.6f, 0.85f, -50.2f), 0f, 0.38f,
            "s11-window-closeup-0900.png");

        GetTree().Quit(0);
    }

    private async Task Shoot(TimeManager clock, FirstPersonController player, Camera3D camera,
        int minute, Vector3 position, float yaw, float pitch, string fileName)
    {
        AdvanceTo(clock, minute);
        player.ApplySave(position, yaw);
        // WO-01 起 PC 默认越肩第三人称（CallDeferred 生效），会把固定机位带到相机臂上；
        // 本组机位沿用第一人称口径，落位后压回第一人称（仅 dev-only 机位，不改玩法默认）。
        if (player.ThirdPerson)
            player.SetThirdPerson(false);
        // WO-08 在制：角色本体（PlayerAvatar / Tripo 网格）在第一人称下也渲染，固定机位先整体
        // 隐藏玩家的可视子树（保留相机与灯光），避免前景被无关在制件挡住。
        foreach (Node c in player.GetChildren())
            if (c is Node3D n3 && c != camera && c is not Light3D)
                n3.Visible = false;
        camera.Rotation = new Vector3(pitch, 0f, 0f);
        await Settle();
        // CallDeferred 的默认第三人称可能在 settle 期间才落到头上，出图前再压回一次。
        if (player.ThirdPerson)
            player.SetThirdPerson(false);
        foreach (Node c in player.GetChildren())
            if (c is Node3D n3 && c != camera && c is not Light3D)
                n3.Visible = false;
        camera.Rotation = new Vector3(pitch, 0f, 0f);
        // 人群系统（Population_Queue，其他工单在制）含 Sprite3D 路人牌，会贴到镜头前；
        // 本 dev-only 机位隐藏相机附近的 crowd 节点，保证立面/窗近景构图与基线一致。
        foreach (Node t in GetTree().Root.FindChildren("*", "Node3D", true, false))
        {
            if (!t.Name.ToString().StartsWith("Crowd_Queue_"))
                continue;
            if (((Node3D)t).GlobalPosition.DistanceTo(camera.GlobalPosition) < 8f)
                ((Node3D)t).Visible = false;
        }
        // 隐藏要等一帧才进渲染，SaveShot 取的是当前帧画面。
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
                GD.Print($"P1T_S11_BACKUP {backup}");
            }
        }
        Image image = GetViewport().GetTexture().GetImage();
        Error err = image.SavePng(path);
        int drawCalls = (int)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
        GD.Print(err == Error.Ok
            ? $"P1T_S11_SAVED {path} size={image.GetWidth()}x{image.GetHeight()} dc={drawCalls}"
            : $"P1T_S11_FAILED {err}");
    }
}
