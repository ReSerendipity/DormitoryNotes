using Godot;
using System.Collections.Generic;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using DormitoryNotes.NPC;
using DormitoryNotes.Player;
using DormitoryNotes.UI;

namespace DormitoryNotes.Spike;

/// <summary>
/// P0 spike 主构建器 —— Unity 仓 SceneSetupTool/CampusBuilder 的最小语义移植。
/// 验证唯一结构性赌注：校园 100% 程序化构建在 Godot 运行时成立。
/// 布局为 spike 自定（南门→主干道→教学楼→食堂→宿舍楼），不对应 Unity 场景真实坐标。
/// P2 场景接线批起：本类持有 ContentAssets 物化的内容库（27 资产），并按 Unity
/// SceneSetupTool 的摆位数据直译落六名命名 NPC（见 BuildNamedStudents 映射注记）。
/// </summary>
public partial class CampusSpike : Node3D
{
    public int BuiltCount { get; private set; }

    /// <summary>场景内容库（27 资产，P2 物化；headless 自检与 GUI 运行期共用）。</summary>
    public ContentLibrary Library { get; private set; } = null!;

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
        // P2 场景接线批：内容库先行物化（命名 NPC 与后续系统接线都从它取资产；
        // 坏定义不静默——逐条吵出；幂等观测量在 P1aSelfTest 的 P2Content 段对账）
        var contentErrors = new List<string>();
        var library = new ContentLibrary();
        ContentAssets.EnsureAll(library, contentErrors);
        Library = library;
        foreach (string error in contentErrors)
            GD.PrintErr($"[P2Scene] {error}");

        BuildEnvironment();
        BuildCampus();
        SpawnPlayer();

        if (DisplayServer.GetName() == "headless")
        {
            if (Audit.SceneWiringAudit.IsRequested())
            {
                // P3 审计链（批 1）：独立入口，不跑 P1a/SPIKE 自检，避免共用单例互扰；
                // 装运行栈（与 GUI 同一 MountRuntimeSystems），审计对真接线判真伪
                MountRuntimeSystems();
                AddChild(new Audit.SceneWiringAudit { Name = "SceneWiringAudit" });
            }
            else
            {
                AddChild(new SpikeSelfTest());
                AddChild(new P1aSelfTest()); // P1a 纯逻辑断言（EventBus/TimeRules），全过打 P1A_PASS
            }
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
        else if (P2SceneScreenshot.IsRequested())
        {
            // P2 场景接线批：命名 NPC 摆位实拍（--p2w-shot 门控，同款先例）
            AddChild(new P2SceneScreenshot());
        }
        else if (P3GuiEvidence.IsRequested())
        {
            // 第三轮 GUI 证据链：完整运行栈 + 真实输入路径（--p3-evidence 门控）
            MountRuntimeSystems();
            AddChild(new P3GuiEvidence { Name = "P3GuiEvidence" });
        }
        else
        {
            // P2 场景接线批（块 2 起）：纯 GUI 运行态装配（Unity CreateSystems/CreateUI
            // 的 spike 子集，逐块生长——本块：GameManager/Time/压力/理智 + 背包/交互 + HUD）
            MountRuntimeSystems();
        }

        GD.Print($"SPIKE_BUILT nodes={BuiltCount}");
    }

    // ──────────────────────────────────────────────
    // 运行期系统装配（P2 场景接线批；仅纯 GUI 分支——headless 走自检夹具自建自毁，
    // P1e/P1f/P2w 实拍各自搭演示场，都不受本装配干扰）
    // ──────────────────────────────────────────────

