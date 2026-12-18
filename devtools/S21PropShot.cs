using System.Threading.Tasks;
using DormitoryNotes.Core;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// S21 操场/校园道具验收机位（2026-12-03）：长椅（湖岸两张 + 单张 + 铁架特写）、
/// 垃圾桶、旗杆基座 + 旗面、停车场道闸。触发：`godot --path . -- --s21-shot`
/// （同 --p1g-shot 门控；默认路径零变化，不推进玩法状态）。
/// 全部用独立取证相机（玩家站原地不动），机位用 look-at 目标点定朝向，
/// 避免第三人称本体挡住道具。
/// </summary>
public partial class S21PropShot : Node
{
    public static bool IsRequested()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--s21-shot")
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
        var game = new GameManager { Name = "S21ShotGameManager" };
        var clock = new TimeManager { Name = "S21ShotClock" };
        AddChild(game);
        AddChild(clock);
        game.StartNewGame();

        var lighting = new World.DayNightLighting { Name = "S21ShotLighting" };
        var environment = new World.EnvironmentManager { Name = "S21ShotEnvironment" };
        AddChild(lighting);
        AddChild(environment);

        FirstPersonController player = GetNode<FirstPersonController>("../Player");
        Camera3D playerCam = player.GetNode<Camera3D>("Camera3D");

        // B1：09:00 湖岸两张长椅同框（Bench_0/1 在 z=-86），从湖侧步道斜看
        await Shoot(clock, new Vector3(2.6f, 1.85f, -80.2f), new Vector3(-0.9f, 0.55f, -86.2f), 780, 60f,
            "s21-bench-row-1300.png");

        // B2：09:02 单张长椅 3/4 近景（座板 4 条 / 靠背 3 条 / 木扶手 / 铸铁侧架全貌）
        await Shoot(clock, new Vector3(-7.9f, 1.15f, -84.2f), new Vector3(-6f, 0.55f, -86f), 782, 45f,
            "s21-bench-close-1302.png");

        // B3：09:04 铁架特写（LegL / BenchArm_L 落地处，看磨损/锈渍与接触关系）
        await Shoot(clock, new Vector3(-7.6f, 0.75f, -84.9f), new Vector3(-6.15f, 0.15f, -86.05f),
            784, 42f, "s21-bench-iron-1304.png");

        // T1：09:06 垃圾桶（TrashCan_0 在主路东侧；锥形桶身 + 投口 + 两道箍）
        await Shoot(clock, new Vector3(5.7f, 1.05f, 0.1f), new Vector3(3.5f, 0.45f, -2.0f), 786, 42f,
            "s21-trashcan-1306.png");

        // F1：09:08 旗杆（基座方台/压条/钢护圈 + 波纹旗面，仰视把旗面收进画面）
        await Shoot(clock, new Vector3(-15.5f, 1.2f, -14.5f), new Vector3(-17.5f, 4.2f, -30.0f), 788,
            60f, "s21-flag-1308.png");

        // G1：09:10 停车场道闸（底座/立柱/机箱/抬杆红条，杆朝 -Z 伸 4m）
        await Shoot(clock, new Vector3(22.3f, 1.6f, -16.2f), new Vector3(19.8f, 1.2f, -22.4f), 790, 45f,
            "s21-gate-1310.png");

        playerCam.Current = true;
        GetTree().Quit(0);
    }

    private async Task Shoot(TimeManager clock, Vector3 position, Vector3 target, int minute,
        float fov, string fileName)
    {
        AdvanceTo(clock, minute);
        var probe = new Camera3D
        {
            Name = "S21ProbeCam",
            Position = position,
            Fov = fov,
            Current = true,
        };
        AddChild(probe);
        probe.LookAt(target, Vector3.Up);
        await Settle();
        SaveShot(fileName);
        probe.QueueFree();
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
            ? $"S21_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()}"
            : $"S21_SHOT_FAILED {err}");
    }
}
