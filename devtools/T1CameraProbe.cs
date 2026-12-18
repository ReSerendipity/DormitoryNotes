using System.Threading.Tasks;
using DormitoryNotes.Core;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// T1 相机窄空间收臂/收侧偏取证：`--t1-cam-probe`（dev-only，GUI）。
/// 用移动端越肩机位（60°、侧偏 0.50、距 4.0m）依次站到 2026-12-16 真机出问题的 4 个点位
/// （2F 走廊朝东、3F 梯口朝西、医务室朝西、广播室朝东），打印收臂后的距离/侧偏并落截图。
/// 判据：每点 camDist 被收短或 camSide 被收到墙前，截图不再是整屏/半屏墙面。
/// 默认路径零变化（不传参不进）。
/// </summary>
public partial class T1CameraProbe : Node
{
    private static readonly (string Name, Vector3 Pos, float Yaw)[] Spots =
    {
        // 交接文档 §8 T1 的 4 个原点位（存档里的位置）
        ("t1-2f-corridor", new Vector3(15.5f, 3.85f, -83.3f), -90f),
        ("t1-3f-landing", new Vector3(13.8f, 6.85f, -83.3f), 90f),
        ("t1-clinic", new Vector3(-28.4f, 0.85f, -62.0f), 90f),
        ("t1-broadcast", new Vector3(4.3f, 0.85f, -24.0f), -90f),
        // 补充：走廊中段 / 小房间内部贴墙（原存档点位在门口外侧，复现不了室内贴墙）
        ("t1-2f-corridor-mid", new Vector3(18.0f, 3.85f, -83.0f), -90f),
        ("t1-clinic-in", new Vector3(-33.0f, 0.85f, -62.4f), -90f),
        ("t1-clinic-in-n", new Vector3(-33.0f, 0.85f, -62.6f), 0f),
        ("t1-broadcast-in", new Vector3(6.25f, 0.85f, -24.0f), 90f),
        ("t1-broadcast-in-n", new Vector3(7.0f, 0.85f, -23.6f), 0f),
        // 遗留后修（3F/4F 梯改薄踏板）：走 2F 梯途中 / 梯顶的平台视角——确认人头不再穿进 3F 踏步
        ("t1-2f-stairs-mid", new Vector3(11.2f, 2.54f, -83.3f), -90f),
        ("t1-2f-stairs-top", new Vector3(12.3f, 3.51f, -83.3f), -90f),
        ("t1-2f-platform-lookw", new Vector3(14.5f, 3.85f, -83.3f), 90f),
        // 4F 走廊（T7 #1 补细节前后对照）
        ("t1-4f-corridor", new Vector3(14.5f, 9.85f, -83.3f), -90f),
        ("t1-4f-404", new Vector3(22.8f, 9.85f, -83.0f), -90f),
        ("t1-4f-notice", new Vector3(18.6f, 9.85f, -83.55f), 180f),
        ("t1-4f-firebox", new Vector3(15.5f, 9.85f, -83.55f), 180f),
        // T7 #2：宿舍楼前「领被褥」摊位 + 后勤老师 NPC_Logistics
        ("t7-logistics", new Vector3(22.3f, 0.85f, -73.2f), 0f),
    };

    public static bool IsRequested()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--t1-cam-probe")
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
        var game = new GameManager { Name = "T1ProbeGameManager" };
        var clock = new TimeManager { Name = "T1ProbeClock" };
        AddChild(game);
        AddChild(clock);
        game.StartNewGame();
        AddChild(new World.DayNightLighting { Name = "T1ProbeLighting" });
        AddChild(new World.EnvironmentManager { Name = "T1ProbeEnvironment" });

        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        FirstPersonController player = GetNode<FirstPersonController>("../Player");
        PlayerAvatar? avatar = player.GetNodeOrNull<PlayerAvatar>("PlayerAvatar");
        if (avatar == null)
        {
            GD.Print("T1_PROBE avatar missing");
            GetTree().Quit(1);
            return;
        }

