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
        else if (P1fLightingScreenshot.IsRequested())
        {
            // P1f 第 20 批：昼夜光照渲染写回四时段实拍（--p1f-shot 门控，同款先例）
            AddChild(new P1fLightingScreenshot());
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

        // P1f A 块：昼夜光照渲染写回的可见灯件（路灯点光/教学楼走廊灯/夜景窗光覆盖片）
        BuildLightingProps(campus);

        // P1f B 块：判定件生产登记（门锚点/区域体积/区域注册表，不改判定逻辑）
        BuildSceneRegistration(campus);

        // P1f 余项（第 22 批）：OSS-05 雾粒子 GPUFog → GPUParticles3D 重做
        BuildFogParticles(campus);
    }

    /// <summary>
    /// P1f 余项（第 22 批）：OSS-05 操场地面雾（源仓 CampusBuilder 实例化 MirzaBeig
    /// GPU-Fog-Particles 的 Ground Fog.prefab，Unlicense 公有领域）→ Godot GPUParticles3D 重做。
    ///
    /// 参数直译表（源 = Assets/ThirdParty/GPUFog/Ground Fog.prefab + Fog Large.mat）：
    /// - startLifetime 4~10s（minMaxState=3 两常量随机）→ Lifetime=10 + LifetimeRandomness=0.6
    /// - startSize 1~3 → ScaleAmountMin/Max=1/3
    /// - EmissionModule rateOverTime=10/s → Amount=10×平均寿命7≈70（并发换算注记）
    /// - startSpeed=0、startColor=白 → 初速 0、白粒子
    /// - ShapeModule type=5(Box) m_Scale=(5,1,5) → EmissionBoxSize=(2.5,0.5,2.5)
    ///   （Godot 语义为盒半尺寸 extents，源仓 5×1×5 的对半换算）
    /// - prewarm=1/looping=1 → Preprocess=10（预填一整轮寿命）
    /// - 材质 _Float0=0.38 + _ALPHABLEND_ON → 粒子 alpha=0.38（可见度承载）
    ///
    /// **无对应项注记**（不臆造）：GPUFog 专有 shader 的程序化噪声
    /// （Simple/Voronoi/SoftParticles/CameraFade）无 Godot 对应——以 unshaded 半透明
    /// 白色 billboard QuadMesh 承载；噪声纹理与观感候 P2 资产批 / Play 反馈
    /// （源仓 CampusBuilder 同注「范围/强度候 Play 反馈（V 编号）」）。
    /// spike 无操场（P0 自定布局）——摆放点与铺展范围为 spike 自定，
    /// 实例化 scale 语义（源仓操场适配值 28,1,20）以节点 Scale 直给等价。
    /// </summary>
    private void BuildFogParticles(Node3D campus)
    {
        var fog = new GpuParticles3D
        {
            Name = "ExtFog_Ground_Campus",
            Amount = 70,
            Lifetime = 10f,
            Preprocess = 10f, // 源 prewarm：挂树即满场（截图无需等动画热身）
            Emitting = true,
            Position = new Vector3(6f, 0.25f, -30f), // spike 自定：主干道东侧空地
            Scale = new Vector3(10f, 1f, 8f),        // spike 自定铺展（源仓操场 28,1,20）
        };

        var process = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(2.5f, 0.5f, 2.5f), // 源盒 5×1×5 的半尺寸
            Direction = new Vector3(0f, 1f, 0f),
            Spread = 180f,          // startSpeed=0：方向无驱动意义，全域均匀即可
            InitialVelocityMin = 0f,
            InitialVelocityMax = 0f,
            Gravity = new Vector3(0f, 0f, 0f),
            LifetimeRandomness = 0.6f, // 源 startLifetime 4~10：10×(1-0.6×rand)
            ScaleMin = 1f,             // startSize 1~3 直译
            ScaleMax = 3f,
        };
        fog.ProcessMaterial = process;

        // 粒子外观：unshaded 半透明白色 billboard 面（GPUFog Textureless shader 的
        // Godot 承载——alpha=0.38 取自源材质 _Float0；噪声/软粒子候资产批）
        var quad = new QuadMesh { Size = new Vector2(1f, 1f) };
        var surfMat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = new Color(1f, 1f, 1f, 0.38f),
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
        };
        quad.Material = surfMat;
        fog.DrawPass1 = quad;

        campus.AddChild(fog);
        BuiltCount++;
    }

    /// <summary>
    /// P1f B 块生产登记（P1c/P1e 留的接线口径在此闭环，判定逻辑零改动）：
    /// - AreaRegistry：区域注册表挂树（SaveSystem.CanManualSave 主路径的 Instance 依赖）
    /// - 宿舍门锚点：SpawnAnchors.DoorKey 登记——SaveSystem.DistanceToDormitoryDoor
    ///   数据源（未登记＝源仓「门没摆」-1）
    /// - DormitoryZone 触发盒：宿舍楼楼前广场（兼容层：自身触发盒 OR AreaRegistry
    ///   宿舍语义区，双路 OR 的「楼前广场」半边）
    /// - AreaVolume 宿舍楼门厅 / 教学楼门厅：A 期语义区单元（玩家进楼后精确接管）
    ///   Area3D+CollisionShape3D 的父子形态与 Configure 用法＝AreaVolume 文件头示例
    /// </summary>
    private void BuildSceneRegistration(Node3D campus)
    {
        var registry = new Core.AreaRegistry { Name = "AreaRegistry" };
        AddChild(registry); // 判定件单例挂树（Node 形态，P1c 迁移注记口径）

        // 宿舍门锚点（宿舍楼南面门口）
        var door = new Node3D { Name = "DormitoryDoor" };
        door.Position = new Vector3(16, 0, -78.5f);
        campus.AddChild(door);
        Core.SpawnAnchors.Register(Core.SpawnAnchors.DoorKey, door);

        // 宿舍楼楼前广场触发盒（DormitoryZone 兼容层）
        var dormZoneArea = new Area3D { Name = "DormitoryZone" };
        dormZoneArea.Position = new Vector3(16, 3, -76);
        dormZoneArea.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(26, 6, 14) },
        });
        dormZoneArea.AddChild(new World.DormitoryZone { Name = "DormitoryZoneNode" });
        campus.AddChild(dormZoneArea);

        // 宿舍楼门厅（AreaVolume A 期语义区）
        var dormHallArea = new Area3D { Name = "Area_Dorm1F_Hall" };
        dormHallArea.Position = new Vector3(16, 2.5f, -78);
        dormHallArea.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(10, 5, 6) },
        });
        var dormHall = new World.AreaVolume { Name = "DormHallVolume" };
        dormHallArea.AddChild(dormHall);
        dormHall.Configure(Core.AreaKind.DormitoryHall, 0, "宿舍楼");
        campus.AddChild(dormHallArea);

        // 教学楼门厅
        var teachHallArea = new Area3D { Name = "Area_Teach1F_Hall" };
        teachHallArea.Position = new Vector3(-14, 2.5f, -53);
        teachHallArea.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(10, 5, 6) },
        });
        var teachHall = new World.AreaVolume { Name = "TeachHallVolume" };
        teachHallArea.AddChild(teachHall);
        teachHall.Configure(Core.AreaKind.TeachingBuildingHall, 0, "教学楼");
        campus.AddChild(teachHallArea);
    }

    /// <summary>
    /// P1f A 块灯件摆放（spike 场景生产登记，P1c 留的接线口径在此闭环）：
    /// - 路灯点光：名含 Lamp 的灯头下挂 Light3D 名 "Light"——DayNightLighting
    ///   路灯收集/夜间点亮/距离分层（M5·B3 A案-1）由此可辨
    /// - 教学楼走廊灯：容器名含"教学楼"+子 Light3D 名 "Light"（走廊灯收集判据。
    ///   spike 楼体节点名是英文 TeachingBuilding——场景侧以中文名容器适配，
    ///   不改 DayNightLighting 的源仓判据）
    /// - 夜景窗光覆盖片：MeshInstance3D 名前缀 WGlowT_/WGlowD_ 是分组凭证
    ///   （E1 分档灭灯：教学楼 22:30 / 宿舍 23:30）。门卫室 WGlowG spike 未建
    ///   门卫室建筑——不发明建筑，收集为空走源仓安静回退，候场景批补
    /// </summary>
    private void BuildLightingProps(Node3D campus)
    {
        // 教学楼走廊灯 ×2（楼体南面门两侧，守卫夜巡照明口径）
        for (int i = 0; i < 2; i++)
        {
            var lamp = new Node3D { Name = $"教学楼_走廊灯_{i:00}" };
            lamp.Position = new Vector3(-14 + (i == 0 ? -6 : 6), 4.5f, -53f);
            var light = new OmniLight3D
            {
                Name = "Light",
                LightColor = new Color("ffe9c8"),
                OmniRange = 16f, // spike 场景自定照距（非 Unity 直译；观感候 P5 走查）
                LightEnergy = 0f, // 昼夜开关与强度由 DayNightLighting 写回
                ShadowEnabled = false,
            };
            lamp.AddChild(light);
            campus.AddChild(lamp);
            BuiltCount++;
        }

        // 教学楼南立面窗光 ×2（z=-54 面）
        campus.AddChild(GeometryKit.Box("WGlowT_0", new Vector3(2.4f, 1.4f, 0.12f),
            new Vector3(-19, 5.5f, -53.9f), GeometryKit.Glow("WindowGlow", new Color("ffdca8"), 3f)));
        campus.AddChild(GeometryKit.Box("WGlowT_1", new Vector3(2.4f, 1.4f, 0.12f),
            new Vector3(-9, 5.5f, -53.9f), GeometryKit.Glow("WindowGlow", new Color("ffdca8"), 3f)));

        // 宿舍楼南立面窗光 ×2（z=-79 面）
        campus.AddChild(GeometryKit.Box("WGlowD_0", new Vector3(2f, 1.2f, 0.12f),
            new Vector3(11, 6.5f, -78.9f), GeometryKit.Glow("WindowGlow", new Color("ffdca8"), 3f)));
        campus.AddChild(GeometryKit.Box("WGlowD_1", new Vector3(2f, 1.2f, 0.12f),
            new Vector3(21, 6.5f, -78.9f), GeometryKit.Glow("WindowGlow", new Color("ffdca8"), 3f)));
        BuiltCount += 4;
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
        var head = GeometryKit.Box(name + "_Head", new Vector3(0.5f, 0.3f, 0.5f), basePos + new Vector3(0, 4.35f, 0),
            GeometryKit.Glow("LampGlow", new Color("ffd9a0"), 2.0f));
        parent.AddChild(head);

        // P1f A 块：路灯点光（灯头下挂 Light3D 名 "Light"——DayNightLighting 收集口径）
        var light = new OmniLight3D
        {
            Name = "Light",
            LightColor = new Color("ffd9a0"), // 灯头发光同色（spike 场景自定件）
            OmniRange = 14f,                   // spike 场景自定照距（非 Unity 直译；观感候 P5）
            LightEnergy = 0f,                  // 昼夜开关与距离分层由 DayNightLighting 写回
            ShadowEnabled = false,
        };
        head.AddChild(light);
        BuiltCount += 3;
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
