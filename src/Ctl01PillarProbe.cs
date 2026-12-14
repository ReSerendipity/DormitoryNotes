using System.Threading.Tasks;
using DormitoryNotes.Core;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// CTL-01 遮挡取证：`--ctl01-pillar`。在主路边立一根 0.6×4.0×0.6 的柱子，
/// 让玩家贴身站到柱子前，再把镜头转到柱子在人与相机之间——真实游玩里
/// 2026-12-13 真机就是这么被整根灯柱挡没的。
/// 判据：相机距离被拉到 ≤ 1.6m（初始 4.0m），且画面中心能看到人。
/// </summary>
public partial class Ctl01PillarProbe : Node
{
    public static bool IsRequested()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--ctl01-pillar")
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
        var game = new GameManager { Name = "PillarGameManager" };
        var clock = new TimeManager { Name = "PillarClock" };
        AddChild(game);
        AddChild(clock);
        game.StartNewGame();
        AddChild(new World.DayNightLighting { Name = "PillarLighting" });
        AddChild(new World.EnvironmentManager { Name = "PillarEnvironment" });

        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        FirstPersonController player = GetNode<FirstPersonController>("../Player");
        PlayerAvatar? avatar = player.GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
        if (avatar == null)
        {
            GD.Print("CTL01_PILLAR avatar missing");
            GetTree().Quit(1);
            return;
        }

        // 10:00 白天，主路北段空地
        clock.AdvanceMinutes(600 - clock.CurrentTime);
        player.ApplySave(new Vector3(0f, 0.85f, -20f), 0f);
        avatar.EnableThirdPerson(true);

        // 柱子立在玩家正后方 1.4m：相机想退到 4m，必然落在柱子后面。
        var pillar = new StaticBody3D
        {
            Name = "Ctl01Pillar",
            Position = new Vector3(0f, 2f, -18.6f),
        };
        pillar.AddChild(new CollisionShape3D
        {
            Name = "Ctl01PillarShape",
            Shape = new BoxShape3D { Size = new Vector3(0.6f, 4f, 0.6f) },
        });
        pillar.AddChild(new MeshInstance3D
        {
            Name = "Ctl01PillarMesh",
            Mesh = new BoxMesh { Size = new Vector3(0.6f, 4f, 0.6f) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.42f, 0.40f, 0.38f) },
        });
        AddChild(pillar);

        await Wait(1.4f);
        float near = avatar.DebugCameraDistance;
        GD.Print($"CTL01_PILLAR occluded camDist={near:F2} (CamDist={4.0f:F1})");
        await Shot("ctl01-pillar-occluded.png");

        // 把柱子挪走，相机应回到 4m 附近——证明拉近是遮挡触发而不是永远贴着人。
        pillar.QueueFree();
        await Wait(1.4f);
        float clear = avatar.DebugCameraDistance;
        GD.Print($"CTL01_PILLAR clear camDist={clear:F2}");
        await Shot("ctl01-pillar-clear.png");

        bool pass = near <= 1.6f && clear >= 3.4f;
        GD.Print($"CTL01_PILLAR {(pass ? "PASS" : "FAIL")} near={near:F2} clear={clear:F2}");
        GetTree().Quit(pass ? 0 : 1);
    }

    private async Task Shot(string fileName)
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var image = GetViewport().GetTexture().GetImage();
        string path = ReportPaths.ShotFile(fileName);
        Error err = image.SavePng(path);
        GD.Print(err == Error.Ok ? $"CTL01_SHOT {path}" : $"CTL01_SHOT_FAILED {fileName} {err}");
    }

    private async Task Wait(float seconds)
    {
        await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
    }
}