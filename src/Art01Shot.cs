using System.Threading.Tasks;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.NPC;

namespace DormitoryNotes.Spike;

/// <summary>
/// ART-01 取证：六名命名 NPC 的六套外观一行排开，正面/侧面各一张；
/// 左三 idle、右三 walk 定格在中步，证明骨架动作在引擎内可播。
/// 触发：`godot --path . -- --art01-shot`（dev-only）。
/// </summary>
public partial class Art01Shot : Node
{
    private static string FrontPath => ReportPaths.ShotFile("art01-npc-lineup-front.png");
    private static string BackPath => ReportPaths.ShotFile("art01-npc-lineup-back.png");
    private static string SidePath => ReportPaths.ShotFile("art01-npc-lineup-side.png");
    private static string WalkPath => ReportPaths.ShotFile("art01-npc-walk-closeup.png");

    public static bool IsRequested()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--art01-shot")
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
        // 空旷场地：600m 外铺一块地板，排除校园遮挡
        var floor = new MeshInstance3D
        {
            Name = "Art01Floor",
            Mesh = new PlaneMesh { Size = new Vector2(24f, 24f) },
            Position = new Vector3(600f, 0f, 600f),
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color(0.42f, 0.44f, 0.46f),
                Roughness = 0.95f,
            },
        };
        AddChild(floor);

        var packed = ResourceLoader.Load<PackedScene>(
            "res://assets/art/models/avatar/ai_hero_v4_hq.glb");
        if (packed == null)
        {
            GD.PrintErr("ART01_SHOT_FAILED no hero glb");
            GetTree().Quit(1);
            return;
        }

        var models = new Node3D[6];
        for (int i = 0; i < 6; i++)
        {
            var model = packed.Instantiate<Node3D>();
            model.Name = $"Art01Npc_{i}";
            model.Position = new Vector3(600f - 3.75f + i * 1.5f, 0f, 600f);
            model.RotationDegrees = new Vector3(0f, 90f, 0f);
            AddChild(model);
            NpcRiggedVisual.Apply(model, i);

            var anim = model.FindChild("AnimationPlayer", true, false) as AnimationPlayer;
            if (anim != null)
            {
                anim.Play(i < 3 ? "idle" : "walk");
                if (i >= 3)
                {
                    // 定格在中步（walk 长度的 25%），侧面能看见前后腿分开
                    double len = anim.GetAnimation(anim.CurrentAnimation).Length;
                    anim.Seek(len * 0.25, true);
                    anim.SpeedScale = 0f;
                }
            }

            models[i] = model;
        }

        var camera = new Camera3D { Name = "Art01Camera", Current = true };
        AddChild(camera);
        await ToSignal(GetTree().CreateTimer(0.8), SceneTreeTimer.SignalName.Timeout);

        camera.Position = new Vector3(600f, 1.15f, 600f + 5.2f);
        camera.LookAt(new Vector3(600f, 0.85f, 600f));
        await ToSignal(GetTree().CreateTimer(0.3), SceneTreeTimer.SignalName.Timeout);
        SaveShot(FrontPath);

        camera.Position = new Vector3(600f, 1.15f, 600f - 5.2f);
        camera.LookAt(new Vector3(600f, 0.85f, 600f));
        await ToSignal(GetTree().CreateTimer(0.3f), SceneTreeTimer.SignalName.Timeout);
        SaveShot(BackPath);

        camera.Position = new Vector3(600f + 6.2f, 1.15f, 600f);
        camera.LookAt(new Vector3(600f, 0.85f, 600f));
        await ToSignal(GetTree().CreateTimer(0.3f), SceneTreeTimer.SignalName.Timeout);
        SaveShot(SidePath);

        // walk 近景：正对右三的中间一位
        camera.Position = new Vector3(600f + 1.5f, 1.05f, 600f + 2.2f);
        camera.LookAt(new Vector3(600f + 1.5f, 0.85f, 600f));
        await ToSignal(GetTree().CreateTimer(0.3f), SceneTreeTimer.SignalName.Timeout);
        SaveShot(WalkPath);

        GetTree().Quit(0);
    }

    private void SaveShot(string path)
    {
        Image image = GetViewport().GetTexture().GetImage();
        Error err = image.SavePng(path);
        GD.Print(err == Error.Ok
            ? $"ART01_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()}"
            : $"ART01_SHOT_FAILED {err}");
    }
}
