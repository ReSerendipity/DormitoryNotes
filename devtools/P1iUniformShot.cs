using System.IO;
using System.Threading.Tasks;
using DormitoryNotes.Core;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// S08 学生校服取证（2026-11-29）：三室友近景正面/侧面两张 + 走/站/起立三姿态穿插检查。
/// 触发：`godot --path . -- --p1i-uniform`（同 --p1g/--p1h 门控；默认路径零变化）。
/// 相机从玩家身上解下独立摆位（避免主角 avatar 挡镜）；姿态用各学生 StudentModel 自带的
/// AnimationPlayer 直接 Seek，不改场景内容。
/// </summary>
public partial class P1iUniformShot : Node
{
    private Camera3D? _camera;

    private static readonly string[] Roommates =
        { "NPC_Roommate_A", "NPC_Roommate_B", "NPC_Roommate_C" };

    public static bool IsRequested()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--p1i-uniform")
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
        var game = new GameManager { Name = "P1iShotGameManager" };
        var clock = new TimeManager { Name = "P1iShotClock" };
        AddChild(game);
        AddChild(clock);
        game.StartNewGame();

        var lighting = new World.DayNightLighting { Name = "P1iShotLighting" };
        var environment = new World.EnvironmentManager { Name = "P1iShotEnvironment" };
        AddChild(lighting);
        AddChild(environment);

        // 取证补光：院子三面被楼包住，正午也在楼影里，单靠太阳拍出来偏暗；加一盏无影
        // 平行补光 + 抬高环境光，只为让人物衣褶与肤色可读（不改场景资源、不影响默认路径）。
        var fill = new DirectionalLight3D
        {
            Name = "P1iShotFill",
            LightEnergy = 0.55f,
            ShadowEnabled = false,
            RotationDegrees = new Vector3(-52f, 30f, 0f),
        };
        AddChild(fill);
        if (GetTree().Root.FindChild("WorldEnvironment", true, false) is WorldEnvironment worldEnv
            && worldEnv.Environment != null)
        {
            worldEnv.Environment.AmbientLightEnergy = 1.6f;
        }

        // 先把树跑稳，再把「活着的那个 GameManager」的时钟拨到 12:00：DayNightLighting 读的是
        // GameManager.Instance.Time，另起 TimeManager 只发事件不改它的时间（S08 首轮因此拍成夜里）。
        await Settle();
        if (GameManager.Instance?.Time is { } live)
        {
            live.RestoreTime(720);
            clock.RestoreTime(720);
        }

        FirstPersonController player = GetNode<FirstPersonController>("../Player");
        Camera3D camera = player.GetNode<Camera3D>("Camera3D");

        // 相机解挂：独立摆机位，不受玩家朝向/姿势影响；玩家传送回出生点并隐藏，避免挡镜。
        camera.GetParent().RemoveChild(camera);
        AddChild(camera);
        _camera = camera;
        _camera.Fov = 58f; // 取证用中长焦，把三名学生压进同一框
        _camera.Current = true;
        player.Visible = false;
        player.GlobalPosition = new Vector3(0f, 1f, 4f);
        // 取证机位以命名学生为对象：临时隐掉人群（探针局部，不改场景内容）。
        foreach (string group in new[] { "Population_Queue", "Population_Stroll" })
        {
            if (GetNodeOrNull<Node3D>($"../Campus/{group}") is Node3D population)
                population.Visible = false;
        }

        // 两张规定近景：三室友正面 / 侧面（09:40 柔和顺光）
        await Shoot(clock, 720, new Vector3(15f, 1.6f, -71.8f),
            new Vector3(15f, 1.15f, -76.8f), "S08-front.png");
        await Shoot(clock, 721, new Vector3(26.0f, 1.8f, -75.8f),
            new Vector3(13f, 1.10f, -76.6f), "S08-side.png");

        // 三姿态穿插检查：每套各拍一名（A 体育 / B 夏 / C 秋），走/站/起立逐帧停在
        // 最拉扯衣服的一帧，近景核对壳-体、壳-壳无互穿。
        foreach (string clip in new[] { "walk", "idle", "sit" })
        {
            double seek01 = clip == "walk" ? 0.34 : clip == "idle" ? 0.25 : 0.50;
            string label = clip == "walk" ? "walk" : clip == "idle" ? "stand" : "rise";
            foreach (string name in Roommates)
            {
                var npc = GetNodeOrNull<NPC.NpcDialogueInteractable>($"../Campus/NamedStudents/{name}");
                var anim = npc?.GetNodeOrNull<AnimationPlayer>("Student/StudentModel/AnimationPlayer");
                if (anim != null && anim.HasAnimation(clip))
                {
                    double length = Mathf.Max(anim.GetAnimation(clip).Length, 0.1);
                    anim.Play(clip);
                    anim.Seek(length * seek01, true);
                    anim.Pause();
                }

                Vector3 p = npc!.GlobalPosition;
                AdvanceTo(clock, 722);
                await Shoot(clock, new Vector3(p.X, 1.50f, p.Z + 3.0f),
                    new Vector3(p.X, 0.95f, p.Z - 0.2f),
                    $"S08-pose-{label}-{name[name.Length - 1]}.png");
            }
        }

        GetTree().Quit(0);
    }

    private static void AdvanceTo(TimeManager clock, int targetMinute)
    {
        int step = targetMinute - clock.CurrentTime;
        if (step > 0)
            clock.AdvanceMinutes(step);
    }

    private async Task Shoot(TimeManager clock, int minute, Vector3 position, Vector3 target,
        string fileName)
    {
        AdvanceTo(clock, minute);
        await Shoot(clock, position, target, fileName);
    }

    private async Task Shoot(TimeManager clock, Vector3 position, Vector3 target, string fileName)
    {
        _camera!.Position = position;
        _camera!.LookAt(target, Vector3.Up);
        await Settle();
        SaveShot(fileName);
    }

    private async Task Settle()
    {
        await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    private void SaveShot(string fileName)
    {
        string dir = ReportPaths.ShotDir("blender-migration/previews/S08");
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, fileName);
        Image image = GetViewport().GetTexture().GetImage();
        Error err = image.SavePng(path);
        GD.Print(err == Error.Ok
            ? $"P1I_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()}"
            : $"P1I_SHOT_FAILED {err}");
    }
}
