using System.Threading.Tasks;
using DormitoryNotes.Core;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// 楼梯通行探针（`--stair-walk-probe`，dev-only GUI）：用与 P1a 同口径的
/// CharacterBody3D 胶囊（r0.35 / h1.7，mask=1 与玩家相同）按路点真实 MoveAndSlide：
///   2F 走廊东段 (13.6,-83.3) → 绕到北侧楼板 (z=-86) → 西行到 (8.3,-86) → 下到 2F 西端 (8.3,-83.3)
///   → 沿 3F 梯东行上到 3F (12.9,-83.3) → 3F 走廊 (14.5,-83.3)
///   → 同样绕北侧楼板到 3F 西端 → 沿 4F 梯上到 4F (14.5,-83.3)。
/// 打印每到一个路点的位置；用于确认 2F→3F→4F 在真实碰撞下是否走得通。
/// </summary>
public partial class StairWalkProbe : Node
{
    public static bool IsRequested()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--stair-walk-probe")
                return true;
        }
        return false;
    }

    private sealed partial class Walker : CharacterBody3D
    {
        public Vector3[] Waypoints = System.Array.Empty<Vector3>();
        public int Index;
        public float Speed = 2.0f;
        public bool Fell;
        public float MaxY;

        public override void _PhysicsProcess(double delta)
        {
            MaxY = Mathf.Max(MaxY, GlobalPosition.Y);
            if (GlobalPosition.Y < -2f)
                Fell = true;
            if (Index >= Waypoints.Length)
            {
                Velocity = Vector3.Zero;
                MoveAndSlide();
                return;
            }
            Vector3 target = Waypoints[Index];
            Vector3 flat = new(target.X - GlobalPosition.X, 0, target.Z - GlobalPosition.Z);
            if (flat.Length() < 0.3f)
                Index++;
            Vector3 dir = flat.Length() > 0.001f ? flat.Normalized() : Vector3.Zero;
            Velocity = dir * Speed + new Vector3(0, Velocity.Y - 9.8f * (float)delta, 0);
            MoveAndSlide();
        }
    }

    public override void _Ready()
    {
        _ = Run();
    }

    private async Task Run()
    {
        var game = new GameManager { Name = "StairProbeGameManager" };
        var clock = new TimeManager { Name = "StairProbeClock" };
        AddChild(game);
        AddChild(clock);
        game.StartNewGame();
        AddChild(new World.DayNightLighting { Name = "StairProbeLighting" });
        AddChild(new World.EnvironmentManager { Name = "StairProbeEnvironment" });
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        var walker = new Walker
        {
            Name = "StairProbeWalker",
            Position = new Vector3(13.6f, 3.86f, -83.3f),
            Waypoints = new[]
            {
                new Vector3(13.6f, 0, -86.0f),  // 0 2F 走廊 → 北侧楼板
                new Vector3(8.3f, 0, -86.0f),   // 1 西行
                new Vector3(8.3f, 0, -83.3f),   // 2 下到 2F 西端（3F 梯脚）
                new Vector3(12.9f, 0, -83.3f),  // 3 沿 3F 梯上到 3F 板面
                new Vector3(14.5f, 0, -83.3f),  // 4 3F 走廊
                new Vector3(14.5f, 0, -86.0f),  // 5 3F 北侧楼板
                new Vector3(8.3f, 0, -86.0f),   // 6 西行
                new Vector3(8.3f, 0, -83.3f),   // 7 3F 西端（4F 梯脚）
                new Vector3(12.9f, 0, -83.3f),  // 8 沿 4F 梯上到 4F 板面
                new Vector3(14.5f, 0, -83.3f),  // 9 4F 走廊
            },
        };
        walker.AddChild(new CollisionShape3D
        {
            Name = "StairProbeShape",
            Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.7f },
        });
        AddChild(walker);

        int lastIndex = -1;
        float elapsed = 0f;
        while (elapsed < 40f && walker.Index < walker.Waypoints.Length && !walker.Fell)
        {
            await ToSignal(GetTree().CreateTimer(0.25f), SceneTreeTimer.SignalName.Timeout);
            elapsed += 0.25f;
            if (walker.Index != lastIndex)
            {
                lastIndex = walker.Index;
                Vector3 p = walker.GlobalPosition;
                GD.Print($"STAIR_WP {lastIndex}/10 pos=({p.X:F2},{p.Y:F2},{p.Z:F2}) t={elapsed:F1}s");
            }
        }
        Vector3 end = walker.GlobalPosition;
        bool ok = !walker.Fell && walker.Index >= walker.Waypoints.Length;
        GD.Print($"STAIR_WALK {(ok ? "PASS" : "FAIL")} index={walker.Index}/10 " +
                 $"end=({end.X:F2},{end.Y:F2},{end.Z:F2}) maxY={walker.MaxY:F2} fell={walker.Fell} t={elapsed:F1}s");
        GetTree().Quit(ok ? 0 : 1);
    }
}