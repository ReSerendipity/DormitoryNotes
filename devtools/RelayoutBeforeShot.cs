using System.Threading.Tasks;
using DormitoryNotes.Core;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// P0-3 校园重排·现状对照取证（只读截图辅助，2026-12-30）：
/// 在未做任何布局改动的前提下，一次进程拍下重排前的 6 个对应机位（日景），
/// 作为 P6-2 前后对照的「前」组。
/// 触发：`godot --path . -- --relayout-before-shot`（dev-only 门控；默认路径零变化）。
/// 纪律：只移动玩家/相机、推进时钟、隐藏玩家可视子树，不改场景几何/玩法状态/节点名。
/// 机位全部复用仓库既有取证机位（相机高度按 P1SiteShot 口径：cam.y = position.y + 1.45）：
///   01 校门   (0, 13) yaw 0 pitch 0.03     ← P1SiteShot.cs L660 S29 校门机位（眼高由 3.15 降到 1.45）
///   02 主干道 (0.4, -30) yaw 1 pitch 0.03  ← P1SiteShot.cs L747 GroundMode Q2「主路：路面中线」
///   03 教学楼 (-14, -34) yaw 0 pitch 0.12  ← P1SiteShot.cs L521 FinalMode「s18-teach」
///   04 田径场 (-36, -8) yaw 0 pitch 0.03   ← ParityBaselineShot.cs L80「操场」（原 17:30 改 09:00 日景）
///   05 宿舍楼 (16, -68) yaw 0 pitch -0.05  ← P2SceneScreenshot.cs L72「宿舍楼前小广场」（眼高 1.70）
///   06 未名湖 (0, -76) yaw 14 pitch -0.077 ← P2GeometryScreenshot.cs L87-88「lake-far」路尽头远看
///      （眼高 2.40；原机位 09:00 湖盆落楼影，改 10:00 上午课，避开西岸人群挡镜）
/// 输出只落 reports/relayout-before-01..06-*.png 六张（＋日志行 RELAYOUT_BEFORE_*）。
/// </summary>
public partial class RelayoutBeforeShot : Node
{
    public static bool IsRequested()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--relayout-before-shot")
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
        var game = new GameManager { Name = "RelayoutBeforeGameManager" };
        var clock = new TimeManager { Name = "RelayoutBeforeClock" };
        AddChild(game);
        AddChild(clock);
        game.StartNewGame();

        var lighting = new World.DayNightLighting { Name = "RelayoutBeforeLighting" };
        var environment = new World.EnvironmentManager { Name = "RelayoutBeforeEnvironment" };
        AddChild(lighting);
        AddChild(environment);

        FirstPersonController player = GetNode<FirstPersonController>("../Player");
        Camera3D camera = player.GetNode<Camera3D>("Camera3D");

        // 时间只增不减：09:00（540）五张日景 → 10:00（600）湖面全景
        //（09:00 湖盆落东侧楼影，见 P1SiteShot K1 注；10:00 上午课避开 13:00 湖畔人群挡镜）。
        await Shoot(clock, player, camera, 540, new Vector3(0f, 0.0f, 13f), 0f, 0.03f,
            "relayout-before-01-gate.png");
        await Shoot(clock, player, camera, 540, new Vector3(0.4f, 0.2f, -30f), 1f, 0.03f,
            "relayout-before-02-axis.png");
        await Shoot(clock, player, camera, 540, new Vector3(-14f, 0.85f, -34f), 0f, 0.12f,
            "relayout-before-03-teach.png");
        await Shoot(clock, player, camera, 540, new Vector3(-36f, 0.0f, -8f), 0f, 0.03f,
            "relayout-before-04-track.png");
        await Shoot(clock, player, camera, 540, new Vector3(16f, 0.25f, -68f), 0f, -0.05f,
            "relayout-before-05-dorm.png");
        await Shoot(clock, player, camera, 600, new Vector3(0f, 0.95f, -76f), 14f, -0.077f,
            "relayout-before-06-lake.png");

        GetTree().Quit(0);
    }

    /// <summary>与 P1SiteShot.Shoot 同口径：ProbeTeleport → 压回第一人称隐藏玩家 → 冻结 → 相机 TopLevel 定高 → 出图。</summary>
    private async Task Shoot(TimeManager clock, FirstPersonController player, Camera3D camera,
        int minute, Vector3 position, float yaw, float pitch, string fileName)
    {
        AdvanceTo(clock, minute);
        player.ProbeTeleport(position, yaw);
        if (player.ThirdPerson)
            player.SetThirdPerson(false);
        foreach (Node c in player.GetChildren())
            if (c is Node3D n3 && c != camera && c is not Light3D)
                n3.Visible = false;
        camera.Rotation = new Vector3(pitch, 0f, 0f);
        await Settle();
        player.SetPhysicsProcess(false);
        player.SetProcess(false);
        player.SetProcessInput(false);
        FreezeSubtree(player);
        camera.TopLevel = true;
        camera.GlobalPosition = new Vector3(position.X, position.Y + 1.45f, position.Z);
        camera.RotationDegrees = new Vector3(Mathf.RadToDeg(pitch), yaw, 0f);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        GD.Print($"RELAYOUT_BEFORE_CAM {fileName} minute={clock.CurrentTime} " +
            $"player={player.GlobalPosition} cam={camera.GlobalPosition} yaw={yaw} pitch={pitch}");
        SaveShot(fileName, clock.CurrentTime, yaw, pitch);
    }

    private static void AdvanceTo(TimeManager clock, int targetMinute)
    {
        int step = targetMinute - clock.CurrentTime;
        if (step > 0)
            clock.AdvanceMinutes(step);
    }

    private static void FreezeSubtree(Node node)
    {
        node.SetProcess(false);
        node.SetProcessInput(false);
        node.SetPhysicsProcess(false);
        foreach (Node child in node.GetChildren())
            FreezeSubtree(child);
    }

    private async Task Settle()
    {
        await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    private void SaveShot(string fileName, int minute, float yaw, float pitch)
    {
        string path = ReportPaths.ShotFile(fileName);
        // Intel Arc + Vulkan 下 swapchain 回读会拿到滞后/局部未刷新的帧；取图前强制一次全量重绘（同 P1SiteShot）。
        RenderingServer.ForceDraw();
        Image image = GetViewport().GetTexture().GetImage();
        Error err = image.SavePng(path);
        int drawCalls = (int)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
        GD.Print(err == Error.Ok
            ? $"RELAYOUT_BEFORE_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()} " +
              $"minute={minute} yaw={yaw} pitch={pitch} dc={drawCalls}"
            : $"RELAYOUT_BEFORE_SHOT_FAILED {path} {err}");
    }
}