    /// <summary>
    /// 块 2（第 29 批）：基础运行栈 + 背包接 P2 目录。接线前后：
    /// 前——GUI 无任何系统（走点外的纯场景），背包不存在，存档读档的物品
    /// id→资产解析没有目录可走；后——玩家挂 InventorySystem/InteractionSystem，
    /// InventorySystem.BindCatalog(场景库物品目录)：Tab 背包显示真实物品，
    /// 存档 id 往返经目录还原（Unity WireInventory 等价：_catalog 序列化注入）。
    /// 块 3（第 30 批）：DialogueSystem/QuestManager/ErrandManager + 跑腿目录接线。
    /// 前——对话跑腿选项恒不可见不可选（候批注记路径）；后——周远/李笑/赵磊的
    /// 接/交选项按时段窗口真实门控，接单占 HUD 任务槽（QuestManager 显示真跑腿）。
    /// 块 4（第 31 批）：SocialEventDirector + 事件池接线（EndingPanel 社交计数）。
    /// 块 5（第 33 批）：Unity CreateSystems 其余已迁移系统全量接入 + 主面板族 +
    /// 开机走 MainMenu 态（Unity Setup 语义；此前直切 Playing）。前后：前——暂停/
    /// 存档/静音/昼夜在 GUI 全无宿主（各系统不挂树，行为只能 headless 夹具内证）；
    /// 后——Violation/Punishment/Environment/Audio(素材槽空——不引资源纪律)/
    /// DayNight/Dirt/Duty/Money/Academic/Diary/Save 全走真实实例，主菜单/暂停/
    /// 存读/设置/结局面板齐备，Esc 暂停、宿舍半径手动存档、静音、昼夜推进即开即用。
    /// 未迁移件：无（CurfewSystem/DarknessDrain/DelusionSystem/DebugTool 已在前三批落地，
    /// InfoSystem 由情报批补齐）。
    /// </summary>
    private void MountRuntimeSystems()
    {
        var game = new GameManager { Name = "GameManager" };
        AddChild(game);
        AddChild(new TimeManager { Name = "TimeManager" });
        AddChild(new PressureManager { Name = "PressureManager" });
        AddChild(new SanityManager { Name = "SanityManager" });
        AddChild(new ViolationManager { Name = "ViolationManager" });
        AddChild(new PunishmentSystem { Name = "PunishmentSystem" });
        AddChild(new World.EnvironmentManager { Name = "EnvironmentManager" });
        AddChild(new World.AudioManager { Name = "AudioManager" }); // 素材槽空：不引音频资源纪律，静音/增益照常
        var lightingNode = new World.DayNightLighting { Name = "DayNightLighting" };
        AddChild(lightingNode);
        // 直迁批（第 35 批）：黑暗侵蚀挂昼夜节点下（Unity 同物体组件的父子等价）
        lightingNode.AddChild(new World.DarknessDrain { Name = "DarknessDrain" });
        // 直迁批（第 36 批）：臆想系统接入（Unity CreateSystems 同位，DarknessDrain 之后）
        AddChild(new DormitoryNotes.Pressure.DelusionSystem { Name = "DelusionSystem" });
        AddChild(new DirtSystem { Name = "DirtSystem" });
        AddChild(new DutySystem { Name = "DutySystem" });
        // 直迁批（第 34 批）：宵禁系统接入（Unity CreateSystems 同位，Duty 之后）
        AddChild(new CurfewSystem { Name = "CurfewSystem" });
        AddChild(new MoneySystem { Name = "MoneySystem" });
        AddChild(new AcademicSystem { Name = "AcademicSystem" });
        AddChild(new DiarySystem { Name = "DiarySystem" });
        // 情报批（第 38 批）：情报账本接入（Unity CreateSystems 同位，Diary 之后 / Save 之前）
        AddChild(new InfoSystem { Name = "InfoSystem" });
        AddChild(new SaveSystem { Name = "SaveSystem" });

        var dialogue = new DormitoryNotes.NPC.DialogueSystem { Name = "DialogueSystem" };
        AddChild(dialogue);
        var quest = new DormitoryNotes.Quest.QuestManager { Name = "QuestManager" };
        // 场景接线批（源仓 SceneSetupTool 的四个目标点写入）：
        // 修复前四个 [Export] 留空 → _Ready 对每个时段打印「未配置目标点，已跳过」，
        // 任务距离事件永不发出；修复后按锚点表取实际门口/操场位置。
        quest.ConfigureTargets(
            ResolveAnchorOrNull(Core.SpawnAnchors.ClassroomDoorKey),
            ResolveAnchorOrNull(Core.SpawnAnchors.TrackCenterKey),
            ResolveAnchorOrNull(Core.SpawnAnchors.DoorKey),
            ResolveAnchorOrNull(Core.SpawnAnchors.CanteenDoorKey));
        AddChild(quest);

        var errandBoard = new ErrandManager { Name = "ErrandManager" };
        errandBoard.BindCatalog(Library.ErrandCatalog); // 先绑再挂树：_Ready 体检要看到目录
        AddChild(errandBoard);

        // 块 4（第 31 批）：社交事件池接线。前——日常插曲零触发、结局社交计数
        // 走 null 回退恒 0；后——换日确定性取样结算（信任/理智/压抑/通知），
        // EndingPanel 的"社交参与"读 TriggeredCount 不再取 0。
        var socialDirector = new DormitoryNotes.NPC.SocialEventDirector { Name = "SocialEventDirector" };
        socialDirector.BindCatalog(Library.SocialEventCatalog);
        AddChild(socialDirector);

        // 直迁批（第 37 批）：调试工具——开发态门控（OS.IsDebugBuild，Unity Editor/
        // Development Build 对应物），release 出货不装，不污染正式运行路径
        if (DebugTool.IsDevBuild)
            AddChild(new DebugTool { Name = "DebugTool" });

        var player = GetNode<FirstPersonController>("Player");
        var inventory = new InventorySystem { Name = "InventorySystem" };
        player.AddChild(inventory);
        inventory.BindCatalog(Library.ItemCatalog);
        var interaction = new InteractionSystem { Name = "InteractionSystem" };
        player.AddChild(interaction);

        // HUD + 面板族（P1e 建造器；建造序照源仓：Inventory→MainMenu→Pause→Save→
        // Settings→Ending，Ending 后建盖上；主菜单/暂停面板持有覆盖层引用）
        HudCanvasBuilder.Build(this);
        var panels = GetNode<CanvasLayer>("PanelsCanvas");
        HudCanvasBuilder.BuildInventoryPanel(panels);
        UI.SavePanel savePanel = HudCanvasBuilder.BuildSavePanel(panels);
        UI.SettingsPanel settings = HudCanvasBuilder.BuildSettingsPanel(panels);
        UI.EndingPanel endingPanel = HudCanvasBuilder.BuildEndingPanel(panels);
        HudCanvasBuilder.BuildMainMenuPanel(panels, savePanel, settings, endingPanel);
        HudCanvasBuilder.BuildPausePanel(panels, savePanel, settings);

        // 开机停 MainMenu 态（GameManager 默认态，Unity Setup 语义）——不调
        // StartNewGame：MainMenuPanel 状态驱动自动打开，点「新开局」进 Playing；
        // 此前块 2~4 直切 Playing 的旧行为随之取消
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
        // 第三轮 B3：教学楼/宿舍楼按源仓 InteriorKit 补正面门洞（1.2×2.4）+ 贴墙内侧
        // 3.2m 门厅过渡；原先 Building() 的整箱碰撞把门洞做成实心，门厅语义区不可达。
        BuildingWithDoor(campus, "TeachingBuilding", new Vector3(24, 9, 12), new Vector3(-14, 0, -60),
            GeometryKit.Solid("BuildingTeaching", new Color("c3b7a3")));
        Building(campus, "Canteen", new Vector3(14, 5, 10), new Vector3(18, 0, -45),
            GeometryKit.Solid("BuildingCanteen", new Color("a8b8c8")));
        BuildingWithDoor(campus, "DormitoryBuilding", new Vector3(20, 12, 12), new Vector3(16, 0, -85),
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

        // P2 场景接线：六名命名 NPC 按 Unity 摆位数据映射落位
        BuildNamedStudents(campus);

        // P2 场景接线·取物点块：六处 ErrandItemSource 按 Unity PropBuilder 数据映射落位
        BuildErrandSources(campus);
    }

    // ──────────────────────────────────────────────
    // 跑腿取物点（Unity PropBuilder.BuildErrandSources/BuildHelpErrandSources/
    // BuildT5bErrandSources 直译；第 32 批）
    // ──────────────────────────────────────────────

    /// <summary>
    /// 六处取物点摆位（Unity 源仓数据直译 + spike 锚点映射，映射规则同命名 NPC 批：
    /// 各取物点按其 Unity 语义锚的局部系偏移落位）。
    /// Unity 源值：早餐窗口 (35.3,0,22) 贴食堂西墙（墙面 x≈35.5，门 z=26——窗口在门南 4m、
    /// 必经门侧）；便当柜 (35.3,0,16) 同墙（窗口南 6m）；占座条/作业纸/值日表三柱
    /// (−28.5,0,16/30/38) 沿教学楼东侧步道（间距 14/8）；包裹 (6,0,38) 宿舍广场东南
    /// （离主楼门 >5m、不压主干道）。
    /// spike 映射：食堂西墙（朝主干道，Unity 同侧语义）↔ spike 食堂西脸 x=11，
    /// 沿墙 z 由 Unity 门 z=26 ↔ spike 墙中心 z=−45 推得（22→−41、16→−35）；
    /// 教学步道线 x=−28.5 ↔ spike 主干道西缘 x=−4.5（中心对齐 x=−0.5 会落路心挡
    /// 走点动线，退到路缘——与课代表右向残差同款待拍板注记），沿路 z 由教学楼门
    /// z≈10.2 ↔ spike 门前 z=−52 推得（16→−46.2、30→−32.2、38→−24.2，间距 14/8 保持）；
    /// 包裹柱按宿舍门局部系（前 5m/右 −4m）→ (20,0,−73.5)。
    /// 提示语/时段门控/关闭文案全部逐字（见各行）；构造=Unity 各 Box 尺寸/颜色直译。
    /// </summary>
    private void BuildErrandSources(Node3D campus)
    {
        var library = Library;

        // ── 早餐窗口（食堂西墙，Breakfast 时段；Unity BuildErrandSources 直译）──
        var sources = new Node3D { Name = "ErrandSources" };
        campus.AddChild(sources);

        var window = new Player.ErrandItemSource { Name = "ErrandSource_CanteenWindow" };
        window.Position = new Vector3(11.2f, 0, -41);
        window.Configure(library.ItemById("canteen_breakfast")!, 1,
            Core.Data.ContentAssets.ErrandBreakfastId);
        window.SetPromptText("从窗口要一份早餐");
        window.SetAvailablePeriods(new[] { TimePeriod.Breakfast });
        window.SetClosedNotice("窗口收了，餐盘都摞起来了。明天早起再来。");
        window.SetHideAfterCompleted(false);

        var frame = GeometryKit.Solid("CanteenWindowFrame", new Color(0.42f, 0.45f, 0.5f));
        var tray = GeometryKit.Solid("CanteenWindowTray", new Color(0.72f, 0.7f, 0.64f));
        var windowBody = new StaticBody3D { Name = "Frame" }; // 窗框即碰撞体（Unity hasCollider 在 Frame）
        windowBody.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.3f, 1.8f, 2.4f) } });
        var frameMesh = new MeshInstance3D
        {
            Name = "FrameMesh",
            Mesh = new BoxMesh { Size = new Vector3(0.3f, 1.8f, 2.4f) },
            MaterialOverride = frame,
        };
        windowBody.Position = new Vector3(0, 0.9f, 0);
        windowBody.AddChild(frameMesh);
        window.AddChild(windowBody);

        var counter = new MeshInstance3D { Name = "Counter" }; // 台面（Unity 无碰撞）
        counter.Mesh = new BoxMesh { Size = new Vector3(0.4f, 0.12f, 2f) };
        counter.Position = new Vector3(-0.35f, 0.95f, 0);
        counter.MaterialOverride = tray;
        window.AddChild(counter);

        var dark = GeometryKit.Solid("DoorDark", new Color(0.03f, 0.03f, 0.04f));
        var open = new MeshInstance3D { Name = "SvcWin_Open_A" }; // "洞口"深色背板
        open.Mesh = new BoxMesh { Size = new Vector3(0.02f, 1.1f, 1.4f) };
        open.Position = new Vector3(-0.17f, 1.15f, 0);
        open.MaterialOverride = dark;
        window.AddChild(open);
        for (int side = -1; side <= 1; side += 2) // 两侧衬板（洞口三拼读感）
        {
            var jamb = new MeshInstance3D { Name = $"SvcWin_Jamb_A_{(side < 0 ? "L" : "R")}" };
            jamb.Mesh = new BoxMesh { Size = new Vector3(0.02f, 1.3f, 0.18f) };
            jamb.Position = new Vector3(-0.17f, 1.15f, side * 0.85f);
            jamb.MaterialOverride = frame;
            window.AddChild(jamb);
        }
        var menuBoard = new MeshInstance3D { Name = "SvcWin_Menu_Board" }; // 墙侧菜单牌
        menuBoard.Mesh = new BoxMesh { Size = new Vector3(0.02f, 0.55f, 0.55f) };
        menuBoard.Position = new Vector3(0.175f, 1.6f, 1.7f);
        menuBoard.MaterialOverride = GeometryKit.Solid("BoardFrame", new Color(0.3f, 0.25f, 0.18f));
        window.AddChild(menuBoard);
        for (int i = 1; i <= 2; i++) // 两张纸片
        {
            var paper = new MeshInstance3D { Name = $"SvcWin_Menu_Paper{i}" };
            paper.Mesh = new BoxMesh { Size = new Vector3(0.01f, 0.13f, 0.1f) };
            paper.Position = new Vector3(0.15f, i == 1 ? 1.72f : 1.48f, i == 1 ? 1.62f : 1.78f);
            paper.MaterialOverride = tray;
            window.AddChild(paper);
        }

        var sign = new Label3D { Name = "WindowSign" }; // 牌匾（Unity GeometryKit.Sign 直译）
        sign.Text = "早餐窗口";
        sign.Position = new Vector3(-0.3f, 2.15f, 0);
        sign.RotationDegrees = new Vector3(0, -90, 0); // 面向 -x=朝主干道（Unity 同向）
        sign.FontSize = 96;
        sign.PixelSize = 0.005f; // ≈0.48m 字高，远处可辨
        sign.Modulate = new Color(0.94f, 0.92f, 0.86f);
        window.AddChild(sign);

        sources.AddChild(window);
        BuiltCount++;

        // ── 便当柜（食堂西墙同侧，Lunch 时段；Unity BuildHelpErrandSources 直译）──
        var help = new Node3D { Name = "HelpErrandSources" };
        campus.AddChild(help);
        BuildOneHelpSource(help, "HelpSource_LunchBox", new Vector3(11.2f, 0, -35),
            library.ItemById("lunch_box")!, 1, Core.Data.ContentAssets.ErrandBringMealId,
            TimePeriod.Lunch, "从柜台上拿一份便当", "便当柜收了。明天午休再来。");
        BuildOneHelpSource(help, "HelpSource_SeatTag", new Vector3(-4.5f, 0, -46.2f),
            library.ItemById("seat_tag")!, 1, Core.Data.ContentAssets.ErrandReserveSeatId,
            TimePeriod.NoonBreak, "从讲台抽屉拿一张占座条", "占座条发完了。明天午休再来。");
        BuildOneHelpSource(help, "HelpSource_Homework", new Vector3(-4.5f, 0, -32.2f),
            library.ItemById("homework_sheet")!, 1, Core.Data.ContentAssets.ErrandCopyHomeworkId,
            TimePeriod.FreeTime, "从作业本里抽一叠空白纸", "作业纸用完了。明天自由活动再来。");

        // ── T5b 两柱（值日表 Dawn / 包裹 EveningStudy；Unity BuildT5bErrandSources 直译）──
        var t5b = new Node3D { Name = "T5bErrandSources" };
        campus.AddChild(t5b);
        BuildOneHelpSource(t5b, "HelpSource_DutyRoster", new Vector3(-4.5f, 0, -24.2f),
            library.ItemById("duty_roster")!, 1, Core.Data.ContentAssets.ErrandRosterId,
            TimePeriod.Dawn, "从教导处门口的夹板上抽一沓空白值日表", "表领完了。明儿早起再来。");
        BuildOneHelpSource(t5b, "HelpSource_MailParcel", new Vector3(20, 0, -73.5f),
            library.ItemById("mail_parcel")!, 1, Core.Data.ContentAssets.ErrandParcelId,
            TimePeriod.EveningStudy, "跟传达室报名字领包裹", "传达室落了锁。明儿下了晚自习再来。");
    }

    /// <summary>
    /// 单个取物立柱（Unity BuildOneHelpSource 直译）：Post 柱体（唯一碰撞体）+
    /// 裙板/台面板（柜体读感，无碰撞）；服务跑腿的提示语/时段/关闭文案逐字。
    /// </summary>
    private void BuildOneHelpSource(Node3D group, string name, Vector3 pos,
        Core.Data.ItemData item, int count, string errandId, TimePeriod period,
        string prompt, string closedNotice)
    {
        var node = new Player.ErrandItemSource { Name = name };
        node.Position = pos;
        node.Configure(item, count, errandId);
        node.SetPromptText(prompt);
        node.SetAvailablePeriods(new[] { period });
        node.SetClosedNotice(closedNotice);
        node.SetHideAfterCompleted(false);

        var postFrame = GeometryKit.Solid(name + "Frame", new Color(0.5f, 0.52f, 0.55f));
        var post = new StaticBody3D { Name = "Post" }; // 柱体即碰撞体（Unity hasCollider 在 Post）
        post.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.3f, 1.8f, 0.3f) } });
        var postMesh = new MeshInstance3D
        {
            Name = "PostMesh",
            Mesh = new BoxMesh { Size = new Vector3(0.3f, 1.8f, 0.3f) },
            MaterialOverride = postFrame,
        };
        post.Position = new Vector3(0, 0.9f, 0);
        post.AddChild(postMesh);
        node.AddChild(post);

        var cab = GeometryKit.Solid("CabWood", new Color(0.45f, 0.32f, 0.2f));
        var skirt = new MeshInstance3D { Name = "Cab_Skirt" }; // 下裙板（无碰撞）
        skirt.Mesh = new BoxMesh { Size = new Vector3(0.55f, 1.0f, 0.55f) };
        skirt.Position = new Vector3(0, 0.5f, 0);
        skirt.MaterialOverride = cab;
        node.AddChild(skirt);
        var cap = new MeshInstance3D { Name = "Cab_Cap" }; // 顶台面板（无碰撞）
        cap.Mesh = new BoxMesh { Size = new Vector3(0.6f, 0.08f, 0.6f) };
        cap.Position = new Vector3(0, 1.85f, 0);
        cap.MaterialOverride = cab;
        node.AddChild(cap);

        group.AddChild(node);
        BuiltCount++;
    }

    // ──────────────────────────────────────────────
    // 命名 NPC（P2 场景接线块 1：Unity SceneSetupTool.BuildPopulation 直译）
    // ──────────────────────────────────────────────

    /// <summary>
    /// 六名命名 NPC 摆位。Unity 源仓摆位数据（SceneSetupTool.BuildPopulation 的
    /// NpcBuilder.BuildNamedStudent 六处调用，逐字）：
    ///   Roommate_A(-2, 0.85, 40) yaw180 / Roommate_B(4, 0.85, 40.8) yaw180 /
    ///   Roommate_C(1, 0.85, 42.2) yaw180——宿舍门(2, 1.6, 43)前小广场贴门原地站立；
    ///   ClassRep(-28.5, 0.85, 24) yaw90——教学楼一门前步道；
    ///   Homeroom(28.5, 0.85, 24) yaw270 / Subject(28.5, 0.85, 40) yaw270——
    ///   东侧楼前墙/步道，与课代表镜像同法、两人同线错开 16m。
    /// spike 布局是 P0 拍板的压缩自定布局且南北轴向与 Unity 相反（Unity +z=北，
    /// spike −z=北），Unity 坐标不能直接落。映射规则（机械推导，不发明布点）：
    ///   ① 以各 NPC 的 Unity 语义锚为基准表达偏移：宿舍门 Unity(2,43) ↔
    ///      spike(16,-78.5)（BuildSceneRegistration 登记门）；教学楼一门洞
    ///      Unity≈(-36,10.2)（BlackFigure 兜底值反推）↔ spike(-14,-52)（走点
    ///      "教学楼门前"）；食堂中心 Unity(42,26)（前脸朝西）↔ spike(18,-45)
    ///      （朝南，两楼进深同 10m——中心↔中心与前脸↔前脸等价）。
    ///   ② 局部系"门前/左右"分量同值落到 spike 锚局部系（spike 门一律朝南=+z）。
    ///   ③ 朝向换算 yaw_spike = 360 − yaw_unity（两引擎前向约定相差 180°，
    ///      南北镜像再补 180°，两数恰抵——180→180、90→270、270→90，各自仍面向
    ///      语义中的"前"）。
    /// 已知残差（如实注明，候用户 Play 后拍板微调）：课代表的右向 13.8m 分量
    /// 对应 Unity"一号楼与二号楼门之间"，spike 无二号楼无步道——该分量取 0，
    /// 落在教学楼门前中轴线上。
    /// </summary>
    private void BuildNamedStudents(Node3D campus)
    {
        var group = new Node3D { Name = "NamedStudents" };
        campus.AddChild(group);

        //（位置=y 0.85=Unity BodyY 根系约定；胶囊 mesh 中心在根、总高 1.7 → 底面贴地）
        BuildNamedStudent(group, "NPC_Roommate_A", new Vector3(12, 0.85f, -75.5f), 180f,
            Library.NpcById("roommate_a")!);
        BuildNamedStudent(group, "NPC_Roommate_B", new Vector3(18, 0.85f, -76.3f), 180f,
            Library.NpcById("roommate_b")!);
        BuildNamedStudent(group, "NPC_Roommate_C", new Vector3(15, 0.85f, -77.7f), 180f,
            Library.NpcById("roommate_c")!);
        BuildNamedStudent(group, "NPC_ClassRep", new Vector3(-14, 0.85f, -44.5f), 270f,
            Library.NpcById("class_rep")!);
        BuildNamedStudent(group, "NPC_Homeroom", new Vector3(20, 0.85f, -31.5f), 90f,
            Library.NpcById("homeroom")!);
        BuildNamedStudent(group, "NPC_Subject", new Vector3(4, 0.85f, -31.5f), 90f,
            Library.NpcById("subject")!);

        BuiltCount += 6;
    }

    /// <summary>
    /// 单个命名 NPC 构造：Unity NpcBuilder.BuildStudent 的"资产缺失降级兜底"分支
    /// 逐值直译（胶囊三件套体构——Kenney 真模型属美术资产，按"不引资源"纪律候资产批）。
    /// 节点树（Unity 同物体多组件的等价展开）：根 = NpcDialogueInteractable，
    /// 子 = StudentNPC（挂 Body/Head/Backpack 网格，异常态隐藏由它统一接管）+
    /// StaticBody3D 胶囊碰撞（交互射线经父链命中根交互件；InteractionSystem
    /// 只认 IsEnabled，异常态由 NpcDialogueInteractable._Process 关闭）。
    /// </summary>
    private void BuildNamedStudent(Node3D group, string nodeName, Vector3 position,
        float yaw, NPCData npcData)
    {
        var root = new NpcDialogueInteractable { Name = nodeName };
        root.Position = position;
        root.RotationDegrees = new Vector3(0, yaw, 0);
        root.SetPromptText($"与{npcData.DisplayName}交谈");

        var uniform = GeometryKit.Solid("StudentUniform", new Color(0.2f, 0.33f, 0.55f));
        var headNormal = GeometryKit.Solid("StudentHead", new Color(0.78f, 0.68f, 0.58f));
        var headFaceless = GeometryKit.Solid("StudentHeadFaceless", new Color(0.05f, 0.05f, 0.06f));
        var backpack = GeometryKit.Solid("StudentBackpack", new Color(0.12f, 0.13f, 0.16f));

        // 体构兜底分支（Unity 值）：胶囊 r0.18/h1.7 中心在根；头球 r0.16 局部(0,0.95,0)；
        // 背包 0.3×0.44×0.16 局部(0,0.28,0.24)——Unity z=-0.24 在其(+z 前)背面，
        // Godot 前向为 -z，镜像取 +0.24
        var student = new StudentNPC { Name = "Student" };
        root.AddChild(student);

        var body = new MeshInstance3D { Name = "Body" };
        body.Mesh = new CapsuleMesh { Radius = 0.18f, Height = 1.7f };
        body.MaterialOverride = uniform;
        student.AddChild(body);

        var head = new MeshInstance3D { Name = "Head" };
        head.Mesh = new SphereMesh { Radius = 0.16f, Height = 0.32f };
        head.Position = new Vector3(0, 0.95f, 0);
        head.MaterialOverride = headNormal;
        student.AddChild(head);

        var pack = new MeshInstance3D { Name = "Backpack" };
        pack.Mesh = new BoxMesh { Size = new Vector3(0.3f, 0.44f, 0.16f) };
        pack.Position = new Vector3(0, 0.28f, 0.24f);
        pack.MaterialOverride = backpack;
        student.AddChild(pack);

        // 静止单点路径（Unity path=new Vector3[0] → 单点"原地"）；walkSpeed 公式
        // 1.5+(len%3)*0.25 len=1 → 1.75，runSpeed 4.6，groundY=BodyY 0.85
        student.Setup(new[] { position }, 1.75f, 4.6f, 0.85f, yaw,
            headNormal, headFaceless);
        root.Configure(npcData, student);

        var colliderBody = new StaticBody3D { Name = "BodyCollider" };
        colliderBody.AddChild(new CollisionShape3D
        {
            Shape = new CapsuleShape3D { Radius = 0.18f, Height = 1.7f },
        });
        root.AddChild(colliderBody);

        group.AddChild(root);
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

        // 任务目标锚点（源仓 SceneSetupTool 写进 QuestManager 的四个 Transform）：
        // 位置取自既有摆位映射，不新增布局——
        // 教学楼南面门洞 (-14,-52)；食堂西脸（朝主干道一侧）门外 0.5m (10.5,-45)，
        // 与早餐窗口同侧（BuildErrandSources 的“食堂西墙 x=11”口径）；
        // 操场在 spike 无独立几何，沿用 BuildFogParticles 既有的操场替位 (6,-30)。
        var classroomDoor = new Node3D { Name = "ClassroomDoor" };
        classroomDoor.Position = new Vector3(-14, 0, -52);
        campus.AddChild(classroomDoor);
        Core.SpawnAnchors.Register(Core.SpawnAnchors.ClassroomDoorKey, classroomDoor);

        var canteenDoor = new Node3D { Name = "CanteenDoor" };
        canteenDoor.Position = new Vector3(10.5f, 0, -45);
        campus.AddChild(canteenDoor);
        Core.SpawnAnchors.Register(Core.SpawnAnchors.CanteenDoorKey, canteenDoor);

        var trackCenter = new Node3D { Name = "TrackCenter" };
        trackCenter.Position = new Vector3(6, 0, -30);
        campus.AddChild(trackCenter);
        Core.SpawnAnchors.Register(Core.SpawnAnchors.TrackCenterKey, trackCenter);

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
        // 源仓 InteriorKit.BuildDormHall：门厅贴楼内侧，进深 HallDepth=3.2m，宽=BW-2*WallThickness-0.2
        // （P1f 场景摆放批误取了 (10,5,6) 居中于 (16,2.5,-78)，导致 z=-79 墙面外的 4m 仍判门厅）。
        // 楼体 z∈[-91,-79]、x∈[6,26] → 门厅 z∈[-82.2,-79]、x∈[6.35,25.65]。
        var dormHallArea = new Area3D { Name = "Area_Dorm1F_Hall" };
        dormHallArea.Position = new Vector3(16, 2.5f, -80.6f);
        dormHallArea.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(19.3f, 5, 3.2f) },
        });
        var dormHall = new World.AreaVolume { Name = "DormHallVolume" };
        dormHallArea.AddChild(dormHall);
        dormHall.Configure(Core.AreaKind.DormitoryHall, 0, "宿舍楼");
        campus.AddChild(dormHallArea);

        // 教学楼门厅（同一 P1f 批的外扩取值，同步按源仓几何归位）
        // 楼体 z∈[-66,-54]、x∈[-26,-2] → 门厅 z∈[-57.2,-54]、x∈[-25.65,-2.35]。
        var teachHallArea = new Area3D { Name = "Area_Teach1F_Hall" };
        teachHallArea.Position = new Vector3(-14, 2.5f, -55.6f);
        teachHallArea.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(23.3f, 5, 3.2f) },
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

        // 宿舍楼 F1 走廊/门厅灯 ×2 —— 源仓数值直译：
        // Unity `InteriorKit.BuildCorridorLighting`（InteriorKit.cs:806-843）在两栋楼各层都建走廊灯，
        // 宿舍楼 F1 由 `CampusBuilder.cs:943` 调用；spike 只迁了教学楼侧，宿舍门厅因此夜间全黑。
        // 直译项：强度 0.85、范围 7、颜色 (1, 0.9, 0.7)、不投射阴影、
        //         y = FloorHeight(3.0) - 0.34 = 2.66、z = ±0.31 × 走廊纵深、
        //         灯泡发光体 0.16×0.22×0.16 / 自发光 (1, 0.93, 0.72) / 灯体下挂 0.1。
        // 位置适配：spike 门厅纵深 3.2m（源仓宿舍楼纵深 9.6m），按源仓同一比例
        //         ±0.31×3.2 = ±0.992 落在门厅入口内与纵深，不发明新坐标体系。
        for (int i = 0; i < 2; i++)
        {
            var bulb = new Node3D { Name = $"宿舍楼_F1_Bulb_{i:00}" };
            bulb.Position = new Vector3(16, 2.66f, -80.6f + (i == 0 ? -0.992f : 0.992f));
            var light = new OmniLight3D
            {
                Name = "Light",
                LightColor = new Color(1f, 0.9f, 0.7f),
                OmniRange = 7f,
                LightEnergy = 0.85f, // 源仓宿舍走廊灯不在 Lamp/教学楼收集组，常量常亮
                ShadowEnabled = false,
            };
            bulb.AddChild(light);
            bulb.AddChild(GeometryKit.Box("BulbGlobe", new Vector3(0.16f, 0.22f, 0.16f),
                new Vector3(0, -0.1f, 0), GeometryKit.Glow("InteriorBulb",
                    new Color(1f, 0.93f, 0.72f), 1f)));
            campus.AddChild(bulb);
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

    /// <summary>
    /// 带正面门洞的楼体（源仓 InteriorKit）：1.2×2.4 门洞 + 贴墙内侧 3.2m 门厅过渡，
    /// 门厅尽头是一道内隔墙（spike 无室内，隔墙让门厅成为一个真实的 3.2m 过渡空间）。
    /// 视觉与碰撞用同一组三角面：单个 MeshInstance3D + 单个 ConcavePolygonShape3D，
    /// 节点数与 BuiltCount 口径均与 Building() 相同（+3），不改变 SPIKE_PASS built=53。
    /// 双面渲染（CullMode=Disabled）让门厅内壁可见——这也是源仓内壁可见的同一观感来源。
    /// </summary>
    private void BuildingWithDoor(Node3D parent, string name, Vector3 size, Vector3 basePos,
        StandardMaterial3D mat, float hallDepth = 3.2f)
    {
        Vector3 center = basePos + new Vector3(0, size.Y / 2f, 0);
        float x0 = center.X - size.X / 2f, x1 = center.X + size.X / 2f;
        float zBack = center.Z - size.Z / 2f, zFront = center.Z + size.Z / 2f;
        float y0 = basePos.Y, y1 = basePos.Y + size.Y;
        const float wall = 0.3f;
        const float doorHalf = 0.6f;   // 源仓 DoorWidth 1.2
        const float doorHeight = 2.4f; // 源仓 DoorHeight 2.4

        var tris = new List<Vector3>();
        var normals = new List<Vector3>();

        // 正面墙（南侧，zFront 向内 wall 厚）：门洞左右两段 + 门楣
        AddBoxTris(tris, normals,
            new Vector3(x0, y0, zFront - wall), new Vector3(center.X - doorHalf, y1, zFront));
        AddBoxTris(tris, normals,
            new Vector3(center.X + doorHalf, y0, zFront - wall), new Vector3(x1, y1, zFront));
        AddBoxTris(tris, normals,
            new Vector3(center.X - doorHalf, doorHeight, zFront - wall),
            new Vector3(center.X + doorHalf, y1, zFront));

        // 侧墙 / 后墙 / 顶板
        AddBoxTris(tris, normals, new Vector3(x0, y0, zBack), new Vector3(x0 + wall, y1, zFront));
        AddBoxTris(tris, normals, new Vector3(x1 - wall, y0, zBack), new Vector3(x1, y1, zFront));
        AddBoxTris(tris, normals, new Vector3(x0, y0, zBack), new Vector3(x1, y1, zBack + wall));
        AddBoxTris(tris, normals, new Vector3(x0, y1 - wall, zBack), new Vector3(x1, y1, zFront));

        // 门厅尽头内隔墙（与 AreaVolume 的 3.2m 进深严格对齐）
        AddBoxTris(tris, normals,
            new Vector3(x0, y0, zFront - hallDepth - wall),
            new Vector3(x1, y1, zFront - hallDepth));

        var shellMat = (StandardMaterial3D)mat.Duplicate();
        shellMat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < tris.Count; i++)
        {
            st.SetNormal(normals[i]);
            st.AddVertex(tris[i]);
        }
        parent.AddChild(new MeshInstance3D
        {
            Name = name,
            Mesh = st.Commit(),
            MaterialOverride = shellMat,
        });

        var body = new StaticBody3D { Name = name + "_Collider" };
        body.AddChild(new CollisionShape3D
        {
            // Godot 4 C# 把 PackedVector3Array 暴露为 Vector3[]；三角面顺序即碰撞面
            Shape = new ConcavePolygonShape3D { Data = tris.ToArray() },
        });
        parent.AddChild(body);

        Vector3 trimSize = size + new Vector3(0.4f, 0.5f, 0.4f);
        Vector3 trimPos = center + new Vector3(0, size.Y / 2f, 0);
        parent.AddChild(GeometryKit.Box(name + "_RoofTrim", trimSize, trimPos,
            GeometryKit.Solid("RoofTrim", new Color("6e5148"))));
        BuiltCount += 3;
    }

    /// <summary>把轴对齐盒的 6 个面写成三角形（外法线），供门洞楼体的视觉/碰撞共用。</summary>
    private static void AddBoxTris(List<Vector3> tris, List<Vector3> normals, Vector3 min, Vector3 max)
    {
        void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 n)
        {
            tris.Add(p0); tris.Add(p1); tris.Add(p2);
            tris.Add(p0); tris.Add(p2); tris.Add(p3);
            for (int i = 0; i < 6; i++)
                normals.Add(n);
        }

        // +X / -X
        Quad(new Vector3(max.X, min.Y, min.Z), new Vector3(max.X, min.Y, max.Z),
             new Vector3(max.X, max.Y, max.Z), new Vector3(max.X, max.Y, min.Z), Vector3.Right);
        Quad(new Vector3(min.X, min.Y, min.Z), new Vector3(min.X, max.Y, min.Z),
             new Vector3(min.X, max.Y, max.Z), new Vector3(min.X, min.Y, max.Z), Vector3.Left);
        // +Y / -Y
        Quad(new Vector3(min.X, max.Y, min.Z), new Vector3(max.X, max.Y, min.Z),
             new Vector3(max.X, max.Y, max.Z), new Vector3(min.X, max.Y, max.Z), Vector3.Up);
        Quad(new Vector3(min.X, min.Y, min.Z), new Vector3(min.X, min.Y, max.Z),
             new Vector3(max.X, min.Y, max.Z), new Vector3(max.X, min.Y, min.Z), Vector3.Down);
        // +Z / -Z
        Quad(new Vector3(min.X, min.Y, max.Z), new Vector3(min.X, max.Y, max.Z),
             new Vector3(max.X, max.Y, max.Z), new Vector3(max.X, min.Y, max.Z), Vector3.Back);
        Quad(new Vector3(min.X, min.Y, min.Z), new Vector3(max.X, min.Y, min.Z),
             new Vector3(max.X, max.Y, min.Z), new Vector3(min.X, max.Y, min.Z), Vector3.Forward);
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

    private static Node3D? ResolveAnchorOrNull(string key) =>
        Core.SpawnAnchors.TryGet(key, out Node3D? anchor) ? anchor : null;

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