        clock.AdvanceMinutes(600 - clock.CurrentTime); // 10:00 白天
        // 与真机一致：移动端越肩（60°、侧偏 0.50、距 4.0m）。
        avatar.EnableThirdPerson(true);
        avatar.SetMobileThirdPerson(true);

        foreach (var (name, pos, yaw) in Spots)
        {
            // 室内点位跨房间瞬移会被 Teleport 的墙挡住，走 ProbeTeleport（同 WO-00 探针口径）。
            player.ProbeTeleport(pos, yaw);
            await Wait(1.4f); // 收快放慢：等贴墙距离收敛 + 画面稳定
            GD.Print($"T1_PROBE {name} pos=({pos.X:F1},{pos.Y:F2},{pos.Z:F1}) yaw={yaw:F0} " +
                     $"camDist={avatar.DebugCameraDistance:F2} camSide={avatar.DebugCameraSide:F2}");
            DumpRays(player, pos, yaw);
            await Shot(name + ".png");
        }

        GD.Print("T1_PROBE_DONE");
        GetTree().Quit(0);
    }

    /// <summary>调试：头高向四面各打一条 6m 射线，打印撞到的碰撞体名/距离/命中点，查「视觉有墙、碰撞没墙」。</summary>
    private void DumpRays(FirstPersonController player, Vector3 pos, float yaw)
    {
        var space = player.GetWorld3D().DirectSpaceState;
        Vector3 head = pos + new Vector3(0f, 0.55f, 0f);
        var exclude = new Godot.Collections.Array<Rid> { player.GetRid() };
        (string tag, Vector3 dir)[] dirs =
        {
            ("+X", Vector3.Right), ("-X", Vector3.Left), ("+Z", Vector3.Back), ("-Z", Vector3.Forward),
        };
        foreach (var (tag, dir) in dirs)
        {
            var q = PhysicsRayQueryParameters3D.Create(head, head + dir * 6f, uint.MaxValue, exclude);
            q.HitFromInside = true;
            var hit = space.IntersectRay(q);
            if (hit.Count == 0)
            {
                GD.Print($"T1_RAY {tag} none");
                continue;
            }
            Vector3 p = (Vector3)hit["position"];
            string collider = hit["collider"].As<Node>()?.Name.ToString() ?? "?";
            GD.Print($"T1_RAY {tag} hit={collider} d={(p - head).Length():F2} at=({p.X:F2},{p.Y:F2},{p.Z:F2})");
        }

        // 复算收臂球扫掠：打印球停在哪儿、贴到的是哪个碰撞体。
        Basis basis = player.GlobalTransform.Basis;
        var sphere = new SphereShape3D { Radius = 0.28f };
        Vector3 offset = basis * new Vector3(0.50f, 0f, 4.0f);
        var sp = new PhysicsShapeQueryParameters3D
        {
            Shape = sphere, Transform = new Transform3D(Basis.Identity, head), Motion = offset,
            CollisionMask = uint.MaxValue, Exclude = exclude,
        };
        float[] cast = space.CastMotion(sp);
        float frac = cast.Length > 0 ? Mathf.Clamp(cast[0], 0f, 1f) : 1f;
        var rest = new PhysicsShapeQueryParameters3D
        {
            Shape = sphere, Transform = new Transform3D(Basis.Identity, head + offset * frac),
            CollisionMask = uint.MaxValue, Exclude = exclude,
        };
        var restHit = space.GetRestInfo(rest);
        string restName = restHit.Count > 0
            ? (restHit["collider"].As<Node>()?.Name.ToString() ?? "?") : "none";
        GD.Print($"T1_SPHERECAST frac={frac:F3} rest={restName}");
    }

    private async Task Shot(string fileName)
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var image = GetViewport().GetTexture().GetImage();
        string path = ReportPaths.ShotFile(fileName);
        Error err = image.SavePng(path);
        GD.Print(err == Error.Ok ? $"T1_SHOT {path}" : $"T1_SHOT_FAILED {fileName} {err}");
    }

    private async Task Wait(float seconds)
    {
        await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
    }
}