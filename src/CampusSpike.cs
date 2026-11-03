using Godot;
using System.Collections.Generic;

namespace DormitoryNotes.Spike;

/// <summary>
/// P0 spike 主构建器 —— Unity 仓 SceneSetupTool/CampusBuilder 的最小语义移植。
/// 验证唯一结构性赌注：校园 100% 程序化构建在 Godot 运行时成立。
/// 布局为 spike 自定（南门→主干道→教学楼→食堂→宿舍楼），不对应 Unity 场景真实坐标。
/// </summary>
public partial class CampusSpike : Node3D
{
    public int BuiltCount { get; private set; }

    /// <summary>自检走点（南门→主干道→教学楼门前→回主干道→宿舍门前），y=地面。</summary>
    public Vector3[] Waypoints { get; } = new Vector3[]
    {
        new(0, 0, 2),      // 南门内
        new(0, 0, -30),    // 主干道中段
        new(-14, 0, -52),  // 教学楼门前
        new(0, 0, -52),    // 回主干道
        new(16, 0, -78),   // 宿舍楼门前
    };

    public override void _Ready()
    {
        BuildEnvironment();
        BuildCampus();
        SpawnPlayer();

        if (DisplayServer.GetName() == "headless")
        {
            AddChild(new SpikeSelfTest());
            AddChild(new P1aSelfTest()); // P1a 纯逻辑断言（EventBus/TimeRules），全过打 P1A_PASS
        }
        else if (P1eHudScreenshot.IsRequested())
        {
            // P1e 第 12 批：HUD 渲染验证模式（--p1e-shot 用户参数门控；
            // 默认路径零变化，spike 既有行为不动）
            AddChild(new P1eHudScreenshot());
        }

        GD.Print($"SPIKE_BUILT nodes={BuiltCount}");
    }

    // —— 环境（对应 Unity 仓 DayNightLighting 的 spike 等价物：白昼一档） ——

    private void BuildEnvironment()
    {
        var sun = new DirectionalLight3D
        {
            Name = "SunLight",
            RotationDegrees = new Vector3(-50, -30, 0),
            LightEnergy = 1.2f,
            ShadowEnabled = true,
        };
        AddChild(sun);
        BuiltCount++;

        var worldEnv = new WorldEnvironment
        {
            Name = "WorldEnvironment",
            Environment = new Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = new Color("87a5c4"),
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color("b8c4d4"),
                AmbientLightEnergy = 1.0f,
            },
        };
        AddChild(worldEnv);
        BuiltCount++;
    }

    // —— 校园（纯色盒/柱 + 同尺寸静态碰撞，随建随挂） ——

    private void BuildCampus()
    {
        var campus = new Node3D { Name = "Campus" };
        AddChild(campus);

        // 地表与主干道
        Slab(campus, "Ground", new Vector3(120, 0.2f, 170), new Vector3(0, -0.1f, -50),
            GeometryKit.Solid("Ground", new Color("7a8568")));
        Slab(campus, "MainRoad", new Vector3(6, 0.06f, 104), new Vector3(0, 0.03f, -50),
            GeometryKit.Solid("MainRoad", new Color("565d66")));

        // 南门（门柱×2 + 横梁）
        Pillar(campus, "SouthGate_PostL", new Vector3(0.8f, 3.2f, 0.8f), new Vector3(-5, 1.6f, 0),
            GeometryKit.Solid("GateConcrete", new Color("9a9a94")));
        Pillar(campus, "SouthGate_PostR", new Vector3(0.8f, 3.2f, 0.8f), new Vector3(5, 1.6f, 0),
            GeometryKit.Solid("GateConcrete", new Color("9a9a94")));
        Slab(campus, "SouthGate_Beam", new Vector3(10.8f, 0.6f, 0.8f), new Vector3(0, 3.5f, 0),
            GeometryKit.Solid("GateConcrete", new Color("9a9a94")));

        // 教学楼（西）+ 食堂（东）+ 宿舍楼（东北）
        Building(campus, "TeachingBuilding", new Vector3(24, 9, 12), new Vector3(-14, 0, -60),
            GeometryKit.Solid("BuildingTeaching", new Color("c3b7a3")));
        Building(campus, "Canteen", new Vector3(14, 5, 10), new Vector3(18, 0, -45),
            GeometryKit.Solid("BuildingCanteen", new Color("a8b8c8")));
        Building(campus, "DormitoryBuilding", new Vector3(20, 12, 12), new Vector3(16, 0, -85),
            GeometryKit.Solid("BuildingDormitory", new Color("b7a8a8")));

        // 主干道路灯 ×4（对应 Unity 仓 PropBuilder 路灯 + LampGlow 发光语义）
        for (int i = 0; i < 4; i++)
        {
            float z = -15 - 10 * i;
            float x = (i % 2 == 0) ? -4 : 4;
            Lamp(campus, $"Lamp_{i:00}", new Vector3(x, 0, z));
        }
    }

    private void Slab(Node3D parent, string name, Vector3 size, Vector3 pos, StandardMaterial3D mat)
    {
        parent.AddChild(GeometryKit.Box(name, size, pos, mat));
        parent.AddChild(GeometryKit.StaticBox(name + "_Collider", size, pos));
        BuiltCount += 2;
    }

    private void Pillar(Node3D parent, string name, Vector3 size, Vector3 pos, StandardMaterial3D mat)
    {
        parent.AddChild(GeometryKit.Box(name, size, pos, mat));
        parent.AddChild(GeometryKit.StaticBox(name + "_Collider", size, pos));
        BuiltCount += 2;
    }

    private void Building(Node3D parent, string name, Vector3 size, Vector3 basePos, StandardMaterial3D mat)
    {
        Vector3 center = basePos + new Vector3(0, size.Y / 2f, 0);
        parent.AddChild(GeometryKit.Box(name, size, center, mat));
        parent.AddChild(GeometryKit.StaticBox(name + "_Collider", size, center));

        // 屋檐收边（对应 M5·A1 勒脚/檐口微调语义的 spike 存在性占位）
        Vector3 trimSize = size + new Vector3(0.4f, 0.5f, 0.4f);
        Vector3 trimPos = center + new Vector3(0, size.Y / 2f, 0);
        parent.AddChild(GeometryKit.Box(name + "_RoofTrim", trimSize, trimPos,
            GeometryKit.Solid("RoofTrim", new Color("6e5148"))));
        BuiltCount += 3;
    }

    private void Lamp(Node3D parent, string name, Vector3 basePos)
    {
        parent.AddChild(GeometryKit.Cylinder(name + "_Post", 4.2f, 0.25f, basePos + new Vector3(0, 2.1f, 0),
            GeometryKit.Solid("LampPost", new Color("3c4048"))));
        parent.AddChild(GeometryKit.Box(name + "_Head", new Vector3(0.5f, 0.3f, 0.5f), basePos + new Vector3(0, 4.35f, 0),
            GeometryKit.Glow("LampGlow", new Color("ffd9a0"), 2.0f)));
        BuiltCount += 2;
    }

    // —— 玩家 ——

    private void SpawnPlayer()
    {
        var player = new FirstPersonController { Name = "Player" };
        var shape = new CollisionShape3D
        {
            Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.7f },
        };
        var camera = new Camera3D { Name = "Camera3D", Position = new Vector3(0, 0.6f, 0), Current = true };

        player.AddChild(shape);
        player.AddChild(camera);
        player.Position = new Vector3(0, 1.0f, 4); // 南门外起步，面向 -Z
        AddChild(player);
        BuiltCount++;
    }
}
