using System.Threading.Tasks;
using DormitoryNotes.Core;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// S22 宿舍 2F 生活件验收机位（2026-12-03）：水房洗衣盆近景、晾衣绳、
/// 203 值日角、水房全景。触发：`godot --path . -- --s22-shot`
/// （同 --s21-shot 门控；默认路径零变化，不推进玩法状态）。
/// 独立取证相机 + look-at，玩家站原地不动，避免第三人称本体挡住小件。
/// </summary>
public partial class S22DormShot : Node
{
    public static bool IsRequested()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--s22-shot")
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
        var game = new GameManager { Name = "S22ShotGameManager" };
        var clock = new TimeManager { Name = "S22ShotClock" };
        AddChild(game);
        AddChild(clock);
        game.StartNewGame();

        var lighting = new World.DayNightLighting { Name = "S22ShotLighting" };
        var environment = new World.EnvironmentManager { Name = "S22ShotEnvironment" };
        AddChild(lighting);
        AddChild(environment);

        FirstPersonController player = GetNode<FirstPersonController>("../Player");
        Camera3D playerCam = player.GetNode<Camera3D>("Camera3D");

        // W1：13:00 洗衣盆近景（水房东南角，盆心 25.15/-80.65，从西南斜看盆口）
        await Shoot(clock, new Vector3(23.75f, 3.80f, -81.95f), new Vector3(25.15f, 3.18f, -80.65f),
            780, 45f, "s22-tub-1300.png");

        // W2：13:02 晾衣绳（立柱 20.95 / z -81.55…-80.45，绳 y=4.55，布压绳上）
        await Shoot(clock, new Vector3(23.60f, 3.90f, -82.60f), new Vector3(20.95f, 3.65f, -81.00f),
            782, 55f, "s22-clothesline-1302.png");

        // R1：13:04 203 值日角（DutyCorner 25.4/-87.65：扫帚 + 刷毛 + 簸箕，东北墙角）
        // 墙角被书桌（桌面顶 3.725）与衣柜（高 2.0）夹住，只能从桌面上方俯看；
        // 且不在任何走廊灯照距内，取证时补一盏贴身点光（只挂本截图节点，场景零改动）。
        await Shoot(clock, new Vector3(25.20f, 4.60f, -86.30f), new Vector3(25.35f, 3.40f, -87.60f),
            784, 55f, "s22-duty-1304.png", new Vector3(25.30f, 4.30f, -87.00f));

        // W3：13:06 水房全景（门内向东看：洗衣盆与长条水槽的净距 + 三龙头/管路）
        await Shoot(clock, new Vector3(22.95f, 3.95f, -82.55f), new Vector3(24.35f, 3.35f, -80.00f),
            786, 72f, "s22-waterroom-1306.png");

        playerCam.Current = true;
        GetTree().Quit(0);
    }

    private async Task Shoot(TimeManager clock, Vector3 position, Vector3 target, int minute,
        float fov, string fileName, Vector3? fillAt = null)
    {
        AdvanceTo(clock, minute);
        OmniLight3D? fill = null;
        if (fillAt.HasValue)
        {
            fill = new OmniLight3D
            {
                Name = "S22ProbeFill",
                Position = fillAt.Value,
                LightColor = new Color(1f, 0.93f, 0.82f),
                OmniRange = 3.0f,
                LightEnergy = 1.6f,
            };
            AddChild(fill);
        }

        var probe = new Camera3D
        {
            Name = "S22ProbeCam",
            Position = position,
            Fov = fov,
            Current = true,
        };
        AddChild(probe);
        probe.LookAt(target, Vector3.Up);
        await Settle();
        SaveShot(fileName);
        probe.QueueFree();
        if (fill != null)
            fill.QueueFree();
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
            ? $"S22_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()}"
            : $"S22_SHOT_FAILED {err}");
    }
}
