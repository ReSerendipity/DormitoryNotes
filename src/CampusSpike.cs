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

    // P7 批 3b：人群组（BuildCampus 建群、MountRuntimeSystems 接线调度器）
    private NPC.StudentNPC[] _queueStudents = System.Array.Empty<NPC.StudentNPC>();
    private NPC.StudentNPC[] _strollStudents = System.Array.Empty<NPC.StudentNPC>();

    // M7BY：人群近档 v2 模型。PackedScene 只加载一次，22 个实例共享网格与材质源；
    // 配色/校服变体靠 UniformVariants（按 RID×variant 缓存，5 份重建）。
    private PackedScene? _crowdV2Scene;
    private bool _crowdV2Tried;
    private int _crowdVisualIndex;
    private CrowdLod? _crowdLod;

    // M7X：参考图的教学楼在画面里占高约 35%，当前 16.2m 楼体在 54m 前庭后只有 24%。
    // 不搬楼、不缩前庭（会连带碰撞/室内/任务），只把教学楼视觉簇绕自身中线做
    // X/Y 各 1.25 倍放大：底边 y=0、正面 z=-54、门厅中心 x=-14 均保持不变；
    // 局部 x 用 3.5+1.25x 换算，正好让 x=-14 不动。窗/空调/走廊灯/门厅体积
    // 都挂到同一根缩放根下，避免“楼放大、窗悬空”。Z 不缩放，前庭纵深与室内进深不变。
    private Node3D _teachingScaleRoot = null!;
    private const float TeachingScale = 1.25f;
    private const float TeachingScaleOffsetX = 3.5f;

    private static float TeachWorldX(float x) => TeachingScaleOffsetX + TeachingScale * x;
    private static float TeachWorldY(float y) => TeachingScale * y;

    // M7BH：夜景抽亮的散列 salt（WindowLightRules 的「楼号×3」口径：教学楼=3，
    // 左翼/右翼各 4/5，让三段立面不至于亮出同一列形状）。
    private const int TeachGlowSalt = 3;
    private const int WingLeftGlowSalt = 4;
    private const int WingRightGlowSalt = 5;

    /// <summary>
    /// 环境线索观察点 ×4（P7 批 3c，2026-11-17）：假线索交互件（GDD §7.2 环境线索通道）
    /// ——湖畔反光/走廊尽头 404/公告栏/操场边天台影。交互即收集（ClueSystem.Collect），
    /// 全部臆想假线索（IsTrue=false，可现实解释）；真线索走对话通道（深交段完成收集）。
    /// </summary>
    private void BuildEnvironmentClues(Node3D campus)
    {
        var group = new Node3D { Name = "EnvironmentClues" };
        campus.AddChild(group);

        (string Id, string Name, string Prompt, string Notice, Vector3 Pos)[] spots =
        {
            ("clue_fake_lake", "湖面的反光", "查看湖面",
                "夜里的湖面偶尔亮一下，像手电。走近了看，只是对岸路灯的倒影。",
                new Vector3(-6f, 0.3f, -88f)),
            ("clue_fake_404", "走廊尽头的门", "查看尽头那扇门",
                "那扇门总关着。周远说那屋不住学生——可门缝里明明晾着毛巾。",
                new Vector3(-31.0f, 1.0f, -56f)),
            ("clue_fake_roster", "公告栏的成绩单", "查看公告栏",
                "成绩单上好像多了一个名字。凑近再看，纸面只有墨渍。",
                new Vector3(9f, 1.0f, -2f)),
            ("clue_fake_shadow", "操场边的天台", "望向教学楼天台",
                "头顶好像有人影掠过。抬头只有云，和一只过路的鸟。",
                new Vector3(-14f, 0.3f, -53f)),
        };

        foreach (var spot in spots)
        {
            var node = new World.EnvClueNode { Name = "EnvClue_" + spot.Id, Position = spot.Pos };
            node.Configure(spot.Id, spot.Prompt, spot.Notice);
            group.AddChild(node);
            var body = new StaticBody3D { Name = "EnvClueBody_" + spot.Id };
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.2f, 2.0f, 1.2f) } });
            node.AddChild(body);
            var marker = new MeshInstance3D { Name = "EnvClueMark_" + spot.Id };
            marker.Mesh = new BoxMesh { Size = new Vector3(0.5f, 0.9f, 0.06f) };
            marker.Position = new Vector3(0, 1.2f, 0);
            marker.MaterialOverride = GeometryKit.Textured("ClueBoard", SurfaceTextures.Wood,
                new Vector3(1, 1, 1), new Color(0.42f, 0.34f, 0.24f));
            node.AddChild(marker);
            BuiltCount += 3;
        }
    }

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
        // P9-D3（2026-11-18）：GUI 启动时在 HUD 建造前读入字号档/高对比/动效；
        // headless 自检与审计不读，保持 100%/标准/动效开的可复现基线。
        // 截图门控（--p1e-shot/--p9-shot）同样跳过，否则玩家本地设置会污染对照图。
        bool screenshotRun = false;
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--p1e-shot" || arg == "--p9-shot")
            {
                screenshotRun = true;
                break;
            }
        }
        if (DisplayServer.GetName() != "headless" && !screenshotRun)
            UI.HudTheme.LoadPersistedAccessibility();

        // P2 场景接线批：内容库先行物化（命名 NPC 与后续系统接线都从它取资产；
        // 坏定义不静默——逐条吵出；幂等观测量在 P1aSelfTest 的 P2Content 段对账）
        var contentErrors = new List<string>();
        var library = new ContentLibrary();
        ContentAssets.EnsureAll(library, contentErrors);
        // D8-a：12 件物品挂程序化图标（纯代码、零资源；无图物品仍走面板首字回退）
        UI.ItemIconFactory.Apply(library);
        Library = library;
        foreach (string error in contentErrors)
            GD.PrintErr($"[P2Scene] {error}");

        BuildEnvironment();
        BuildCampus();
        SpawnPlayer();

        // P9-7：正常 GUI 启动时测 3s 平均帧率，<45 fps 自动降中档。
        // 带 `--` 用户参数的 dev 门控（审计/自检/截图）不跑，保持基线可复现。
        if (DisplayServer.GetName() != "headless" && OS.GetCmdlineUserArgs().Length == 0)
            AddChild(new World.VisualQualityAutoTuner { Name = "VisualQualityAutoTuner" });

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
        else if (P9VisualScreenshot.IsRequested())
        {
            // P9-A 视觉验收固定机位 V1–V5（--p9-shot 门控，dev-only）
            AddChild(new P9VisualScreenshot());
        }
        else if (P22GateShot.IsRequested())
        {
            // P22 校门样板取证：门外四时段/机位（--p22-shot + --p22-tag= 门控，dev-only）
            // 参考图需要真实 HUD/NPC/昼夜，先把运行栈装齐，再进取证脚本。
            MountRuntimeSystems();
            AddChild(new P22GateShot());
        }
        else if (P10LightingShot.IsRequested())
        {
            // P10 组 1 色彩分级小样：5 张固定机位 A/B（--p10-shot + --p10-tag= 门控，dev-only）
            AddChild(new P10LightingShot());
        }
        else if (P11HudFadeShot.IsRequested())
        {
            // P11-2 HUD 按需显示取证：唤醒/空闲/再唤醒三连拍（--p11-shot 门控，dev-only）
            AddChild(new P11HudFadeShot());
        }
        else if (P11NightShot.IsRequested())
        {
            // P11-3 夜间主视觉取证：21:30 五机位（--p11-night 门控，dev-only）
            AddChild(new P11NightShot());
        }
        else if (P11TimeMatrixShot.IsRequested())
        {
            // P11-9 主时段矩阵：3 机位 × 4 时段（--p11-time 门控，dev-only）
            AddChild(new P11TimeMatrixShot());
        }
        else if (P2SceneScreenshot.IsRequested())
        {
            // P2 场景接线批：命名 NPC 摆位实拍（--p2w-shot 门控，同款先例）
            AddChild(new P2SceneScreenshot());
        }
        else if (P2GeometryScreenshot.IsRequested())
        {
            // 场景几何复刻批：新构件逐件实拍（--p2g-shot 门控，同款先例）
            AddChild(new P2GeometryScreenshot());
        }
        else if (P2ScenePropsScreenshot.IsRequested())
        {
            // 场景件摆位批：摆件逐件实拍（--p2p-shot 门控，同款先例）
            AddChild(new P2ScenePropsScreenshot());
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
        var audio = new World.AudioManager { Name = "AudioManager" };
        AddChild(audio);
        // F-0012 八个音频槽：源仓 ProceduralSounds 的固定种子算法在内存里合成
        // AudioStreamWAV（16bit/44.1k/单声道，环境声带循环），不落盘、不引外部资源。
        World.ProceduralAudio.BindAll(audio);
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
        // P7 批 3a：关系系统（亲密度/可疑度内存账 + 档位/钩子登记；Trust 既有存档账本不动）
        AddChild(new Core.RelationshipSystem { Name = "RelationshipSystem" });
        AddChild(new Core.ClueSystem { Name = "ClueSystem" });
        // P7 批 3e-3：压抑事件表 ×4（阶段切换一次性 Notice，GDD §13 待填①）
        AddChild(new Core.PressureMilestones { Name = "PressureMilestones" });
        AddChild(new SaveSystem { Name = "SaveSystem" });

        var dialogue = new DormitoryNotes.NPC.DialogueSystem { Name = "DialogueSystem" };
        dialogue.BindLibrary(Library); // P7 批 3a：钩子/深交段选择器取库（注入先例）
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

        // P7 批 3b：种群调度落地（GDD §6.1b——方阵 12+日常人流 10，出勤率表/疏离收敛版）；
        // 建群在 BuildCampus（Population_Queue/Stroll 组），此处只挂调度器接线
        var population = new NPC.CampusPopulationDirector { Name = "CampusPopulationDirector" };
        population.Setup(_queueStudents, _strollStudents);
        AddChild(population);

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
        World.VisualQualitySettings.ApplySun(sun);
        AddChild(sun);
        BuiltCount++;

        // 参考图的夕照是美术光：楼在背光面仍被暖橙填亮。单盏主方向光不能改
        // 朝向（会破坏阴影方向），补一盏无阴影暖点光只负责黄昏填光，能量由
        // DayNightLighting 按 warm 写入，白天为 0。
        var duskFill = new OmniLight3D
        {
            Name = "DuskFacadeFill",
            Position = new Vector3(-14f, 10f, -46f),
            LightColor = new Color(1.00f, 0.70f, 0.48f),
            LightEnergy = 0f,
            ShadowEnabled = false,
            OmniRange = 46f,
            LightSpecular = 0f,
            // 只给世界填暖光；角色在第 3 视觉层、校门石材在第 6 层，均排除。
            LightCullMask = 0xFFFFFFDB,
        };
        AddChild(duskFill);
        BuiltCount++;

        // 参考图教学楼是冷灰混凝土、白窗框；只靠暖填光会把整面墙染成粉色。
        // 第二盏冷填光只负责把墙/窗框拉回中性，能量同样由黄昏权重驱动。
        var duskCoolFill = new OmniLight3D
        {
            Name = "DuskFacadeCool",
            Position = new Vector3(0f, 6.5f, -40f),
            LightColor = new Color(0.56f, 0.66f, 0.84f),
            LightEnergy = 0f,
            ShadowEnabled = false,
            OmniRange = 85f,
            LightSpecular = 0f,
            LightCullMask = 0xFFFFFFDB,
        };
        AddChild(duskCoolFill);
        BuiltCount++;

        var environment = new Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color("87a5c4"),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color("b8c4d4"),
            AmbientLightEnergy = 1.0f,
        };

        // P9-A1（2026-11-18）：天空从纯色升级为程序化 Sky；保留 BackgroundColor 写回，
        // 作为加载失败回退与 P1a 既有色彩断言的兼容值。天空参数由 DayNightLighting
        // 按分钟写回，这里只负责资源与 tonemap/glow 的初始口径。
        Sky? sky = World.VisualEnvironment.CreateSky();
        if (sky != null)
        {
            environment.Sky = sky;
            environment.BackgroundMode = Godot.Environment.BGMode.Sky;
        }

        World.VisualEnvironment.ApplyToneMapping(environment);
        // D6（2026-11-06）：只补 Bloom。P9-A1 把阈值从 1.2 收到 1.05，让自发光
        // 更早进入光晕，同时强度/ Bloom 仍压低，避免白天窗面糊成一片白。
        World.VisualEnvironment.ApplyGlow(environment);
        // P9-A2：默认高档（SSAO+SSIL+高度雾+体积雾+4 splits 软阴影）。
        World.VisualQualitySettings.ApplyEnvironment(environment);

        var worldEnv = new WorldEnvironment
        {
            Name = "WorldEnvironment",
            Environment = environment,
        };
        // 显式只开 2..5 号 mip 层级（其余置 0）：normalized 下四层均分，
        // 扩散柔和不出现单层硬边。
        for (int level = 1; level <= 6; level++) // MAX_GLOW_LEVELS=7 → 合法索引 0..6
            worldEnv.Environment.SetGlowLevel(level, level is >= 2 and <= 5 ? 1f : 0f);
        AddChild(worldEnv);
        BuiltCount++;
        GD.Print($"[P9] sky={(sky != null ? "shader" : "fallback")} " +
                 $"background={worldEnv.Environment.BackgroundMode} " +
                 $"tonemap={worldEnv.Environment.TonemapMode}");
    }

    // —— 校园（纯色盒/柱 + 同尺寸静态碰撞，随建随挂） ——

    private void BuildCampus()
    {
        var campus = new Node3D { Name = "Campus" };
        AddChild(campus);

        // M7X：教学楼视觉簇的缩放根（见字段注释）。放在 origin 旁，只做 X/Y 放大。
        _teachingScaleRoot = new Node3D
        {
            Name = "TeachingScaleRoot",
            Position = new Vector3(TeachingScaleOffsetX, 0f, 0f),
            Scale = new Vector3(TeachingScale, TeachingScale, 1f),
        };
        campus.AddChild(_teachingScaleRoot);

        // 地表与主干道
        Slab(campus, "Ground", new Vector3(120, 0.2f, 170), new Vector3(0, -0.1f, -50),
            GeometryKit.GroundGrass("GroundGrass"));
        // 主路北端收在湖岸前 1m（源仓 CampusBuilder.cs:99-100 终点 z=7、水面南缘 8）：
        // spike 湖心 z=-102、水面 r=14 → 南缘 -88，路端收到 -87（长度 104→89）。
        Slab(campus, "MainRoad", new Vector3(6, 0.06f, 89), new Vector3(0, 0.03f, -42.5f),
            GeometryKit.GroundAsphalt("MainRoadSurface"));
        BuildRoadWeathering(campus);
        BuildRoadMarkings(campus);

        // D16：主干道按源仓改用 CC0 Asphalt009。源仓 4 个停车场（-22,-44 / -52,-14 /
        // 22,-44 / 52,-14）在 spike 未建几何；保留西侧最近一处（源 -52,-14 线性映射到
        // -34.7,-58.8）的 10×7m 停车坪，承载程序化 T_Asphalt，保证 AUD-401 的 11 张贴图
        // 仍全部有真实 Mesh 使用（不是空挂材质）。
        Slab(campus, "ParkingPad", new Vector3(10, 0.06f, 7), new Vector3(-34.7f, 0.03f, -58.8f),
            GeometryKit.Textured("ParkingAsphalt", SurfaceTextures.Asphalt,
                new Vector3(10f / 3f, 7f / 3f, 1f)));

        // 南门（门柱×2 + 横梁）——参考图的校门不是横梁门，而是右侧一整块
        // 石质竖碑「第一中学」+ 左侧铁栅。横梁只保留节点名与碰撞（AUD-431），
        // 不建可见网格；右门柱视觉由竖碑取代，左柱保留但改石质。
        StandardMaterial3D gateConcrete = GeometryKit.TexturedAsset("GateConcrete",
            Cc0SurfaceTextures.Concrete030, new Vector3(2.7f, 0.8f, 0.2f),
            new Color(0.96f, 0.97f, 1f));

        StandardMaterial3D granite = GeometryKit.Textured("SouthGateGranite",
            SurfaceTextures.Cement, new Vector3(6.0f, 10.0f, 1f),
            new Color(0.47f, 0.48f, 0.49f));
        granite.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;

        StandardMaterial3D postStone = GeometryKit.Textured("SouthGatePostStone",
            SurfaceTextures.Cement, new Vector3(5.0f, 10.0f, 1f),
            new Color(0.45f, 0.46f, 0.47f));
        postStone.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;

        StandardMaterial3D gateCap = GeometryKit.Textured("SouthGateCapStone",
            SurfaceTextures.Cement, new Vector3(4.0f, 4.0f, 1f),
            new Color(0.43f, 0.44f, 0.45f));
        gateCap.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;

        Pillar(campus, "SouthGate_PostL", new Vector3(0.82f, 3.30f, 0.82f), new Vector3(-8.0f, 1.65f, 1.5f),
            postStone);
        var postCap = GeometryKit.Box("SouthGate_PostL_Cap", new Vector3(1.10f, 0.22f, 1.10f),
            new Vector3(-8.0f, 3.41f, 1.5f), gateCap);
        var postBase = GeometryKit.Box("SouthGate_PostL_Base", new Vector3(1.05f, 0.34f, 1.05f),
            new Vector3(-8.0f, 0.17f, 1.5f), gateCap);
        campus.AddChild(postCap);
        campus.AddChild(postBase);
        // 参考图左侧是较矮的灯柱式门柱：柱顶一盏暖灯，不参与主体剪影。
        var gateLampHead = GeometryKit.Box("SouthGate_PostL_Lamp",
            new Vector3(0.46f, 0.12f, 0.46f), new Vector3(-8.0f, 3.60f, 1.5f),
            GeometryKit.Glow("GatePostLampGlow", new Color("ffe2ae"), 1.7f));
        gateLampHead.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        gateLampHead.Layers = 32;
        campus.AddChild(gateLampHead);
        campus.AddChild(new OmniLight3D
        {
            Name = "SouthGate_PostL_Light",
            Position = new Vector3(-8.0f, 3.48f, 1.5f),
            LightColor = new Color("ffd9a4"),
            LightEnergy = 1.1f,
            OmniRange = 5.5f,
            ShadowEnabled = false,
        });
        // 右柱在竖碑内部，视觉隐藏但保留同名节点/碰撞供审计与门体阻挡。
        campus.AddChild(new Node3D
        {
            Name = "SouthGate_PostR",
            Position = new Vector3(5, 1.6f, 0),
        });
        campus.AddChild(GeometryKit.StaticBox("SouthGate_PostR_Collider",
            new Vector3(0.8f, 3.2f, 0.8f), new Vector3(5, 1.6f, 0)));

        campus.AddChild(new Node3D { Name = "SouthGate_Beam", Position = new Vector3(0, 3.5f, 0) });
        campus.AddChild(GeometryKit.StaticBox("SouthGate_Beam_Collider",
            new Vector3(10.8f, 0.6f, 0.8f), new Vector3(0, 3.5f, 0)));
        // GateConcrete 贴图必须仍有一张 MeshInstance 账（AUD-402/552）；参考图无横梁，
        // 用不可见梁体承载材质，可见网格保持为空。
        var beamMesh = GeometryKit.Box("SouthGate_BeamMesh", new Vector3(10.8f, 0.6f, 0.8f),
            new Vector3(0, 3.5f, 0), gateConcrete);
        beamMesh.Visible = false;
        campus.AddChild(beamMesh);

        // M7X：参考图右侧竖碑是近景框柱，但碑顶低于人物头顶；当前 5.6m 会顶到画面上沿，
        // 收到 4.9m，加宽到 1.7×1.7，字面同步缩小，保留“近景大碑”而不抢人物。
        Pillar(campus, "SouthGate_NamePylon", new Vector3(1.70f, 4.90f, 1.70f),
            new Vector3(6.20f, 2.45f, 0), granite);
        var pylonCap = GeometryKit.Box("SouthGate_NameCap", new Vector3(2.18f, 0.24f, 2.18f),
            new Vector3(6.20f, 5.02f, 0), granite);
        var pylonBase = GeometryKit.Box("SouthGate_NameBase", new Vector3(2.02f, 0.42f, 2.02f),
            new Vector3(6.20f, 0.21f, 0), granite);
        campus.AddChild(pylonCap);
        campus.AddChild(pylonBase);

        // 校门石材单独吃一枚冷天光：世界暖填光会把花岗岩烧成红棕（M7X 实测），
        // 用 layer 6 隔离，太阳/主光仍照，暖填光排除。
        foreach (string gateNode in new[]
                 {
                     "SouthGate_PostL", "SouthGate_NamePylon",
                 })
        {
            if (campus.GetNodeOrNull<GeometryInstance3D>(gateNode) is { } gateMesh)
                gateMesh.Layers = 32;
        }
        pylonCap.Layers = 32;
        pylonBase.Layers = 32;
        postCap.Layers = 32;
        postBase.Layers = 32;
        campus.AddChild(new OmniLight3D
        {
            Name = "SouthGateCoolFill",
            Position = new Vector3(-1f, 7.5f, 2f),
            LightColor = new Color(0.56f, 0.66f, 0.84f),
            LightEnergy = 2.2f,
            OmniRange = 26f,
            ShadowEnabled = false,
            LightSpecular = 0f,
            LightCullMask = 32,
        });

        var pylonSign = new Label3D
        {
            Name = "SouthGate_VerticalName",
            Text = "第\n一\n中\n学",
            Position = new Vector3(6.20f, 2.43f, 0.86f),
            FontSize = 76,
            PixelSize = 0.0054f,
            Modulate = new Color(0.19f, 0.18f, 0.17f),
            Billboard = BaseMaterial3D.BillboardModeEnum.Disabled,
        };
        campus.AddChild(pylonSign);

        // 左侧铁栅（视觉件，不给碰撞；开口留在中央，玩家从 x≈0 通过）。
        var iron = GeometryKit.Solid("SouthGateIron", new Color(0.11f, 0.12f, 0.13f));
        iron.Metallic = 0.72f;
        iron.Roughness = 0.52f;
        var ironGate = new Node3D { Name = "SouthGate_IronPanel", Position = new Vector3(-3.8f, 0, 0.15f) };
        campus.AddChild(ironGate);
        for (int i = 0; i < 11; i++)
        {
            float x = -1.2f + i * 0.24f;
            ironGate.AddChild(GeometryKit.Box($"IronBar_{i}", new Vector3(0.045f, 1.95f, 0.045f),
                new Vector3(x, 0.98f, 0), iron));
        }
        ironGate.AddChild(GeometryKit.Box("IronRailTop", new Vector3(2.55f, 0.055f, 0.06f),
            new Vector3(0, 1.88f, 0), iron));
        ironGate.AddChild(GeometryKit.Box("IronRailMid", new Vector3(2.55f, 0.055f, 0.06f),
            new Vector3(0, 0.36f, 0), iron));

        // 教学楼（西）+ 食堂（东）+ 宿舍楼（东北）
        // 第三轮 B3：教学楼/宿舍楼按源仓 InteriorKit 补正面门洞（1.2×2.4）+ 贴墙内侧
        // 3.2m 门厅过渡；原先 Building() 的整箱碰撞把门洞做成实心，门厅语义区不可达。
        BuildingWithDoor(_teachingScaleRoot, "TeachingBuilding", new Vector3(24, 16.2f, 12), new Vector3(-14, 0, -60),
            GeometryKit.BuildingWall("BuildingTeaching", new Color("8f9698"), 1.5f));
        Building(campus, "Canteen", new Vector3(14, 4.2f, 10), new Vector3(18, 0, -45),
            GeometryKit.BuildingWall("BuildingCanteen", new Color("6e6a60"), 1.2f));
        BuildingWithDoor(campus, "DormitoryBuilding", new Vector3(20, 12, 12), new Vector3(16, 0, -85),
            GeometryKit.BuildingWall("BuildingDormitory", new Color("bfa99e"), 1.6f), hallDoorCenterX: 8.0f,
            hallUpperOpenX: new Vector2(20.3f, 25.8f));
        BuildDormInterior(campus);
        BuildGroundFloorInterior(campus);

        // 主干道路灯 ×10（P5 路灯口径批）：源仓 PropBuilder.BuildStreetlights 主干道
        // 5×2 交错（西 x=-6.5 z=-46+11i；东 x=+6.5 z=-40.5+11i，灯头/点光朝路心偏 1.15）。
        // spike 主路与源仓几何不同（宽 6 vs 9、长 89 vs 62、校门 z=0 vs -55），按两处
        // 共用锚点（校门/北路端）线性映射：x 按路宽缩 6/9；z 把源仓 -55→0、+7→-87，
        // 间距 11m 与交错 5.5m 随比例拉伸——不另定新参数。
        const float xScale = 6f / 9f;
        const float zScale = 89f / 62f;
        const float srcGateZ = -55f;
        for (int i = 0; i < 5; i++)
        {
            float westZ = -((-46f + 11f * i) - srcGateZ) * zScale;
            float eastZ = -((-40.5f + 11f * i) - srcGateZ) * zScale;
            // 源仓 BuildStreetlight 手挑 2 盏坏灯（西段 i=3 + 停车场侧）：坏灯只灭灯子物体、
            // 发光片换死灰，杆/灯头/横臂几何与碰撞照旧（P5 补齐坏灯态，判据见 AUD-616）。
            Lamp(campus, $"Lamp_{(i * 2):00}", new Vector3(-6.5f * xScale, 0, westZ), 1f,
                broken: i == 3);
            Lamp(campus, $"Lamp_{(i * 2 + 1):00}", new Vector3(6.5f * xScale, 0, eastZ), -1f);
        }

        // 其余 11 盏（源仓 PropBuilder.BuildStreetlights 全表 21 盏：4 环湖 + 4 操场/停车场
        // + 3 宿舍/教学楼前）。源仓 21 盏全部走同一个 BuildStreetlight（同款杆/灯头/点光），
        // 故直接复用上面同一 Lamp() 几何与光照参数，不另造型号。坐标按各簇源仓语义锚映射：
        // ① 环湖 4：源仓环湖广场（圆盘 r=21、圆心 (0,22)）→ spike 宿舍前广场
        //    （(16,-70)、r=9，BuildPlazaTerrazzo 已登记的替位），同比例 9/21；
        //    源仓 +z=北 / spike -z=北，故 z 相对量取反。源仓坐标按 (x,z) 写在调用旁。
        // ② 操场/停车场 4：沿用主干道同一线性映射（x 6/9、z 以校门 -55→0 拉伸 89/62），
        //    落点均为建筑外空地（已避开教学楼/食堂/宿舍footprint）；停车场侧 (52,-14)
        //    为源仓第二盏坏灯（`Lamp_17`），按源仓 broken 态落位。
        // ③ 宿舍/教学楼前 3：按源仓相对门位偏移直落——宿舍门源仓 (2,43) ↔ spike (16,-78.5)、
        //    课代表位源仓 (-28.5,24) ↔ spike (-14,-44.5)；偏移 (-10,-2)/(+10,-2)/(-2.5,-2)
        //    落 spike 南向局部系（源仓南=spike +z）。
        // P7 批 2 段 7（2026-11-17，D14 替位撤销·语义真位重钉）：
        // ① 环湖 4：源仓偏移相对湖心 (0,22)——(-14,-10)/(+14,-8)/(-13,+10)/(+13,+11)——
        //    按 spike 湖心 (-6,-102) z 镜像落位（距湖心 16.3~17.9m，均在驳岸 r15.6 外，
        //    与源仓「距湖心 16.1~17.1」同档）；旧宿舍前广场替位 (plazaScale 9/21) 销账。
        // ② 操场/停车场 4：源仓相对操场组心 (-36,-28) / 停车场组心 (36,-28) 的偏移
        //    → spike 操场组 (-36,-28)（1:1 即源值）与停车场组 (36,-24)（段 1 北移 4m
        //    避食堂，z 随 +4）；旧主干道线性映射销账。
        // ③ 宿舍/教学楼前 3（Lamp_18/19/20）保持门位偏移映射（语义正确，未动）。
        // 环湖（源 (-14,12) / (14,14) / (-13,32) / (13,33)，湖心 (0,22)）
        Lamp(campus, "Lamp_10", new Vector3(-6f - 14f, 0, -102f + 10f), 1f);
        Lamp(campus, "Lamp_11", new Vector3(-6f + 14f, 0, -102f - 8f), -1f);
        Lamp(campus, "Lamp_12", new Vector3(-6f - 13f, 0, -102f - 10f), 1f);
        Lamp(campus, "Lamp_13", new Vector3(-6f + 13f, 0, -102f - 11f), -1f);
        // 操场/停车场（源 (-22,-44) / (-52,-14) / (22,-44) / (52,-14)）
        Lamp(campus, "Lamp_14", new Vector3(-22f, 0, -44f), 1f);
        Lamp(campus, "Lamp_15", new Vector3(-52f, 0, -14f), 1f);
        Lamp(campus, "Lamp_16", new Vector3(22f, 0, -40f), -1f);
        Lamp(campus, "Lamp_17", new Vector3(52f, 0, -10f), -1f,
            broken: true);
        // 宿舍前 ×2（源 (-8,41)/(12,41)，宿舍门 (2,43)）
        Lamp(campus, "Lamp_18", new Vector3(16 - 10f, 0, -78.5f + 2f), 1f);
        Lamp(campus, "Lamp_19", new Vector3(16 + 10f, 0, -78.5f + 2f), -1f);
        // 教学楼前 ×1（源 (-31,22)，课代表位 (-28.5,24)）
        Lamp(campus, "Lamp_20", new Vector3(-14 - 2.5f, 0, -44.5f + 2f), 1f);

        // P7 批 2 段 7：二三号楼门口步道（主路西缘 x=-4.5 → 楼门口；先例 Path_Teaching）
        campus.AddChild(GeometryKit.Box("Path_TB2", new Vector3(10f, 0.08f, 3f),
            new Vector3(-9.5f, -0.01f, -68.5f),
            GeometryKit.Textured("PathCement2", SurfaceTextures.Cement, new Vector3(5, 1, 1))));
        BuiltCount++;
        campus.AddChild(GeometryKit.Box("Path_TB3", new Vector3(31f, 0.08f, 3f),
            new Vector3(-20f, -0.01f, -68.5f),
            GeometryKit.Textured("PathCement3", SurfaceTextures.Cement, new Vector3(5, 1, 1))));
        BuiltCount++;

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

        // 场景件摆位批（2026-11-05 提案逐件落地）：电话亭 / 活动点×4 / 食堂窗口 / 道具组
        // （高危三件——玩家床/外部床覆层/盥洗台——依赖宿舍 2F 室内，不在本批）
        BuildSceneProps(campus);

        // 场景几何复刻批（P0 简化构件）：
        // 立面细件 AUD-421 / 墙外环带 AUD-601 / 墙外电线杆 AUD-561 /
        // 广场分层 AUD-611 / 门卫室（源仓 PropBuilder.BuildGateHardware）/ 教学楼前步道
        BuildFacadeDetails(campus);
        BuildFacadeWindows(campus);
        BuildFacadeEquipment(campus);
        // M7X：教学楼立面道具挂缩放根，窗台/壁柱/钟楼随楼体一起放大。
        BuildTeachingFacadeProps(_teachingScaleRoot);
        // M2b 远景主楼暂不挂载：既有三层楼挡在前面，远景块要么被完全遮住、
        // 要么放大到压满天空。正确做法是把既有教学楼本体升到 5 层（P26b），
        // GLB 与 BuildMainBlock() 保留待用。
        BuildOutsideRing(campus);
        BuildSouthBoundary(campus);
        BuildUtilityPoles(campus);
        BuildPlazaTerrazzo(campus);
        BuildGatehouse(campus);
        BuildTeachingPath(campus);
        BuildWetForecourt(campus);
        BuildPlayground(campus);
        BuildParkingLot(campus);
        BuildLibrary(campus);
        BuildTeachingExpansion(campus);
        _queueStudents = BuildPopulation(campus);
        _strollStudents = BuildPopulationStroll(campus);
        BuildPerimeterWalls(campus);
        BuildEnvironmentClues(campus);
        BuildSceneContent(campus);
        BuildLake(campus);
        // D16：源仓 BuildTrees 位置表第 5 棵 (-35,0,3) 的旧版直译树（Bark004 的唯一
        // 源仓挂载点；当前源仓已升级外部模型，旧 BuildTree 路径仍保留，按它落一棵）。
        BuildLegacyBarkTree(campus);
        BuildCampusTrees(campus);
        BuildCc0Nature(campus);
        BuildCc0NatureDetail(campus);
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
        // 源仓 Unity 组 (35.3,0,22)：Frame 0.3 厚占 x 35.15..35.45，食堂墙外表面 35.5
        // （5cm 缝，整体在墙外）。spike 食堂西墙面 x=11 → 组落 x=10.8，Frame 占
        // 10.65..10.95，命中体在实心楼体碰撞箱(x≥11)之外，交互射线才能先命中 Frame。
        window.Position = new Vector3(10.8f, 0, -41);
        window.Configure(library.ItemById("canteen_breakfast")!, 1,
            Core.Data.ContentAssets.ErrandBreakfastId);
        window.SetPromptText("从窗口要一份早餐");
        window.SetAvailablePeriods(new[] { TimePeriod.Breakfast },
            GameConstants.MealTailMinutes); // 与打饭窗口同口径（单源常量）：07:30–07:49 尾巴
        window.SetClosedNotice("窗口收了，餐盘都摞起来了。明天早起再来。");
        window.SetHideAfterCompleted(false);

        var frame = GeometryKit.Solid("CanteenWindowFrame", new Color(0.44f, 0.42f, 0.38f));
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

        var dark = GeometryKit.Textured("DoorDark", SurfaceTextures.WindowGlass, new Vector3(1, 1, 1));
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

        var cab = GeometryKit.Textured("CabWood", SurfaceTextures.Wood, new Vector3(2, 2, 1));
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
    // 场景件摆位批（2026-11-05 提案逐件落地）
    // ──────────────────────────────────────────────

    /// <summary>
    /// 场景件摆位组。摆位坐标全部来自 reports/scene-props-placement-proposal-2026-11-05.md
    /// （Unity PropBuilder 源仓数据 + 锚点映射 + 楼宽夹紧），本批只做「摆进场景 +
    /// 挂到运行栈 + 触发体接线」，不引资源、不改美术数值。
    /// </summary>
    private void BuildSceneProps(Node3D campus)
    {
        var group = new Node3D { Name = "SceneProps" };
        campus.AddChild(group);

        BuildPhoneBooth(group);
        BuildRecreationSpots(group);
        BuildCanteenWindow(group);
        BuildBenches(group);
        BuildTrashCans(group);
        BuildFlagpole(group);
    }

    /// <summary>
    /// 课外减压活动点 ×4（源仓 PropBuilder.BuildRecreationSpots L877-907）：每处一个
    /// 招牌 + World.RecreationSpot，Configure(kind, spotId) 的 id 与源仓逐字一致
    /// （串 id 会让「每处每日一次」记账串台）。源仓只有招牌、无碰撞；Godot 射线交互
    /// 必需命中体，故每处立一根 0.3×2.0×0.3 的实体立柱。
    ///
    /// 提案坐标：篮球 (23,0,-34)（操场锚 +17/+4）/ 跑步 (6,0,-18)（+0/−12）/
    /// 小卖部 (9,0,-73.1)（宿舍门锚 −7/−5.4，与电话亭 8m 对望）/
    /// 阅读 (−22,0,−51.5)（spike 无图书馆，换语义到教学楼前步道西端，待用户确认）。
    /// 注：提案建议立柱 0.3×1.2×0.3，但相机眼高 1.7m 的水平射线会越过 1.2m 顶，
    /// 交互永远打不中；按功能必需抬到 2.0m（见 docs/scene-wiring-audit.md 注记）。
    /// </summary>
    private void BuildRecreationSpots(Node3D group)
    {
        var postMat = GeometryKit.Solid("RecSpotPost", new Color(0.32f, 0.28f, 0.22f));

        (string name, RecreationKind kind, string id, string prompt, string sign, Vector3 pos)[] spots =
        {
            ("Rec_Basketball", RecreationKind.Basketball, "rec_basketball",
                "打篮球", "篮球架", new Vector3(23, 0, -34)),
            ("Rec_Running", RecreationKind.Running, "rec_running",
                "绕操场跑步", "跑道起点", new Vector3(6, 0, -18)),
            ("Rec_Reading", RecreationKind.Reading, "rec_reading",
                "在图书馆门前看书", "图书馆门前石桌", new Vector3(-22, 0, -51.5f)),
            ("Rec_Store", RecreationKind.Store, "rec_store",
                "去小卖部买零食", "小卖部窗口", new Vector3(9, 0, -73.1f)),
        };

        foreach ((string name, RecreationKind kind, string id, string prompt, string sign, Vector3 pos) in spots)
        {
            var spot = new World.RecreationSpot { Name = name, Position = pos };
            spot.Configure(kind, id);
            spot.SetPromptText(prompt);

            var post = new StaticBody3D { Name = "SpotPost", Position = new Vector3(0, 1f, 0) };
            post.AddChild(new CollisionShape3D
            {
                Name = "PostShape",
                Shape = new BoxShape3D { Size = new Vector3(0.3f, 2f, 0.3f) },
            });
            post.AddChild(new MeshInstance3D
            {
                Name = "PostMesh",
                Mesh = new BoxMesh { Size = new Vector3(0.3f, 2f, 0.3f) },
                MaterialOverride = postMat,
            });
            spot.AddChild(post);

            // 招牌（无碰撞）：源仓 fontSize 1.0 / characterSize 0.14 → 世界字高 0.14m
            var label = new Label3D
            {
                Name = "SpotSign",
                Text = sign,
                Position = new Vector3(0, 2.2f, 0.4f),
                FontSize = 28,
                PixelSize = 0.005f,
                Modulate = new Color(0.94f, 0.92f, 0.86f),
            };
            spot.AddChild(label);

            group.AddChild(spot);
            BuiltCount++;
        }
    }

    /// <summary>
    /// 公共电话（AUD-203；源仓 PropBuilder.BuildPhone 直译）。
    /// 源仓：组 (3,0,37.6) yaw0，Shell 0.9×2.2×0.9 @ 局部 (0,1.1,0)（唯一碰撞体），
    /// 招牌「公共电话」@ (0,2.5,0.46)，组件 World.PhoneBooth，提示「给家里打个电话」。
    /// 提案落位：宿舍门锚 (16,-78.5) 的局部系 Δx=+1、Δz=−5.4（门前 5.4m、东偏 1m）
    /// → (17,0,-73.1)，在广场水磨石内盘（装饰层无碰撞），距包裹柱 (20,-73.5) 3.0m
    /// （>交互半径 2.5m）。
    /// </summary>
    private void BuildPhoneBooth(Node3D group)
    {
        var booth = new World.PhoneBooth { Name = "PhoneBooth" };
        booth.Position = new Vector3(17, 0, -73.1f);
        booth.SetPromptText("给家里打个电话");

        var shellMat = GeometryKit.Solid("PhoneBoothShell", new Color(0.3f, 0.42f, 0.38f));
        var shell = new StaticBody3D { Name = "Shell" }; // 壳体即碰撞体（源仓唯一碰撞）
        shell.Position = new Vector3(0, 1.1f, 0);
        shell.AddChild(new CollisionShape3D
        {
            Name = "ShellCollider",
            Shape = new BoxShape3D { Size = new Vector3(0.9f, 2.2f, 0.9f) },
        });
        shell.AddChild(new MeshInstance3D
        {
            Name = "ShellMesh",
            Mesh = new BoxMesh { Size = new Vector3(0.9f, 2.2f, 0.9f) },
            MaterialOverride = shellMat,
        });
        booth.AddChild(shell);

        // 招牌（无碰撞）：源仓 fontSize 1.0 / characterSize 0.16 → 世界字高 0.16m
        // （FontSize×PixelSize=32×0.005），4 字总宽 0.64m < 亭宽 0.9m
        var sign = new Label3D
        {
            Name = "PhoneSign",
            Text = "公共电话",
            Position = new Vector3(0, 2.5f, 0.46f),
            FontSize = 32,
            PixelSize = 0.005f,
            Modulate = new Color(0.94f, 0.92f, 0.86f),
        };
        booth.AddChild(sign);

        group.AddChild(booth);
        BuiltCount++;
    }

    /// <summary>
    /// 食堂打饭窗口（AUD-221；源仓 PropBuilder.BuildCanteenDining L805-848 直译）。
    /// 源仓：组 (35.3,0,30) yaw0，Frame 0.6×1.8×1.6（hasCollider:false）/ Counter
    /// 0.4×0.12×2（无碰撞）/ 招牌「食堂打饭」@ (−0.3,2.15,0) yaw −90 / 洞口背板 + 两侧衬板 /
    /// 台面两饭盆（直径0.5×高0.18）+ 一汤桶（直径0.56×高0.36）/ 组件 World.CanteenWindow，
    /// 提示「在食堂打饭」。
    /// 提案落位：(11.2,0,-49)（食堂中心锚 Δx=−6.7/Δz=+4；与既有早餐取物点 (11.2,-41)
    /// 正好 8m，保持源仓「z=30 与 z=22 差 8m」的两窗分工：早餐=取物、三餐=吃饭）。
    /// 组朝向沿用既有早餐窗同一贴墙口径 yaw0（西墙面 x=11 沿 z 走向；若按提案字面
    /// 组 yaw −90，窗框会垂直于墙、插入楼体 0.8m 且招牌朝南——朝向 −90 实为招牌朝向）。
    /// 源仓 Frame 无碰撞，Godot 相机射线交互必需命中体 → 另挂独立 StaticBody3D
    /// 「WindowBody」（0.3×1.8×1.0，贴西墙面外 0.1m），不并入 Frame。
    /// </summary>
    private void BuildCanteenWindow(Node3D group)
    {
        var window = new World.CanteenWindow { Name = "CanteenWindow" };
        window.Position = new Vector3(11.2f, 0, -49);
        window.SetPromptText("在食堂打饭");

        var frameMat = GeometryKit.Solid("CanteenDiningFrame", new Color(0.42f, 0.45f, 0.5f));
        var trayMat = GeometryKit.Solid("CanteenDiningTray", new Color(0.72f, 0.7f, 0.64f));
        var darkMat = GeometryKit.Textured("DoorDark", SurfaceTextures.WindowGlass, new Vector3(1, 1, 1));

        // 独立命中体：窗框西面外侧 0.1m（x 全局 10.6~10.9），不与楼体碰撞体(x≥11)重叠
        var body = new StaticBody3D
        {
            Name = "WindowBody",
            Position = new Vector3(-0.45f, 0.9f, 0),
        };
        body.AddChild(new CollisionShape3D
        {
            Name = "BodyShape",
            Shape = new BoxShape3D { Size = new Vector3(0.3f, 1.8f, 1f) },
        });
        window.AddChild(body);

        // 窗框 / 台面（源仓两件均无碰撞）
        window.AddChild(GeometryKit.Box("Frame", new Vector3(0.6f, 1.8f, 1.6f),
            new Vector3(0, 0.9f, 0), frameMat));
        window.AddChild(GeometryKit.Box("Counter", new Vector3(0.4f, 0.12f, 2f),
            new Vector3(-0.35f, 0.95f, 0), trayMat));

        // 洞口背板 + 两侧衬板（源仓 M5·V16/V17 同款；均无碰撞）
        window.AddChild(GeometryKit.Box("SvcWin_Open_B", new Vector3(0.02f, 1.1f, 1.05f),
            new Vector3(-0.32f, 1.15f, 0), darkMat));
        window.AddChild(GeometryKit.Box("SvcWin_Jamb_B_L", new Vector3(0.02f, 1.3f, 0.16f),
            new Vector3(-0.32f, 1.15f, -0.65f), frameMat));
        window.AddChild(GeometryKit.Box("SvcWin_Jamb_B_R", new Vector3(0.02f, 1.3f, 0.16f),
            new Vector3(-0.32f, 1.15f, 0.65f), frameMat));

        // 台面三件（源仓 Cylinder 参数序为 直径→高，Godot 为 高→直径，已换算）
        window.AddChild(GeometryKit.Cylinder("SvcWin_Basin_1", 0.18f, 0.5f,
            new Vector3(-0.35f, 1.101f, -0.5f), trayMat));
        window.AddChild(GeometryKit.Cylinder("SvcWin_Basin_2", 0.18f, 0.5f,
            new Vector3(-0.35f, 1.101f, 0.05f), trayMat));
        window.AddChild(GeometryKit.Cylinder("SvcWin_SoupBarrel", 0.36f, 0.56f,
            new Vector3(-0.35f, 1.192f, 0.6f), trayMat));

        // 招牌（无碰撞）：源仓 characterSize 0.2 → 世界字高 0.2m（40×0.005），朝向 −90（朝西/主干道）
        var sign = new Label3D
        {
            Name = "WindowSign",
            Text = "食堂打饭",
            Position = new Vector3(-0.3f, 2.15f, 0),
            RotationDegrees = new Vector3(0, -90, 0),
            FontSize = 40,
            PixelSize = 0.005f,
            Modulate = new Color(0.94f, 0.92f, 0.86f),
        };
        window.AddChild(sign);

        group.AddChild(window);
        BuiltCount++;
    }

    /// <summary>
    /// 长椅 ×6（源仓 PropBuilder.BuildBenches L414-470 数值直译；落点按提案 §6 职责重选，
    /// 非逐点映射——环湖/操场几何 spike 未迁）。Seat 1.8×0.06×0.5 @ y0.42 是唯一碰撞
    /// （坐面顶 0.50 由 4 条板条构成），靠背/扶手/铁架零碰撞。
    /// 第 3 张按实测走点冲突西移 2m：`(-10,0,-46)` → `(-12,0,-46)`（原落点压在
    /// `(0,-30)→(-14,-52)` 走点连线上，walked 339.6m；西移后 101.3m、5/5）。
    /// </summary>
    private void BuildBenches(Node3D group)
    {
        var wood = GeometryKit.Solid("BenchWood", new Color(0.45f, 0.34f, 0.24f));
        // P9-C3：源仓金属件是深铁灰，不是白漆；白件在草地/水泥地上过亮，读作塑料板。
        // P9-B3：铁架改用金属磨损 shader（底部锈渍/雨痕），共享缓存口径不变。
        var metal = GeometryKit.MetalWear("BenchMetalWear",
            new Color(0.23f, 0.24f, 0.25f), sampleIronPaint: false,
            wearStrength: 0.38f, roughness: 0.45f, metallic: 0.45f);

        (Vector3 pos, float yaw)[] placements =
        {
            (new Vector3(-6, 0, -86), 180f),   // 湖岸南侧，面向湖
            (new Vector3(2, 0, -86), 180f),    // 同上，避让宿舍楼 x≥6
            (new Vector3(-12, 0, -46), 90f),   // 教学楼前步道东侧（原 -10 挡走点，西移 2m）
            (new Vector3(5, 0, -20), 270f),    // 主路东侧、路灯之间
            (new Vector3(12, 0, -70), 90f),    // 宿舍前广场西缘
            (new Vector3(8, 0, -36), 90f),     // 食堂前空地
        };

        float[] slatZ = { -0.165f, -0.055f, 0.055f, 0.165f };
        for (int i = 0; i < placements.Length; i++)
        {
            var bench = new Node3D { Name = $"Bench_{i}", Position = placements[i].pos };
            bench.RotationDegrees = new Vector3(0, placements[i].yaw, 0);

            bench.AddChild(GeometryKit.Box("Seat", new Vector3(1.8f, 0.06f, 0.5f),
                new Vector3(0, 0.42f, 0), wood));
            bench.AddChild(GeometryKit.StaticBox("SeatBody", new Vector3(1.8f, 0.06f, 0.5f),
                new Vector3(0, 0.42f, 0)));

            for (int s = 0; s < 4; s++)
            {
                bench.AddChild(GeometryKit.Box($"BenchSlat_{s}", new Vector3(1.78f, 0.05f, 0.1f),
                    new Vector3(0, 0.475f, slatZ[s]), wood));
            }

            bench.AddChild(GeometryKit.Box("Backrest", new Vector3(1.8f, 0.1f, 0.06f),
                new Vector3(0, 0.92f, -0.22f), wood));
            bench.AddChild(GeometryKit.Box("BackSlat_Low", new Vector3(1.8f, 0.1f, 0.06f),
                new Vector3(0, 0.72f, -0.22f), wood));

            bench.AddChild(GeometryKit.Box("LegL", new Vector3(0.06f, 0.42f, 0.34f),
                new Vector3(-0.75f, 0.21f, 0), metal));
            bench.AddChild(GeometryKit.Box("LegR", new Vector3(0.06f, 0.42f, 0.34f),
                new Vector3(0.75f, 0.21f, 0), metal));
            bench.AddChild(GeometryKit.Box("BenchArm_L", new Vector3(0.05f, 0.05f, 0.46f),
                new Vector3(-0.86f, 0.58f, 0), metal));
            bench.AddChild(GeometryKit.Box("BenchArm_R", new Vector3(0.05f, 0.05f, 0.46f),
                new Vector3(0.86f, 0.58f, 0), metal));

            group.AddChild(bench);
            BuiltCount++;
        }
    }

    /// <summary>
    /// 垃圾桶 ×5（源仓 PropBuilder.BuildTrashCans L472-501 数值直译）。Body 0.46×0.86×0.46
    /// 是唯一碰撞，盖/箍/投口零碰撞。
    /// </summary>
    private void BuildTrashCans(Node3D group)
    {
        var canMat = GeometryKit.Solid("TrashCan", new Color(0.25f, 0.3f, 0.28f));
        var bandMat = GeometryKit.Solid("TrashBand", new Color(0.25f, 0.26f, 0.28f));

        Vector3[] positions =
        {
            new(3.5f, 0, -2), new(-3.5f, 0, -2), new(12.5f, 0, -72),
            new(4.5f, 0, -46), new(-24, 0, -50),
        };

        for (int i = 0; i < positions.Length; i++)
        {
            var can = new Node3D { Name = $"TrashCan_{i}", Position = positions[i] };
            can.AddChild(GeometryKit.Box("Body", new Vector3(0.46f, 0.86f, 0.46f),
                new Vector3(0, 0.43f, 0), canMat));
            can.AddChild(GeometryKit.StaticBox("TrashBody", new Vector3(0.46f, 0.86f, 0.46f),
                new Vector3(0, 0.43f, 0)));
            can.AddChild(GeometryKit.Box("Lid", new Vector3(0.5f, 0.06f, 0.5f),
                new Vector3(0, 0.89f, 0), canMat));
            can.AddChild(GeometryKit.Box("CanBand_Low", new Vector3(0.5f, 0.05f, 0.5f),
                new Vector3(0, 0.16f, 0), bandMat));
            can.AddChild(GeometryKit.Box("CanBand_High", new Vector3(0.5f, 0.05f, 0.5f),
                new Vector3(0, 0.66f, 0), bandMat));
            can.AddChild(GeometryKit.Box("CanSlot", new Vector3(0.22f, 0.03f, 0.07f),
                new Vector3(0, 0.925f, 0.1f), bandMat));

            group.AddChild(can);
            BuiltCount++;
        }
    }

    /// <summary>
    /// 旗杆 ×1（源仓 PropBuilder.BuildFlagpole L503-533 数值直译）。Pole r0.16×h11
    /// 是唯一碰撞（含杆顶球/旗绳/7 片旗布全零碰撞）。
    /// </summary>
    private void BuildFlagpole(Node3D group)
    {
        var poleMat = GeometryKit.Solid("FlagPole", new Color(0.75f, 0.76f, 0.78f));
        var baseMat = GeometryKit.Solid("FlagBase", new Color(0.55f, 0.55f, 0.52f));
        var flagRed = GeometryKit.Solid("FlagRed", new Color(0.7f, 0.12f, 0.12f));

        var pole = new Node3D { Name = "Flagpole", Position = new Vector3(-24.5f, 0, -30) };

        pole.AddChild(GeometryKit.Cylinder("Pole", 11f, 0.32f, new Vector3(0, 5.5f, 0), poleMat));
        var body = new StaticBody3D { Name = "FlagPoleBody", Position = new Vector3(0, 5.5f, 0) };
        body.AddChild(new CollisionShape3D
        {
            Name = "FlagPoleShape",
            Shape = new CylinderShape3D { Radius = 0.16f, Height = 11f },
        });
        pole.AddChild(body);
        pole.AddChild(GeometryKit.Box("Base", new Vector3(1.4f, 0.3f, 1.4f),
            new Vector3(0, 0.15f, 0), baseMat));

        float[] segYaw = { 2f, 5f, 9f, 6f, -2f, -8f, -5f };
        float[] segZ = { 0.00f, 0.04f, 0.09f, 0.11f, 0.08f, 0.00f, -0.08f };
        for (int i = 0; i < 7; i++)
        {
            var seg = GeometryKit.Box($"FlagSeg_{i + 1}", new Vector3(0.32f, 1.3f, 0.03f),
                new Vector3(0.17f + 0.31f * i, 10f, segZ[i]), flagRed);
            seg.RotationDegrees = new Vector3(0, segYaw[i], 0);
            pole.AddChild(seg);
        }

        var ball = new MeshInstance3D
        {
            Name = "FlagBall",
            Mesh = new SphereMesh { Radius = 0.12f, Height = 0.24f },
            Position = new Vector3(0, 11.1f, 0),
            MaterialOverride = poleMat,
        };
        pole.AddChild(ball);
        pole.AddChild(GeometryKit.Cylinder("FlagRope", 10.9f, 0.04f,
            new Vector3(-0.11f, 5.45f, 0), poleMat));

        group.AddChild(pole);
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
    /// 场景内容件（P7 批 3f，2026-11-18；源仓 PropBuilder.BuildCars/BuildAnnouncementBoard/
    /// BuildSportsEquipment + SceneSetupTool.CreateBattery 直译）：
    /// ① 停车场车辆 ×7（SlotWorld 公式随 spike 停车场组心 (36,-24) z+4；车身/座舱/前后窗/
    ///    侧窗/门缝/后视镜/车牌/轮×4=14 件/车；朝向以索引奇偶替代 Unity Random.value 保持确定性）；
    ///    车身/座舱带碰撞（源仓默认），其余零碰撞。
    /// ② 宣传栏 @ (9,-46)（Face/Frame/Roof/双柱+告示纸 3 张，源仓同坐标）。
    /// ③ 体育器材·单杠（3 件：双柱+横杠，场东南角源坐标）+ 篮球架（3 件，SceneContent，
    ///    篮球活动点语义位）/ 足球门×2（各 3 件，Playground 子树，场地两端）——续件 2026-11-20，
    ///    源值不在本机按语义替位+残差注记候销账。
    /// ④ 电池 ×4（校内三处+墙外西窄道一处奖励翻墙探索；PickupBatteryNode 交互拾取→背包
    ///    battery；坐标随 spike 组心映射）。
    /// </summary>
    private void BuildSceneContent(Node3D campus)
    {
        var group = new Node3D { Name = "SceneContent" };
        campus.AddChild(group);

        var glass = GeometryKit.Solid("CarGlass", new Color(0.1f, 0.12f, 0.15f));
        var tire = GeometryKit.Solid("CarTire", new Color(0.06f, 0.06f, 0.07f));
        var line = GeometryKit.Solid("LineWhite", new Color(0.92f, 0.92f, 0.9f));
        Color[] carColors =
        {
            new(0.24f, 0.26f, 0.3f), new(0.5f, 0.48f, 0.45f),
            new(0.16f, 0.18f, 0.2f), new(0.42f, 0.2f, 0.18f),
            new(0.3f, 0.32f, 0.34f), new(0.6f, 0.58f, 0.55f),
            new(0.2f, 0.22f, 0.25f)
        };
        (int Slot, bool North)[] carSlots =
        {
            (0, true), (1, true), (3, true), (4, true),
            (1, false), (2, false), (5, false)
        };

        // 停车场组心 spike (36,-24)（源仓 (36,-28) 北移 4m 残差随段 1/2）
        float lotCx = 36f, lotCz = -24f;
        for (int i = 0; i < carSlots.Length; i++)
        {
            float slotX = lotCx + (-13f + carSlots[i].Slot * 5.2f + 2.6f);
            float slotZ = lotCz + (carSlots[i].North ? 8.5f : -8.5f);
            var car = new Node3D { Name = "Car_" + i, Position = new Vector3(slotX, 0, slotZ) };
            // 确定性朝向（源仓 Random.value<0.5 → 索引奇偶替代）
            car.RotationDegrees = new Vector3(0, i % 2 == 0 ? 0 : 180, 0);
            group.AddChild(car);
            // AUD-541 合批口径：按名共享缓存（GeometryKit.Solid 缓存），逐车不同色但同色两件共享
            var bodyColor = GeometryKit.Solid("CarBody" + i, carColors[i % carColors.Length]);
            car.AddChild(GeometryKit.Box("Body", new Vector3(1.85f, 0.55f, 4.3f),
                new Vector3(0, 0.55f, 0), bodyColor));
            car.AddChild(GeometryKit.StaticBox("Body_Body", new Vector3(1.85f, 0.55f, 4.3f),
                new Vector3(0, 0.55f, 0)));
            car.AddChild(GeometryKit.Box("Cabin", new Vector3(1.65f, 0.6f, 2.1f),
                new Vector3(0, 1.12f, -0.2f), bodyColor));
            car.AddChild(GeometryKit.Box("Windshield", new Vector3(1.5f, 0.5f, 0.1f),
                new Vector3(0, 1.12f, 0.9f), glass));
            car.AddChild(GeometryKit.Box("RearWindow", new Vector3(1.5f, 0.45f, 0.1f),
                new Vector3(0, 1.12f, -1.3f), glass));
            foreach (float sideX in new[] { -0.86f, 0.86f })
            {
                string side = sideX < 0 ? "L" : "R";
                car.AddChild(GeometryKit.Box("WinSide_" + side + "_" + i,
                    new Vector3(0.03f, 0.45f, 1.7f), new Vector3(sideX, 1.12f, -0.2f), glass));
                car.AddChild(GeometryKit.Box("DoorSeam_" + side + "_" + i,
                    new Vector3(0.012f, 0.52f, 0.045f),
                    new Vector3(sideX < 0 ? -0.94f : 0.94f, 0.55f, -0.6f), tire));
                car.AddChild(GeometryKit.Box("Mirror_" + side + "_" + i,
                    new Vector3(0.16f, 0.09f, 0.08f),
                    new Vector3(sideX < 0 ? -1.0f : 1.0f, 1.02f, 0.75f), tire));
            }
            car.AddChild(GeometryKit.Box("PlateRear", new Vector3(0.55f, 0.16f, 0.03f),
                new Vector3(0, 0.45f, -2.17f), line));
            for (int w = 0; w < 4; w++)
            {
                float wx = w % 2 == 0 ? -0.92f : 0.92f;
                float wz = w < 2 ? 1.4f : -1.4f;
                var wheel = GeometryKit.Cylinder("Wheel_" + i + "_" + w, 0.62f, 0.24f,
                    new Vector3(wx, 0.32f, wz), tire);
                wheel.RotationDegrees = new Vector3(0, 0, 90);
                car.AddChild(wheel);
            }
            BuiltCount += 30;
        }

        // 宣传栏 @ (9,-46)（源仓同坐标；主路东侧、南门内侧）
        var board = new Node3D { Name = "AnnouncementBoard", Position = new Vector3(9f, 0, -46f) };
        group.AddChild(board);
        var frameMat = GeometryKit.Solid("BoardFrame", new Color(0.3f, 0.25f, 0.18f));
        var faceMat = GeometryKit.Solid("BoardFace", new Color(0.16f, 0.2f, 0.24f));
        board.AddChild(GeometryKit.Box("Face", new Vector3(4.4f, 2.2f, 0.25f),
            new Vector3(0, 1.8f, 0.05f), faceMat));
        board.AddChild(GeometryKit.Box("Frame", new Vector3(4.7f, 2.5f, 0.2f),
            new Vector3(0, 1.8f, 0), frameMat));
        board.AddChild(GeometryKit.Box("Roof", new Vector3(5f, 0.15f, 0.8f),
            new Vector3(0, 3.15f, 0.2f), frameMat));
        board.AddChild(GeometryKit.Box("PostL", new Vector3(0.2f, 1.2f, 0.2f),
            new Vector3(-1.8f, 0.6f, 0), frameMat));
        board.AddChild(GeometryKit.Box("PostR", new Vector3(0.2f, 1.2f, 0.2f),
            new Vector3(1.8f, 0.6f, 0), frameMat));
        var paperW = GeometryKit.Solid("NoticePaperWhite", new Color(0.93f, 0.92f, 0.88f));
        var paperY = GeometryKit.Solid("NoticePaperAged", new Color(0.87f, 0.83f, 0.70f));
        board.AddChild(GeometryKit.Box("NoticePaper_0", new Vector3(0.6f, 0.8f, 0.02f),
            new Vector3(-1.2f, 1.9f, 0.19f), paperW));
        board.AddChild(GeometryKit.Box("NoticePaper_1", new Vector3(0.6f, 0.8f, 0.02f),
            new Vector3(0f, 1.9f, 0.19f), paperY));
        board.AddChild(GeometryKit.Box("NoticePaper_2", new Vector3(0.6f, 0.8f, 0.02f),
            new Vector3(1.2f, 1.9f, 0.19f), paperW));
        BuiltCount += 7;

        // 体育器材·单杠（源仓场东南角坐标）
        var steel = GeometryKit.Solid("SportsSteel", new Color(0.36f, 0.38f, 0.40f));
        group.AddChild(GeometryKit.Box("Bars_Post_L", new Vector3(0.12f, 1.5f, 0.12f),
            new Vector3(-25.4f, 0.75f, -36.5f), steel));
        group.AddChild(GeometryKit.Box("Bars_Post_R", new Vector3(0.12f, 1.5f, 0.12f),
            new Vector3(-24.6f, 0.75f, -36.5f), steel));
        group.AddChild(GeometryKit.Box("Bars_Bar", new Vector3(1.5f, 0.09f, 0.09f),
            new Vector3(-25f, 1.5f, -36.5f), steel));
        BuiltCount += 3;

        // 体育器材·篮球架（批 3 续件，2026-11-20）：源仓逐值不在本机——按篮球活动点
        // (23,0,-34) 语义位替位（其招牌「篮球架」所指），残差注记候源仓核对销账（D14 先例）。
        // 篮板下沿 2.575/筐口 2.6 简化口径；归 SceneContent 子树（AUD-723 子树计数）。
        var hoopSteel = GeometryKit.Solid("HoopSteel", new Color(0.45f, 0.47f, 0.5f));
        var hoopBoard = GeometryKit.Solid("HoopBoard", new Color(0.9f, 0.92f, 0.95f));
        var hoopRim = GeometryKit.Solid("HoopRim", new Color(0.85f, 0.35f, 0.12f));
        group.AddChild(GeometryKit.Box("Hoop_Post", new Vector3(0.16f, 3.6f, 0.16f),
            new Vector3(23.5f, 1.8f, -36f), hoopSteel));
        group.AddChild(GeometryKit.Box("Hoop_Board", new Vector3(1.8f, 1.05f, 0.06f),
            new Vector3(23.5f, 3.1f, -35.85f), hoopBoard));
        group.AddChild(GeometryKit.Cylinder("Hoop_Rim", 0.04f, 0.46f,
            new Vector3(23.5f, 2.6f, -35.55f), hoopRim));
        BuiltCount += 3;

        // 电池 ×4（校内三处+墙外西窄道；源仓 CreateBattery 直译：横放圆柱+拾取交互）
        var batteryMetal = GeometryKit.Solid("BatteryMetal", new Color(0.7f, 0.72f, 0.75f));
        (string Name, Vector3 Pos)[] batteries =
        {
            ("Battery_Parking", new Vector3(52f, 0.45f, -32f)),
            ("Battery_Playground", new Vector3(-52f, 0.45f, -14f)),
            ("Battery_Plaza", new Vector3(-14f, 0.45f, -92f)),
            ("Battery_OutsideWest", new Vector3(-63f, 0.45f, -38f)),
        };
        var batteryItem = Library.ItemById("battery");
        foreach (var battery in batteries)
        {
            var node = new World.PickupBatteryNode
            { Name = battery.Name, Position = battery.Pos };
            node.Configure(batteryItem, "捡起电池",
                "你把电池揣进了口袋。（手电的备件+1）");
            group.AddChild(node);
            var body = new StaticBody3D { Name = battery.Name + "_Body" };
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.6f, 0.6f, 0.6f) } });
            node.AddChild(body);
            var cylinder = GeometryKit.Cylinder(battery.Name + "_Body_Mesh", 0.4f, 0.24f,
                new Vector3(0, 0.2f, 0), batteryMetal);
            cylinder.RotationDegrees = new Vector3(0, 0, 90);
            node.AddChild(cylinder);
            BuiltCount += 3;
        }
    }

    /// <summary>
    /// 人群组建（P7 批 3b，GDD §6.1b）：早操方阵 12（操场跑道环 r13 均匀分布）+
    /// 日常人流 10（四路线：环湖/食堂向/教学楼步道向/校门向；各线 2~3 点折返路径）。
    /// 路径点贴地 y=0.1（groundY）；学生用胶囊体构（人群无交互/无对话，真模型批不覆盖——
    /// 源仓 48+ 模型全量铺开候资产批，注记）。Director.Setup 接线后按出勤表调度。
    /// </summary>
    private StudentNPC[] BuildPopulation(Node3D campus)
    {
        var group = new Node3D { Name = "Population_Queue" };
        campus.AddChild(group);

        const float cx = -36f, cz = -28f, ringR = 13f;
        var students = new List<StudentNPC>();
        for (int i = 0; i < 12; i++)
        {
            float ang = i * 30f;
            float rad = Mathf.DegToRad(ang);
            Vector3 p = new Vector3(cx + Mathf.Cos(rad) * ringR, 0.1f, cz - Mathf.Sin(rad) * ringR);
            students.Add(BuildCrowdStudent(group, $"Crowd_Queue_{i:00}", new[] { p }));
        }

        // 方阵环形路径（队形感）：每人沿自己所在的弧段缓步走 3 点小环
        for (int i = 0; i < students.Count; i++)
        {
            float ang0 = i * 30f, ang1 = i * 30f + 12f, ang2 = i * 30f + 24f;
            var path = new List<Vector3>();
            foreach (float a in new[] { ang0, ang1, ang2 })
            {
                float rad = Mathf.DegToRad(a);
                path.Add(new Vector3(cx + Mathf.Cos(rad) * ringR, 0.1f, cz - Mathf.Sin(rad) * ringR));
            }
            students[i].Setup(path.ToArray(), 0.9f, 3.5f, 0.1f, 0f, null, null);
        }

        BuiltCount += 12 * 6;
        return students.ToArray();
    }

    private StudentNPC[] BuildPopulationStroll(Node3D campus)
    {
        var group = new Node3D { Name = "Population_Stroll" };
        campus.AddChild(group);

        // 四路线（GDD §6.1b：环湖/食堂向/教学楼步道向/校门向）
        Vector3[][] routes =
        {
            // 环湖 3（湖心 (-6,-102) 环 r11 折返三弧点）
            new[] { new Vector3(-6f, 0.1f, -91f), new Vector3(5f, 0.1f, -102f), new Vector3(-6f, 0.1f, -113f) },
            // 食堂向 3（宿舍门 (16,-78.5) → 食堂门 (10.5,-45) 沿主路西缘）
            new[] { new Vector3(14f, 0.1f, -76f), new Vector3(11f, 0.1f, -60f), new Vector3(10f, 0.1f, -46f) },
            // 教学楼步道向 2（主路 → 一号楼门前步道）
            new[] { new Vector3(-4f, 0.1f, -30f), new Vector3(-13f, 0.1f, -50f) },
            // 校门向 2（主路中段 → 南门）
            new[] { new Vector3(0f, 0.1f, -20f), new Vector3(0.5f, 0.1f, -2f) },
        };
        int[] perRoute = { 3, 3, 2, 2 };

        var students = new List<StudentNPC>();
        int id = 0;
        for (int r = 0; r < routes.Length; r++)
        {
            for (int k = 0; k < perRoute[r]; k++)
            {
                // 同线多人错峰：路径整体沿 z 偏移 k*1.2m（前后拉开距离）
                var path = new Vector3[routes[r].Length];
                for (int i2 = 0; i2 < routes[r].Length; i2++)
                    path[i2] = new Vector3(routes[r][i2].X + k * 0.8f, 0.1f, routes[r][i2].Z + k * 1.2f);
                students.Add(BuildCrowdStudent(group, $"Crowd_Stroll_{id:00}", path));
                students[^1].Setup(path, 1.3f + (path.Length % 3) * 0.15f, 4.0f, 0.1f, 0f, null, null);
                id++;
            }
        }

        BuiltCount += 10 * 6;
        return students.ToArray();
    }

    /// <summary>
    /// 人群学生（M7BY）：近档 v2 真模型 + 远档胶囊三件套，由 CrowdLod 按 26m 切换。
    /// 无交互件；共享材质直用——调暗走克隆。资产缺失时胶囊常显，行为/路径/断言不变。
    /// </summary>
    private StudentNPC BuildCrowdStudent(Node3D group, string name, Vector3[] path)
    {
        var root = new StudentNPC { Name = name, Position = path[0] };
        group.AddChild(root);

        var uniform = GeometryKit.Solid("CrowdUniform", new Color(0.3f, 0.34f, 0.42f));
        var skin = GeometryKit.Solid("CrowdSkin", new Color(0.78f, 0.68f, 0.58f));
        var pack = GeometryKit.Solid("CrowdPack", new Color(0.2f, 0.22f, 0.26f));

        var simple = new Node3D { Name = "Simple", Visible = false };
        // 远档胶囊要按「脚在地面」摆：胶囊网格是中心锚点，抬 0.85 才不让下半身埋进操场
        // （旧版人群就是埋了 0.75m，30m 外读成一根根矮桩，也是这轮换 v2 时才发现）。
        simple.Position = new Vector3(0f, 0.85f, 0f);
        root.AddChild(simple);
        var body = new MeshInstance3D { Name = "Body" };
        body.Mesh = new CapsuleMesh { Radius = 0.18f, Height = 1.7f };
        body.MaterialOverride = uniform;
        simple.AddChild(body);
        var head = new MeshInstance3D { Name = "Head" };
        head.Mesh = new SphereMesh { Radius = 0.16f, Height = 0.32f };
        head.Position = new Vector3(0, 0.95f, 0);
        head.MaterialOverride = skin;
        simple.AddChild(head);
        var backpack = new MeshInstance3D { Name = "Backpack" };
        backpack.Mesh = new BoxMesh { Size = new Vector3(0.3f, 0.44f, 0.16f) };
        backpack.Position = new Vector3(0, 0.28f, 0.24f);
        backpack.MaterialOverride = pack;
        simple.AddChild(backpack);

        Node3D? detail = TryBuildCrowdV2Visual(_crowdVisualIndex++);
        if (detail == null)
        {
            simple.Visible = true;
            return root;
        }

        root.AddChild(detail);
        if (_crowdLod == null)
        {
            _crowdLod = new CrowdLod { Name = "CrowdLod" };
            group.AddChild(_crowdLod);
        }
        _crowdLod.Register(root, detail, simple);
        return root;
    }

    /// <summary>
    /// M7BY：把 v2 资产装成一名人群学生的近档视觉。与 p22 取证人群同一口径
    /// （1.07 放大、配色变体、静态步行帧）：人群在走，脚必须落在步行帧上，
    /// 所以按序号错开相位 Seek 后再 Pause，避免 22 个人同一帧、像立牌。
    /// </summary>
    private Node3D? TryBuildCrowdV2Visual(int index)
    {
        if (!_crowdV2Tried)
        {
            _crowdV2Tried = true;
            const string path = "res://assets/art/ai_avatar_v2_uni.glb";
            if (ResourceLoader.Exists(path))
                _crowdV2Scene = ResourceLoader.Load<PackedScene>(path);
            if (_crowdV2Scene == null)
                GD.PushWarning($"M7BY: 人群 v2 资产缺失（{path}），人群沿用胶囊替身");
        }
        if (_crowdV2Scene == null || _crowdV2Scene.Instantiate() is not Node3D model)
            return null;

        model.Name = "Detail";
        // 与主角同口径：v2 模型自身朝 +Z，挂 180° 才和节点 -Z 前向一致。
        model.RotationDegrees = new Vector3(0f, 180f, 0f);
        float heightBias = 0.96f + (index % 5) * 0.02f;
        model.Scale = Vector3.One * (1.07f * heightBias);
        UniformVariants.Apply(model, index);
        float bright = 1.00f + ((index % 3) - 1) * 0.04f;
        UniformVariants.ApplyLook(model, new Color(bright, bright, bright));

        foreach (Node node in model.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (node is not MeshInstance3D mesh)
                continue;
            // 人群不投影：22 套骨骼阴影会把黄昏的低角度太阳切成一片碎影，成本也不划算。
            mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            mesh.Layers = 3;
        }

        foreach (Node node in model.FindChildren("*", "AnimationPlayer", true, false))
        {
            if (node is not AnimationPlayer player)
                continue;
            string[] clips = player.GetAnimationList();
            if (clips.Length > 0)
            {
                double length = player.GetAnimation(clips[0]).Length;
                player.Play(clips[0]);
                player.Seek((0.3 + index * 0.19) % Mathf.Max(length, 0.1), true);
                player.Pause();
            }
            break;
        }

        return model;
    }

    /// <summary>
    /// 单个命名 NPC 构造：Unity NpcBuilder.BuildStudent 全分支直译（P7 批 1，2026-11-17）。
    /// 主分支 = Kenney Blocky 真模型（12 款池按 name 稳定哈希轮转，proto.114 同构：
    /// 自适应缩放到身高 1.45m、脚底贴地落位、FBX 自带 AnimationPlayer 闲置——
    /// 骨骼动画拍板文本明确本批不接，滑行沿用 M-5a 口径）；降级分支 = 胶囊三件套
    /// （资产缺失兜底，学生不消失）。节点树（Unity 同物体多组件的等价展开）：
    /// 根 = NpcDialogueInteractable，子 = StudentNPC（模型或胶囊体构，异常态隐藏由它
    /// 统一接管）+ StaticBody3D 胶囊碰撞（交互射线经父链命中根交互件；
    /// InteractionSystem 只认 IsEnabled，异常态由 NpcDialogueInteractable._Process 关闭）。
    /// 碰撞统一沿用降级分支口径（r0.18/h1.7 中心在根）——源仓模型分支
    /// （r0.24/h1.45 center(0,0.7,0)）与其降级分支本就异构，Godot 两侧统一，
    /// 交互命中/挡玩家语义不因资产在场与否变化（差异注记，见验收报告 §二十一）。
    /// </summary>
    private void BuildNamedStudent(Node3D group, string nodeName, Vector3 position,
        float yaw, NPCData npcData)
    {
        var root = new NpcDialogueInteractable { Name = nodeName };
        root.Position = position;
        root.RotationDegrees = new Vector3(0, yaw, 0);
        root.SetPromptText($"与{npcData.DisplayName}交谈");

        var headNormal = GeometryKit.Solid("StudentHead", new Color(0.78f, 0.68f, 0.58f));
        var headFaceless = GeometryKit.Solid("StudentHeadFaceless", new Color(0.05f, 0.05f, 0.06f));

        var student = new StudentNPC { Name = "Student" };
        root.AddChild(student);

        PackedScene? modelScene = LoadStudentModel(nodeName, out string modelId);
        if (modelScene != null)
        {
            // 主分支：真模型实例化。ufbx 实测 0 碰撞件（探针 2026-11-17），
            // 源仓「剥 Collider/marker」在本侧为无对应件（注记，不臆造）。
            var model = modelScene.Instantiate<Node3D>();
            model.Name = "StudentModel";
            student.AddChild(model);

            // 自适应缩放：渲染包围盒高度 → 目标身高 1.45m（对齐原胶囊系，源仓同款门限）
            Aabb aabb = ComputeSubtreeAabb(model);
            float rawHeight = aabb.Size.Y;
            if (rawHeight > 0.01f)
            {
                float s = 1.45f / rawHeight;
                model.Scale = new Vector3(s, s, s);
            }

            // 落位：ufbx 实测 FBX 原点=脚底（vmin_y=0、身高 2.7，探针 2026-11-17）→
            // 缩放后脚底在 model 局部 0；根系约定根=胶囊中心（y0.85），脚底贴地取
            // Position.y=-BodyY。源仓 localPosition=0 的落位依赖其导入器原点约定，
            // 「学生站立贴地」语义目标一致，根系换算差异如实注记（验收报告 §二十一）。
            model.Position = new Vector3(0, -0.85f, 0);

            // FBX 自带动画库解扣（迁移计划 §3 预留项，2026-11-17 用户放行）：
            // 走行态 walk 循环、待立态 idle，缺席停播（StudentNPC.UpdateAnimation）。
            student.BindAnimation(model.FindChild("AnimationPlayer", true, false)
                as AnimationPlayer);
        }
        else
        {
            GD.PushError("[CampusSpike] 盘上无 Kenney 角色模型（M-5a 资产缺失）：" + modelId
                + " —— 回退胶囊拼装（学生不消失）");
            var uniform = GeometryKit.Solid("StudentUniform", new Color(0.2f, 0.33f, 0.55f));
            var backpack = GeometryKit.Solid("StudentBackpack", new Color(0.12f, 0.13f, 0.16f));

            // 体构兜底分支（Unity 值）：胶囊 r0.18/h1.7 中心在根；头球 r0.16 局部(0,0.95,0)；
            // 背包 0.3×0.44×0.16 局部(0,0.28,0.24)——Unity z=-0.24 在其(+z 前)背面，
            // Godot 前向为 -z，镜像取 +0.24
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
        }

        // 静止单点路径（Unity path=new Vector3[0] → 单点"原地"）；walkSpeed 公式
        // 1.5+(len%3)*0.25 len=1 → 1.75，runSpeed 4.6，groundY=BodyY 0.85。
        // 两态材质两分支同传（proto.114 接口不变）：模型分支无 "Head" 节点
        // （FBX 内部网格节点名为小写 head），面容换装在模型分支静默跳过 =
        // 源仓模型分支同构（黑影态整模黑化候对接批）。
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
    /// Kenney Blocky 模型池（源仓 NpcBuilder.BuildStudent:147 逐款一致，
    /// a~r 款号范围内取 12 款）与稳定名哈希轮转。Unity string.GetHashCode 运行时
    /// 相关（.NET 进程内随机化），跨引擎不可复现——「同名固定款、名间差异化确定」
    /// 的轮转语义以固定算法承载（FNV-1a 32），判据钉确定性不变量，不追求与 Unity
    /// 逐字节同款（源仓自身跨 Unity 版本亦不保证，注记）。
    /// </summary>
    internal static readonly string[] StudentModelPool =
    {
        "character-a", "character-b", "character-e", "character-g",
        "character-j", "character-k", "character-m", "character-o",
        "character-q", "character-r", "character-d", "character-f",
    };

    internal static int StableNameHash(string s)
    {
        unchecked
        {
            uint hash = 2166136261u;
            foreach (char c in s)
            {
                hash ^= c;
                hash *= 16777619u;
            }
            return (int)hash;
        }
    }

    /// <summary>按名取款并加载 FBX 场景；缺盘返回 null（降级兜底分支接管）。</summary>
    private static PackedScene? LoadStudentModel(string nodeName, out string modelId)
    {
        int hash = System.Math.Abs(StableNameHash(nodeName));
        modelId = StudentModelPool[hash % StudentModelPool.Length];
        return ResourceLoader.Load<PackedScene>(
            $"res://assets/art/models/students/{modelId}.fbx");
    }

    /// <summary>子树合并 AABB（局部系；transform 累乘 × mesh.GetAabb，探针算法搬正）。</summary>
    private static Aabb ComputeSubtreeAabb(Node3D root)
    {
        Aabb merged = default;
        bool first = true;
        WalkAabb(root, new Transform3D(Basis.Identity, Vector3.Zero), ref merged, ref first);
        return merged;
    }

    private static void WalkAabb(Node3D node, Transform3D parentXf, ref Aabb merged, ref bool first)
    {
        Transform3D xf = parentXf * node.Transform;
        if (node is MeshInstance3D mi && mi.Mesh != null)
        {
            Aabb world = xf * mi.Mesh.GetAabb();
            merged = first ? world : merged.Merge(world);
            first = false;
        }
        foreach (Node child in node.GetChildren())
        {
            if (child is Node3D n3)
                WalkAabb(n3, xf, ref merged, ref first);
        }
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
    /// 白色 billboard QuadMesh 承载；噪声纹理与观感候 Play 反馈
    /// （源仓 CampusBuilder 同注「范围/强度候 Play 反馈（V 编号）」）。
    /// P7 批 2 段 1（2026-11-17）：操场几何落地，雾粒子随源仓语义挪入操场组心
    /// （源仓 localPosition (0,0.25,0)、scale (28,1,20) 逐值直译；此前为 spike
    /// 自定替位 (6,-30)/scale(10,1,8)，判据 AUD-591 随销账制改名，见 §二十二）。
    /// </summary>
    private void BuildFogParticles(Node3D campus)
    {
        var fog = new GpuParticles3D
        {
            Name = "ExtFog_Ground_Playground",
            Amount = 70,
            Lifetime = 10f,
            Preprocess = 10f, // 源 prewarm：挂树即满场（截图无需等动画热身）
            Emitting = true,
            Position = new Vector3(-36f, 0.25f, -28f), // 源仓操场组心 (−36,0,−28) + 局部 y0.25
            Scale = new Vector3(28f, 1f, 20f),         // 源仓操场适配值逐值直译
        };

        var process = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
            // 源盒 5×1×5 的半尺寸；竖直 1m 盒让相机朝向 billboard 悬在半空，
            // 终版补验 #5 改成贴地：竖直半尺寸收到 0.05，粒子中心只离地 0.01~0.11m。
            EmissionBoxExtents = new Vector3(2.5f, 0.05f, 2.5f),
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

        // 粒子外观：unshaded 半透明白色贴地面片（GPUFog Textureless shader 的
        // Godot 承载——alpha=0.38 取自源材质 _Float0）。复测缺陷 2：纯白 QuadMesh 在白天
        // 读成硬边灰白方块；此处用径向 alpha sprite 收成柔边雾团。终版补验 #5：不再用
        // billboard（相机朝向的竖片会悬空成白色圆斑），改成 FaceY 水平面片贴地。
        var quad = new PlaneMesh
        {
            Size = new Vector2(1f, 1f),
            Orientation = PlaneMesh.OrientationEnum.Y, // Face +Y，水平铺地
        };
        var surfMat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = new Color(1f, 1f, 1f, 0.38f),
            AlbedoTexture = FogSprite(),
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Disabled,
        };
        quad.Material = surfMat;
        fog.DrawPass1 = quad;

        campus.AddChild(fog);
        BuiltCount++;
    }

    /// <summary>雾 sprite 的单例缓存（64² RGBA，中心 alpha 1 → 边缘 0）。</summary>
    private static ImageTexture? _fogSprite;

    /// <summary>
    /// 程序化径向软边 sprite（零资源文件，与 SurfaceTextures 同一「运行期生成」路线，
    /// 但独立于 AUD-401 的 11 张贴图目录，不改该判据）。源仓 GPUFog 的噪声/软粒子在
    /// Godot 无对应项，用软 alpha 边承载观感，避免再出现硬边灰白方块。
    /// </summary>
    private static ImageTexture FogSprite()
    {
        if (_fogSprite != null)
            return _fogSprite;

        const int n = 64;
        var image = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float dx = (x + 0.5f) / n * 2f - 1f;
            float dy = (y + 0.5f) / n * 2f - 1f;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float a = Mathf.Clamp(1f - d, 0f, 1f);
            a *= a; // 二次缓出：边缘更软，中心仍保持源仓 0.38 的可见度
            image.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }

        _fogSprite = ImageTexture.CreateFromImage(image);
        return _fogSprite;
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
        // 教学楼南面门洞 (-14,-52)；食堂西脸（朝主干道一侧）门外 0.5m (10.5,-45)，
        // 与早餐窗口同侧（BuildErrandSources 的“食堂西墙 x=11”口径）；
        // 操场中心 = 源仓 result.TrackCenter（=Playground 组心）语义，P7 批 2 段 1
        // 操场落地后改指真操场 (-36,-28)（此前为替位 (6,-30)，判据销账注记 §二十二；
        // 宿舍门→操场 72m 步行 18s，仍在 30s 早操时段余量内）。
        var classroomDoor = new Node3D { Name = "ClassroomDoor" };
        classroomDoor.Position = new Vector3(-14, 0, -52);
        campus.AddChild(classroomDoor);
        Core.SpawnAnchors.Register(Core.SpawnAnchors.ClassroomDoorKey, classroomDoor);

        var canteenDoor = new Node3D { Name = "CanteenDoor" };
        canteenDoor.Position = new Vector3(10.5f, 0, -45);
        campus.AddChild(canteenDoor);
        Core.SpawnAnchors.Register(Core.SpawnAnchors.CanteenDoorKey, canteenDoor);

        var trackCenter = new Node3D { Name = "TrackCenter" };
        trackCenter.Position = new Vector3(-36, 0, -28);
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
        // 源仓 InteriorKit.BuildDormHall：门厅贴楼内侧，进深 HallDepth=3.2m，宽=BW-2*WallThickness-0.2，
        // **高度=FloorHeight(3.0)、中心 y=FloorHeight*0.5(1.5)**（InteriorKit.cs:514-517）。
        // （P1f 场景摆放批误取了 (10,5,6) 居中于 (16,2.5,-78)，导致 z=-79 墙面外的 4m 仍判门厅）。
        // 本批复测修正：竖直方向同样按源仓取 3.0m——旧值 y∈[0,5] 越过 2F 楼板，
        // 与 Area_Dorm2F_WaterRoom（y∈[3,6]、z∈[-82.7,-79.3]）在 3D 上重叠；
        // 玩家从 2F 走廊横向进水房时会"再次进入"1F 门厅体积，AreaStack 按最后进入取栈顶，
        // 于是水房被 1F 门厅顶掉（复测：水房内 DEBUG 仍显示 DormitoryHall）。压到 y∈[0,3] 后不再重叠。
        // 楼体 z∈[-91,-79]、x∈[6,26] → 门厅 z∈[-82.2,-79]、x∈[6.35,25.65]、y∈[0,3]。
        var dormHallArea = new Area3D { Name = "Area_Dorm1F_Hall" };
        dormHallArea.Position = new Vector3(16, 1.5f, -80.6f);
        dormHallArea.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(19.3f, 3f, 3.2f) },
        });
        var dormHall = new World.AreaVolume { Name = "DormHallVolume" };
        dormHallArea.AddChild(dormHall);
        dormHall.Configure(Core.AreaKind.DormitoryHall, 0, "宿舍楼");
        campus.AddChild(dormHallArea);

        // 宿舍 1F 楼梯前室 + 梯段语义区（DormitoryStairwell / floor=0）
        // 源仓 InteriorKit.BuildStairwell 以 stairwellKind + fromFloorIndex 建卷；spike
        // 前室在门厅隔墙以南、楼梯坡道底端以西，此前不在任何语义卷内 → 位置标签误判 Outdoor。
        // 内空 x∈[6.35,13.2]、z∈[-84.0,-82.25]；竖直压到 y∈[0,3]，与 2F 走廊 y∈[3,6]
        // 不重叠（延续既有跨层压高口径），存档判定按 AreaKind 生效。
        var dormStairArea = new Area3D { Name = "Area_Dorm1F_Stairwell" };
        dormStairArea.Position = new Vector3(9.775f, 1.5f, -83.125f);
        dormStairArea.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(6.85f, 3f, 1.75f) },
        });
        var dormStair = new World.AreaVolume { Name = "Dorm1FStairwellVolume" };
        dormStairArea.AddChild(dormStair);
        dormStair.Configure(Core.AreaKind.DormitoryStairwell, 0, "宿舍楼");
        campus.AddChild(dormStairArea);

        // 宿舍 2F·阶段 2：203 寝室语义区（DormitoryRoom / floor=1）
        // 与房壳内空严格对齐：x∈[20.55,25.85]、z∈[-88.1,-84.7]、y∈[3,6]。
        var dormRoomArea = new Area3D { Name = "Area_Dorm2F_Room203" };
        dormRoomArea.Position = new Vector3(23.2f, 4.5f, -86.4f);
        dormRoomArea.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(5.3f, 3f, 3.4f) },
        });
        var dormRoom = new World.AreaVolume { Name = "Dorm2FRoom203Volume" };
        dormRoomArea.AddChild(dormRoom);
        dormRoom.Configure(Core.AreaKind.DormitoryRoom, 1, "宿舍楼");
        campus.AddChild(dormRoomArea);

        // 宿舍 2F·阶段 3：水房语义区（DormitoryShared / floor=1）
        // 与房壳内空对齐：x∈[20.4,25.7]、z∈[-82.7,-79.3]、y∈[3,6]。
        var waterArea = new Area3D { Name = "Area_Dorm2F_WaterRoom" };
        waterArea.Position = new Vector3(23.05f, 4.5f, -81.0f);
        waterArea.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(5.3f, 3f, 3.4f) },
        });
        var waterVolume = new World.AreaVolume { Name = "Dorm2FWaterRoomVolume" };
        waterArea.AddChild(waterVolume);
        waterVolume.Configure(Core.AreaKind.DormitoryShared, 1, "宿舍楼");
        campus.AddChild(waterArea);

        // 宿舍 2F·阶段 4：走廊语义区（DormitoryCorridor / floor=1）
        // 与阶段 1 走廊对齐：x∈[7,25]、z∈[-84,-82]、y∈[3,6]；
        // 存档判定按 AreaKind 生效（IsInDormitorySaveZone 与楼层无关），1F 门厅语义不变。
        var dormCorridorArea = new Area3D { Name = "Area_Dorm2F_Corridor" };
        dormCorridorArea.Position = new Vector3(16f, 4.5f, -83f);
        dormCorridorArea.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(18f, 3f, 2f) },
        });
        var dormCorridor = new World.AreaVolume { Name = "Dorm2FCorridorVolume" };
        dormCorridorArea.AddChild(dormCorridor);
        dormCorridor.Configure(Core.AreaKind.DormitoryCorridor, 1, "宿舍楼");
        campus.AddChild(dormCorridorArea);

        // 教学楼门厅（同一 P1f 批的外扩取值，同步按源仓几何归位）
        // 高度口径与宿舍门厅同批修正：源仓 BuildTeachingHall 亦取 FloorHeight(3.0)
        // （InteriorKit.cs:553-556），竖直压到 y∈[0,3]，避免同样的跨层重叠。
        // 楼体 z∈[-66,-54]、x∈[-26,-2] → 门厅 z∈[-57.2,-54]、x∈[-25.65,-2.35]。
        var teachHallArea = new Area3D { Name = "Area_Teach1F_Hall" };
        teachHallArea.Position = new Vector3(-14, 1.5f, -55.6f);
        teachHallArea.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(23.3f, 3f, 3.2f) },
        });
        var teachHall = new World.AreaVolume { Name = "TeachHallVolume" };
        teachHallArea.AddChild(teachHall);
        teachHall.Configure(Core.AreaKind.TeachingBuildingHall, 0, "教学楼");
        // M7X：门厅语义体积随楼体缩放（门宽 1.5m、层高 3.75m），避免放大后门洞与
        // 体积错位导致进不了楼。
        _teachingScaleRoot.AddChild(teachHallArea);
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
            // M7X：走廊灯随教学楼缩放根一起落位（x/y 放大，z 不变）。
            _teachingScaleRoot.AddChild(lamp);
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

        // 宿舍楼 F2 走廊灯 ×2（阶段 4）——源仓数值直译（同 F1 门厅灯口径）：
        // `InteriorKit.BuildCorridorLighting` 宿舍 2F 由 `CampusBuilder.cs:943` 调用；
        // 强度 0.85、范围 7、颜色 (1,0.9,0.7)、不投射阴影、y = 2×3.0 + 3.0 - 0.34 = 5.66、
        // 灯泡发光体 0.16×0.22×0.16 / 自发光 (1,0.93,0.72) / 下挂 0.1。
        // 位置适配：spike 2F 走廊沿 x 长 18m（阶段 1 实测 x∈[7,25]、z∈[-84,-82]），
        // 按源仓同一比例 ±0.31×18 = ±5.58 沿走廊长轴布点（x=10.42/21.58、z=-83），
        // 与 1F 门厅「沿通行长轴 ±0.31×纵深」同口径。灯名不含 Lamp/教学楼，
        // 不进 DayNightLighting 收集组 → 保持常亮（源仓宿舍室内灯白昼不熄）。
        for (int i = 0; i < 2; i++)
        {
            var bulb = new Node3D { Name = $"宿舍楼_F2_Bulb_{i:00}" };
            bulb.Position = new Vector3(16f + (i == 0 ? -5.58f : 5.58f), 5.66f, -83f);
            var light = new OmniLight3D
            {
                Name = "Light",
                LightColor = new Color(1f, 0.9f, 0.7f),
                OmniRange = 7f,
                LightEnergy = 0.85f,
                ShadowEnabled = false,
            };
            bulb.AddChild(light);
            bulb.AddChild(GeometryKit.Box("BulbGlobe", new Vector3(0.16f, 0.22f, 0.16f),
                new Vector3(0, -0.1f, 0), GeometryKit.Glow("InteriorBulb",
                    new Color(1f, 0.93f, 0.72f), 1f)));
            campus.AddChild(bulb);
            BuiltCount++;
        }

        // 教学楼南立面窗光：M7BH 起不在这里建固定覆盖片——改为 BuildFacadeWindows 里按
        // WindowLightRules 的 20% 抽亮，把「亮玻璃」逐格嵌进真实窗框（WGlowT_0..13）。
        // 旧的两片固定片（x=-19/-9、y=5.5、1.45×1.30）在 M7X 楼体放大 1.25× 后与窗格
        // 错位 0.4–0.5m，21:30 整栋楼只有两块偏着的发光矩形，等于抽亮规则没落地。

        // 宿舍楼南立面窗光 ×2（z=-79 面；对齐 2F 窗 y=6.4）。
        // M7BH：x 从 11/21 改 11/23——21 落在 19 与 23 两樘之间的实墙上，夜里是一块悬空光斑；
        // z 从 -78.93 收到 -78.988（窗玻璃前 3mm），不再离墙 5cm 悬浮。
        // M7BJ：宿舍两片也接进「光源口径」——Unshaded（不吃光、不打亮核）+ 挂 Spill 点光，
        // 与教学楼 23 盏同一套参数。亮度从 3.0 收到 1.2：Unshaded 下输出≈albedo+emission，
        // 原来的 3.0 会把窗面推到过曝（近看是一块死白），1.2 与教学楼 1.15 同一档。
        Material dormLit = GlowUnshaded("WindowGlowDorm", new Color("ffdca8"), 1.2f);
        var dormPane0 = GeometryKit.Box("WGlowD_0", new Vector3(1.42f, 1.26f, 0.012f),
            new Vector3(11, 6.4f, -78.9905f), dormLit);
        AttachWindowSpill(dormPane0);
        campus.AddChild(dormPane0);
        var dormPane1 = GeometryKit.Box("WGlowD_1", new Vector3(1.42f, 1.26f, 0.012f),
            new Vector3(23, 6.4f, -78.9905f), dormLit);
        AttachWindowSpill(dormPane1);
        campus.AddChild(dormPane1);
        BuiltCount += 2;
    }

    // ──────────────────────────────────────────────
    // 场景几何复刻批（P0 简化构件）
    // ──────────────────────────────────────────────

    /// <summary>
    /// 立面细件（AUD-421 转真判据）。数值/命名照 Unity 仓
    /// `CampusBuilder.BuildFacadeTrim`（CampusBuilder.cs:1368-1495）：
    /// 女儿墙 0.7×0.24、压顶 0.06 厚每侧外挑 0.07、勒脚 0.6×0.12（正立面拆两段让门洞）、
    /// 雨水管直径 0.16 背侧两角、屋顶水箱 9 件/座、天线 4 件/座（立杆+三横杆）。
    /// 门头雨棚照 `CampusBuilder.cs:1039-1052`（3 件：顶板+两撑）；门头压梁照
    /// `CampusBuilder.cs:626-631`；楼名匾照 `CampusBuilder.cs:571-577`（板宽按字数推导）。
    ///
    /// spike 适配（逐条注记，不发明新数值）：
    /// - spike 只有 3 栋楼体（教学/食堂/宿舍）→ 计数按 3 栋派生：女儿墙 12、压顶 12、
    ///   勒脚 14（教学/宿舍各 5 段=拆门洞，食堂无门 4 段）、雨水管 6、水箱 9、天线 4；
    /// - 既有 `Building()` 的 RoofTrim 已按源仓改为宽+1.6/厚 0.6 的屋顶薄板
    ///   （CampusBuilder.cs:480-482），女儿墙立在板顶边缘、整圈露出；
    /// - spike 无门廊，楼名匾/压梁贴墙面 4cm 落位（源仓 +0.40/+2.60 的外挑量按门廊存在推导，
    ///   spike 无门廊时照搬会悬空）；
    /// - 楼名匾高度按 spike 可见墙面落位（教学 3.6 / 食堂 1.6 / 宿舍 5.1，板宽公式与字位关系不变）；
    /// 全部 hasCollider=false（源仓两条硬约束：不给门洞净空塞挡路者）。
    /// </summary>
    private void BuildFacadeDetails(Node3D campus)
    {
        var details = new Node3D { Name = "FacadeDetails" };
        campus.AddChild(details);
        // M7X：教学楼细件随楼体一起放大；食堂/宿舍仍挂原 group。
        var teachDetails = new Node3D { Name = "FacadeDetailsTeach" };
        _teachingScaleRoot.AddChild(teachDetails);

        // 教学楼（24×16.2×12，五层，门洞 1.2×2.4，正面 z=-54）——源仓 roofTank:true、roofAntenna:index==1
        BuildFacadeTrim(teachDetails, "Teach", new Vector3(-14, 0, -60), new Vector3(24, 16.2f, 12),
            0.6f, true, false, true, "教学楼", 3.6f);
        // 食堂（14×5×10，无门洞，正面 z=-40）
        BuildFacadeTrim(details, "Canteen", new Vector3(18, 0, -45), new Vector3(14, 4.2f, 10),
            0f, false, false, false, "食堂", 1.6f);
        // 宿舍楼（20×12×12，门洞 1.2×2.4，正面 z=-79）——源仓 roofTank:true
        BuildFacadeTrim(details, "Dorm", new Vector3(16, 0, -85), new Vector3(20, 12, 12),
            0.6f, true, true, false, "宿舍楼", 5.1f);
    }

    private void BuildFacadeTrim(Node3D parent, string tag, Vector3 basePos, Vector3 size,
        float doorHalf, bool hasPlinth, bool roofTank, bool roofAntenna, string plaqueText, float plaqueY)
    {
        const float ParapetH = 0.7f;
        const float ParapetT = 0.24f;
        const float CapH = 0.06f;
        const float CapOver = 0.07f;
        const float PlinthH = 0.6f;
        const float PlinthT = 0.12f;
        const float PipeD = 0.16f;

        StandardMaterial3D parapetMat = GeometryKit.Solid("Parapet", new Color(0.60f, 0.59f, 0.56f));
        StandardMaterial3D plinthMat = GeometryKit.Solid("PlinthBand", new Color(0.34f, 0.35f, 0.36f));
        StandardMaterial3D pipeMat = GeometryKit.Solid("DrainPipe", new Color(0.295f, 0.285f, 0.265f));
        StandardMaterial3D equipMat = GeometryKit.Solid("RoofEquip", new Color(0.30f, 0.31f, 0.33f));
        StandardMaterial3D boardMat = GeometryKit.Solid("BoardFrame", new Color(0.30f, 0.25f, 0.18f));

        float x0 = basePos.X - size.X / 2f, x1 = basePos.X + size.X / 2f;
        float z0 = basePos.Z - size.Z / 2f, z1 = basePos.Z + size.Z / 2f;
        float cx = basePos.X, cz = basePos.Z;
        float topY = basePos.Y + size.Y;
        // 源仓 CampusBuilder.cs:480-482：Roof 薄板宽+1.6/厚0.6，板顶=楼体顶+0.6；
        // 女儿墙立在板顶边缘内侧 0.12（CampusBuilder.cs:1387-1397 用 roofW/roofD 起算）。
        float roofW = size.X + 1.6f, roofD = size.Z + 1.6f;
        float rx0 = x0 - 0.8f, rx1 = x1 + 0.8f, rz0 = z0 - 0.8f, rz1 = z1 + 0.8f;
        float parapetBase = topY + 0.6f;
        float roofTop = topY + 0.6f;

        // ── 女儿墙四边（源仓 1386-1397）──
        float py = parapetBase + ParapetH * 0.5f;
        float pzF = rz1 - ParapetT * 0.5f, pzB = rz0 + ParapetT * 0.5f;
        float pxL = rx0 + ParapetT * 0.5f, pxR = rx1 - ParapetT * 0.5f;
        parent.AddChild(GeometryKit.Box("Parapet_" + tag + "_F", new Vector3(roofW, ParapetH, ParapetT),
            new Vector3(cx, py, pzF), parapetMat));
        parent.AddChild(GeometryKit.Box("Parapet_" + tag + "_B", new Vector3(roofW, ParapetH, ParapetT),
            new Vector3(cx, py, pzB), parapetMat));
        parent.AddChild(GeometryKit.Box("Parapet_" + tag + "_L", new Vector3(ParapetT, ParapetH, roofD - 2f * ParapetT),
            new Vector3(pxL, py, cz), parapetMat));
        parent.AddChild(GeometryKit.Box("Parapet_" + tag + "_R", new Vector3(ParapetT, ParapetH, roofD - 2f * ParapetT),
            new Vector3(pxR, py, cz), parapetMat));

        // ── 压顶四边（源仓 1399-1410）──
        float cy = parapetBase + ParapetH + CapH * 0.5f;
        parent.AddChild(GeometryKit.Box("ParapetCap_" + tag + "_F",
            new Vector3(roofW + 2f * CapOver, CapH, ParapetT + 2f * CapOver),
            new Vector3(cx, cy, pzF), parapetMat));
        parent.AddChild(GeometryKit.Box("ParapetCap_" + tag + "_B",
            new Vector3(roofW + 2f * CapOver, CapH, ParapetT + 2f * CapOver),
            new Vector3(cx, cy, pzB), parapetMat));
        parent.AddChild(GeometryKit.Box("ParapetCap_" + tag + "_L",
            new Vector3(ParapetT + 2f * CapOver, CapH, roofD - 2f * ParapetT + 2f * CapOver),
            new Vector3(pxL, cy, cz), parapetMat));
        parent.AddChild(GeometryKit.Box("ParapetCap_" + tag + "_R",
            new Vector3(ParapetT + 2f * CapOver, CapH, roofD - 2f * ParapetT + 2f * CapOver),
            new Vector3(pxR, cy, cz), parapetMat));
        BuiltCount += 8;

        // ── 勒脚（源仓 1412-1429）：正立面拆两段让门洞；无门楼体整段 ──
        if (hasPlinth)
        {
            float by = PlinthH * 0.5f;
            float frontZ = z1 + PlinthT * 0.25f;
            float sideX = size.X * 0.5f + PlinthT * 0.25f;
            float segLen = size.X * 0.5f - doorHalf;
            float segCenter = doorHalf + segLen * 0.5f;
            parent.AddChild(GeometryKit.Box("PlinthBand_" + tag + "_F1",
                new Vector3(segLen, PlinthH, PlinthT), new Vector3(cx + segCenter, by, frontZ), plinthMat));
            parent.AddChild(GeometryKit.Box("PlinthBand_" + tag + "_F2",
                new Vector3(segLen, PlinthH, PlinthT), new Vector3(cx - segCenter, by, frontZ), plinthMat));
            parent.AddChild(GeometryKit.Box("PlinthBand_" + tag + "_B",
                new Vector3(size.X, PlinthH, PlinthT), new Vector3(cx, by, z0 - PlinthT * 0.25f), plinthMat));
            parent.AddChild(GeometryKit.Box("PlinthBand_" + tag + "_L",
                new Vector3(PlinthT, PlinthH, size.Z), new Vector3(cx - sideX, by, cz), plinthMat));
            parent.AddChild(GeometryKit.Box("PlinthBand_" + tag + "_R",
                new Vector3(PlinthT, PlinthH, size.Z), new Vector3(cx + sideX, by, cz), plinthMat));
        }
        else
        {
            float by = PlinthH * 0.5f;
            float frontZ = z1 + PlinthT * 0.25f;
            float sideX = size.X * 0.5f + PlinthT * 0.25f;
            parent.AddChild(GeometryKit.Box("PlinthBand_" + tag + "_F",
                new Vector3(size.X, PlinthH, PlinthT), new Vector3(cx, by, frontZ), plinthMat));
            parent.AddChild(GeometryKit.Box("PlinthBand_" + tag + "_B",
                new Vector3(size.X, PlinthH, PlinthT), new Vector3(cx, by, z0 - PlinthT * 0.25f), plinthMat));
            parent.AddChild(GeometryKit.Box("PlinthBand_" + tag + "_L",
                new Vector3(PlinthT, PlinthH, size.Z), new Vector3(cx - sideX, by, cz), plinthMat));
            parent.AddChild(GeometryKit.Box("PlinthBand_" + tag + "_R",
                new Vector3(PlinthT, PlinthH, size.Z), new Vector3(cx + sideX, by, cz), plinthMat));
        }
        BuiltCount += 5;

        // ── 雨水管两根（源仓 1432-1439）：背侧两角，高到楼顶 ──
        float pipeY = size.Y * 0.5f;
        float pipeX = size.X * 0.5f - 0.45f;
        float pipeZ = z0 - 0.06f;
        parent.AddChild(GeometryKit.Cylinder("DrainPipe_" + tag + "_L", size.Y, PipeD,
            new Vector3(cx - pipeX, pipeY, pipeZ), pipeMat));
        parent.AddChild(GeometryKit.Cylinder("DrainPipe_" + tag + "_R", size.Y, PipeD,
            new Vector3(cx + pipeX, pipeY, pipeZ), pipeMat));
        BuiltCount += 2;

        // ── 屋顶水箱 9 件（源仓 1446-1475）──
        if (roofTank)
        {
            const float LegH = 0.5f;
            const float TankW = 2.4f, TankH = 1.5f, TankD = 1.7f;
            float tx = cx - size.X * 0.2f;
            parent.AddChild(GeometryKit.Box("RoofTank_" + tag,
                new Vector3(TankW, TankH, TankD), new Vector3(tx, roofTop + LegH + TankH * 0.5f, cz), equipMat));
            parent.AddChild(GeometryKit.Box("RoofTankLeg_" + tag + "_1",
                new Vector3(0.14f, LegH, TankD * 0.9f), new Vector3(tx - TankW * 0.35f, roofTop + LegH * 0.5f, cz), equipMat));
            parent.AddChild(GeometryKit.Box("RoofTankLeg_" + tag + "_2",
                new Vector3(0.14f, LegH, TankD * 0.9f), new Vector3(tx + TankW * 0.35f, roofTop + LegH * 0.5f, cz), equipMat));
            parent.AddChild(GeometryKit.Box("RoofTankFlash_" + tag,
                new Vector3(TankW + 0.5f, 0.1f, TankD + 0.5f), new Vector3(tx, roofTop + 0.06f, cz), equipMat));
            parent.AddChild(GeometryKit.Box("RoofTankLadder_" + tag,
                new Vector3(0.16f, TankH + 0.1f, 0.05f),
                new Vector3(tx, roofTop + LegH + TankH * 0.5f, cz + TankD * 0.5f + 0.035f), equipMat));
            for (int rung = 1; rung <= 3; rung++)
            {
                parent.AddChild(GeometryKit.Box("RoofTankRung_" + tag + "_" + rung,
                    new Vector3(0.22f, 0.04f, 0.04f),
                    new Vector3(tx, roofTop + LegH + TankH * 0.5f + (rung - 2) * 0.5f, cz + TankD * 0.5f + 0.08f),
                    equipMat));
            }
            parent.AddChild(GeometryKit.Cylinder("RoofTankSpout_" + tag, 0.5f, 0.08f,
                new Vector3(tx + TankW * 0.45f, roofTop + 0.27f, cz + TankD * 0.3f), equipMat));
            BuiltCount += 9;
        }

        // ── 屋顶天线 4 件（源仓 1477-1493）──
        if (roofAntenna)
        {
            float ax = cx + size.X * 0.22f;
            parent.AddChild(GeometryKit.Cylinder("RoofAntenna_" + tag + "_Mast", 2.2f, 0.06f,
                new Vector3(ax, roofTop + 1.1f, cz), equipMat));
            parent.AddChild(GeometryKit.Box("RoofAntenna_" + tag + "_Bar",
                new Vector3(0.8f, 0.05f, 0.05f), new Vector3(ax, roofTop + 1.95f, cz), equipMat));
            parent.AddChild(GeometryKit.Box("RoofAntenna_" + tag + "_Bar2",
                new Vector3(0.6f, 0.05f, 0.05f), new Vector3(ax, roofTop + 1.55f, cz), equipMat));
            parent.AddChild(GeometryKit.Box("RoofAntenna_" + tag + "_Bar3",
                new Vector3(0.4f, 0.05f, 0.05f), new Vector3(ax, roofTop + 1.15f, cz), equipMat));
            BuiltCount += 4;
        }

        // ── 宿舍门头雨棚 3 件（源仓 1039-1052）：spike 正面 z1 ──
        if (tag == "Dorm")
        {
            float canopyZ = z1 + 0.55f;
            parent.AddChild(GeometryKit.Box("DoorCanopy_Top",
                new Vector3(3.0f, 0.14f, 1.1f), new Vector3(cx, 2.78f, canopyZ), parapetMat));
            parent.AddChild(GeometryKit.Box("DoorCanopy_Brace_L",
                new Vector3(0.10f, 0.35f, 0.9f), new Vector3(cx - 1.35f, 2.55f, canopyZ - 0.05f), parapetMat));
            parent.AddChild(GeometryKit.Box("DoorCanopy_Brace_R",
                new Vector3(0.10f, 0.35f, 0.9f), new Vector3(cx + 1.35f, 2.55f, canopyZ - 0.05f), parapetMat));
            BuiltCount += 3;
        }

        // ── 门头压梁（源仓 626-631）：spike 无门廊，按门洞上沿 2.4+0.14 贴墙 ──
        if (doorHalf > 0f)
        {
            parent.AddChild(GeometryKit.Box("PorchLintel_" + tag,
                new Vector3(size.X * 0.62f, 0.28f, 0.45f), new Vector3(cx, 2.54f, z1 + 0.04f), parapetMat));
            BuiltCount++;
        }

        // ── 楼名匾（源仓 571-577）：板宽按字数推导，贴墙面 4cm ──
        float plaqueW = plaqueText.Length * 0.52f + 0.5f;
        parent.AddChild(GeometryKit.Box("NamePlaque_" + tag,
            new Vector3(plaqueW, 0.85f, 0.06f), new Vector3(cx, plaqueY, z1 + 0.04f), boardMat));
        var label = new Label3D
        {
            Name = "PlaqueText_" + tag,
            Text = plaqueText,
            Position = new Vector3(cx, plaqueY, z1 + 0.09f),
            FontSize = 64,
            PixelSize = 0.006f,
            Modulate = new Color(0.94f, 0.92f, 0.86f),
        };
        parent.AddChild(label);
        BuiltCount += 2;
    }

    /// <summary>
    /// 墙外环带（AUD-601 转真判据）。数值照 Unity 仓 `CampusBuilder.BuildOutsideRing`
    /// （CampusBuilder.cs:1754-1852）：土带 4 条、踩踏土路 4 条（宽 2.2、顶 -0.055）、
    /// 墙根散水 4 条（宽 0.5、顶 -0.04）、杂草 120 簇×3 瓣、碎石 60 粒、固定种子 20261027；
    /// 升级件全零碰撞，土带本体保留碰撞（翻墙后站立面）。
    ///
    /// spike 适配：校园矩形 x∈[-60,60]、z∈[-135,35]（Ground 120×170 中心 (0,-50)），
    /// 土带宽度/向外距离/件数/颜色全部照源仓；沿墙分布区间按 spike 边长取
    /// （Unity ±70/±55 → spike ±60 / z 全幅），种子与计数不变。
    /// 材质不引纹理：源仓 T_Dirt/T_Cement 贴图在「不引资源」纪律下以源仓 tint 的
    /// 纯色近似（OutsideTread/OutsideApron），几何与计数不受影响。
    /// </summary>
    private void BuildOutsideRing(Node3D campus)
    {
        var outside = new Node3D { Name = "OutsideRing" };
        campus.AddChild(outside);

        const float band = 16f;
        const float xMin = -60f, xMax = 60f, zMin = -135f, zMax = 35f;
        float spanX = (xMax - xMin) + band * 2f;
        float depth = zMax - zMin;

        StandardMaterial3D dirt = GeometryKit.Textured("OutsideDirt", SurfaceTextures.Dirt,
            new Vector3(20, 20, 1));
        StandardMaterial3D tread = GeometryKit.Solid("OutsideTread", new Color(0.36f, 0.33f, 0.28f));
        StandardMaterial3D apron = GeometryKit.Solid("OutsideApron", new Color(0.70f, 0.70f, 0.68f));
        StandardMaterial3D weedA = GeometryKit.Solid("BushLeafDark", new Color(0.16f, 0.215f, 0.142f));
        StandardMaterial3D weedB = GeometryKit.Solid("BushLeaf", new Color(0.17f, 0.23f, 0.15f));
        StandardMaterial3D weedC = GeometryKit.Solid("TreeLeafWinter", new Color(0.2f, 0.26f, 0.18f));
        StandardMaterial3D pebbleMat = GeometryKit.Solid("OutsidePebble", new Color(0.46f, 0.44f, 0.4f));

        // 土带 4 条（源仓 1765-1772，带碰撞）
        float czMid = (zMin + zMax) * 0.5f;
        AddBand(outside, "Outside_S", new Vector3(0f, -0.1f, zMax + band / 2f),
            new Vector3(spanX, 0.06f, band), dirt);
        AddBand(outside, "Outside_N", new Vector3(0f, -0.1f, zMin - band / 2f),
            new Vector3(spanX, 0.06f, band), dirt);
        AddBand(outside, "Outside_W", new Vector3(xMin - band / 2f, -0.1f, czMid),
            new Vector3(band, 0.06f, depth), dirt);
        AddBand(outside, "Outside_E", new Vector3(xMax + band / 2f, -0.1f, czMid),
            new Vector3(band, 0.06f, depth), dirt);
        BuiltCount += 8;

        // 踩踏土路 4 条（源仓 1785-1792）
        outside.AddChild(GeometryKit.Box("Tread_S", new Vector3(spanX, 0.015f, 2.2f),
            new Vector3(0f, -0.0625f, zMax + 1.6f), tread));
        outside.AddChild(GeometryKit.Box("Tread_N", new Vector3(spanX, 0.015f, 2.2f),
            new Vector3(0f, -0.0625f, zMin - 1.6f), tread));
        outside.AddChild(GeometryKit.Box("Tread_W", new Vector3(2.2f, 0.015f, depth - 5.4f),
            new Vector3(xMin - 1.6f, -0.0625f, czMid), tread));
        outside.AddChild(GeometryKit.Box("Tread_E", new Vector3(2.2f, 0.015f, depth - 5.4f),
            new Vector3(xMax + 1.6f, -0.0625f, czMid), tread));

        // 墙根散水 4 条（源仓 1794-1801）
        outside.AddChild(GeometryKit.Box("Apron_S", new Vector3(spanX, 0.025f, 0.5f),
            new Vector3(0f, -0.0525f, zMax + 0.25f), apron));
        outside.AddChild(GeometryKit.Box("Apron_N", new Vector3(spanX, 0.025f, 0.5f),
            new Vector3(0f, -0.0525f, zMin - 0.25f), apron));
        outside.AddChild(GeometryKit.Box("Apron_W", new Vector3(0.5f, 0.025f, depth - 1f),
            new Vector3(xMin - 0.25f, -0.0525f, czMid), apron));
        outside.AddChild(GeometryKit.Box("Apron_E", new Vector3(0.5f, 0.025f, depth - 1f),
            new Vector3(xMax + 0.25f, -0.0525f, czMid), apron));
        BuiltCount += 8;

        // 杂草 120 簇×3 瓣（源仓 1809-1834，种子/计数不变）
        var rng = new System.Random(20261027);
        for (int i = 0; i < 120; i++)
        {
            int side = rng.Next(4);
            float along = side < 2
                ? xMin + (float)rng.NextDouble() * (xMax - xMin)
                : zMin + (float)rng.NextDouble() * depth;
            float outward = 3f + (float)rng.NextDouble() * 12f;
            float baseX, baseZ;
            if (side == 0) { baseX = along; baseZ = zMax + outward; }
            else if (side == 1) { baseX = along; baseZ = zMin - outward; }
            else if (side == 2) { baseX = xMin - outward; baseZ = along; }
            else { baseX = xMax + outward; baseZ = along; }

            var tuft = new Node3D
            {
                Name = "Weed_" + i,
                Position = new Vector3(baseX, -0.07f, baseZ),
                RotationDegrees = new Vector3(0f, (float)rng.NextDouble() * 360f, 0f),
            };
            StandardMaterial3D leaf = i % 3 == 0 ? weedA : (i % 3 == 1 ? weedB : weedC);
            for (int j = 0; j < 3; j++)
            {
                float a = j * 2.094f + (float)rng.NextDouble() * 0.8f;
                float rr = 0.12f + (float)rng.NextDouble() * 0.1f;
                float h = 0.14f + (float)rng.NextDouble() * 0.1f;
                var blade = new MeshInstance3D
                {
                    Name = "Blade_" + j,
                    Mesh = UnitSphere,
                    Position = new Vector3(Mathf.Cos(a) * rr, h * 0.5f, Mathf.Sin(a) * rr),
                    Scale = new Vector3(0.16f + (float)rng.NextDouble() * 0.1f, h,
                        0.16f + (float)rng.NextDouble() * 0.1f),
                    MaterialOverride = leaf,
                };
                tuft.AddChild(blade);
            }
            outside.AddChild(tuft);
        }
        BuiltCount += 120 + 360;

        // 碎石 60 粒（源仓 1835-1851）
        for (int i = 0; i < 60; i++)
        {
            int side = rng.Next(4);
            float along = side < 2
                ? xMin + (float)rng.NextDouble() * (xMax - xMin)
                : zMin + (float)rng.NextDouble() * depth;
            float outward = 1.2f + (float)rng.NextDouble() * 13f;
            float sx = 0.1f + (float)rng.NextDouble() * 0.16f;
            float sz = 0.1f + (float)rng.NextDouble() * 0.16f;
            float sy = 0.05f + (float)rng.NextDouble() * 0.06f;
            Vector3 pos;
            if (side == 0) pos = new Vector3(along, -0.07f + sy * 0.4f, zMax + outward);
            else if (side == 1) pos = new Vector3(along, -0.07f + sy * 0.4f, zMin - outward);
            else if (side == 2) pos = new Vector3(xMin - outward, -0.07f + sy * 0.4f, along);
            else pos = new Vector3(xMax + outward, -0.07f + sy * 0.4f, along);
            outside.AddChild(GeometryKit.Box("Pebble_" + i, new Vector3(sx, sy, sz), pos, pebbleMat));
        }
        BuiltCount += 60;
    }

    /// <summary>
    /// 南侧边界（交付前验收缺陷 3，阻断）：校园南缘外环土带止于 z=51，
    /// 此前再往 +Z 就是无地面虚空（试玩可走进纯黑，只能按 N 自救）。
    /// 与既有口径一致：土带本体保留碰撞作翻墙后站立面，此处沿其外沿补一条
    /// 不可见 StaticBody3D 阻挡（视觉件零碰撞的相反面——判定件不引资源、不出现在画面），
    /// 跨 x∈[-76,76] 覆盖南带全宽，高 3.2m 防止跳跃越出。
    /// 只收南侧；东/西/北侧不在本次缺陷范围（不扩改）。
    /// </summary>
    private void BuildSouthBoundary(Node3D campus)
    {
        var body = new StaticBody3D
        {
            Name = "SouthBoundary",
            Position = new Vector3(0f, 1.4f, 51f),
        };
        body.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(152f, 3.2f, 0.5f) },
        });
        campus.AddChild(body);
        BuiltCount += 1;

        // D14（P5 视觉批）：在隐形墙前补"可见的理由"——中性土坎收边。
        // 源仓没有"世界外沿"对应物（其南墙在校园边缘 + 外侧 10m 土带），此处不搬围墙、
        // 不造建筑，只用既有 OutsideDirt 共享材质做一道 0.75m 土坎 + 坎后土台（零碰撞，
        // 阻挡仍由上面的 SouthBoundary 判定体承担）；玩家撞到判定体时眼前是土坎而非空气墙。
        // P23：土坎在 x∈[-76,-4.6]/[4.6,76] 两段收边，**让出校门 8.8m 门洞**——
        // 此前整条 152m 土坎横穿门洞，从校内看就是一道挡住门洞的深色矮墙。
        StandardMaterial3D edgeDirt = GeometryKit.Textured("OutsideDirt", SurfaceTextures.Dirt,
            new Vector3(20, 20, 1));
        const float gateClear = 4.6f;
        float segW = 76f - gateClear;
        foreach (float sign in new[] { -1f, 1f })
        {
            float cx = sign * (gateClear + segW / 2f);
            campus.AddChild(GeometryKit.Box("SouthEdgeShelf", new Vector3(segW, 0.06f, 3f),
                new Vector3(cx, -0.1f, 52.5f), edgeDirt));
            campus.AddChild(GeometryKit.Box("SouthEdgeBerm", new Vector3(segW, 0.75f, 2f),
                new Vector3(cx, 0.3f, 52.2f), edgeDirt));
        }
        BuiltCount += 2;
    }

    private void AddBand(Node3D parent, string name, Vector3 pos, Vector3 size, StandardMaterial3D mat)
    {
        // 土带节点本体＝带碰撞的 StaticBody3D（与 Unity 侧「墙外带 transform 持碰撞」同构）；
        // 视觉盖片作为独立 MeshInstance3D 兄弟节点（Outside_S_Mesh）。
        var body = new StaticBody3D { Name = name, Position = pos };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        parent.AddChild(body);
        parent.AddChild(GeometryKit.Box(name + "_Mesh", size, pos, mat));
        BuiltCount += 2;
    }

    /// <summary>
    /// 墙外电线杆（AUD-561 转真判据）。数值照 Unity 仓 `PropBuilder.BuildUtilityPoles`
    /// （PropBuilder.cs:137-176）：六杆、杆高 7、直径 0.26、横担 1.9×0.09×0.12、
    /// 绝缘子 3 枚/杆（d0.13/h0.18）、电线两跨三点垂弧（跨中垂 0.7、线径 0.035），
    /// 全件 hasCollider=false（墙外远景件，给碰撞＝穿墙隐形墙，E3 红线判据）。
    ///
    /// spike 适配（补位依据）：spike 无围墙，校园西缘 x=-60；电线杆按源仓「墙外带内
    /// 10m」的同一相对量落在西土带（带心 x=-68）。源仓首杆 z=-45、间隔 18m（南端起）——
    /// spike 南北轴与之同长（-45…+45 落在校园/南带内），故 z 序列照数值搬，只把
    /// Unity 的 x=-80 映射到 spike 西带 x=-68（墙 -70→-60，源仓杆在墙外 10m→带心 8m）。
    /// </summary>
    private void BuildUtilityPoles(Node3D campus)
    {
        StandardMaterial3D poleMat = GeometryKit.Solid("UtilityPole", new Color(0.36f, 0.30f, 0.23f));
        StandardMaterial3D isoMat = GeometryKit.Solid("UtilityInsulator", new Color(0.83f, 0.82f, 0.75f));
        StandardMaterial3D wireMat = GeometryKit.Solid("UtilityWire", new Color(0.09f, 0.09f, 0.11f));

        var group = new Node3D { Name = "UtilityPoles" };
        campus.AddChild(group);

        const float poleX = -68f;
        const int poleCount = 6;
        const float wireY = 6.85f;
        float[] poleZ = new float[poleCount];

        for (int i = 0; i < poleCount; i++)
        {
            poleZ[i] = -45f + i * 18f;
            group.AddChild(GeometryKit.Cylinder("UtilityPole_" + i, 7f, 0.26f,
                new Vector3(poleX, 3.5f, poleZ[i]), poleMat));
            group.AddChild(GeometryKit.Box("UtilityArm_" + i, new Vector3(1.9f, 0.09f, 0.12f),
                new Vector3(poleX, 6.6f, poleZ[i]), poleMat));
            float[] isoOffsets = { -0.8f, 0f, 0.8f };
            for (int k = 0; k < isoOffsets.Length; k++)
            {
                group.AddChild(GeometryKit.Cylinder("UtilityIso_" + i + "_" + k, 0.18f, 0.13f,
                    new Vector3(poleX + isoOffsets[k], 6.74f, poleZ[i]), isoMat));
            }
        }
        BuiltCount += poleCount * 5;

        // 电线段（源仓 168-175 两跨三点垂弧）
        for (int s = 0; s < poleCount - 1; s++)
        {
            Vector3 a = new Vector3(poleX, wireY, poleZ[s]);
            Vector3 mid = new Vector3(poleX, wireY - 0.7f, (poleZ[s] + poleZ[s + 1]) * 0.5f);
            Vector3 b = new Vector3(poleX, wireY, poleZ[s + 1]);
            AddWireSegment(group, a, mid, "UtilityWire_" + s + "_a", wireMat);
            AddWireSegment(group, mid, b, "UtilityWire_" + s + "_b", wireMat);
        }
        BuiltCount += 10;
    }

    /// <summary>电线段：旋转组携带盒线段（源仓 AddWireSegment 同法）；
    /// Godot 前向为 -Z，故子件落局部 -len/2、LookAt 直接指向终点。</summary>
    private void AddWireSegment(Node3D parent, Vector3 from, Vector3 to, string name, StandardMaterial3D mat)
    {
        float len = (to - from).Length();
        var pivot = new Node3D { Name = "WirePivot_" + name, Position = from };
        parent.AddChild(pivot);
        pivot.LookAt(to);
        pivot.AddChild(GeometryKit.Box(name, new Vector3(0.035f, 0.035f, len + 0.01f),
            new Vector3(0f, 0f, -len * 0.5f), mat));
        BuiltCount++;
    }

    /// <summary>
    /// 广场水磨石分层（AUD-611 转真判据）。层数与相对尺寸照 Unity 仓
    /// `CampusBuilder.BuildRoads` 的 V07 三件（CampusBuilder.cs:118-132）：
    /// 外圈散水（半径 +1.2、顶 -0.01）、压边砖环（半径 +0.5、顶 +0.005）、
    /// 内盘砖（半径 -0.6、顶 +0.015）；三层全 hasCollider=false（装饰层，碰撞唯一真源
    /// 仍是 Ground）。材质不引纹理：源仓 Terrazzo/Cement 贴图按纯色档位近似，
    /// 压边环取深一档灰以便读出层序（源仓为砖环/水磨石两种贴图，纯色档位近似）。
    ///
    /// spike 适配（补位依据）：Unity 广场是环湖圆盘（半径 21，圆心=湖心 (0,22)）；
    /// spike 无湖且楼前广场即宿舍门前到达面，故取宿舍门前空地 (16,-70) 为圆心、
    /// 半径 9（与宿舍正门 z=-79 留 0.6m、不压门洞净空）；三层半径差与层高照源仓公式。
    /// </summary>
    private void BuildPlazaTerrazzo(Node3D campus)
    {
        var plaza = new Node3D { Name = "PlazaTerrazzo" };
        campus.AddChild(plaza);

        StandardMaterial3D terrazzo = GeometryKit.Textured("PlazaTerrazzo", SurfaceTextures.Terrazzo,
            new Vector3(6, 6, 1));
        StandardMaterial3D ringMat = GeometryKit.Solid("PlazaRing", new Color(0.55f, 0.54f, 0.51f));
        StandardMaterial3D apronMat = GeometryKit.Solid("PlazaApron", new Color(0.62f, 0.62f, 0.60f));

        const float cx = 16f, cz = -70f;
        const float r = 9f;
        // 地面（Ground）顶面 y=0；源仓三层顶面 -0.01/+0.005/+0.015 相对草地顶 -0.05，
        // 这里整体抬到 0 基准：顶面 +0.01/+0.025/+0.035（层序与间距照源仓）
        float apronTop = 0.01f, ringTop = 0.025f, innerTop = 0.035f;
        plaza.AddChild(GeometryKit.Cylinder("PlazaApron", 0.04f, (r + 1.2f) * 2f,
            new Vector3(cx, apronTop - 0.02f, cz), apronMat));
        plaza.AddChild(GeometryKit.Cylinder("PlazaRing", 0.045f, (r + 0.5f) * 2f,
            new Vector3(cx, ringTop - 0.0225f, cz), ringMat));
        plaza.AddChild(GeometryKit.Cylinder("PlazaTerrazzoInner", 0.04f, (r - 0.6f) * 2f,
            new Vector3(cx, innerTop - 0.02f, cz), terrazzo));
        BuiltCount += 3;
    }

    /// <summary>
    /// 水面（源仓 `CampusBuilder.cs:307-417` BuildLake 直译，方案 A）：
    /// 湖心 spike (-6,-102)、`LakeRadius=13` 不变（源仓 :39-41）。
    /// 尺寸关系逐项照源仓——驳岸 r=15.6/顶 0.10（:330-331）、水面 r=14/高 0.1/顶 0.35
    /// （:332-333）、16 段石圈 r=15.3（5.6×0.56×0.5，顶 0.56）+ 湿痕带（:338-352）、
    /// 3 汀步石（:355-365）、10 散石（:370-379）、6×3 芦苇（:380-393）、
    /// 南岸 3 级台阶（:395-403）——全部视觉件无碰撞。
    /// 阻挡照 :405-416：LakeWaterZone 实体盒 22×3×22（isTrigger=false），盒心＝湖心 (y=0.9)。
    /// spike 北=-z、源仓北=+z：局部件按 z 镜像（cos,-sin）+ 偏航 ang-90，使台阶正对主路。
    /// 不搬 r=21 环湖广场（:109-110）——spike 已有宿舍前 (16,-70) r=9 广场承担到达面。
    /// </summary>
    private void BuildLake(Node3D campus)
    {
        const float lakeR = 13f;
        var lake = new Node3D { Name = "Lake", Position = new Vector3(-6, 0, -102) };
        campus.AddChild(lake);

        StandardMaterial3D stone = GeometryKit.Solid("LakeShore", new Color(0.4f, 0.4f, 0.42f));
        // 源仓 TexturedTiled(LakeWater, tint=(0.95,0.98,1), Water, tiles=7) 直译；
        // 水面不加法线/透明/反射（源仓就没有，见 :337）
        StandardMaterial3D water = GeometryKit.Textured("LakeWater", SurfaceTextures.Water,
            new Vector3(7, 7, 1), new Color(0.95f, 0.98f, 1f));
        StandardMaterial3D rock = GeometryKit.Solid("LakeRock", new Color(0.32f, 0.32f, 0.34f));
        StandardMaterial3D wet = GeometryKit.TexturedAsset("ShoreWet",
            Cc0SurfaceTextures.BrownMud03,
            new Vector3(5.6f / 2f, 0.22f / 0.35f, 0.03f / 2f),
            new Color(0.9f, 0.91f, 0.93f));
        StandardMaterial3D reed = GeometryKit.Solid("ReedGreen", new Color(0.3f, 0.36f, 0.22f));
        StandardMaterial3D stair = GeometryKit.Solid("LakeStair", new Color(0.48f, 0.48f, 0.45f));

        lake.AddChild(GeometryKit.Cylinder("ShoreApron", 0.1f, (lakeR + 2.6f) * 2f,
            new Vector3(0, 0.05f, 0), stone));
        lake.AddChild(GeometryKit.Cylinder("WaterSurface", 0.1f, (lakeR + 1f) * 2f,
            new Vector3(0, 0.3f, 0), water));

        // 驳岸石圈 16 段（段长 5.6 > 弦长 5.58，微叠合拢；全视觉无碰撞）
        const int rimSegments = 16;
        float rimR = lakeR + 1.3f;
        for (int i = 0; i < rimSegments; i++)
        {
            float ang = i * 360f / rimSegments;
            float rad = Mathf.DegToRad(ang);
            var seg = GeometryKit.Box("ShoreRim_" + i, new Vector3(5.6f, 0.56f, 0.5f),
                new Vector3(Mathf.Cos(rad) * rimR, 0.28f, -Mathf.Sin(rad) * rimR), stone);
            seg.RotationDegrees = new Vector3(0, ang - 90f, 0);
            lake.AddChild(seg);

            var band = GeometryKit.Box("ShoreWetBand_" + i, new Vector3(5.6f, 0.22f, 0.03f),
                new Vector3(Mathf.Cos(rad) * (rimR - 0.26f), 0.2f, -Mathf.Sin(rad) * (rimR - 0.26f)),
                wet);
            band.RotationDegrees = new Vector3(0, ang - 90f, 0);
            lake.AddChild(band);
        }

        // 汀步石 3 块（水面抬升后半浸水中）
        Vector3[] rocks =
        {
            new Vector3(lakeR - 1f, 0.3f, -2f),
            new Vector3(-(lakeR - 2f), 0.26f, 4f),
            new Vector3(3f, 0.24f, lakeR - 1.5f),
        };
        for (int i = 0; i < rocks.Length; i++)
        {
            lake.AddChild(SpherePart("Rock_" + i, rocks[i],
                new Vector3(1.1f - i * 0.15f, 0.6f, 1f - i * 0.1f), rock));
        }

        // 驳岸外坡散石 10 块（三档尺寸、伪随机角位，破"正圆"岸线）
        for (int i = 0; i < 10; i++)
        {
            float ang = i * 36f + 14f;
            float rad = Mathf.DegToRad(ang);
            float rr = lakeR + 2.0f + (i % 3) * 0.35f;
            float s = 0.75f - (i % 4) * 0.12f;
            lake.AddChild(SpherePart("SlopeStone_" + i,
                new Vector3(Mathf.Cos(rad) * rr, 0.08f, -Mathf.Sin(rad) * rr),
                new Vector3(s, 0.32f, s * 0.82f), rock));
        }

        // 芦苇 6 簇×3 秆（细秆无碰撞）
        for (int i = 0; i < 6; i++)
        {
            float ang = 150f + i * 36f;
            float rad = Mathf.DegToRad(ang);
            float rr = lakeR + 3.1f;
            Vector3 basePos = new Vector3(Mathf.Cos(rad) * rr, 0f, -Mathf.Sin(rad) * rr);
            for (int j = 0; j < 3; j++)
            {
                float h = 0.95f + ((i + j) % 3) * 0.22f;
                lake.AddChild(GeometryKit.Cylinder("Reed_" + i + "_" + j, h, 0.05f,
                    basePos + new Vector3(j * 0.14f - 0.14f, h * 0.5f,
                        -((j % 2) * 0.12f - 0.06f)), reed));
            }
        }

        // 南岸 3 级入水台阶（装饰衔接，正对主路，无碰撞）
        lake.AddChild(GeometryKit.Box("EntryStep_1", new Vector3(2.4f, 0.07f, 0.55f),
            new Vector3(0, -0.015f, 16.15f), stair));
        lake.AddChild(GeometryKit.Box("EntryStep_2", new Vector3(2.4f, 0.16f, 0.55f),
            new Vector3(0, 0.03f, 15.6f), stair));
        lake.AddChild(GeometryKit.Box("EntryStep_3", new Vector3(2.4f, 0.22f, 0.55f),
            new Vector3(0, 0.06f, 15.05f), stair));

        // 水体阻挡（源仓 :405-416）：实体盒、盒心＝湖心、3m 高防跳越；纯碰撞无网格
        var blocker = new StaticBody3D { Name = "LakeWaterZone", Position = new Vector3(0, 0.9f, 0) };
        blocker.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3((lakeR - 2f) * 2f, 3f, (lakeR - 2f) * 2f) },
        });
        lake.AddChild(blocker);

        // P1c 先例挂载：Area3D 父 + LakeZone 物理帧逐批（深水冲岸走 PlayerMover 真源）。
        // 区域半径 = 实体盒半宽 11（=LakeRadius-2），区域边与盒面重合：玩家到盒面即被挡住，
        // 不会提前 2m 入区被冲回。
        var zoneArea = new Area3D { Name = "LakeZoneArea", Position = new Vector3(0, 0.9f, 0) };
        zoneArea.AddChild(new CollisionShape3D
        {
            Shape = new CylinderShape3D { Radius = lakeR - 2f, Height = 3f },
        });
        var lakeZone = new World.LakeZone { Name = "LakeZoneNode" };
        lakeZone.Configure(new Vector3(-6, 0, -102), lakeR - 2f);
        zoneArea.AddChild(lakeZone);
        lake.AddChild(zoneArea);

        BuiltCount += 3 + rimSegments * 2 + rocks.Length + 10 + 6 * 3 + 3 + 3;
    }

    /// <summary>单位球按缩放落位（对应源仓 GeometryKit.Sphere 的 scale 语义）。</summary>
    private static MeshInstance3D SpherePart(string name, Vector3 pos, Vector3 scale,
        StandardMaterial3D mat)
    {
        return new MeshInstance3D
        {
            Name = name,
            Mesh = UnitSphere,
            Position = pos,
            Scale = scale,
            MaterialOverride = mat,
        };
    }

    /// <summary>
    /// D16：源仓 PropBuilder.BuildTree（旧版，M5 后作为回滚路径保留）的单棵直译。
    /// 坐标取源仓位置表第 5 项 (-35,0,3)；树干圆柱 0.3×2.2 带碰撞，外覆 0.34×0.34×2.2
    /// 薄 Box 壳承载 Bark004（圆柱归一化 UV 不能走米制贴图，源仓同款壳方案），
    /// 四层压扁叶冠用源仓同尺寸/同侧冠参数。纯装饰，不新增交互。
    /// </summary>
    private void BuildLegacyBarkTree(Node3D campus)
    {
        BuildTree(campus, "Tree_Legacy_Bark004", new Vector3(-35f, 0f, 3f), 1f,
            "TreeLeafDark");
    }

    /// <summary>
    /// P9-C2（2026-11-18）：主路/湖岸补 10 棵同款程序化树（源仓旧版 BuildTree 的
    /// 干+四层压扁叶冠），只复制已验收的树形，不引外部模型。位置避开主路（|x|≤3）、
    /// 路灯（±6.5）与三栋楼体，树干保留碰撞；命名 Vis_Tree_*，BuiltCount 不计装饰件。
    /// </summary>
    private void BuildCampusTrees(Node3D campus)
    {
        var group = new Node3D { Name = "Vis_Trees" };
        campus.AddChild(group);

        (float X, float Z, float Scale, string Leaf)[] trees =
        {
            // 第一棵近景树改由程序化树承担；CC0 自然资产审计只允许 7 个实例，不能用 CC0 补。
            (-14.5f, -12f, 1.15f, "GateTreeLeaf"),
            (9.5f, -20f, 0.92f, "TreeLeafMid"),
            (15f, -34f, 0.95f, "TreeLeafMid"), // M6Y：原 -9.5,-34 站在教学楼正前方，挡右半张脸
            (16f, -46f, 0.86f, "TreeLeafDark"), // M6Y：原 9.5,-48 正好挡住教学楼右半
            (-9.0f, -72f, 1.04f, "TreeLeafMid"),
            (9.0f, -72f, 0.90f, "TreeLeafDark"),
            (-20f, -94f, 1.10f, "TreeLeafDark"),
            (20f, -94f, 1.00f, "TreeLeafMid"),
            (-24f, -112f, 0.95f, "TreeLeafMid"),
            (24f, -112f, 1.06f, "TreeLeafDark"),
        };
        for (int i = 0; i < trees.Length; i++)
        {
            var (x, z, scale, leaf) = trees[i];
            BuildTree(group, $"Vis_Tree_{i:00}", new Vector3(x, 0f, z), scale, leaf);
        }
    }

    private const string Cc0NatureDir = "res://assets/art/models/nature/";

    /// <summary>
    /// P9-E（2026-11-19）：Quaternius Stylized Nature（CC0）4 个模型 × 7 实例。
    /// 只读复制自自家 Unity 源仓，许可与 SHA256 见 docs/cc0-nature.md / AUD-718。
    /// 树干加圆柱碰撞（不在主路/步行动线上）；灌木零碰撞。BuiltCount 不计装饰件。
    /// 每面材质覆盖为 SolidCache 共享实例，AUD-541 的静态合批口径不变。
    /// </summary>
    private void BuildCc0Nature(Node3D campus)
    {
        var group = new Node3D { Name = "Cc0_Nature" };
        campus.AddChild(group);

        (string Model, string Name, Vector3 Pos, float Yaw, float Height, bool Collider)[] items =
        {
            ("CommonTree_1", "Cc0_CommonTree_00", new Vector3(-26f, 0f, -88f), 15f, 7.0f, true),
            ("CommonTree_1", "Cc0_CommonTree_01", new Vector3(11.5f, 0f, -60f), 200f, 6.4f, true),
            ("TwistedTree_1", "Cc0_TwistedTree_00", new Vector3(-30f, 0f, -118f), 80f, 8.0f, true),
            ("TwistedTree_1", "Cc0_TwistedTree_01", new Vector3(30f, 0f, -100f), 300f, 7.2f, true),
            ("DeadTree_1", "Cc0_DeadTree_00", new Vector3(-52f, 0f, -84f), 45f, 5.6f, true),
            ("Bush_Common", "Cc0_Bush_00", new Vector3(6.2f, 0f, -27.5f), 0f, 1.5f, false),
            ("Bush_Common", "Cc0_Bush_01", new Vector3(-24f, 0f, -84f), 130f, 1.35f, false),
        };

        StandardMaterial3D barkNormal = GeometryKit.Cc0Nature("Cc0BarkNormal",
            Cc0NatureDir + "Bark_NormalTree.png", cutout: false,
            normalPath: Cc0NatureDir + "Bark_NormalTree_Normal.png");
        StandardMaterial3D barkTwisted = GeometryKit.Cc0Nature("Cc0BarkTwisted",
            Cc0NatureDir + "Bark_TwistedTree.png", cutout: false,
            normalPath: Cc0NatureDir + "Bark_TwistedTree_Normal.png");
        StandardMaterial3D barkDead = GeometryKit.Cc0Nature("Cc0BarkDead",
            Cc0NatureDir + "Bark_DeadTree.png", cutout: false,
            normalPath: Cc0NatureDir + "Bark_DeadTree_Normal.png");
        StandardMaterial3D leafNormal = GeometryKit.Cc0Nature("Cc0LeavesNormal",
            Cc0NatureDir + "Leaves_NormalTree_C.png", cutout: true);
        StandardMaterial3D leafTwisted = GeometryKit.Cc0Nature("Cc0LeavesTwisted",
            Cc0NatureDir + "Leaves_TwistedTree_C.png", cutout: true);
        // 黄昏参考图的近景树是压暗的墨绿剪影；CC0 原贴图偏亮黄绿，给共享材质压一层冷绿。
        leafNormal.AlbedoColor = new Color(0.30f, 0.37f, 0.25f);
        leafTwisted.AlbedoColor = new Color(0.27f, 0.34f, 0.23f);
        barkNormal.AlbedoColor = new Color(0.38f, 0.33f, 0.28f);
        barkTwisted.AlbedoColor = new Color(0.34f, 0.29f, 0.25f);
        barkDead.AlbedoColor = new Color(0.32f, 0.28f, 0.24f);

        foreach (var item in items)
        {
            PackedScene? scene = GD.Load<PackedScene>(Cc0NatureDir + item.Model + ".fbx");
            if (scene == null)
            {
                GD.PushWarning($"[P9] CC0 nature missing: {item.Model}");
                continue;
            }

            var root = scene.Instantiate<Node3D>();
            root.Name = item.Name;
            root.RotationDegrees = new Vector3(0f, item.Yaw, 0f);

            MeshInstance3D? mesh = FindFirstMeshInstance(root);
            if (mesh == null || mesh.Mesh == null)
            {
                GD.PushWarning($"[P9] CC0 nature has no mesh: {item.Model}");
                continue;
            }

            Aabb local = mesh.Transform * mesh.GetAabb();
            float scale = item.Height / local.Size.Y;
            root.Scale = new Vector3(scale, scale, scale);
            root.Position = item.Pos + new Vector3(0f, -local.Position.Y * scale, 0f);

            StandardMaterial3D bark = item.Model switch
            {
                "TwistedTree_1" => barkTwisted,
                "DeadTree_1" => barkDead,
                _ => barkNormal,
            };
            StandardMaterial3D leaf = item.Model == "CommonTree_1" ? leafNormal : leafTwisted;

            // 直接替换共享 Mesh 的面材质（不是逐实例 override）：
            // AUD-541 的「SurfaceGetMaterial 均为共享实例」口径保持原样，无需放宽。
            for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
            {
                string surfaceName = mesh.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? string.Empty;
                bool isLeaf = surfaceName.Contains("Leaves",
                    System.StringComparison.OrdinalIgnoreCase);
                mesh.Mesh.SurfaceSetMaterial(i, isLeaf ? leaf : bark);
            }

            group.AddChild(root);

            if (!item.Collider)
            {
                continue;
            }

            AddTrunkBody(group, item.Name, item.Pos, item.Height);
        }
    }

    /// <summary>树干碰撞：只在树根位置加一个圆柱，尺寸随目标高度缩放。</summary>
    private static void AddTrunkBody(Node3D parent, string name, Vector3 pos, float height)
    {
        float trunkHeight = height * 0.32f;
        float radius = Mathf.Max(0.12f, height * 0.035f);
        var body = new StaticBody3D
        {
            Name = name + "_TrunkBody",
            Position = pos + new Vector3(0f, trunkHeight * 0.5f, 0f),
        };
        body.AddChild(new CollisionShape3D
        {
            Name = "TrunkShape",
            Shape = new CylinderShape3D { Height = trunkHeight, Radius = radius },
        });
        parent.AddChild(body);
    }

    /// <summary>
    /// P9-E 追加（2026-11-19）：在 7 个主体实例之外补 Pine ×3、路缘/湖岸碎石、
    /// 花卉与草丛。源仓 Nature 包只有树/灌木模型，岩石与花草没有可直接复制的网格；
    /// 因此使用同一批 CC0 贴图（PathRocks / Flowers / Grass）驱动程序化低模/卡片，
    /// 仍满足「只读复制、许可留痕、哈希硬边界」。全部装饰件零碰撞、BuiltCount 不计。
    /// </summary>
    private void BuildCc0NatureDetail(Node3D campus)
    {
        var group = new Node3D { Name = "Cc0_NatureDetail" };
        campus.AddChild(group);

        BuildCc0Pines(group);
        BuildCc0Rocks(group);
        BuildCc0Flowers(group);
        BuildCc0Grass(group);
    }

    private void BuildCc0Pines(Node3D detail)
    {
        var group = new Node3D { Name = "Cc0_Pines" };
        detail.AddChild(group);

        (string Name, Vector3 Pos, float Yaw, float Height)[] pines =
        {
            ("Cc0_Pine_00", new Vector3(-38f, 0f, -100f), 30f, 7.8f),
            ("Cc0_Pine_01", new Vector3(36f, 0f, -112f), 110f, 8.6f),
            ("Cc0_Pine_02", new Vector3(42f, 0f, -64f), 210f, 7.2f),
        };

        StandardMaterial3D bark = GeometryKit.Cc0Nature("Cc0BarkNormal",
            Cc0NatureDir + "Bark_NormalTree.png", cutout: false,
            normalPath: Cc0NatureDir + "Bark_NormalTree_Normal.png");
        StandardMaterial3D leaf = GeometryKit.Cc0Nature("Cc0PineLeaves",
            Cc0NatureDir + "Leaf_Pine_C.png", cutout: true);

        foreach (var item in pines)
        {
            PackedScene? scene = GD.Load<PackedScene>(Cc0NatureDir + "Pine_1.fbx");
            if (scene == null)
            {
                GD.PushWarning("[P9] CC0 nature missing: Pine_1");
                continue;
            }

            var root = scene.Instantiate<Node3D>();
            root.Name = item.Name;
            root.RotationDegrees = new Vector3(0f, item.Yaw, 0f);

            MeshInstance3D? mesh = FindFirstMeshInstance(root);
            if (mesh == null || mesh.Mesh == null)
            {
                GD.PushWarning("[P9] CC0 nature has no mesh: Pine_1");
                continue;
            }

            Aabb local = mesh.Transform * mesh.GetAabb();
            float scale = item.Height / local.Size.Y;
            root.Scale = new Vector3(scale, scale, scale);
            root.Position = item.Pos + new Vector3(0f, -local.Position.Y * scale, 0f);

            for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
            {
                string surfaceName = mesh.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? string.Empty;
                bool isLeaf = surfaceName.Contains("Leaves",
                    System.StringComparison.OrdinalIgnoreCase);
                mesh.Mesh.SurfaceSetMaterial(i, isLeaf ? leaf : bark);
            }

            group.AddChild(root);
            AddTrunkBody(group, item.Name, item.Pos, item.Height);
        }
    }

    /// <summary>
    /// 路缘/湖岸碎石：源包无岩石网格，用 8 组低模球×3 块拼成散石，贴 PathRocks
    /// 的 CC0 漫反射图。全部沉入地面 30%，不挂碰撞、不挡步行线。
    /// </summary>
    private void BuildCc0Rocks(Node3D detail)
    {
        var group = new Node3D { Name = "Cc0_Rocks" };
        detail.AddChild(group);

        StandardMaterial3D rockMat = GeometryKit.Cc0Nature("Cc0PathRock",
            Cc0NatureDir + "PathRocks_Diffuse.png", cutout: false);
        rockMat.Uv1Scale = new Vector3(1.25f, 0.85f, 1f);

        (float X, float Z, float Scale)[] clusters =
        {
            (4.9f, -13f, 0.72f),
            (-5.0f, -21f, 0.64f),
            (5.1f, -35f, 0.82f),
            (-4.9f, -49f, 0.60f),
            (5.0f, -63f, 0.76f),
            (-5.1f, -77f, 0.68f),
            (4.8f, -88f, 0.62f),
            (-17.5f, -90f, 0.70f),
        };

        var mesh = new SphereMesh
        {
            Radius = 0.5f,
            Height = 1f,
            RadialSegments = 8,
            Rings = 4,
        };
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = mesh,
            InstanceCount = clusters.Length * 3,
            CustomAabb = campusFoliageBounds,
        };

        int index = 0;
        for (int c = 0; c < clusters.Length; c++)
        {
            var (cx, cz, clusterScale) = clusters[c];
            for (int k = 0; k < 3; k++)
            {
                float angle = Mathf.DegToRad(c * 41f + k * 113f);
                float radius = 0.24f + k * 0.24f;
                float sx = clusterScale * (0.92f - k * 0.16f);
                float sy = sx * (0.55f + 0.10f * ((c + k) % 3));
                float sz = sx * (0.78f + 0.10f * ((c + 2 * k) % 3));
                Basis rot = Basis.FromEuler(new Vector3(0f,
                    Mathf.DegToRad((c * 47 + k * 83) % 360), 0f));
                var basis = new Basis(rot.X * sx, rot.Y * sy, rot.Z * sz);
                var pos = new Vector3(
                    cx + Mathf.Cos(angle) * radius,
                    sy * 0.30f,
                    cz + Mathf.Sin(angle) * radius);
                mm.SetInstanceTransform(index++, new Transform3D(basis, pos));
            }
        }

        group.AddChild(new MultiMeshInstance3D
        {
            Name = "Cc0_RockBatch",
            Multimesh = mm,
            MaterialOverride = rockMat,
        });
    }

    private void BuildCc0Flowers(Node3D detail)
    {
        var group = new Node3D { Name = "Cc0_Flowers" };
        detail.AddChild(group);

        var transforms = new List<Transform3D>[3];
        for (int i = 0; i < transforms.Length; i++)
        {
            transforms[i] = new List<Transform3D>();
        }

        int flowerIndex = 0;
        void Place(Vector3 pos, float scale)
        {
            int variant = flowerIndex % transforms.Length;
            AddFoliageTransform(transforms[variant], pos, flowerIndex * 37f, scale);
            flowerIndex++;
        }

        // 主路两侧草带：避开 x=±4.33 的路灯基座，落在 5.35~5.6m。
        for (int i = 0; i < 18; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * (5.35f + 0.25f * ((i * 5) % 3));
            float z = -6.5f - i * 4.5f;
            Place(new Vector3(x, 0.02f, z), 0.88f + 0.22f * ((i * 7) % 5) / 4f);
        }

        // 湖岸南弧：半径 16.4（驳岸 15.6 外），角度 20~145°。
        for (int i = 0; i < 12; i++)
        {
            float angle = Mathf.DegToRad(20f + i * 11.5f);
            float r = 16.4f + 0.35f * ((i * 3) % 3);
            float x = -6f + Mathf.Cos(angle) * r;
            float z = -102f + Mathf.Sin(angle) * r;
            Place(new Vector3(x, 0.02f, z), 0.82f + 0.20f * ((i * 3) % 4) / 3f);
        }

        // 图书馆南侧草坪：6 丛，离开东门廊与教学区步道。
        for (int i = 0; i < 6; i++)
        {
            float x = -45f + i * 2f;
            Place(new Vector3(x, 0.02f, -51.8f), 0.90f + 0.14f * (i % 3));
        }

        var mesh = BuildFlowerCardMesh();
        (string Name, Vector2 Offset, Vector2 Scale)[] variants =
        {
            ("Cc0_FlowersCream", new Vector2(0.02f, 0.02f), new Vector2(0.46f, 0.42f)),
            ("Cc0_FlowersPink", new Vector2(0.34f, 0.32f), new Vector2(0.32f, 0.36f)),
            ("Cc0_FlowersYellow", new Vector2(0.64f, 0.55f), new Vector2(0.33f, 0.43f)),
        };
        for (int i = 0; i < variants.Length; i++)
        {
            var (name, offset, uvScale) = variants[i];
            ShaderMaterial mat = GeometryKit.Cc0KeyedFoliage(name,
                Cc0NatureDir + "Flowers.png", uvScale, offset, 0.99f);
            mat.SetShaderParameter("key_color", new Color(1.0f, 0.376f, 0.145f));
            mat.SetShaderParameter("key_tolerance", 0.10f);
            mat.SetShaderParameter("alpha_cutoff", 0.80f);
            AddFoliageBatch(group, name + "Batch", mesh, mat, transforms[i]);
        }
    }

    private void BuildCc0Grass(Node3D detail)
    {
        var group = new Node3D { Name = "Cc0_Grass" };
        detail.AddChild(group);

        var transforms = new List<Transform3D>();
        for (int i = 0; i < 42; i++)
        {
            float z = -4f - i * 2f;
            for (int sideIndex = 0; sideIndex < 2; sideIndex++)
            {
                float side = sideIndex == 0 ? -1f : 1f;
                float x = side * (3.55f + 0.50f * ((i * 7 + sideIndex * 3) % 9) / 8f);
                float scale = 0.78f + 0.36f * ((i * 11 + sideIndex * 5) % 7) / 6f;
                AddFoliageTransform(transforms, new Vector3(x, 0.01f, z),
                    i * 53f + sideIndex * 97f, scale);
            }
        }

        for (int i = 0; i < 28; i++)
        {
            float angle = Mathf.DegToRad(i * 360f / 28f + 7f);
            float r = 16.05f + 0.16f * ((i * 5) % 4);
            float x = -6f + Mathf.Cos(angle) * r;
            float z = -102f + Mathf.Sin(angle) * r;
            if (Mathf.Abs(x) < 3.3f && z > -92f)
            {
                continue;
            }

            float scale = 0.74f + 0.32f * ((i * 3) % 5) / 4f;
            AddFoliageTransform(transforms, new Vector3(x, 0.01f, z), i * 67f, scale);
        }

        ShaderMaterial mat = GeometryKit.Cc0KeyedFoliage("Cc0GrassTufts",
            Cc0NatureDir + "Grass.png", Vector2.One, Vector2.Zero, 0.99f);
        AddFoliageBatch(group, "Cc0_GrassBatch", BuildGrassTuftMesh(), mat, transforms, false);
    }

    private static readonly Aabb campusFoliageBounds =
        new(new Vector3(-60f, 0f, -135f), new Vector3(120f, 16f, 170f));

    private static void AddFoliageTransform(List<Transform3D> into, Vector3 pos,
        float yaw, float scale)
    {
        Basis rot = Basis.FromEuler(new Vector3(0f, Mathf.DegToRad(yaw), 0f));
        var basis = new Basis(rot.X * scale, rot.Y * scale, rot.Z * scale);
        into.Add(new Transform3D(basis, pos));
    }

    private static void AddFoliageBatch(Node3D parent, string name, Mesh mesh, Material mat,
        List<Transform3D> transforms, bool castShadow = true)
    {
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = mesh,
            InstanceCount = transforms.Count,
            CustomAabb = campusFoliageBounds,
        };
        for (int i = 0; i < transforms.Count; i++)
        {
            mm.SetInstanceTransform(i, transforms[i]);
        }

        var batch = new MultiMeshInstance3D
        {
            Name = name,
            Multimesh = mm,
            MaterialOverride = mat,
        };
        if (!castShadow)
        {
            batch.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }

        parent.AddChild(batch);
    }

    /// <summary>
    /// 花卉卡片：两片 0.5×0.42m 十字交叉面，UV 0..1 由变体材质的
    /// uv_offset/uv_scale 取 Flowers.png 图集中的单朵花。法线朝上，与草地同光照。
    /// </summary>
    private static Mesh BuildFlowerCardMesh()
    {
        const float w = 0.25f, h = 0.42f;
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        AddFlowerQuad(st, new Vector3(-w, 0f, 0f), new Vector3(w, 0f, 0f),
            new Vector3(w, h, 0f), new Vector3(-w, h, 0f));
        AddFlowerQuad(st, new Vector3(0f, 0f, -w), new Vector3(0f, 0f, w),
            new Vector3(0f, h, w), new Vector3(0f, h, -w));
        return st.Commit();
    }

    private static void AddFlowerQuad(SurfaceTool st, Vector3 bl, Vector3 br,
        Vector3 tr, Vector3 tl)
    {
        // UV 原点在贴图左上：顶部 v=0，底部 v=1。
        AddFlowerVertex(st, bl, new Vector2(0f, 1f));
        AddFlowerVertex(st, br, new Vector2(1f, 1f));
        AddFlowerVertex(st, tr, new Vector2(1f, 0f));
        AddFlowerVertex(st, bl, new Vector2(0f, 1f));
        AddFlowerVertex(st, tr, new Vector2(1f, 0f));
        AddFlowerVertex(st, tl, new Vector2(0f, 0f));
    }

    private static void AddFlowerVertex(SurfaceTool st, Vector3 pos, Vector2 uv)
    {
        st.SetNormal(Vector3.Up);
        st.SetUV(uv);
        st.AddVertex(pos);
    }

    /// <summary>
    /// 草丛网格：5 片三角草叶，UV 取 Grass.png 左侧色带；顶端 v≈0.02（亮）、
    /// 根部 v≈0.98（暗），保留源图纵向渐变。叶片法线统一朝上，避免双面卡片
    /// 在逆光面发黑。
    /// </summary>
    private static Mesh BuildGrassTuftMesh()
    {
        float[] stripU = { 0.025f, 0.085f, 0.145f, 0.205f };
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for (int b = 0; b < 7; b++)
        {
            float angle = b * 137.5f * Mathf.Pi / 180f;
            float rx = Mathf.Cos(angle), rz = Mathf.Sin(angle);
            float halfWidth = 0.042f + 0.006f * (b % 3);
            float height = 0.26f + 0.045f * (b % 4);
            var root = new Vector3(rx * 0.03f, 0f, rz * 0.03f);
            var side = new Vector3(-rz, 0f, rx) * halfWidth;
            var tip = root + new Vector3(rx * 0.06f, height, rz * 0.06f);
            float u = stripU[b % stripU.Length];

            AddGrassVertex(st, root + side, new Vector2(u, 0.98f));
            AddGrassVertex(st, root - side, new Vector2(u + 0.014f, 0.98f));
            AddGrassVertex(st, tip, new Vector2(u + 0.007f, 0.02f));
        }

        return st.Commit();
    }

    private static void AddGrassVertex(SurfaceTool st, Vector3 pos, Vector2 uv)
    {
        st.SetNormal(Vector3.Up);
        st.SetUV(uv);
        st.AddVertex(pos);
    }

    private static MeshInstance3D? FindFirstMeshInstance(Node root)
    {
        if (root is MeshInstance3D mesh)
        {
            return mesh;
        }

        foreach (Node child in root.GetChildren())
        {
            MeshInstance3D? found = FindFirstMeshInstance(child);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    private void BuildTree(Node3D parent, string name, Vector3 position, float scale,
        string leafMaterial)
    {
        var tree = new Node3D
        {
            Name = name,
            Position = position,
            Scale = new Vector3(scale, scale, scale),
        };
        parent.AddChild(tree);

        var trunkMat = GeometryKit.Solid("TreeTrunk", new Color(0.32f, 0.24f, 0.17f));
        // 源仓 TexturedFromAsset metresAcross=1.5；Godot Box 用归一化 UV，按 0.34×2.2 壳换算。
        var barkMat = GeometryKit.TexturedAsset("TreeBark", Cc0SurfaceTextures.Bark004,
            new Vector3(0.34f / 1.5f, 2.2f / 1.5f, 0.34f / 1.5f),
            new Color(0.96f, 0.95f, 0.93f));
        var leafMat = leafMaterial == "TreeLeafMid"
            ? GeometryKit.Solid("TreeLeafMid", new Color(0.075f, 0.105f, 0.060f))
            : leafMaterial == "GateTreeLeaf"
                ? GeometryKit.Solid("GateTreeLeaf", new Color(0.025f, 0.040f, 0.025f))
                : GeometryKit.Solid("TreeLeafDark", new Color(0.045f, 0.065f, 0.038f));
        if (leafMaterial == "GateTreeLeaf")
            leafMat.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;

        tree.AddChild(GeometryKit.Cylinder("Trunk", 2.2f, 0.3f, new Vector3(0, 1.1f, 0), trunkMat));
        tree.AddChild(GeometryKit.StaticBox("TrunkBody", new Vector3(0.3f, 2.2f, 0.3f),
            new Vector3(0, 1.1f, 0)));
        tree.AddChild(GeometryKit.Box("TrunkBark", new Vector3(0.34f, 2.2f, 0.34f),
            new Vector3(0, 1.1f, 0), barkMat));
        tree.AddChild(GeometryKit.Sphere("Leaf_Low", new Vector3(2.4f, 1.55f, 2.4f),
            new Vector3(0, 2.5f, 0), leafMat));
        tree.AddChild(GeometryKit.Sphere("Leaf_Mid", new Vector3(1.8f, 1.2f, 1.8f),
            new Vector3(0.3f, 3.4f, -0.2f), leafMat));
        tree.AddChild(GeometryKit.Sphere("Leaf_Top", new Vector3(1.3f, 0.9f, 1.3f),
            new Vector3(-0.2f, 4.1f, 0.2f), leafMat));
        tree.AddChild(GeometryKit.Sphere("Leaf_Side", new Vector3(1.2f, 0.85f, 1.2f),
            new Vector3(-1.1f, 3.0f, -0.7f), leafMat));
    }

    /// <summary>
    /// 门卫室（源仓 `PropBuilder.BuildGateHardware`，PropBuilder.cs:1319-1366）：
    /// 4.0×2.6×3.0 壳体（墙厚 0.2）、屋顶 4.4×0.2×3.4、门 0.9×2.0、窗 1.4×0.9、
    /// 门面三件（挑檐/窗框四边/门斗）与台阶。
    /// 与源仓的唯一差异＝门洞真的可进：源仓北墙是整面实心（门只是贴在墙上的薄片），
    /// 这里按 spike 门厅壳体先例（`BuildingWithDoor`，CampusSpike.cs:815-878）把北墙
    /// 拆成「左段 + 右段 + 门楣」并用同一组三角面做 ConcavePolygonShape3D 碰撞，
    /// 内部 3.6×2.6×2.6 成为真实可进入空间（用户要求：门卫室须有可进入门洞与内部空间）。
    /// 门扇按敞开门位（西侧门柱外挂，无碰撞）——源仓注释「东扇外敞…不造隐形墙」同口径。
    /// 位置映射：源仓门卫室 (12,-52) 距右门柱 (4.4,-55) 东 7.6m、场内 3m →
    /// spike 右门柱 (5,0) → 门卫室 (12,0,-3)（保持同侧同进深）。
    /// 窗光片 WGlowG 刻意不建：既有 AUD-411 已钉 WGlow 组=4，新窗光会改既有计数语义
    /// （用户纪律：不改既有计数语义），候窗光批单独拍板。
    /// </summary>
    private void BuildGatehouse(Node3D campus)
    {
        var hut = new Node3D { Name = "GuardRoom", Position = new Vector3(12f, 0f, -3f) };
        campus.AddChild(hut);

        StandardMaterial3D wallMat = GeometryKit.Solid("GuardWall", new Color(0.66f, 0.66f, 0.62f));
        StandardMaterial3D roofMat = GeometryKit.Solid("GuardRoof", new Color(0.34f, 0.17f, 0.12f));
        StandardMaterial3D grilleMat = GeometryKit.Textured("DoorDark", SurfaceTextures.WindowGlass, new Vector3(1, 1, 1));

        // 壳体三角面（局部坐标）：外壳 4.0×2.6×3.0、墙厚 0.2、北墙门洞 0.9×2.0
        const float x0 = -2f, x1 = 2f, z0 = -1.5f, z1 = 1.5f;
        const float wall = 0.2f, top = 2.6f;
        const float doorL = 0.55f, doorR = 1.45f, doorTop = 2.0f;
        var tris = new List<Vector3>();
        var normals = new List<Vector3>();

        // 北墙（z0..z0+wall）：左段 / 右段 / 门楣
        AddBoxTris(tris, normals, new Vector3(x0, 0f, z0), new Vector3(doorL, top, z0 + wall));
        AddBoxTris(tris, normals, new Vector3(doorR, 0f, z0), new Vector3(x1, top, z0 + wall));
        AddBoxTris(tris, normals, new Vector3(doorL, doorTop, z0), new Vector3(doorR, top, z0 + wall));
        // 南墙 / 东墙 / 西墙
        AddBoxTris(tris, normals, new Vector3(x0, 0f, z1 - wall), new Vector3(x1, top, z1));
        AddBoxTris(tris, normals, new Vector3(x1 - wall, 0f, z0 + wall), new Vector3(x1, top, z1 - wall));
        AddBoxTris(tris, normals, new Vector3(x0, 0f, z0 + wall), new Vector3(x0 + wall, top, z1 - wall));

        // 双面材质按名缓存一次（不逐实例克隆；AUD-541 静态几何共享材质判据）
        var shellMat = GeometryKit.DoubleSided("GuardRoomShell", wallMat);
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < tris.Count; i++)
        {
            st.SetNormal(normals[i]);
            st.AddVertex(tris[i]);
        }
        hut.AddChild(new MeshInstance3D
        {
            Name = "GuardRoom_Shell",
            Mesh = st.Commit(),
            MaterialOverride = shellMat,
        });
        var body = new StaticBody3D { Name = "GuardRoom_Collider" };
        body.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = tris.ToArray() } });
        hut.AddChild(body);

        // 屋顶（源仓 no collider：4.4×0.2×3.4 @ y2.8）
        hut.AddChild(GeometryKit.Box("GuardRoom_Roof", new Vector3(4.4f, 0.2f, 3.4f),
            new Vector3(0f, 2.8f, 0f), roofMat));
        // 敞开门扇（源仓门位 0.9×2.0；按外敞 90° 挂在西侧门柱外，无碰撞）
        hut.AddChild(GeometryKit.Box("GuardRoom_Door", new Vector3(0.08f, 2.0f, 0.9f),
            new Vector3(doorL - 0.04f, 1.0f, z0 - 0.45f), grilleMat));
        // 窗（源仓 1.4×0.9 @ (-0.9,1.7)）
        hut.AddChild(GeometryKit.Box("GuardRoom_Window", new Vector3(1.4f, 0.9f, 0.06f),
            new Vector3(-0.9f, 1.7f, z0 - 0.01f), grilleMat));
        // 门面三件（V05）：挑檐 / 窗框四边 / 门斗
        hut.AddChild(GeometryKit.Box("GuardTrim_Eave", new Vector3(4.7f, 0.1f, 3.7f),
            new Vector3(0f, 2.96f, 0f), roofMat));
        hut.AddChild(GeometryKit.Box("GuardTrim_WinFrame_T", new Vector3(1.6f, 0.1f, 0.08f),
            new Vector3(-0.9f, 2.2f, z0 - 0.03f), roofMat));
        hut.AddChild(GeometryKit.Box("GuardTrim_WinFrame_B", new Vector3(1.6f, 0.1f, 0.08f),
            new Vector3(-0.9f, 1.2f, z0 - 0.03f), roofMat));
        hut.AddChild(GeometryKit.Box("GuardTrim_WinFrame_L", new Vector3(0.1f, 0.9f, 0.08f),
            new Vector3(-1.65f, 1.7f, z0 - 0.03f), roofMat));
        hut.AddChild(GeometryKit.Box("GuardTrim_WinFrame_R", new Vector3(0.1f, 0.9f, 0.08f),
            new Vector3(-0.15f, 1.7f, z0 - 0.03f), roofMat));
        hut.AddChild(GeometryKit.Box("GuardTrim_Porch", new Vector3(1.3f, 0.08f, 0.7f),
            new Vector3(1f, 2.15f, z0 - 0.25f), roofMat));
        hut.AddChild(GeometryKit.Box("GuardRoom_Step", new Vector3(1.2f, 0.12f, 0.6f),
            new Vector3(1f, 0.06f, z0 - 0.45f), wallMat));
        hut.AddChild(new Node3D { Name = "GuardRoom_Interior", Position = new Vector3(0f, 1.3f, 0f) });
        BuiltCount += 12;
    }

    /// <summary>
    /// 教学楼前步道（源仓 `CampusBuilder.BuildRoads` Path_Teaching，
    /// CampusBuilder.cs:140-142：5m 宽、0.08 厚、沿教学楼入口一线、hasCollider:false）。
    /// spike 适配：教学楼正面 z=-54，步道贴门前横铺（20×0.08×4 @ z=-52），不压主干道。
    /// </summary>
    private void BuildTeachingPath(Node3D campus)
    {
        // M7X：步道挂教学楼缩放根，宽度随楼体 1.25×；Z 不变，仍贴楼正面 z=-54。
        _teachingScaleRoot.AddChild(GeometryKit.Box("Path_Teaching", new Vector3(20f, 0.08f, 4f),
            new Vector3(-14f, -0.01f, -52f),
            GeometryKit.Textured("PathCement", SurfaceTextures.Cement, new Vector3(5, 1, 1))));
        BuiltCount++;
    }

    /// <summary>
    /// M5 湿前庭（参考图的“雨后排球场/前庭”）：校门内侧到教学楼南墙铺一整块
    /// 深色湿沥青，低粗糙度 + 微金属度让天空/夕阳在面上形成整片高光，而不是
    /// 画一条假反光条。视觉面顶 +2cm，真正站立面仍是 Ground 碰撞。
    /// </summary>
    private void BuildWetForecourt(Node3D campus)
    {
        var wet = GeometryKit.Textured("WetForecourtStone", SurfaceTextures.Cement,
            new Vector3(26f, 44f, 1f), new Color(0.74f, 0.72f, 0.70f, 1f));
        wet.Roughness = 0.30f;
        wet.Metallic = 0.04f;
        wet.MetallicSpecular = 0.45f;
        wet.ClearcoatEnabled = true;
        wet.Clearcoat = 0.20f;
        wet.ClearcoatRoughness = 0.22f;
        campus.AddChild(GeometryKit.Box("Vis_WetForecourt", new Vector3(34f, 0.06f, 70f),
            new Vector3(0f, 0.02f, -17f), wet));
        // 参考图前庭是石板铺装，不是一整片灰面；用细缝把 34×70 分成 4m 石板，
        // 只抬 6mm 不参与碰撞，近景才有铺装尺度。M7X 把缝加深/加宽，避免黄昏
        // 低对比下完全看不见；UV 也收到 26×44 让石面噪声落到约 1.3m 一格。
        var joint = GeometryKit.Solid("ForecourtJoint", new Color(0.46f, 0.42f, 0.38f));
        joint.Roughness = 0.90f;
        var jointRoot = new Node3D { Name = "Vis_ForecourtJoints" };
        campus.AddChild(jointRoot);
        for (int i = -4; i <= 4; i++)
        {
            jointRoot.AddChild(GeometryKit.Box($"Vis_JointX_{i + 4:00}",
                new Vector3(0.022f, 0.005f, 70f), new Vector3(i * 4f, 0.0532f, -17f), joint));
        }
        for (int i = -9; i <= 9; i++)
        {
            jointRoot.AddChild(GeometryKit.Box($"Vis_JointZ_{i + 9:00}",
                new Vector3(34f, 0.005f, 0.022f), new Vector3(0f, 0.0532f, -17f + i * 4f), joint));
        }
        // M7X：在 4m 主缝之间补 2m 次缝，给近景石板更多尺度层级；仍是纯视觉件。
        for (int i = -8; i <= 8; i++)
        {
            if (i % 2 == 0) continue; // 与 4m 主缝重合的 2m 线跳过，避免共面闪线
            jointRoot.AddChild(GeometryKit.Box($"Vis_JointX2_{i + 8:00}",
                new Vector3(0.010f, 0.004f, 70f), new Vector3(i * 2f, 0.0530f, -17f), joint));
        }
        for (int i = -17; i <= 17; i++)
        {
            if (i % 2 == 0) continue;
            jointRoot.AddChild(GeometryKit.Box($"Vis_JointZ2_{i + 17:00}",
                new Vector3(34f, 0.004f, 0.010f), new Vector3(0f, 0.0530f, -17f + i * 2f), joint));
        }
        // 湿地不是只靠天空高光：放一枚一次性 ReflectionProbe，把校门/教学楼/树
        // 的暗部收进反射立方图，低粗糙度地面才会出现建筑倒影。
        campus.AddChild(new ReflectionProbe
        {
            Name = "WetForecourtProbe",
            Position = new Vector3(0f, 4.5f, -17f),
            Size = new Vector3(40f, 10f, 72f),
            BoxProjection = true,
            UpdateMode = ReflectionProbe.UpdateModeEnum.Once,
            Intensity = 0.92f,
            MaxDistance = 90f,
        });
        // 参考图是雨后前庭：靠 ReflectionProbe + 低粗糙石面出高光；不做实体水洼，
        // 圆柱水洼在低机位会被读成发光圆盘（M7X-i 试验否定）。
        BuiltCount += 2;
    }

    // ──────────────────────────────────────────────
    // 操场 / 停车场（P7 批 2 段 1/2，2026-11-17：源仓 CampusBuilder.BuildPlayground:166-255 /
    // BuildParkingLot:256-306 逐值直译）。spike 世界外环（x±60 / z-135..35）内直接落位：
    // 主干道西侧空地无既有件冲突（课代表 (-14,0.85,-44.5) 在操场东缘外 5m、直译树
    // (-35,0,3) 在操场南缘外 14m、电杆 x=-68 在外环上）；停车场组心北移 4m
    // （Unity (36,-28)→(36,-24)）避食堂西北角（spike 食堂 x=11..25 / z=-40..-50，
    // 原 z 落位将叠食堂 5×1m，残差注记见验收报告 §二十二）。
    // spike 北=-z、源仓北=+z（湖先例）：两段几何四角/两排对称，z 镜像不可见，
    // 局部坐标照搬 Unity 原值。全件无碰撞（贴地装饰层，源仓 hasCollider:false）。
    // ──────────────────────────────────────────────

    /// <summary>
    /// 操场（源仓 BuildPlayground 逐值直译）：跑道 4 直段（N/S 18×3.6 @z±13、
    /// W/E 3.6×14 @x±15）+ 足球场 26.4×22.4（T_Grass 鲜绿 tint (1.0,1.2,0.95)）+
    /// 分道白线 6 条 + 四角 1/4 圆弧 12 段（弧心 (±9,±7) 半径 6，每角 3 段 30° 一档、
    /// 弦长 3.1＜弧距 3.106 取不重叠——同高共面交叠会 z-fighting，宁留发丝缝；
    /// Box 无旋转参数→组旋转携向径，与源仓同方案）+ 地面雾挂组心（BuildFogParticles）。
    /// </summary>
    private void BuildPlayground(Node3D campus)
    {
        var area = new Node3D { Name = "Playground", Position = new Vector3(-36f, 0f, -28f) };
        campus.AddChild(area);

        var trackRed = GeometryKit.Solid("TrackRed", new Color(0.55f, 0.12f, 0.1f));
        var fieldGreen = GeometryKit.Textured("FieldGreen", SurfaceTextures.Grass,
            new Vector3(1, 1, 1), new Color(1.0f, 1.2f, 0.95f));
        var line = GeometryKit.Solid("LineWhite", new Color(0.92f, 0.92f, 0.9f));

        area.AddChild(GeometryKit.Box("Track_North", new Vector3(18f, 0.08f, 3.6f),
            new Vector3(0, 0.02f, 13f), trackRed));
        area.AddChild(GeometryKit.Box("Track_South", new Vector3(18f, 0.08f, 3.6f),
            new Vector3(0, 0.02f, -13f), trackRed));
        area.AddChild(GeometryKit.Box("Track_West", new Vector3(3.6f, 0.08f, 14f),
            new Vector3(-15f, 0.02f, 0), trackRed));
        area.AddChild(GeometryKit.Box("Track_East", new Vector3(3.6f, 0.08f, 14f),
            new Vector3(15f, 0.02f, 0), trackRed));

        area.AddChild(GeometryKit.Box("Field", new Vector3(26.4f, 0.08f, 22.4f),
            new Vector3(0, 0.03f, 0), fieldGreen));

        // 体育器材·足球门×2（批 3 续件，2026-11-20）：源仓 BuildSportsEquipment 的足球门逐值
        // 不在本机（Unity 仓不在盘、仓内文档无摘录）——按场地语义两端各一门（门宽 7.32m
        // 标准值、球门线内收 0.5m 避出界），残差注记候源仓核对销账（P7 批 2 D14 替位先例）。
        // 归 Playground 子树落地（非 SceneContent），以入 AUD-617f 子树计数判据（防跨组串扰）。
        var goalWhite = GeometryKit.Solid("GoalWhite", new Color(0.92f, 0.92f, 0.9f));
        (string Name, float X)[] goals = { ("Goal_W", -12.7f), ("Goal_E", 12.7f) };
        foreach (var goal in goals)
        {
            area.AddChild(GeometryKit.Box(goal.Name + "_Post_L", new Vector3(0.12f, 2.44f, 0.12f),
                new Vector3(goal.X, 1.22f, -3.66f), goalWhite));
            area.AddChild(GeometryKit.Box(goal.Name + "_Post_R", new Vector3(0.12f, 2.44f, 0.12f),
                new Vector3(goal.X, 1.22f, 3.66f), goalWhite));
            area.AddChild(GeometryKit.Box(goal.Name + "_Cross", new Vector3(0.12f, 0.12f, 7.44f),
                new Vector3(goal.X, 2.44f, 0f), goalWhite));
            BuiltCount += 3;
        }

        for (int i = 1; i <= 3; i++)
        {
            area.AddChild(GeometryKit.Box("TrackLine_N" + i, new Vector3(18f, 0.02f, 0.12f),
                new Vector3(0, 0.07f, 13f - i), line));
            area.AddChild(GeometryKit.Box("TrackLine_S" + i, new Vector3(18f, 0.02f, 0.12f),
                new Vector3(0, 0.07f, -13f + i), line));
        }

        Vector3[] arcCenters =
        {
            new(-9f, 0, 7f), new(9f, 0, 7f),
            new(-9f, 0, -7f), new(9f, 0, -7f),
        };
        float[][] arcAngles =
        {
            new[] { 105f, 135f, 165f }, new[] { 15f, 45f, 75f },
            new[] { 195f, 225f, 255f }, new[] { 285f, 315f, 345f },
        };
        for (int c = 0; c < 4; c++)
        {
            for (int s = 0; s < 3; s++)
            {
                var pivot = new Node3D { Name = "TrackArcP_" + c + "_" + s };
                pivot.Position = arcCenters[c];
                pivot.RotationDegrees = new Vector3(0, -arcAngles[c][s], 0);
                area.AddChild(pivot);
                pivot.AddChild(GeometryKit.Box("TrackArc_" + c + "_" + s,
                    new Vector3(3.6f, 0.08f, 3.1f), new Vector3(6f, 0.02f, 0), trackRed));
            }
        }

        // 源仓雾粒子挂 Playground 组心（ExtFog_Ground_Playground，BuildFogParticles 同值）
        BuiltCount += 4 + 1 + 6 + 12 + 1;
    }

    /// <summary>
    /// 停车场（源仓 BuildParkingLot 逐值直译）：沥青面 32×26 + 两排车位线 12 条
    /// （x=-13+i*5.2、z=±8.5）+ 排端边线 2 条 + 挡车器 12 条（6 位×2 排，车尾后 25cm）+
    /// 西入口道闸 4 件套（底座/立柱/横杆/红条，抬杆态——车辆动线本就开放）。
    /// y 底 0.02 埋进沥青面 1cm 防共面；命名 ParkStop_/ParkGate_ 不撞任何被计前缀（源仓注）。
    /// </summary>
    private void BuildParkingLot(Node3D campus)
    {
        var area = new Node3D { Name = "ParkingLot", Position = new Vector3(36f, 0f, -24f) };
        campus.AddChild(area);

        var asphalt = GeometryKit.Solid("ParkingAsphalt", new Color(0.22f, 0.22f, 0.24f));
        var line = GeometryKit.Solid("LineWhite", new Color(0.92f, 0.92f, 0.9f));

        area.AddChild(GeometryKit.Box("Surface", new Vector3(32f, 0.1f, 26f),
            new Vector3(0, -0.02f, 0), asphalt));

        for (int i = 0; i < 6; i++)
        {
            float x = -13f + i * 5.2f;
            area.AddChild(GeometryKit.Box("Slot_N_" + i, new Vector3(0.12f, 0.02f, 5f),
                new Vector3(x, 0.04f, 8.5f), line));
            area.AddChild(GeometryKit.Box("Slot_S_" + i, new Vector3(0.12f, 0.02f, 5f),
                new Vector3(x, 0.04f, -8.5f), line));
        }

        area.AddChild(GeometryKit.Box("SlotEdge_N", new Vector3(5f, 0.02f, 0.12f),
            new Vector3(13f, 0.04f, 8.5f), line));
        area.AddChild(GeometryKit.Box("SlotEdge_S", new Vector3(5f, 0.02f, 0.12f),
            new Vector3(13f, 0.04f, -8.5f), line));

        for (int s = 0; s < 6; s++)
        {
            float sx = -10.4f + s * 5.2f;
            area.AddChild(GeometryKit.Box("ParkStop_N_" + s, new Vector3(3.2f, 0.16f, 0.18f),
                new Vector3(sx, 0.1f, 10.9f), line));
            area.AddChild(GeometryKit.Box("ParkStop_S_" + s, new Vector3(3.2f, 0.16f, 0.18f),
                new Vector3(sx, 0.1f, -10.9f), line));
        }

        var sportRed = GeometryKit.Solid("SportPadRed", new Color(0.48f, 0.16f, 0.13f));
        area.AddChild(GeometryKit.Box("ParkGate_Base", new Vector3(0.4f, 0.3f, 0.4f),
            new Vector3(-16.2f, 0.15f, 2.1f), asphalt));
        area.AddChild(GeometryKit.Box("ParkGate_Post", new Vector3(0.22f, 1.15f, 0.22f),
            new Vector3(-16.2f, 0.875f, 2.1f), asphalt));
        area.AddChild(GeometryKit.Box("ParkGate_Arm", new Vector3(0.1f, 0.09f, 4.0f),
            new Vector3(-16.2f, 1.45f, 0.1f), line));
        area.AddChild(GeometryKit.Box("ParkGate_Strip", new Vector3(0.11f, 0.1f, 0.8f),
            new Vector3(-16.2f, 1.45f, -1.3f), sportRed));

        BuiltCount += 1 + 12 + 2 + 12 + 4;
    }

    /// <summary>
    /// 图书馆（P7 批 2 段 3，2026-11-17：源仓 CampusBuilder.BuildLibrary:640-741 直译）。
    /// 落位：源仓 center (-55,0,31)（教学楼区北端、湖岸北段）→ spike 教学楼西南侧
    /// (-40,0,-60)——spike 单栋教学楼（x=-26..-2）+ 操场占西侧（z=-45..-11），取
    /// 教学楼与操场之间的西南空地，语义「主路西侧教学区旁的独立楼」一致，残差注记
    /// （验收报告 §二十二）。源仓组 yaw90（门朝世界 +x）在本侧以尺寸对调直接表达：
    /// 局部 width 14 沿世界 z、depth 11 沿世界 x，门/门廊朝 +x（朝教学楼方向）。
    /// 石质基座 + 主体三层 9m + 出檐 + 门廊双柱 + 门框三边/双开门扇/把手（源仓 V25
    /// 配方，探到背板前 2cm、中缝 8cm）+ 楼名匾 + 「图书馆」Label3D + 女儿墙/压顶/
    /// 落水管（源仓 BuildFacadeTrim LIB 参数：hasPlinth=false——已有 Plinth 免共面、
    /// roofTank/roofAntenna=false）。窗：源仓 WindowGrid 22 窗 + curtainSalt 窗帘在
    /// spike 无窗格生成器，按 spike 楼体窗光片口径以 LibWin_* 独立命名建正/背脸各
    /// 4 片（WindowGlass 深色玻璃；不入 WGlow 灭灯分组——源仓该调用未传 lightGroup，
    /// 语义同 None；AUD-411 WGlow 组=4 计数不动），窗帘随机不搬（Unity 观感件，
    /// spike 无先例，注记）。全件除 Plinth 主体外无碰撞（源仓 hasCollider:false 口径；
    /// 主体/基座碰撞不建——楼体非交互物，与操场/停车场贴地层同口径）。
    /// </summary>
    private void BuildLibrary(Node3D campus)
    {
        const float Width = 14f;   // 局部宽 → 世界 z 向
        const float Depth = 11f;   // 局部深 → 世界 x 向
        const float BodyH = 9f;    // 3 层 × 3m
        const float Cx = -40f, Cz = -60f;

        var lib = new Node3D { Name = "Library", Position = new Vector3(Cx, 0, Cz) };
        campus.AddChild(lib);

        var wall = GeometryKit.Textured("LibraryWall", SurfaceTextures.Cement,
            new Vector3(4, 4, 1), new Color(0.62f, 0.65f, 0.7f));
        var roof = GeometryKit.Solid("LibraryRoof", new Color(0.24f, 0.28f, 0.34f));
        var stone = GeometryKit.Textured("LibraryBase", SurfaceTextures.Cement,
            new Vector3(4, 1, 1), new Color(0.5f, 0.5f, 0.52f));

        // 石质基座 + 主体 + 出檐（局部 (0,y,0) → 世界 (Cx,y,Cz)；宽深对调）
        lib.AddChild(GeometryKit.Box("Plinth", new Vector3(Depth + 1.2f, 0.6f, Width + 1.2f),
            new Vector3(Cx, 0.3f, Cz), stone));
        lib.AddChild(GeometryKit.Box("Main", new Vector3(Depth, BodyH, Width),
            new Vector3(Cx, BodyH / 2f + 0.3f, Cz), wall));
        lib.AddChild(GeometryKit.Box("Roof", new Vector3(Depth + 1.8f, 0.6f, Width + 1.8f),
            new Vector3(Cx, BodyH + 0.75f, Cz), roof));

        // 门廊双柱（局部 (±3.2,2.4,depth/2+1.2) → 世界 x=Cx+6.7、z=Cz∓3.2）
        float porchX = Cx + Depth / 2f + 1.2f;
        lib.AddChild(GeometryKit.Cylinder("Pillar_L", 4.2f, 0.5f,
            new Vector3(porchX, 2.4f, Cz - 3.2f), stone));
        lib.AddChild(GeometryKit.Cylinder("Pillar_R", 4.2f, 0.5f,
            new Vector3(porchX, 2.4f, Cz + 3.2f), stone));
        lib.AddChild(GeometryKit.Box("PorchRoof", new Vector3(2.6f, 0.35f, Width * 0.8f),
            new Vector3(porchX, 4.7f, Cz), roof));

        // 门：黑背板（读"门里有洞"）+ 门框三边 + 双开门扇（探到背板前 2cm）+ 把手
        // 局部 z=depth/2+d → 世界 x=Cx+depth/2+d；局部 x 偏移 → 世界 z 偏移
        float doorX = Cx + Depth / 2f;
        var doorDark = GeometryKit.Solid("DoorDark", new Color(0.03f, 0.03f, 0.04f));
        var libLeaf = GeometryKit.Solid("CanteenDoorLeaf", new Color(0.40f, 0.28f, 0.18f));
        var libHardware = GeometryKit.Solid("CanteenHardware", new Color(0.55f, 0.5f, 0.4f));
        lib.AddChild(GeometryKit.Box("Doorway", new Vector3(0.4f, 3.7f, 3f),
            new Vector3(doorX + 0.05f, 2.15f, Cz), doorDark));
        lib.AddChild(GeometryKit.Box("DoorFrame_L", new Vector3(0.26f, 3.9f, 0.24f),
            new Vector3(doorX + 0.14f, 2.15f, Cz - 1.7f), libLeaf));
        lib.AddChild(GeometryKit.Box("DoorFrame_R", new Vector3(0.26f, 3.9f, 0.24f),
            new Vector3(doorX + 0.14f, 2.15f, Cz + 1.7f), libLeaf));
        lib.AddChild(GeometryKit.Box("DoorFrame_Top", new Vector3(0.26f, 0.24f, 3.64f),
            new Vector3(doorX + 0.14f, 4.2f, Cz), libLeaf));
        lib.AddChild(GeometryKit.Box("DoorLeaf_L", new Vector3(0.08f, 3.5f, 1.36f),
            new Vector3(doorX + 0.23f, 2.05f, Cz - 0.72f), libLeaf));
        lib.AddChild(GeometryKit.Box("DoorLeaf_R", new Vector3(0.08f, 3.5f, 1.36f),
            new Vector3(doorX + 0.23f, 2.05f, Cz + 0.72f), libLeaf));
        lib.AddChild(GeometryKit.Box("DoorHandle_L", new Vector3(0.05f, 0.28f, 0.05f),
            new Vector3(doorX + 0.30f, 2.0f, Cz - 0.18f), libHardware));
        lib.AddChild(GeometryKit.Box("DoorHandle_R", new Vector3(0.05f, 0.28f, 0.05f),
            new Vector3(doorX + 0.30f, 2.0f, Cz + 0.18f), libHardware));

        // 楼名匾 + 「图书馆」招牌（Unity GeometryKit.Sign → Label3D，先例 WindowSign）
        var boardFrame = GeometryKit.Solid("BoardFrame", new Color(0.3f, 0.25f, 0.18f));
        lib.AddChild(GeometryKit.Box("NamePlaque_Lib", new Vector3(0.06f, 0.85f, 2.1f),
            new Vector3(doorX + 0.40f, 5.6f, Cz), boardFrame));
        var sign = new Label3D
        {
            Name = "LibrarySign",
            Text = "图书馆",
            Position = new Vector3(doorX + 0.45f, 5.6f, Cz),
            FontSize = 96,
            PixelSize = 0.0125f, // ≈1.2m 字高（源仓 Sign fontSize:3）
            Modulate = new Color(0.9f, 0.92f, 0.96f),
            Billboard = BaseMaterial3D.BillboardModeEnum.Disabled,
        };
        sign.RotationDegrees = new Vector3(0, 90, 0); // 字面朝 +x（门向）
        lib.AddChild(sign);

        // 二层起高窗（阅览室感）：正/背脸各 4 片深色玻璃（spike 窗光片口径；
        // 源仓 22 窗网格+窗帘随机的裁减与命名口径见方法头注记）
        var glass = GeometryKit.Textured("LibWindowGlass", SurfaceTextures.WindowGlass,
            new Vector3(1, 1, 1));
        for (int i = 0; i < 4; i++)
        {
            float wz = Cz - 4.9f + i * 3.26f;
            lib.AddChild(GeometryKit.Box("LibWin_F_" + i, new Vector3(0.15f, 2.4f, 2.2f),
                new Vector3(Cx + Depth / 2f + 0.06f, 5.4f, wz), glass));
            lib.AddChild(GeometryKit.Box("LibWin_B_" + i, new Vector3(0.15f, 2.4f, 2.2f),
                new Vector3(Cx - Depth / 2f - 0.06f, 5.4f, wz), glass));
        }

        // 女儿墙/压顶（源仓 BuildFacadeTrim LIB：roofW=width+1.8 沿世界 z、roofD=depth+1.8
        // 沿世界 x；女儿墙立屋顶板内缘 0.12、高 0.7 厚 0.24，压顶 +0.06 高 / +0.07 外扩）
        const float ParapetH = 0.7f, ParapetT = 0.24f, CapH = 0.06f, CapOver = 0.07f;
        var parapetMat = GeometryKit.Solid("Parapet", new Color(0.60f, 0.59f, 0.56f));
        float roofWz = Width + 1.8f, roofDx = Depth + 1.8f;
        float roofTop = BodyH + 1.05f;
        float pzF = Cz + roofWz / 2f - ParapetT / 2f, pzB = Cz - roofWz / 2f + ParapetT / 2f;
        float pxW = Cx - roofDx / 2f + ParapetT / 2f, pxE = Cx + roofDx / 2f - ParapetT / 2f;
        float py = roofTop + ParapetH / 2f;
        lib.AddChild(GeometryKit.Box("LibParapet_F", new Vector3(roofDx - 2f * ParapetT, ParapetH, ParapetT),
            new Vector3(Cx, py, pzF), parapetMat));
        lib.AddChild(GeometryKit.Box("LibParapet_B", new Vector3(roofDx - 2f * ParapetT, ParapetH, ParapetT),
            new Vector3(Cx, py, pzB), parapetMat));
        lib.AddChild(GeometryKit.Box("LibParapet_W", new Vector3(ParapetT, ParapetH, roofWz - 2f * ParapetT),
            new Vector3(pxW, py, Cz), parapetMat));
        lib.AddChild(GeometryKit.Box("LibParapet_E", new Vector3(ParapetT, ParapetH, roofWz - 2f * ParapetT),
            new Vector3(pxE, py, Cz), parapetMat));
        float cy = roofTop + ParapetH + CapH / 2f;
        lib.AddChild(GeometryKit.Box("LibCap_F",
            new Vector3(roofDx - 2f * ParapetT + 2f * CapOver, CapH, ParapetT + 2f * CapOver),
            new Vector3(Cx, cy, pzF), parapetMat));
        lib.AddChild(GeometryKit.Box("LibCap_B",
            new Vector3(roofDx - 2f * ParapetT + 2f * CapOver, CapH, ParapetT + 2f * CapOver),
            new Vector3(Cx, cy, pzB), parapetMat));
        lib.AddChild(GeometryKit.Box("LibCap_W",
            new Vector3(ParapetT + 2f * CapOver, CapH, roofWz - 2f * ParapetT + 2f * CapOver),
            new Vector3(pxW, cy, Cz), parapetMat));
        lib.AddChild(GeometryKit.Box("LibCap_E",
            new Vector3(ParapetT + 2f * CapOver, CapH, roofWz - 2f * ParapetT + 2f * CapOver),
            new Vector3(pxE, cy, Cz), parapetMat));

        // 落水管四角（源仓 Trim 常建件；贴墙外缘、顶到女儿墙顶）
        var pipeMat = GeometryKit.Solid("DrainPipe", new Color(0.295f, 0.285f, 0.265f));
        float px0 = Cx - Depth / 2f - 0.10f, px1 = Cx + Depth / 2f + 0.10f;
        float pz0 = Cz - Width / 2f - 0.10f, pz1 = Cz + Width / 2f + 0.10f;
        lib.AddChild(GeometryKit.Cylinder("LibPipe_NW", roofTop, 0.08f,
            new Vector3(px0, roofTop / 2f, pz0), pipeMat));
        lib.AddChild(GeometryKit.Cylinder("LibPipe_NE", roofTop, 0.08f,
            new Vector3(px1, roofTop / 2f, pz0), pipeMat));
        lib.AddChild(GeometryKit.Cylinder("LibPipe_SW", roofTop, 0.08f,
            new Vector3(px0, roofTop / 2f, pz1), pipeMat));
        lib.AddChild(GeometryKit.Cylinder("LibPipe_SE", roofTop, 0.08f,
            new Vector3(px1, roofTop / 2f, pz1), pipeMat));

        BuiltCount += 3 + 2 + 1 + 1 + 8 + 1 + 1 + 8 + 8 + 4;
    }

    // ──────────────────────────────────────────────
    // 围墙（P7 批 2 段 4a，2026-11-17：源仓 CampusBuilder.BuildPerimeterWalls:1501-1528 +
    // BuildWallSide/AddWallSegment:1532-1630 + BuildGate:1686-1720 + BuildWallPillars:1721-1753
    // 直译；翻墙传送交互 WallBreachPoint 属玩法接线，段 4b 单独提交——缺口暂以源仓
    // BreachPair 视觉件封堵（LowWall+碎石带碰撞，玩家不可穿行））。
    // 落位对齐既有口径：西/东/北墙贴墙外环带内缘（x=±60 / z=-135，土带在墙外，
    // 「翻墙后站立面」语义成立）；南墙沿既有 SouthBoundary 隐形墙线 z=+51（D14 土坎在
    // 墙外 1.2m 保留；内区南缘 z=35 与南墙间 16m 土带翻到墙内侧，注记验收报告 §二十二）。
    // 缺口/门洞沿坐标用 Unity 原值（南 breach -28、北 30、西 z=-38、东 z=-20；
    // 校门 gateCenter=0 gateHalf=4——spike 南门楼 z=0 与围墙校门 z=51 并存，双门楼
    // 为 spike 压缩布局残差，校名招牌落围墙门）。墙段带碰撞（Slab；源仓 Box 默认
    // hasCollider），压顶/分缝/柱帽无碰撞。spike z 轴与 Unity 镜像（南=+z），
    // 墙线坐标为 spike 值、缺口沿坐标保持 Unity 值。
    // ──────────────────────────────────────────────

    private const float WallHeight = 2.6f;
    private const float WallThickness = 0.4f;
    private const float BreachGapWidth = 2.6f;

    private void BuildPerimeterWalls(Node3D campus)
    {
        var group = new Node3D { Name = "PerimeterWalls" };
        campus.AddChild(group);

        var wall = GeometryKit.Textured("PerimeterWall", SurfaceTextures.Cement,
            new Vector3(8, 1, 1), new Color(0.5f, 0.48f, 0.45f));

        // 南墙：中央校门 8m + 西侧翻墙缺口 -28（Unity gateCenter/gateHalf/breaches 逐值）
        BuildWallSide(group, wall, horizontal: true, fixedCoord: 51f,
            from: -76f, to: 76f, gateCenter: 0f, gateHalf: 4f,
            breaches: new[] { -28f }, side: "South", outward: 1f);
        // 北墙：宿舍后方一处缺口 30
        BuildWallSide(group, wall, horizontal: true, fixedCoord: -135f,
            from: -76f, to: 76f, gateCenter: float.NaN, gateHalf: 0f,
            breaches: new[] { 30f }, side: "North", outward: -1f);
        // 西墙：操场边一处缺口 z=-38
        BuildWallSide(group, wall, horizontal: false, fixedCoord: -60f,
            from: -135f, to: 51f, gateCenter: float.NaN, gateHalf: 0f,
            breaches: new[] { -38f }, side: "West", outward: -1f);
        // 东墙：停车场边一处缺口 z=-20
        BuildWallSide(group, wall, horizontal: false, fixedCoord: 60f,
            from: -135f, to: 51f, gateCenter: float.NaN, gateHalf: 0f,
            breaches: new[] { -20f }, side: "East", outward: 1f);

        BuildSchoolGate(group);
        BuildWallPillars(group);
    }

    /// <summary>墙边分段（源仓 BuildWallSide cursor 算法逐行：缺口排序、留 0.2m
    /// 最小段长门限；缺口处段 4b 落翻墙交互，本段以 BreachPair 视觉件封堵）。</summary>
    private void BuildWallSide(Node3D parent, StandardMaterial3D wall, bool horizontal,
        float fixedCoord, float from, float to, float gateCenter, float gateHalf,
        float[] breaches, string side, float outward)
    {
        var gaps = new List<(float Center, float Half, bool IsGate)>();
        if (!float.IsNaN(gateCenter))
            gaps.Add((gateCenter, gateHalf, true));
        foreach (float breach in breaches)
            gaps.Add((breach, BreachGapWidth / 2f, false));
        gaps.Sort((a, b) => a.Center.CompareTo(b.Center));

        float cursor = from;
        foreach (var gap in gaps)
        {
            float segmentEnd = gap.Center - gap.Half;
            if (segmentEnd > cursor + 0.2f)
                AddWallSegment(parent, wall, horizontal, fixedCoord, cursor, segmentEnd, side);
            if (!gap.IsGate)
                BuildBreachPair(parent, horizontal, fixedCoord, gap.Center, outward, side);
            cursor = gap.Center + gap.Half;
        }
        if (to > cursor + 0.2f)
            AddWallSegment(parent, wall, horizontal, fixedCoord, cursor, to, side);
    }

    private void AddWallSegment(Node3D parent, StandardMaterial3D wall, bool horizontal,
        float fixedCoord, float from, float to, string side)
    {
        float length = to - from;
        float middle = (from + to) / 2f;
        float halfHeight = WallHeight / 2f;

        Vector3 position = horizontal
            ? new Vector3(middle, halfHeight, fixedCoord)
            : new Vector3(fixedCoord, halfHeight, middle);
        Vector3 size = horizontal
            ? new Vector3(length, WallHeight, WallThickness)
            : new Vector3(WallThickness, WallHeight, length);

        parent.AddChild(GeometryKit.Box("Wall_" + side + "_" + middle.ToString("F0"), size, position, wall));
        parent.AddChild(GeometryKit.StaticBox("WallCollider_" + side + "_" + middle.ToString("F0"), size, position));
        BuiltCount += 2;

        // M5·A1d V04 逐值：压顶条 +6cm 出檐；分缝 4m 一道（比墙深 4cm 贯穿窄板，
        // 与 10m 墙柱只在 20m 公倍数相遇，柱身吞缝无需避让）。全件无碰撞（头顶之上）。
        var capMat = GeometryKit.Solid("WallCap", new Color(0.42f, 0.40f, 0.37f));
        Vector3 capPosition = horizontal
            ? new Vector3(middle, WallHeight + 0.06f, fixedCoord)
            : new Vector3(fixedCoord, WallHeight + 0.06f, middle);
        Vector3 capSize = horizontal
            ? new Vector3(length + 0.12f, 0.12f, WallThickness + 0.12f)
            : new Vector3(WallThickness + 0.12f, 0.12f, length + 0.12f);
        parent.AddChild(GeometryKit.Box("WallCap_" + side + "_" + middle.ToString("F0"),
            capSize, capPosition, capMat));

        var jointMat = GeometryKit.Solid("WallJoint", new Color(0.36f, 0.345f, 0.32f));
        int joints = 0;
        for (float joint = 4f; joint < length - 0.3f; joint += 4f)
        {
            float at = from + joint;
            Vector3 jointPosition = horizontal
                ? new Vector3(at, halfHeight, fixedCoord)
                : new Vector3(fixedCoord, halfHeight, at);
            Vector3 jointSize = horizontal
                ? new Vector3(0.07f, WallHeight, WallThickness + 0.08f)
                : new Vector3(WallThickness + 0.08f, WallHeight, 0.07f);
            parent.AddChild(GeometryKit.Box("WallJoint_" + side + "_" + at.ToString("F0"),
                jointSize, jointPosition, jointMat));
            joints++;
        }
        BuiltCount += 2 + joints;
    }

    /// <summary>
    /// 翻墙缺口（源仓 BuildBreachPair + CreateBreachPair 直译，段 4b，2026-11-17）：
    /// 倒塌半截墙 + 碎石两球（视觉/挡行）+ 双侧交互点 Breach_Inside/Outside——
    /// 各挂 WallBreachPoint（配置对侧落点与方向），实体触发盒 1.8×2.2×1.8（Godot
    /// 交互射线只打实体 body，InteractionSystem 注记①；Unity trigger 的"无阻挡"
    /// 由盒位悬高 1.2m 承载：LowWall 0.9m 挡行、交互盒只受射线）。交互后
    /// PlayerMover.Teleport 传对侧；出校侧经 WallBreachPoint.Interact 记违规
    /// +3/翻墙账本/压抑 +2，禁足封锁只拦出校方向（源仓同构）。
    /// </summary>
    private void BuildBreachPair(Node3D parent, bool horizontal, float fixedCoord,
        float along, float outward, string side)
    {
        const float outsideDistance = 3.6f;
        const float insideDistance = 2.6f;

        Vector3 breachCenter = horizontal
            ? new Vector3(along, 0f, fixedCoord)
            : new Vector3(fixedCoord, 0f, along);
        Vector3 outwardOffset = horizontal
            ? new Vector3(0, 0, outward * outsideDistance)
            : new Vector3(outward * outsideDistance, 0, 0);
        Vector3 inwardOffset = horizontal
            ? new Vector3(0, 0, -outward * insideDistance)
            : new Vector3(-outward * insideDistance, 0, 0);

        var breach = new Node3D { Name = "WallBreach_" + side + "_" + along.ToString("F0"), Position = breachCenter };
        parent.AddChild(breach);

        var rubble = GeometryKit.Solid("WallRubble", new Color(0.42f, 0.4f, 0.38f));
        breach.AddChild(GeometryKit.Box("LowWall",
            horizontal ? new Vector3(1.1f, 0.9f, 0.5f) : new Vector3(0.5f, 0.9f, 1.1f),
            new Vector3(0, 0.45f, 0), rubble));
        breach.AddChild(GeometryKit.StaticBox("LowWallCollider_" + side,
            horizontal ? new Vector3(1.1f, 0.9f, 0.5f) : new Vector3(0.5f, 0.9f, 1.1f),
            new Vector3(0, 0.45f, 0)));
        breach.AddChild(SpherePart("Rubble_A", new Vector3(-0.8f, 0.2f, 0.3f),
            new Vector3(0.5f, 0.35f, 0.5f), rubble));
        breach.AddChild(SpherePart("Rubble_B", new Vector3(0.7f, 0.16f, -0.4f),
            new Vector3(0.4f, 0.3f, 0.4f), rubble));

        var outsideLanding = new Node3D { Name = "Landing_Outside" };
        outsideLanding.Position = outwardOffset + Vector3.Up * 0.1f;
        breach.AddChild(outsideLanding);
        var insideLanding = new Node3D { Name = "Landing_Inside" };
        insideLanding.Position = inwardOffset + Vector3.Up * 0.1f;
        breach.AddChild(insideLanding);

        var inside = new World.WallBreachPoint { Name = "Breach_Inside" };
        inside.Position = inwardOffset + Vector3.Up * 1.2f;
        breach.AddChild(inside);
        inside.Configure("翻越围墙", outsideLanding, leadsOutside: true);
        inside.AddChild(BreachTriggerBody("BreachTrigger_Inside_" + side));

        var outside = new World.WallBreachPoint { Name = "Breach_Outside" };
        outside.Position = outwardOffset + Vector3.Up * 1.2f;
        breach.AddChild(outside);
        outside.Configure("翻回校内", insideLanding, leadsOutside: false);
        outside.AddChild(BreachTriggerBody("BreachTrigger_Outside_" + side));

        BuiltCount += 4 + 2 + 2 + 2;
    }

    /// <summary>翻墙交互触发盒（实体 body 供交互射线命中；源仓 trigger 1.8×2.2×1.8）。</summary>
    private StaticBody3D BreachTriggerBody(string name)
    {
        var body = new StaticBody3D { Name = name };
        body.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(1.8f, 2.2f, 1.8f) },
        });
        return body;
    }

    /// <summary>围墙正门（源仓 BuildGate 逐值：双柱/横梁/柱帽/柱础/牌匾底板/校名，
    /// 门洞中央在线上；校名 Label3D 面朝门外 +z）。柱/梁带碰撞（源仓默认），
    /// 帽/础/匾/字无碰撞（源仓 hasCollider:false）。</summary>
    private void BuildSchoolGate(Node3D parent)
    {
        const float GateZ = 51f;
        var gateMat = GeometryKit.Solid("SchoolGate", new Color(0.45f, 0.2f, 0.18f));

        parent.AddChild(GeometryKit.Box("GatePillarLeft", new Vector3(0.7f, 4f, 0.7f),
            new Vector3(-4.4f, 2f, GateZ), gateMat));
        parent.AddChild(GeometryKit.Box("GatePillarLeft_Collider", new Vector3(0.7f, 4f, 0.7f),
            new Vector3(-4.4f, 2f, GateZ), gateMat));
        parent.AddChild(GeometryKit.Box("GatePillarRight", new Vector3(0.7f, 4f, 0.7f),
            new Vector3(4.4f, 2f, GateZ), gateMat));
        parent.AddChild(GeometryKit.Box("GateBeam", new Vector3(9.5f, 0.6f, 0.7f),
            new Vector3(0f, 3.9f, GateZ), gateMat));
        parent.AddChild(GeometryKit.Box("GateBeam_Collider", new Vector3(9.5f, 0.6f, 0.7f),
            new Vector3(0f, 3.9f, GateZ), gateMat));

        // M5·A1d V03 逐值：柱帽坐梁顶（4.20 起缝）、柱础落地收边、匾垫字与门梁之间
        var gateTrim = GeometryKit.Solid("GateTrim", new Color(0.34f, 0.31f, 0.29f));
        parent.AddChild(GeometryKit.Box("GatePillarCap_L", new Vector3(1.05f, 0.14f, 1.05f),
            new Vector3(-4.4f, 4.27f, GateZ), gateTrim));
        parent.AddChild(GeometryKit.Box("GatePillarCap_R", new Vector3(1.05f, 0.14f, 1.05f),
            new Vector3(4.4f, 4.27f, GateZ), gateTrim));
        parent.AddChild(GeometryKit.Box("GatePillarBase_L", new Vector3(0.95f, 0.35f, 0.95f),
            new Vector3(-4.4f, 0.175f, GateZ), gateTrim));
        parent.AddChild(GeometryKit.Box("GatePillarBase_R", new Vector3(0.95f, 0.35f, 0.95f),
            new Vector3(4.4f, 0.175f, GateZ), gateTrim));
        parent.AddChild(GeometryKit.Box("GatePlaque", new Vector3(6.6f, 0.95f, 0.08f),
            new Vector3(0f, 3.9f, GateZ - 0.40f),
            GeometryKit.Solid("GatePlaqueBoard", new Color(0.18f, 0.14f, 0.10f))));

        var sign = new Label3D
        {
            Name = "SchoolSign",
            Text = "实验中学",
            Position = new Vector3(0f, 3.9f, GateZ - 0.45f),
            FontSize = 96,
            PixelSize = 0.016f, // ≈1.5m 字高（源仓 Sign fontSize:4）
            Modulate = new Color(0.95f, 0.85f, 0.55f),
            Billboard = BaseMaterial3D.BillboardModeEnum.Disabled,
        };
        sign.RotationDegrees = new Vector3(0, 180, 0); // 面朝门外 +z（考生进门视角，Unity 同向）
        parent.AddChild(sign);
        BuiltCount += 15;

        // P22 样板件：Blender 建模的花岗岩校门（刻字 + 折叠铁门）替换上面的程序化盒体。
        // 只替换"视觉"，所有 *_Collider 原样保留，碰撞体与审计口径不变。
        BuildGateModel(parent);
        BuildGateApron(parent);
        BuildGateLamps(parent);
    }

    /// <summary>
    /// P24 校门门灯：柱帽顶一对球形/方形灯具 + 灯下点光（名含 Lamp，
    /// 由 DayNightLighting 收集管理昼夜开关，不额外写一套时间逻辑）。
    /// 移动端灯预算：本处只加 2 盏，且夜间才亮。
    /// </summary>
    private void BuildGateLamps(Node3D parent)
    {
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -4.4f : 4.4f;
            var holder = new Node3D { Name = i == 0 ? "GateLamp_L" : "GateLamp_R" };
            holder.Position = new Vector3(x, 4.62f, 51f);
            parent.AddChild(holder);

            holder.AddChild(GeometryKit.Box("GateLampGlow", new Vector3(0.36f, 0.12f, 0.36f),
                new Vector3(0f, 0.06f, 0f), GeometryKit.Glow("LampGlow", new Color("ffedbf"), 2.2f)));
            holder.AddChild(GeometryKit.Box("GateLamp_Cap", new Vector3(0.44f, 0.05f, 0.44f),
                new Vector3(0f, 0.14f, 0f), GeometryKit.Solid("GateLampCap", new Color(0.22f, 0.21f, 0.20f))));

            var light = new OmniLight3D
            {
                Name = "Light",
                Position = new Vector3(0f, -0.20f, 0f),
                OmniRange = 11f,
                LightColor = new Color("ffe3b0"),
                LightEnergy = 1.6f,
                ShadowEnabled = false,
            };
            holder.AddChild(light);
        }
    }

    /// <summary>
    /// P22 门外地坪：此前校外（z&gt;51）没有地形，从校内看门洞会看到地面板的
    /// 侧边/空洞（一道横贯门洞的深色带）。这里补一块校外硬化地坪 + 门前路续接，
    /// 纯装饰、不加碰撞（BuiltCount 不计），材质走 GeometryKit 共享缓存。
    /// </summary>
    private void BuildGateApron(Node3D parent)
    {
        var asphalt = GeometryKit.Textured("GateApronAsphalt", SurfaceTextures.Asphalt,
            new Vector3(13, 9, 1));
        var apron = GeometryKit.Box("Vis_GateApron", new Vector3(28f, 0.10f, 18f),
            new Vector3(0f, -0.05f, 60f), asphalt);
        parent.AddChild(apron);

        // 门前主路续接（与校内主路同宽 7m，一直铺到 z=69）
        var road = GeometryKit.Textured("GateApronRoad", SurfaceTextures.Asphalt,
            new Vector3(3.5f, 9, 1), new Color(0.94f, 0.94f, 0.94f));
        parent.AddChild(GeometryKit.Box("Vis_GateApronRoad", new Vector3(7f, 0.04f, 18f),
            new Vector3(0f, 0.02f, 60f), road));

        // 更远的校外地面：否则地坪尽头（z=69）会露出世界的"空洞"，
        // 在门洞里表现为一道横贯的深色带。用一块大面把视野垫到 200m 外，
        // 让轮廓落到地平线附近，颜色与校外泥土同族。
        var dirt = GeometryKit.Textured("GateOuterDirt", SurfaceTextures.Dirt,
            new Vector3(60, 60, 1));
        parent.AddChild(GeometryKit.Box("Vis_GateOuterGround", new Vector3(220f, 0.10f, 160f),
            new Vector3(0f, -0.11f, 149f), dirt));
    }

    /// <summary>
    /// P22 校门样板：加载 assets/art/gate_campus.glb（Blender 生成，含布尔刻字），
    /// 隐藏原程序化视觉节点（保留碰撞体），石材/铁件改用程序化三平面着色。
    /// </summary>
    private void BuildGateModel(Node3D parent)
    {
        var packed = GD.Load<PackedScene>("res://assets/art/gate_campus.glb");
        if (packed == null)
        {
            GD.PushWarning("P22 gate glb 未导入，保留程序化校门");
            return;
        }

        var inst = packed.Instantiate<Node3D>();
        inst.Name = "GateModelP22";
        inst.Position = new Vector3(0f, 0f, 51f);
        // 刻字面朝校内（+z 是南、门外无地面；玩家在校内活动，刻字要能被看到）
        inst.RotationDegrees = new Vector3(0f, 180f, 0f);
        parent.AddChild(inst);

        // P23：石材/铁件改用 Blender 侧烘好的贴图（三平面投影），
        // 程序化 shader 仅作贴图缺失时的备用。
        Material stoneMat = GeometryKit.GateTextured("P22_Stone",
            "res://assets/art/gate/granite_albedo.png",
            "res://assets/art/gate/granite_rough.png",
            "res://assets/art/gate/granite_normal.png", 1.15f, 0f, 0.74f,
            new Color(0.84f, 0.825f, 0.79f));
        Material ironMat = GeometryKit.GateTextured("P22_Iron",
            "res://assets/art/gate/iron_albedo.png",
            "res://assets/art/gate/iron_rough.png", null, 0.55f, 0.72f, 0.42f);
        // 刻字凹槽共用一份深灰材质（同一实例，避免逐字形克隆）
        var glyphMat = GeometryKit.Solid("P22_GlyphInk", new Color(0.27f, 0.255f, 0.24f));

        foreach (var node in inst.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (node is not MeshInstance3D mi)
            {
                continue;
            }
            string n = mi.Name.ToString();
            if (n.Contains("Stone"))
            {
                mi.MaterialOverride = stoneMat;
            }
            else if (n.Contains("Iron"))
            {
                mi.MaterialOverride = ironMat;
            }
            else if (n.Contains("Glyph"))
            {
                mi.MaterialOverride = glyphMat;
            }
        }

        foreach (string hidden in new[]
                 {
                     "GatePillarLeft", "GatePillarRight", "GateBeam", "GatePillarCap_L",
                     "GatePillarCap_R", "GatePillarBase_L", "GatePillarBase_R", "GatePlaque", "SchoolSign",
                 })
        {
            if (parent.GetNodeOrNull(hidden) is Node3D d)
            {
                d.Visible = false;
            }
        }
    }

    // ──────────────────────────────────────────────
    // 教学楼扩建（P7 批 2 段 5，2026-11-17：源仓 BuildTeachingBuildings:423-448 +
    // NpcBuilder.BuildTeachingBuildingGuards:287-311 直译；D17 已由 P7-2 拍板撤销）。
    // 二号楼（源仓 (−38,32) 4 层宽 13 高三，yaw90 朝东）→ spike (−14,−74)
    // 朝南（BuildingWithDoor 门恒在南脸，朝向残差注记）；三号楼（源仓 (−24,47)
    // 4 层宽 16 高二，yaw180 朝南）→ spike (−40,−74) 朝南。落位避开既有件：
    // 二号楼与主教学楼北墙间隙 2.5m、湖驳岸 6.9m；三号楼与图书馆南缘 0.6m。
    // 走廊语义体积 ×6（3 楼×2 层，AreaKind.TeachingBuildingCorridor，宽 2.4m
    // 容胶囊直径、y∈[0,3]/[3,6]）：一号楼沿门厅隔墙后长轴（x -25..-3、z -60±1.2），
    // 二/三号楼同构沿各自门厅纵深。1F/2F 各 1 名室内门卫（6 名=3 栋×2 层，源仓
    // waypoint 局部 (0,±) 近正门/近后墙语义映射为楼长轴两端内缩点，gY=f*3+0.1）；
    // 1F 门卫在门厅可达区可见、2F 门卫在实心壳内不可见（spike 楼体口径，
    // AUD-501 判据为语义体积 XZ 数学判定，真室内候后续批，注记 §二十二）。
    // 门卫外观按源仓 BuildGuard 逐值：胶囊身体+头+大檐帽+手持夜光棒（emissive，
    // 夜间可见线索；不加手电光锥——性能红线源仓注）。
    // ──────────────────────────────────────────────

    private void BuildTeachingExpansion(Node3D campus)
    {
        // ── 二号楼（高三）／三号楼（高二）：BuildingWithDoor 同构壳体+门廊+牌匾 ──
        BuildTeachingShell(campus, "TeachingBuilding2", "教学楼二", "高三",
            new Vector3(13, 12, 11), new Vector3(-14, 0, -74), 2);
        BuildTeachingShell(campus, "TeachingBuilding3", "教学楼三", "高二",
            new Vector3(16, 12, 11), new Vector3(-40, 0, -74), 3);

        // ── 走廊语义体积 ×6（判据 AUD-501 载体：宽 2.4、每楼沿长轴）──
        BuildCorridorVolume(campus, "TB1Corridor_F1", new Vector3(-14, 1.5f, -58.8f),
            new Vector3(22, 3, 2.4f), 0);
        BuildCorridorVolume(campus, "TB1Corridor_F2", new Vector3(-14, 4.5f, -58.8f),
            new Vector3(22, 3, 2.4f), 1);
        BuildCorridorVolume(campus, "TB2Corridor_F1", new Vector3(-14, 1.5f, -72f),
            new Vector3(10, 3, 2.4f), 0);
        BuildCorridorVolume(campus, "TB2Corridor_F2", new Vector3(-14, 4.5f, -72f),
            new Vector3(10, 3, 2.4f), 1);
        BuildCorridorVolume(campus, "TB3Corridor_F1", new Vector3(-40, 1.5f, -72f),
            new Vector3(12, 3, 2.4f), 0);
        BuildCorridorVolume(campus, "TB3Corridor_F2", new Vector3(-40, 4.5f, -72f),
            new Vector3(12, 3, 2.4f), 1);

        // ── 室内门卫 6 名（源仓 BuildTeachingBuildingGuards：每楼 2 层各 1，
        // waypoint=楼长轴两端内缩（近正门/近后墙），gY=f*3.0+0.1）──
        BuildIndoorGuard(campus, "Guard_TB1_F1",
            new[] { new Vector3(-20f, 0.1f, -58.8f), new Vector3(-8f, 0.1f, -58.8f) });
        BuildIndoorGuard(campus, "Guard_TB1_F2",
            new[] { new Vector3(-20f, 3.1f, -58.8f), new Vector3(-8f, 3.1f, -58.8f) });
        BuildIndoorGuard(campus, "Guard_TB2_F1",
            new[] { new Vector3(-17f, 0.1f, -72f), new Vector3(-11f, 0.1f, -72f) });
        BuildIndoorGuard(campus, "Guard_TB2_F2",
            new[] { new Vector3(-17f, 3.1f, -72f), new Vector3(-11f, 3.1f, -72f) });
        BuildIndoorGuard(campus, "Guard_TB3_F1",
            new[] { new Vector3(-43f, 0.1f, -72f), new Vector3(-37f, 0.1f, -72f) });
        BuildIndoorGuard(campus, "Guard_TB3_F2",
            new[] { new Vector3(-43f, 3.1f, -72f), new Vector3(-37f, 3.1f, -72f) });
    }

    private void BuildTeachingShell(Node3D campus, string name, string displayName,
        string gradeName, Vector3 size, Vector3 basePos, int index)
    {
        BuildingWithDoor(campus, name, size, basePos,
            GeometryKit.Solid("BuildingTeach" + index, new Color(0.67f, 0.7f, 0.66f)));

        // 门廊（源仓 V22 三柱配方逐值：柱顶 4.2、础 0..0.34、帽坐 4.04..4.22）
        var wallMat = GeometryKit.Textured("TBWall" + index, SurfaceTextures.Cement,
            new Vector3(4, 4, 1), new Color(0.72f, 0.68f, 0.6f));
        var roofMat = GeometryKit.Solid("TBRoof" + index, new Color(0.34f, 0.17f, 0.12f));
        var dark = GeometryKit.Solid("DoorDark", new Color(0.03f, 0.03f, 0.04f));
        float porchZ = basePos.Z + size.Z / 2f + 1.4f;
        for (int p = -1; p <= 1; p++)
        {
            float px = basePos.X + p * (size.X / 4f);
            campus.AddChild(GeometryKit.Cylinder("Pillar_" + index + "_" + p, 4.2f, 0.5f,
                new Vector3(px, 2.1f, porchZ), wallMat));
            campus.AddChild(GeometryKit.Box("ColBase_" + index + "_" + p,
                new Vector3(0.72f, 0.34f, 0.72f), new Vector3(px, 0.17f, porchZ), dark));
            campus.AddChild(GeometryKit.Box("ColCap_" + index + "_" + p,
                new Vector3(0.65f, 0.18f, 0.65f), new Vector3(px, 4.13f, porchZ), dark));
        }
        campus.AddChild(GeometryKit.Box("PorchRoof_" + index,
            new Vector3(size.X * 0.72f, 0.35f, 3f),
            new Vector3(basePos.X, 4.4f, porchZ), roofMat));

        // 楼名匾 + 年级牌（源仓 Sign → Label3D，先例 LibrarySign）
        campus.AddChild(GeometryKit.Box("NamePlaque_TB" + index,
            new Vector3(2.1f, 0.85f, 0.06f),
            new Vector3(basePos.X, 5.6f, basePos.Z + size.Z / 2f + 0.40f),
            GeometryKit.Solid("BoardFrame", new Color(0.3f, 0.25f, 0.18f))));
        var sign = new Label3D
        {
            Name = "TeachingSign_" + index,
            Text = displayName + " · " + gradeName,
            Position = new Vector3(basePos.X, 5.6f, basePos.Z + size.Z / 2f + 0.45f),
            FontSize = 96,
            PixelSize = 0.008f, // ≈0.77m 字高
            Modulate = new Color(0.9f, 0.92f, 0.96f),
            Billboard = BaseMaterial3D.BillboardModeEnum.Disabled,
        };
        campus.AddChild(sign);
    }

    private void BuildCorridorVolume(Node3D campus, string name, Vector3 pos,
        Vector3 size, int floor)
    {
        var area = new Area3D { Name = "Area_" + name };
        area.Position = pos;
        area.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        var volume = new World.AreaVolume { Name = name + "Volume" };
        area.AddChild(volume);
        volume.Configure(Core.AreaKind.TeachingBuildingCorridor, floor, "教学楼");
        campus.AddChild(area);
        BuiltCount += 2;
    }

    /// <summary>室内门卫（源仓 BuildGuard 逐值：胶囊身体+头+大檐帽+手持夜光棒
    /// emissive；Setup indoorGuard:true，Path 单点环巡）。碰撞壳带（同命名 NPC）。</summary>
    private void BuildIndoorGuard(Node3D campus, string name, Vector3[] path)
    {
        var group = new Node3D { Name = "IndoorGuards" };
        campus.AddChild(group);
        var root = new NPC.SecurityGuardNPC { Name = name };
        root.Position = path[0];
        group.AddChild(root);

        var uniform = GeometryKit.Solid("GuardUniform", new Color(0.15f, 0.19f, 0.29f));
        var capMat = GeometryKit.Solid("GuardCap", new Color(0.08f, 0.1f, 0.16f));
        var skin = GeometryKit.Solid("GuardHead", new Color(0.78f, 0.68f, 0.58f));
        var nightstick = GeometryKit.Solid("GuardNightstick", new Color(1f, 0.55f, 0.15f));

        var body = new MeshInstance3D { Name = "Body" };
        body.Mesh = new CapsuleMesh { Radius = 0.18f, Height = 1.7f };
        body.MaterialOverride = uniform;
        root.AddChild(body);

        var head = new MeshInstance3D { Name = "Head" };
        head.Mesh = new SphereMesh { Radius = 0.16f, Height = 0.32f };
        head.Position = new Vector3(0, 0.95f, 0);
        head.MaterialOverride = skin;
        root.AddChild(head);

        var cap = new MeshInstance3D { Name = "Cap" };
        cap.Mesh = new CylinderMesh { TopRadius = 0.17f, BottomRadius = 0.17f, Height = 0.12f };
        cap.Position = new Vector3(0, 1.16f, 0);
        cap.MaterialOverride = capMat;
        root.AddChild(cap);

        var stick = new MeshInstance3D { Name = "Nightstick" };
        stick.Mesh = new BoxMesh { Size = new Vector3(0.05f, 0.45f, 0.05f) };
        stick.Position = new Vector3(0.3f, 0.9f, 0.12f);
        stick.MaterialOverride = nightstick;
        root.AddChild(stick);

        var colliderBody = new StaticBody3D { Name = "BodyCollider" };
        colliderBody.AddChild(new CollisionShape3D
        {
            Shape = new CapsuleShape3D { Radius = 0.18f, Height = 1.7f },
        });
        root.AddChild(colliderBody);

        root.Setup(path, 0.1f, indoorGuard: true);
        BuiltCount += 6;
    }

    /// <summary>围墙柱（源仓 BuildWallPillars 逐值：10m 间距、柱身 0.7×3.0×0.7
    /// （墙 2.6+露头 0.4）、压顶石 0.9×0.12 与墙压顶条同材质；柱身带碰撞（源仓默认），
    /// 柱帽无碰撞）。南/北墙沿 x=-76..74、西/东墙沿 z=-125..41（Unity 相对边距 10/9.9）。</summary>
    private void BuildWallPillars(Node3D parent)
    {
        var pillar = GeometryKit.Solid("WallPillar", new Color(0.38f, 0.37f, 0.35f));
        var cap = GeometryKit.Solid("WallCap", new Color(0.42f, 0.40f, 0.37f));
        float top = WallHeight / 2f;
        float capY = top + (WallHeight + 0.4f) * 0.5f + 0.06f;

        for (float x = -76f; x <= 74.1f; x += 10f)
        {
            parent.AddChild(GeometryKit.Box("Pillar_S_" + x.ToString("F0"),
                new Vector3(0.7f, WallHeight + 0.4f, 0.7f), new Vector3(x, top, 51f), pillar));
            parent.AddChild(GeometryKit.Box("PillarCap_S_" + x.ToString("F0"),
                new Vector3(0.9f, 0.12f, 0.9f), new Vector3(x, capY, 51f), cap));
            parent.AddChild(GeometryKit.Box("Pillar_N_" + x.ToString("F0"),
                new Vector3(0.7f, WallHeight + 0.4f, 0.7f), new Vector3(x, top, -135f), pillar));
            parent.AddChild(GeometryKit.Box("PillarCap_N_" + x.ToString("F0"),
                new Vector3(0.9f, 0.12f, 0.9f), new Vector3(x, capY, -135f), cap));
            BuiltCount += 4;
        }
        for (float z = -125f; z <= 41.1f; z += 10f)
        {
            parent.AddChild(GeometryKit.Box("Pillar_W_" + z.ToString("F0"),
                new Vector3(0.7f, WallHeight + 0.4f, 0.7f), new Vector3(-60f, top, z), pillar));
            parent.AddChild(GeometryKit.Box("PillarCap_W_" + z.ToString("F0"),
                new Vector3(0.9f, 0.12f, 0.9f), new Vector3(-60f, capY, z), cap));
            parent.AddChild(GeometryKit.Box("Pillar_E_" + z.ToString("F0"),
                new Vector3(0.7f, WallHeight + 0.4f, 0.7f), new Vector3(60f, top, z), pillar));
            parent.AddChild(GeometryKit.Box("PillarCap_E_" + z.ToString("F0"),
                new Vector3(0.9f, 0.12f, 0.9f), new Vector3(60f, capY, z), cap));
            BuiltCount += 4;
        }
    }

    private static readonly SphereMesh UnitSphere = new() { Radius = 0.5f, Height = 1f };

    private void Slab(Node3D parent, string name, Vector3 size, Vector3 pos, Material mat)
    {
        parent.AddChild(GeometryKit.Box(name, size, pos, mat));
        parent.AddChild(GeometryKit.StaticBox(name + "_Collider", size, pos));
        BuiltCount += 2;
    }

    private void Pillar(Node3D parent, string name, Vector3 size, Vector3 pos, Material mat)
    {
        parent.AddChild(GeometryKit.Box(name, size, pos, mat));
        parent.AddChild(GeometryKit.StaticBox(name + "_Collider", size, pos));
        BuiltCount += 2;
    }

    /// <summary>
    /// P9-B3 路面标线（零资产、纯视觉）：南门内人行横道 6 道 + 停止线 1 条。
    /// 只贴在主路顶面（y=0.067）上，不加碰撞、不改路宽/走向；命名 Vis_ 前缀，
    /// BuiltCount 不计装饰件。白色漆面走共享 Glossy，AUD-541 口径不变。
    /// </summary>
    private void BuildRoadMarkings(Node3D parent)
    {
        var group = new Node3D { Name = "Vis_RoadMarkings" };
        parent.AddChild(group);

        StandardMaterial3D paint = GeometryKit.Glossy("Vis_RoadPaint",
            new Color(0.86f, 0.85f, 0.80f), 0.84f, 0.18f);

        // 6 道斑马线：x 从 -2.6 到 +2.6，道宽 0.45、净距 0.50（总 5.2m，路宽 6m）。
        for (int i = 0; i < 6; i++)
        {
            group.AddChild(GeometryKit.Box($"Vis_Crosswalk_{i:00}",
                new Vector3(0.45f, 0.008f, 0.70f),
                new Vector3(-2.375f + i * 0.95f, 0.067f, -6f), paint));
        }

        // 停止线：横跨 5.2m，位于斑马线南侧 1.45m（北行车流先停后过）。
        group.AddChild(GeometryKit.Box("Vis_StopLine",
            new Vector3(5.2f, 0.008f, 0.18f),
            new Vector3(0f, 0.067f, -4.55f), paint));
    }

    /// <summary>
    /// P9-B2 路面天气化（零资产装饰件）：沥青修补块、井盖。
    /// 只压在主路顶面（y=0.06）上，不加碰撞、不改路宽/走向/贴图；
    /// 命名走 Vis_ 前缀，不污染 Lamp/Track_ 等既有审计前缀。BuiltCount 仍按
    /// 语义建筑单元计（装饰件不计入），避免每次美术加减都抖基线。
    /// </summary>
    private void BuildRoadWeathering(Node3D parent)
    {
        var group = new Node3D { Name = "Vis_RoadWeathering" };
        parent.AddChild(group);

        // 积水：实拍发现无 SSR 时低粗糙圆盘会反射成一块亮蓝/黑洞（P9-B2 记录），
        // 本批先不做水面，只保留修补块/井盖这类硬边可信件。
        StandardMaterial3D patch = GeometryKit.Glossy("Vis_RoadPatch",
            new Color(0.405f, 0.405f, 0.415f), 0.96f, 0.20f);
        (float X, float Z, float W, float D, float Rot)[] patches =
        {
            (-1.9f, -14f, 2.2f, 1.4f, 8f),
            (1.6f, -46f, 1.8f, 1.2f, -12f),
            (-0.4f, -71f, 2.6f, 1.6f, 4f),
        };
        for (int i = 0; i < patches.Length; i++)
        {
            var (x, z, w, d, rot) = patches[i];
            MeshInstance3D box = GeometryKit.Box($"Vis_RoadPatch_{i:00}",
                new Vector3(w, 0.008f, d), new Vector3(x, 0.064f, z), patch);
            box.RotationDegrees = new Vector3(0f, rot, 0f);
            group.AddChild(box);
        }

        StandardMaterial3D rim = GeometryKit.Glossy("Vis_ManholeRim",
            new Color(0.145f, 0.145f, 0.150f), 0.48f, 0.55f, 0.45f);
        StandardMaterial3D lid = GeometryKit.Glossy("Vis_ManholeLid",
            new Color(0.205f, 0.205f, 0.210f), 0.62f, 0.45f, 0.30f);
        (float X, float Z)[] manholes = { (0.8f, -27f), (-1.1f, -58f) };
        for (int i = 0; i < manholes.Length; i++)
        {
            var (x, z) = manholes[i];
            group.AddChild(GeometryKit.Cylinder($"Vis_ManholeRim_{i:00}",
                0.012f, 0.74f, new Vector3(x, 0.066f, z), rim));
            group.AddChild(GeometryKit.Cylinder($"Vis_ManholeLid_{i:00}",
                0.010f, 0.58f, new Vector3(x, 0.072f, z), lid));
        }
    }

    /// <summary>
    /// P9-C1 立面开窗（零资产）：三栋楼正面 + 东西山墙按层/开间补窗洞——深色玻璃 +
    /// 金属框 + 中梃 + 窗台。纯视觉件、不挂碰撞；正面窗位刻意对齐既有 WGlow
    /// 发光片（教学 x=-19/-9、宿舍 x=11/21），夜间仍是"亮窗"而不是贴片悬空。
    /// 全部窗件按材质合到 3 个 MultiMesh（glass/frame/sill），避免 47 樘 × 7 件
    /// 拆成 329 个 draw call；命名 Vis_Win* 前缀，BuiltCount 不计装饰件。
    /// </summary>
    private void BuildFacadeWindows(Node3D parent)
    {
        var group = new Node3D { Name = "Vis_FacadeWindows" };
        parent.AddChild(group);

        // M7BC：窗玻璃从「纯色深蓝平板」换成程序化天光渐变（上沿偏亮、下沿落暗），
        // 正面平光下每樘窗自带一条竖向明暗，不再读成贴在墙上的色块。
        Material glass = BuildWindowGlass();
        StandardMaterial3D frame = GeometryKit.Solid("Vis_WindowFrame",
            new Color(0.86f, 0.85f, 0.80f));
        // 参考图窗框在逆光立面里仍是清楚的浅灰白；仅靠环境光会掉成深灰。
        // 给极低自发光抬一档，夜里也不会变成灯条。
        frame.EmissionEnabled = true;
        frame.Emission = new Color(0.50f, 0.49f, 0.45f);
        frame.EmissionEnergyMultiplier = 0.22f;
        StandardMaterial3D sill = GeometryKit.Solid("Vis_WindowSill",
            new Color(0.84f, 0.82f, 0.76f));
        sill.EmissionEnabled = true;
        sill.Emission = new Color(0.46f, 0.44f, 0.40f);
        sill.EmissionEnergyMultiplier = 0.18f;

        var glassParts = new List<(Vector3 Pos, Basis Basis)>();
        var frameParts = new List<(Vector3 Pos, Basis Basis)>();
        var sillParts = new List<(Vector3 Pos, Basis Basis)>();

        static void AddPart(List<(Vector3 Pos, Basis Basis)> into, Vector3 center,
            float yaw, Vector3 offset, Vector3 size)
        {
            Basis rot = Basis.FromEuler(new Vector3(0f, Mathf.DegToRad(yaw), 0f));
            // 局部尺寸 → 旋转：basis 列 = 旋转后的三个轴 × 对应尺寸。
            var basis = new Basis(rot.X * size.X, rot.Y * size.Y, rot.Z * size.Z);
            into.Add((center + rot * offset, basis));
        }

        void Window(Vector3 center, float yaw, float w, float h)
        {
            AddPart(glassParts, center, yaw, new Vector3(0, 0, 0.010f),
                new Vector3(w - 0.10f, h - 0.10f, 0.018f));
            AddPart(frameParts, center, yaw, new Vector3(0, h / 2f, 0.010f),
                new Vector3(w, 0.12f, 0.04f));
            AddPart(frameParts, center, yaw, new Vector3(0, -h / 2f, 0.010f),
                new Vector3(w, 0.12f, 0.04f));
            AddPart(frameParts, center, yaw, new Vector3(-w / 2f, 0, 0.010f),
                new Vector3(0.12f, h, 0.04f));
            AddPart(frameParts, center, yaw, new Vector3(w / 2f, 0, 0.010f),
                new Vector3(0.12f, h, 0.04f));
            AddPart(frameParts, center, yaw, new Vector3(0, 0, 0.010f),
                new Vector3(0.08f, h - 0.08f, 0.035f));
            // 横向中梃：参考图窗格是 2×2（上亮下暗），不是一整块蓝玻璃。
            AddPart(frameParts, center, yaw, new Vector3(0, 0, 0.010f),
                new Vector3(w - 0.08f, 0.07f, 0.035f));
            AddPart(sillParts, center, yaw, new Vector3(0, -h / 2f - 0.06f, 0.06f),
                new Vector3(w + 0.20f, 0.06f, 0.16f));
        }

        // 教学楼（24×16.2×12）：五层，南面 6 开间 × 5 层（避开 x=-14 门洞）+ 东西山墙各 4 × 5。
        // 参考图的窗阵是“密格”，不是每层四扇孤窗：每层 6 扇、窗宽 1.9m，间距 2.6m。
        // M7X：教学楼视觉簇 X/Y 放大 1.25×；窗心/窗宽/窗高按同一变换放大，
        // 侧墙窗宽沿 Z 不放大，避免窗洞随 X 缩放后穿出 12m 进深。
        Vector3 TeachP(Vector3 p) => new(TeachWorldX(p.X), TeachWorldY(p.Y), p.Z);
        void WindowTeachSouth(Vector3 c, float w, float h)
            => Window(TeachP(c), 0f, w * TeachingScale, h * TeachingScale);
        void WindowTeachSide(Vector3 c, float yaw, float w, float h)
            => Window(TeachP(c), yaw, w, h * TeachingScale);

        float[] teachFloors = { 2.4f, 5.5f, 8.6f, 11.7f, 14.8f };
        // M6X：中间三开间原来为了门洞整段留空，远看像一块没有窗的米色补丁。
        // 门洞只在 x=-14 的一层保留，二至五层补满窗；两侧 -16.8/-11.4 一层也补。
        // M7BH：9 个开间按「列优先」一次铺完（原先是 6 开间 + 3 开间两段），
        // 同时把 WindowLightRules 抽亮的格子记进 teachLit——列号/行号就是抽亮的输入，
        // 夜景亮玻璃直接落在这些窗格里（不再用两张悬空的固定覆盖片）。
        float[] teachSouthX = { -24.6f, -22f, -19.4f, -16.8f, -14f, -11.4f, -8.6f, -6f, -3.4f };
        var teachLit = new List<(float X, float Y)>();
        for (int col = 0; col < teachSouthX.Length; col++)
        {
            for (int row = 0; row < teachFloors.Length; row++)
            {
                float x = teachSouthX[col], y = teachFloors[row];
                if (Mathf.Abs(x + 14f) < 0.01f && Mathf.Abs(y - 2.4f) < 0.01f)
                    continue;
                WindowTeachSouth(new Vector3(x, y, -54.01f), 1.9f, 1.6f);
                if (Core.WindowLightRules.IsCellLit(TeachGlowSalt, row, col))
                    teachLit.Add((x, y));
            }
        }
        // M7AY：侧翼楼梯塔撤稿，三条竖窗一并不再生成（塔体已不在，窗会悬空）。
        foreach (float z in new[] { -65f, -62f, -59f, -56f })
        {
            foreach (float y in teachFloors)
            {
                WindowTeachSide(new Vector3(-1.99f, y, z), 90f, 1.9f, 1.6f);
                WindowTeachSide(new Vector3(-26.01f, y, z), -90f, 1.9f, 1.6f);
            }
        }

        // ── E1 夜景亮玻璃：主楼南立面（M7BH）──────────────────────────────────
        // 把 20% 抽亮真正接进窗阵：点到的格子嵌一块与玻璃同尺寸的发光面，压在中梃/框条
        // 之后（z=-53.990：玻璃面 -53.991 之前 1mm，窗框面 -53.980 之后），不悬空、不盖框。
        // 挂 TeachingScaleRoot：局部坐标即放大前的窗心，父级自带 1.25 缩放，
        // 且 WGlowT_0 必须是该根的直接子节点（P1f 的路径断言）。
        Material litGlass = WindowGlowLitMaterial();
        int litSeq = 0;
        foreach (var (lx, ly) in teachLit)
        {
            var pane = GeometryKit.Box($"WGlowT_{litSeq}", new Vector3(1.74f, 1.44f, 0.012f),
                new Vector3(lx, ly, -53.990f), litGlass);
            pane.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            _teachingScaleRoot.AddChild(pane);
            AttachWindowSpill(pane);
            litSeq++;
        }

        // 食堂（14×5×10）：南面 3 开间 × 1 层 + 东西山墙各 2。
        foreach (float x in new[] { 13f, 18f, 23f })
            Window(new Vector3(x, 2.7f, -40.01f), 0f, 1.8f, 1.3f);
        foreach (float z in new[] { -46f, -42f })
        {
            Window(new Vector3(25.01f, 2.7f, z), 90f, 1.8f, 1.3f);
            Window(new Vector3(10.99f, 2.7f, z), -90f, 1.8f, 1.3f);
        }

        // 宿舍楼（20×12×12）：南面 4 开间 × 2 层（避开 x=8 门洞）+ 东西山墙各 3 × 2；
        // 顶层两扇与既有 WGlowD_0/1（x=11/21）对齐。
        foreach (float x in new[] { 11f, 15f, 19f, 23f })
        {
            Window(new Vector3(x, 2.3f, -79.01f), 0f, 1.6f, 1.4f);
            Window(new Vector3(x, 6.4f, -79.01f), 0f, 1.6f, 1.4f);
        }
        foreach (float z in new[] { -88f, -85f, -82f })
        {
            Window(new Vector3(26.01f, 2.3f, z), 90f, 1.6f, 1.4f);
            Window(new Vector3(26.01f, 6.4f, z), 90f, 1.6f, 1.4f);
            Window(new Vector3(5.99f, 2.3f, z), -90f, 1.6f, 1.4f);
            Window(new Vector3(5.99f, 6.4f, z), -90f, 1.6f, 1.4f);
        }

        AddWindowBatch(group, "Vis_WinGlassBatch", glassParts, glass);
        AddWindowBatch(group, "Vis_WinFrameBatch", frameParts, frame);
        AddWindowBatch(group, "Vis_WinSillBatch", sillParts, sill, castShadow: false);

        // 黄昏亮窗（M7BJ）：原先 6 块手写坐标的覆盖片（1.24×1.16，比窗洞小一圈、位置也偏），
        // 17:50 会在窗格里露出一块偏小偏歪的米色矩形，18:00 又被 WGlow 的 25 块真亮窗替换，
        // 等于「换批」时跳一下。现在改成「WGlow 同一批窗格里的确定性子集」：
        // 同一坐标、同一尺寸、同一深度，18:00 由 WGlow 全套接手时位置严格重合——
        // 只多亮几间、亮度抬一档，读作「晚自习陆续开灯」，不再换批。
        // 名字仍是 DuskLitWindows（DayNightLighting 按名找、只切 Visible；不进 WGlow 计数）。
        var duskGroup = new Node3D { Name = "DuskLitWindows" };
        _teachingScaleRoot.AddChild(duskGroup);
        Material duskGlass = GlowUnshaded("DuskWindowGlow", new Color("ffdfae"), 0.45f);
        for (int i = 0; i < teachLit.Count; i += 3)
        {
            var (lx, ly) = teachLit[i];
            // 逐块 MeshInstance3D（不用 MultiMesh）：与 WGlow 同一套几何/深度，
            // 父级 TeachingScaleRoot 归一，18:00 后两组位置严格重合。
            var pane = GeometryKit.Box($"DuskPane_{i}", new Vector3(1.74f, 1.44f, 0.012f),
                new Vector3(lx, ly, -53.990f), duskGlass);
            pane.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            duskGroup.AddChild(pane);
        }
    }

    /// <summary>
    /// M7BI/M7BJ：窗光发光面统一走 Unshaded——「亮着灯的窗」是光源，不是受光面。
    /// 受光的 StandardMaterial3D 一旦被近处点光（Spill）照到，窗面正中就会浮出一颗
    /// 随灯距变化的亮核（像灯罩里的灯泡）；Unshaded 只吃 albedo+emission，亮度恒定，
    /// 墙面那圈暖光仍由 AttachWindowSpill 的点光负责。
    /// </summary>
    private static Material GlowUnshaded(string name, Color color, float energy)
    {
        Material lit = GeometryKit.Glow(name, color, energy);
        if (lit is StandardMaterial3D std)
            std.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
        return lit;
    }

    private static Material WindowGlowLitMaterial()
        => GlowUnshaded("WindowGlowLit", new Color("ffdca8"), 1.15f);

    /// <summary>
    /// M7BI 夜景光溢出：给一块亮玻璃挂一盏低能量暖色 OmniLight3D。
    /// 灯是亮玻璃节点的子节点——昼夜开关继续走 MeshInstance3D.Visible 的继承可见性，
    /// `DayNightLighting` 只收 MeshInstance3D 的既有口径不用改，灯随窗一起亮/灭。
    /// 参数口径（实拍 A/B 见 M7BI 报告）：
    /// - Range 2.4m < 窗心离地高度（一层 3.0m）：再大点光会穿过无阴影墙体，
    ///   在地面刷出一圈与墙无关的亮斑；
    /// - energy：只把窗四周墙面染暖，不把窗框/玻璃打成白线（A/B 定档见报告）；
    /// - 不投影：23 盏带阴影的点光在 Forward+ 下没有必要，也会让窗框自己投出黑边。
    /// </summary>
    private static void AttachWindowSpill(MeshInstance3D pane, float energy = 0.55f)
    {
        pane.AddChild(new OmniLight3D
        {
            Name = "Spill",
            // 灯压在玻璃面前 0.26m（局部 z 不被 TeachingScaleRoot 的 Z=1 缩放），
            // 离墙太近会把窗框/玻璃打出一颗高光核，太远则墙面只剩一团散光。
            Position = new Vector3(0f, -0.18f, 0.26f),
            LightColor = new Color(1f, 0.78f, 0.52f),
            LightEnergy = energy,
            OmniRange = 2.4f,
            OmniAttenuation = 1.4f,
            ShadowEnabled = false,
            // 高光清零：窗玻璃是发光面不是受光面，留 specular 会在十字中梃上打出一颗白点。
            LightSpecular = 0f,
        });
    }

    private static Material BuildWindowGlass() => GeometryKit.WindowGlass();

    private static void AddWindowBatch(Node3D parent, string name,
        List<(Vector3 Pos, Basis Basis)> parts, Material mat, bool castShadow = true)
    {
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = new BoxMesh { Size = Vector3.One },
            InstanceCount = parts.Count,
            // 校园包络；不做逐实例 AABB，避免进场/转身时整批被裁掉。
            // M7X 教学楼 Y 放大后窗顶到 19.5m，包络高度同步放到 24m。
            CustomAabb = new Aabb(new Vector3(-60f, 0f, -135f), new Vector3(120f, 24f, 170f)),
        };
        for (int i = 0; i < parts.Count; i++)
            mm.SetInstanceTransform(i, new Transform3D(parts[i].Basis, parts[i].Pos));

        parent.AddChild(new MultiMeshInstance3D
        {
            Name = name,
            Multimesh = mm,
            MaterialOverride = mat,
            // M7BC：窗台是 0.16m 外挑的薄板，正午顶光会在下一层窗顶投出一片「黑叶子」，
            // 111 樘整齐重复像墙面污渍；只保留受光，不投影（窗框/玻璃仍投影）。
            CastShadow = castShadow
                ? GeometryInstance3D.ShadowCastingSetting.On
                : GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    /// <summary>
    /// P9-C3 立面设备（零资产）：三栋楼东西山墙各挂一台空调外机（机身+风扇+支架），
    /// 再加两处消防栓。全部纯视觉、无碰撞；命名 Vis_AC_/Vis_Hydrant_，
    /// 不进入既有立面细件计数。
    /// </summary>
    private void BuildFacadeEquipment(Node3D parent)
    {
        var group = new Node3D { Name = "Vis_FacadeEquipment" };
        parent.AddChild(group);

        StandardMaterial3D body = GeometryKit.Solid("Vis_AcBody",
            new Color(0.70f, 0.71f, 0.70f));
        StandardMaterial3D grille = GeometryKit.Solid("Vis_AcGrille",
            new Color(0.16f, 0.17f, 0.18f));
        StandardMaterial3D bracket = GeometryKit.Solid("Vis_AcBracket",
            new Color(0.28f, 0.29f, 0.30f));

        void Ac(string tag, Vector3 wallPoint, float yaw)
        {
            var root = new Node3D
            {
                Name = $"Vis_AC_{tag}",
                Position = wallPoint,
                RotationDegrees = new Vector3(0f, yaw, 0f),
            };
            group.AddChild(root);
            root.AddChild(GeometryKit.Box("Body", new Vector3(0.85f, 0.62f, 0.34f),
                Vector3.Zero, body));
            var fan = GeometryKit.Cylinder("Fan", 0.02f, 0.44f,
                new Vector3(0f, 0f, 0.18f), grille);
            fan.RotationDegrees = new Vector3(90f, 0f, 0f);
            root.AddChild(fan);
            root.AddChild(GeometryKit.Box("Bracket", new Vector3(0.92f, 0.06f, 0.52f),
                new Vector3(0f, -0.36f, 0.06f), bracket));
        }

        // M7X：教学楼 X 放大 1.25× 后，东西山墙从 x=-2/-26 推到 x=+1/-29；
        // 空调外机跟着墙面外移，Y 抬到新层高。
        Ac("T_E", new Vector3(1.20f, 4.90f, -61.5f), 90f);
        Ac("T_W", new Vector3(-29.20f, 4.90f, -58.5f), -90f);
        Ac("C_E", new Vector3(25.20f, 4.00f, -44.0f), 90f);
        Ac("C_W", new Vector3(10.80f, 4.00f, -44.0f), -90f);
        Ac("D_E", new Vector3(26.20f, 4.60f, -86.5f), 90f);
        Ac("D_W", new Vector3(5.80f, 4.60f, -86.5f), -90f);

        StandardMaterial3D hydrant = GeometryKit.Solid("Vis_HydrantBody",
            new Color(0.58f, 0.11f, 0.08f));
        StandardMaterial3D hydrantCap = GeometryKit.Solid("Vis_HydrantCap",
            new Color(0.72f, 0.70f, 0.64f));
        void FireHydrant(string tag, Vector3 pos)
        {
            var root = new Node3D { Name = $"Vis_Hydrant_{tag}", Position = pos };
            group.AddChild(root);
            root.AddChild(GeometryKit.Cylinder("Body", 0.62f, 0.24f,
                new Vector3(0f, 0.31f, 0f), hydrant));
            root.AddChild(GeometryKit.Cylinder("Cap", 0.10f, 0.30f,
                new Vector3(0f, 0.65f, 0f), hydrantCap));
        }

        FireHydrant("00", new Vector3(7.6f, 0f, -6f));
        FireHydrant("01", new Vector3(-6.4f, 0f, -70f));
    }

    /// <summary>
    /// M2b（参考图对齐）：5 层主教学楼地标（Blender 出 GLB，64×14×18m，双面 14×5 窗、
    /// 楼层线脚/壁柱/钟楼表盘）。纯视觉背景件、零碰撞，放在既有教学楼之后 (z=-108)，
    /// 只替换远景天际线；所有 Mesh 覆盖为 GeometryKit 共享材质，AUD-541 不破。
    /// </summary>
    private void BuildMainBlock(Node3D parent)
    {
        var packed = GD.Load<PackedScene>("res://assets/art/mainblock_campus.glb");
        if (packed == null)
        {
            GD.PushWarning("M2b mainblock glb 未导入，跳过背景主楼");
            return;
        }

        var inst = packed.Instantiate<Node3D>();
        inst.Name = "MainBlockP26";
        inst.Position = new Vector3(-14f, 0f, -124f);
        // 远景地标：横 1.1×、纵深 1.2×（纵向不拉伸，窗格保持正确比例）
        inst.Scale = new Vector3(1.1f, 1.0f, 1.2f);
        parent.AddChild(inst);

        Material wall = GeometryKit.GateTextured("MainBlockWall",
            "res://assets/art/gate/granite_albedo.png",
            "res://assets/art/gate/granite_rough.png",
            "res://assets/art/gate/granite_normal.png", 1.8f, 0f, 0.80f,
            new Color(0.98f, 0.945f, 0.87f));
        Material trim = GeometryKit.Solid("MainBlockTrim", new Color(0.72f, 0.70f, 0.65f));
        Material glass = GeometryKit.Solid("MainBlockGlass", new Color(0.10f, 0.13f, 0.15f));
        Material dial = GeometryKit.Solid("MainBlockDial", new Color(0.93f, 0.92f, 0.88f));
        Material ink = GeometryKit.Solid("MainBlockInk", new Color(0.09f, 0.09f, 0.09f));

        foreach (var node in inst.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (node is not MeshInstance3D mi)
            {
                continue;
            }
            string n = mi.Name.ToString();
            if (n.Contains("Glass") || n.Contains("Door_"))
                mi.MaterialOverride = glass;
            else if (n.Contains("Dial") || n.Contains("Face"))
                mi.MaterialOverride = dial;
            else if (n.Contains("Ink") || n.Contains("Hand"))
                mi.MaterialOverride = ink;
            else if (n.Contains("Wall") || n.Contains("Parapet") || n.Contains("Tower"))
                mi.MaterialOverride = wall;
            else
                mi.MaterialOverride = trim;
        }
    }

    /// <summary>
    /// M2（参考图对齐）：教学楼南立面"密度件"——楼层线脚、竖向壁柱、成排空调外机、
    /// 入口雨棚、屋顶钟楼与表盘。全部 Vis_ 纯视觉、共享材质、零碰撞，
    /// 不动楼体尺寸/门洞/语义区，避免推翻既有审计与全链路。
    /// </summary>
    private void BuildTeachingFacadeProps(Node3D parent)
    {
        var group = new Node3D { Name = "Vis_TeachFacade" };
        parent.AddChild(group);

        StandardMaterial3D band = GeometryKit.Solid("Vis_TeachBand",
            new Color(0.84f, 0.81f, 0.73f));
        StandardMaterial3D pilaster = GeometryKit.Solid("Vis_TeachPilaster",
            new Color(0.395f, 0.375f, 0.345f));
        StandardMaterial3D acGrille = GeometryKit.Solid("Vis_AcGrille",
            new Color(0.16f, 0.17f, 0.18f));
        StandardMaterial3D acBracket = GeometryKit.Solid("Vis_AcBracket",
            new Color(0.28f, 0.29f, 0.30f));
        StandardMaterial3D concrete = GeometryKit.Solid("Vis_TeachConcrete",
            new Color(0.62f, 0.60f, 0.565f));
        StandardMaterial3D dial = GeometryKit.Solid("Vis_ClockDial",
            new Color(0.90f, 0.89f, 0.84f));
        dial.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
        StandardMaterial3D clockStone = GeometryKit.Solid("Vis_ClockStone",
            new Color(0.50f, 0.47f, 0.42f));
        StandardMaterial3D hand = GeometryKit.Solid("Vis_ClockHand",
            new Color(0.12f, 0.115f, 0.105f));

        // 四道楼层线脚（3.72 / 6.82 / 9.92 / 13.02m），通长 23.6m（五层）
        foreach (float y in new[] { 3.72f, 6.82f, 9.92f, 13.02f })
        {
            group.AddChild(GeometryKit.Box("Vis_TeachBand", new Vector3(23.6f, 0.16f, 0.14f),
                new Vector3(-14f, y, -53.92f), band));
        }

        // M7BC：檐口压顶——原来屋顶是一刀切的盒体边，天际线没有任何厚度。
        // 24.4×0.34×0.50 压顶外挑（前 0.30 / 左右各 0.25），下面压一条 3cm 暗线当投影，
        // 侧翼本来就有同款 parapet（0.36×0.34×0.46），主楼补上后两头读作同一栋楼。
        StandardMaterial3D parapet = GeometryKit.Solid("Vis_TeachParapet",
            new Color(0.80f, 0.78f, 0.72f));
        StandardMaterial3D parapetShadow = GeometryKit.Solid("Vis_TeachParapetShadow",
            new Color(0.30f, 0.29f, 0.275f));
        group.AddChild(GeometryKit.Box("Vis_TeachParapetCap", new Vector3(24.4f, 0.34f, 0.50f),
            new Vector3(-14f, 16.37f, -53.95f), parapet));
        group.AddChild(GeometryKit.Box("Vis_TeachParapetLine", new Vector3(24.4f, 0.035f, 0.50f),
            new Vector3(-14f, 16.185f, -53.95f), parapetShadow));

        // 六道竖向壁柱（避开窗洞与门洞，五层通高）；参考图靠这些竖条
        // 把整面墙切开，不然就是一张贴了窗的纸。M7AA 从中性砖红改浅灰褐。
        foreach (float x in new[] { -23.6f, -18.2f, -15.4f, -12.7f, -9.8f, -4.4f })
        {
            group.AddChild(GeometryKit.Box("Vis_TeachPilaster", new Vector3(0.42f, 15.7f, 0.22f),
                new Vector3(x, 8.0f, -53.88f), pilaster));
        }

        // M7AY：参考图的立面靠「砖砌基座」建立层次——通长砖红两段（门洞留缺口）。
        // 侧翼外凸楼梯塔试过一版（2.8×12.6×0.9 带三条竖窗）：正午顶光下既没有侧面投影，
        // 颜色又和墙面接近，实机读成一块贴在立面上的浅色板（与 M7W 的「电梯井」同病），
        // 故撤回塔体，只保留基座与雨棚前檐这两项有明确收益的改动。
        StandardMaterial3D brickBase = GeometryKit.Solid("Vis_TeachBrickBase",
            new Color(0.405f, 0.235f, 0.185f));
        foreach (float bx in new[] { -20.5f, -7.5f })
        {
            group.AddChild(GeometryKit.Box("Vis_TeachBrickPlinth", new Vector3(11.0f, 1.15f, 0.30f),
                new Vector3(bx, 0.575f, -53.85f), brickBase));
        }
        // 门廊雨棚加一道前檐边梁：原来 0.18 薄板在黄昏逆光里几乎没有厚度
        group.AddChild(GeometryKit.Box("Vis_TeachCanopyEdge", new Vector3(8.6f, 0.30f, 0.16f),
            new Vector3(-14f, 2.80f, -51.92f), concrete));

        // M7BT：砖砌中央体量（只做分层，不加轮廓）。
        // M7W 的 6.9×17.3 中央开间被读成「空白电梯井」、M7AY 的外凸楼梯塔在正午顶光下
        // 没有侧面投影又读成「贴在立面上的板」——两次判废都说明：加体量在这个光照前提下不成立。
        // 这版改成把中央三开间「读成一段砖体」：中央四道壁柱换砖加厚（0.42→0.60，外凸 8cm）、
        // 四道楼层线脚在中央 8.9m 内换砖并外凸 4cm、女儿墙压顶中央一段换砖。
        // 墙面/窗洞/门洞/碰撞一律不动，所以审计口径与 P1a 断言不受影响。
        //
        // M7BU：M7BT 的砖体在黄昏被暖光拉平（色相差只剩一半，见 p22-m7bt-dusk-facade.png）。
        // 对照参考图（ref-c2-building.png）发现方向做反了：参考里的中央钟塔是**比两翼亮的
        // 米白体量**，不是更暗的砖。黄昏压掉的是色相，压不掉明度差——所以改回明度对比：
        // 同一组壁柱/窗间墙从砖红换成浅石（0.885 对两翼墙 0.560），同时把窗间墙从 1.06
        // 加高到 1.46、底部补一条基带，让中央 8.9m 内的灰墙只剩窗洞本身（壁柱 0.60 正好
        // 盖满 2.6−1.9=0.7m 的窗间缝）。仍不加体量、不动碰撞。
        StandardMaterial3D towerStone = GeometryKit.Solid("Vis_TeachTowerStone",
            new Color(0.885f, 0.868f, 0.822f));
        foreach (float x in new[] { -18.2f, -15.4f, -12.7f, -9.8f })
        {
            // 中间两道正好穿进钟龛（x −15.95..−12.05、y 11.80..15.50）：
            // 在龛的高度断开，让石灰龛板留在前面，不然后加的浅石会把钟盘底座整块压掉。
            bool clockBay = Mathf.Abs(x + 15.4f) < 0.01f || Mathf.Abs(x + 12.7f) < 0.01f;
            if (clockBay)
            {
                group.AddChild(GeometryKit.Box("Vis_TeachTowerPilaster", new Vector3(0.60f, 11.65f, 0.30f),
                    new Vector3(x, 5.975f, -53.84f), towerStone));
                group.AddChild(GeometryKit.Box("Vis_TeachTowerPilaster", new Vector3(0.60f, 0.35f, 0.30f),
                    new Vector3(x, 15.675f, -53.84f), towerStone));
            }
            else
            {
                group.AddChild(GeometryKit.Box("Vis_TeachTowerPilaster", new Vector3(0.60f, 15.7f, 0.30f),
                    new Vector3(x, 8.0f, -53.84f), towerStone));
            }
        }
        // 窗间墙高度取「窗顶 3.4 / 下层窗底 4.5」的整段 1.5：M7BT 的 1.06 会在窗上下
        // 各留 0.22m 灰墙，近看是一圈没刷到的边；加满后中央区只剩 9 个窗洞是灰的。
        foreach (float y in new[] { 3.95f, 7.05f, 10.15f })
        {
            group.AddChild(GeometryKit.Box("Vis_TeachTowerSpandrel", new Vector3(8.9f, 1.46f, 0.20f),
                new Vector3(-14f, y, -53.86f), towerStone));
        }
        // 13.25 那道被钟龛截断：分左右两段，绕开 x −15.95..−12.05
        foreach (float sx in new[] { -17.165f, -10.835f })
        {
            group.AddChild(GeometryKit.Box("Vis_TeachTowerSpandrel", new Vector3(2.37f, 1.46f, 0.20f),
                new Vector3(sx, 13.25f, -53.86f), towerStone));
        }
        // 基带：砖基座顶 1.15 → 一层窗底 1.6 之间那条灰墙，不加就是浅石带下的一截「断脚」
        group.AddChild(GeometryKit.Box("Vis_TeachTowerSpandrel", new Vector3(8.9f, 0.50f, 0.20f),
            new Vector3(-14f, 1.38f, -53.86f), towerStone));
        // 顶带：一层层高 14.8+0.8=15.6 到女儿墙 16.2，M7BT 的 0.42 只盖到 15.76
        group.AddChild(GeometryKit.Box("Vis_TeachTowerSpandrel", new Vector3(8.9f, 0.62f, 0.20f),
            new Vector3(-14f, 15.90f, -53.86f), towerStone));
        group.AddChild(GeometryKit.Box("Vis_TeachTowerParapet", new Vector3(8.9f, 0.36f, 0.54f),
            new Vector3(-14f, 16.37f, -53.93f), towerStone));

        // 南立面空调外机 16 台（二至五层窗下各 4 台）
        // M7BC：原来 y 取 2.02/5.12/8.22/11.32——窗心 2.4/5.5/8.6/11.7 + 窗高 1.6×1.25=2.0，
        // 窗底就在窗心下 1.0，这批外机其实整台骑在窗玻璃上（放大后读成「白眼」）。
        // 现在挂到每层窗台下方：窗心 − 1.39（窗底 1.0 + 窗台 0.09 + 机身半高 0.30）。
        // 机身深度从 0.34 收到 0.22：抬头看时底面是一条 0.22m 的暗带，
        // 0.34m 时会在下一层窗顶上映出一条 0.8×0.2m 的「黑眉毛」，16 台重复像墙上的污渍。
        StandardMaterial3D acBody = GeometryKit.Solid("Vis_AcBody",
            new Color(0.600f, 0.610f, 0.600f));
        acBody.EmissionEnabled = true;
        // M7BD 判废（M7BI 更正）：当时用 --p22-hideac「隐掉全部外机」暗斑仍在，据此排除了外机。
        // 但 GeometryKit 原语不带节点名（树里是 @MeshInstance3D@NN），那次的按名隐藏其实一个也没关，
        // 「已排除」不成立。M7BI 用逐件隐藏抓到真凶：外机排水管的 height/diameter 写反，
        // 变成 Φ1.1 的横圆盘（见下），盘底不受光就是那块暗斑。自发光 0.05→0.16 无变化也与此吻合
        // ——暗斑是盘底自身的受光结果，不是外机机身的投影。
        acBody.Emission = new Color(0.30f, 0.31f, 0.30f);
        acBody.EmissionEnergyMultiplier = 0.05f;
        StandardMaterial3D acShadow = GeometryKit.Solid("Vis_AcShadowPlate",
            new Color(0.245f, 0.250f, 0.245f));
        StandardMaterial3D acPipe = GeometryKit.Solid("Vis_AcDrainPipe",
            new Color(0.400f, 0.405f, 0.395f));

        static void NoShadow(MeshInstance3D mi)
            => mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;

        foreach (float x in new[] { -22f, -19f, -9f, -6f })
        {
            foreach (float y in new[] { 4.11f, 7.21f, 10.31f, 13.41f })
            {
                var body = GeometryKit.Box("Vis_TeachAC", new Vector3(0.85f, 0.60f, 0.22f),
                    new Vector3(x, y, -53.74f), acBody);
                NoShadow(body);
                group.AddChild(body);
                // 判废：风扇盘（Φ0.88 圆柱）投出的椭圆和「黑眉毛」叠在一起，整排像长斑，已撤。
                // 判废：0.92m 通长托板从下往上看是一整条黑板，改成两根 0.10m 悬臂。
                foreach (float armOffset in new[] { -0.30f, 0.30f })
                {
                    var arm = GeometryKit.Box("Vis_TeachACArm", new Vector3(0.10f, 0.05f, 0.30f),
                        new Vector3(x + armOffset, y - 0.31f, -53.76f), acBracket);
                    NoShadow(arm);
                    group.AddChild(arm);
                }
                // M7BI：这行的 height/diameter 原来写反了（Cylinder(名, 0.02f, 1.10f)），
                // 于是每台外机下方挂的是一块 Φ1.1×2cm 的「横圆盘」而不是排水管：盘底朝下
                // 永远不受光，从地面往上看就是窗顶那块 0.9×0.3m 的暗斑（M7BD 记的「黑眉毛」），
                // 16 台 × 4 层整齐重复，正是「墙上污渍」的由来。
                // 修正口径：不补 1.1m 通长竖管（会从窗框正中穿过去，读成玻璃上的裂纹），
                // 只留 0.36m 短排水嘴——上端接外机底（-0.30）、下端停在窗顶（-0.66）之上。
                // 旁注：GeometryKit 原语不写节点名（树里是 @MeshInstance3D@NN），所以
                // --p22-hideac 按名字隐藏从未真正生效——M7BD「已排除空调外机」的结论作废。
                var pipe = GeometryKit.Cylinder("Vis_TeachACDrain", 0.36f, 0.02f,
                    new Vector3(x + 0.30f, y - 0.48f, -53.80f), acPipe);
                NoShadow(pipe);
                group.AddChild(pipe);
            }
        }

        // 入口雨棚（门洞上沿 2.4 + 0.25）——M6Y 加宽成门廊，两柱落地，教学楼不再是一块平板
        // M7BC：顶板从 0.18 加到 0.30（原来正面看只有一条白线），底面压一条 3cm 暗色檐底，
        // 门廊才有「板厚 + 板下阴影」。
        group.AddChild(GeometryKit.Box("Vis_TeachCanopy", new Vector3(8.4f, 0.30f, 2.1f),
            new Vector3(-14f, 2.92f, -52.95f), concrete));
        group.AddChild(GeometryKit.Box("Vis_TeachCanopySoffit", new Vector3(8.36f, 0.03f, 2.06f),
            new Vector3(-14f, 2.755f, -52.95f), acShadow));
        foreach (float x in new[] { -17.5f, -10.5f })
        {
            group.AddChild(GeometryKit.Box("Vis_TeachPorticoColumn", new Vector3(0.34f, 2.78f, 0.34f),
                new Vector3(x, 1.39f, -52.95f), concrete));
            group.AddChild(GeometryKit.Box("Vis_TeachPorticoBase", new Vector3(0.54f, 0.22f, 0.54f),
                new Vector3(x, 0.11f, -52.95f), band));
        }
        // 三级入口台阶：每级 8.4m 宽、0.18m 高，向校内收进 0.35m。
        for (int step = 0; step < 3; step++)
        {
            group.AddChild(GeometryKit.Box("Vis_TeachEntranceStep",
                new Vector3(8.4f, 0.18f, 1.1f + step * 0.35f),
                new Vector3(-14f, 0.09f + step * 0.18f, -52.45f + step * 0.18f), band));
        }

        // 参考图钟面所在的中央体量是凸出的浅灰竖体，但它与主立面同材质、
        // 有连续窗带，不能做成一整块空白板。这里改为只给钟面做浅凸的
        // 竖向钟龛（3.9m 宽），保留窗阵节奏，避免再次读成电梯井。
        StandardMaterial3D clockReveal = GeometryKit.Solid("Vis_TeachClockReveal",
            new Color(0.70f, 0.68f, 0.64f));
        group.AddChild(GeometryKit.Box("Vis_TeachClockPanel", new Vector3(3.90f, 3.70f, 0.16f),
            new Vector3(-14f, 13.65f, -53.96f), clockReveal));
        group.AddChild(GeometryKit.Box("Vis_TeachClockPlate", new Vector3(3.10f, 2.95f, 0.10f),
            new Vector3(-14f, 13.65f, -53.86f), clockStone));
        // 深色底盘让白表盘在立面上读得出来（钟面朝校内 +Z）
        var back = GeometryKit.Cylinder("Vis_TeachClockBack", 0.06f, 2.15f,
            new Vector3(-14f, 13.65f, -53.80f), hand);
        back.RotationDegrees = new Vector3(90f, 0f, 0f);
        group.AddChild(back);
        var face = GeometryKit.Cylinder("Vis_TeachClockFace", 0.06f, 1.95f,
            new Vector3(-14f, 13.65f, -53.73f), dial);
        face.RotationDegrees = new Vector3(90f, 0f, 0f);
        group.AddChild(face);
        // 时针/分针（10:10 姿态）
        var hour = GeometryKit.Box("Vis_ClockHour", new Vector3(0.08f, 0.60f, 0.03f),
            new Vector3(-14f, 13.82f, -53.68f), hand);
        hour.RotationDegrees = new Vector3(0f, 0f, -28f);
        group.AddChild(hour);
        var minute = GeometryKit.Box("Vis_ClockMinute", new Vector3(0.06f, 0.86f, 0.03f),
            new Vector3(-13.92f, 13.72f, -53.68f), hand);
        minute.RotationDegrees = new Vector3(0f, 0f, 62f);
        group.AddChild(minute);

        // 参考图楼顶有一根细天线；它只在天空剪影上占几像素，但能把盒体轮廓破掉。
        group.AddChild(GeometryKit.Box("Vis_TeachAntenna", new Vector3(0.07f, 3.6f, 0.07f),
            new Vector3(-14f, 22.0f, -54.0f), hand));
        group.AddChild(GeometryKit.Box("Vis_TeachAntennaArm", new Vector3(1.30f, 0.05f, 0.05f),
            new Vector3(-14f, 22.6f, -54.0f), hand));
        group.AddChild(GeometryKit.Box("Vis_TeachAntennaTip", new Vector3(0.10f, 0.10f, 0.10f),
            new Vector3(-14f, 23.8f, -54.0f), hand));

        foreach (var clockPart in group.FindChildren("Vis_TeachClock*", "MeshInstance3D", true, false))
            if (clockPart is MeshInstance3D towerMesh)
                towerMesh.Layers = 32;
        foreach (var clockPart in group.FindChildren("Vis_Clock*", "MeshInstance3D", true, false))
            if (clockPart is MeshInstance3D clockMesh)
                clockMesh.Layers = 32;

        // 参考图不是一栋 30m 独立盒子，而是中央五层主楼 + 两侧四层长翼。
        // 补两段纯视觉侧翼：左翼与主楼同一立面衔接；右翼隔着主路，
        // 退到食堂后方，避免压到 x±3 的主路。均不挂碰撞、不改 BuiltCount 语义。
        // M7BC：侧翼原本是「深灰纯色板 + 近黑板窗」，跟主楼不是一个建筑。
        // 墙换主楼同款程序化外墙（浅灰 + 颗粒/潮渍/雨痕），窗共用天光渐变玻璃。
        Material wingWall = GeometryKit.BuildingWall("BuildingWing",
            new Color(0.560f, 0.590f, 0.600f), 1.4f);
        StandardMaterial3D wingBand = GeometryKit.Solid("Vis_WingBand",
            new Color(0.80f, 0.78f, 0.72f));
        StandardMaterial3D wingFrame = GeometryKit.Solid("Vis_WingFrame",
            new Color(0.82f, 0.81f, 0.77f));
        wingFrame.EmissionEnabled = true;
        wingFrame.Emission = new Color(0.46f, 0.45f, 0.41f);
        wingFrame.EmissionEnergyMultiplier = 0.20f;
        Material wingGlass = BuildWindowGlass();
        StandardMaterial3D wingAc = GeometryKit.Solid("Vis_WingAc",
            new Color(0.66f, 0.67f, 0.66f));
        StandardMaterial3D wingSeam = GeometryKit.Solid("Vis_WingSeam",
            new Color(0.455f, 0.445f, 0.425f));
        // M7BW：两翼原来只有横带 + 竖缝 + 窗，参考图的立面是「窗下墙凹槽 + 端部壁柱」的
        // 水平节奏；补窗台条与窗下凹板，再给外端加一道壁柱把长翼收头。
        StandardMaterial3D wingSill = GeometryKit.Solid("Vis_WingSill",
            new Color(0.790f, 0.780f, 0.745f));
        StandardMaterial3D wingPier = GeometryKit.Solid("Vis_WingPier",
            new Color(0.700f, 0.706f, 0.696f));

        void WingWindow(float x, float y, float z)
        {
            // 整块浅色窗框板会在远处把窗读成奶白方块；改成四根细框条 +
            // 中间真正的深色玻璃，黄昏里才像参考图“暗窗+浅框”。
            float fw = 1.52f, fh = 1.62f, bar = 0.10f;
            group.AddChild(GeometryKit.Box("Vis_WingFrameV", new Vector3(bar, fh, 0.05f),
                new Vector3(x - fw * 0.5f + bar * 0.5f, y, z), wingFrame));
            group.AddChild(GeometryKit.Box("Vis_WingFrameV", new Vector3(bar, fh, 0.05f),
                new Vector3(x + fw * 0.5f - bar * 0.5f, y, z), wingFrame));
            group.AddChild(GeometryKit.Box("Vis_WingFrameH", new Vector3(fw, bar, 0.05f),
                new Vector3(x, y + fh * 0.5f - bar * 0.5f, z), wingFrame));
            group.AddChild(GeometryKit.Box("Vis_WingFrameH", new Vector3(fw, bar, 0.05f),
                new Vector3(x, y - fh * 0.5f + bar * 0.5f, z), wingFrame));
            group.AddChild(GeometryKit.Box("Vis_WingGlassPane", new Vector3(1.32f, 1.42f, 0.03f),
                new Vector3(x, y, z + 0.012f), wingGlass));
        }

        void Wing(string tag, Vector3 center, float width, float height, float frontZ,
            float[] windowY, float[] windowX, float[] bandY)
        {
            group.AddChild(GeometryKit.Box($"Vis_WingBody_{tag}",
                new Vector3(width, height, 12f), center, wingWall));
            group.AddChild(GeometryKit.Box($"Vis_WingParapet_{tag}",
                new Vector3(width + 0.36f, 0.34f, 0.46f),
                new Vector3(center.X, height + 0.15f, frontZ - 0.04f), wingBand));
            foreach (float by in bandY)
                group.AddChild(GeometryKit.Box($"Vis_WingBand_{tag}",
                    new Vector3(width, 0.16f, 0.18f),
                    new Vector3(center.X, by, frontZ + 0.03f), wingBand));
            // M7BW：原来只有每隔一个窗间放一根 0.07 暗缝，远看两翼是一片平墙；
            // 改成每个窗间一根 0.34 宽浅色壁柱（窗间净距 0.78，两侧各留 0.22），
            // 立面才有参考图那种「竖向分格」。柱身比墙浅一档，靠受光自己出边。
            for (int i = 1; i < windowX.Length; i++)
            {
                float sx = (windowX[i - 1] + windowX[i]) * 0.5f;
                group.AddChild(GeometryKit.Box($"Vis_WingPierMid_{tag}",
                    new Vector3(0.36f, height, 0.16f),
                    new Vector3(sx, center.Y, frontZ + 0.03f), wingPier));
            }
            foreach (float wy in windowY)
                foreach (float wx in windowX)
                    WingWindow(wx, wy, frontZ + 0.06f);
            // 窗台条 + 台下阴影缝：第一版做的是 0.42m 高的深灰凹板，30m 外读成每扇窗底下
            // 挂了一个灰盒子（像暖气罩），不是参考图的窗下墙；改成 0.09m 的暗缝，
            // 只负责把窗台「抬」起来，墙面仍是一整片。
            foreach (float wy in windowY)
                foreach (float wx in windowX)
                {
                    group.AddChild(GeometryKit.Box($"Vis_WingSill_{tag}",
                        new Vector3(1.66f, 0.07f, 0.16f),
                        new Vector3(wx, wy - 0.845f, frontZ + 0.10f), wingSill));
                    group.AddChild(GeometryKit.Box($"Vis_WingSillShadow_{tag}",
                        new Vector3(1.34f, 0.09f, 0.05f),
                        new Vector3(wx, wy - 0.925f, frontZ + 0.045f), wingSeam));
                }
            // 外端壁柱：长翼不能一刀切在空气里；0.60 宽只收在翼的外端，内端贴着主楼/连桥。
            float outerX = center.X < 0f ? center.X - width * 0.5f + 0.30f : center.X + width * 0.5f - 0.30f;
            group.AddChild(GeometryKit.Box($"Vis_WingPier_{tag}", new Vector3(0.60f, height, 0.24f),
                new Vector3(outerX, center.Y, frontZ + 0.04f), wingPier));
            for (int i = 0; i < windowX.Length; i += 2)
            {
                float ax = windowX[i];
                group.AddChild(GeometryKit.Box($"Vis_WingAc_{tag}",
                    new Vector3(0.78f, 0.52f, 0.30f),
                    new Vector3(ax, windowY[0] - 1.06f, frontZ + 0.12f), wingAc));
            }
        }

        // 左翼：local x -42..-26，贴主楼左缘；front z=-60.0（主立面后 6m）。
        float[] leftX = { -40.6f, -38.3f, -36.0f, -33.7f, -31.4f, -29.1f, -26.8f };
        float[] wingY = { 2.35f, 5.55f, 8.75f, 11.70f };
        Wing("L", new Vector3(-34f, 6.5f, -66f), 16f, 13f, -60f,
            wingY, leftX,
            new[] { 3.40f, 6.60f, 9.80f });

        // 左翼东侧山墙正对相机，只有正立面窗会读成一整块灰板。
        // 补 3 列 ×4 层侧窗与侧向线脚，让它像教学楼而不是挡墙。
        foreach (float by in new[] { 3.40f, 6.60f, 9.80f })
            group.AddChild(GeometryKit.Box("Vis_WingSideBand_L", new Vector3(0.20f, 0.16f, 12f),
                new Vector3(-25.96f, by, -66f), wingBand));
        foreach (float wy in wingY)
            foreach (float wz in new[] { -69.0f, -65.5f, -62.0f })
            {
                group.AddChild(GeometryKit.Box("Vis_WingSideFrame_L", new Vector3(0.05f, 1.62f, 1.52f),
                    new Vector3(-25.972f, wy, wz), wingFrame));
                group.AddChild(GeometryKit.Box("Vis_WingSideGlass_L", new Vector3(0.02f, 1.44f, 1.34f),
                    new Vector3(-25.938f, wy, wz), wingGlass));
            }

        // 右翼：local x -0.2..15.8，左缘贴主楼右缘（留 2.2m 沉降缝），
        // 避开 x±3 主路；front z=-54.4，食堂后方只露上半。
        // M7BV：原来退到 -58（比主楼立面深 4m），正面看就是「主楼旁边站了另一块板」，
        // 1.8m 的缝在 30m 外只有十几像素、连廊塞进去也看不见。这里只把这一栋往前挪 3.6m，
        // 与主楼立面差 0.4m（读作沉降缝而不是断层），x 不动——主路净距 0.75m 保持原样。
        float[] rightX = { +0.8f, +3.1f, +5.4f, +7.7f, +10.0f, +12.3f, +14.6f };
        Wing("R", new Vector3(7.8f, 6.5f, -60.4f), 16f, 13f, -54.4f,
            wingY, rightX,
            new[] { 3.40f, 6.60f, 9.80f });

        // M7BV：右翼 2F 连桥，补上两栋楼之间那道 1.8m（世界 2.25m）沉降缝。
        // M7BU 之后右翼已前移到 front z −54.4，缝只剩 0.4m 进深；连廊仍留 2.8m 进深，
        // 后 2.4m 埋进右翼墙里（不可见），前面 0.4m 露出，正好把缝读成「连着的过道」。
        // 楼板 2.94..3.20、玻璃带到 4.36、顶板 4.44..4.66（比 2F 窗台 4.75 低 9cm，
        // 不压右翼第一排窗），正面比主楼立面凸 0.10m。
        // 不挂碰撞：缺口本来就不可走（P1a 路径不经此处），加碰撞只会新增断言面。
        StandardMaterial3D linkDeck = GeometryKit.Solid("Vis_TeachLinkDeck",
            new Color(0.640f, 0.620f, 0.585f));
        group.AddChild(GeometryKit.Box("Vis_TeachLinkDeck", new Vector3(2.60f, 0.26f, 2.80f),
            new Vector3(-1.10f, 3.07f, -55.40f), linkDeck));
        // 板下阴影线：没有它，挑空的连廊底面会与远处地面混成一片浅灰
        group.AddChild(GeometryKit.Box("Vis_TeachLinkSoffit", new Vector3(2.56f, 0.05f, 2.76f),
            new Vector3(-1.10f, 2.925f, -55.40f), wingSeam));
        // 两侧墙板（夹住玻璃带，同时把缺口两边的缝收干净）
        foreach (float lx in new[] { -2.28f, 0.08f })
        {
            group.AddChild(GeometryKit.Box("Vis_TeachLinkJamb", new Vector3(0.16f, 1.26f, 2.70f),
                new Vector3(lx, 3.83f, -55.35f), linkDeck));
        }
        // 正面玻璃带 + 四边框 + 一根竖挺
        group.AddChild(GeometryKit.Box("Vis_TeachLinkGlass", new Vector3(2.24f, 1.06f, 0.03f),
            new Vector3(-1.10f, 3.83f, -53.905f), wingGlass));
        group.AddChild(GeometryKit.Box("Vis_TeachLinkFrameH", new Vector3(2.36f, 0.08f, 0.05f),
            new Vector3(-1.10f, 4.40f, -53.895f), wingFrame));
        group.AddChild(GeometryKit.Box("Vis_TeachLinkFrameH", new Vector3(2.36f, 0.08f, 0.05f),
            new Vector3(-1.10f, 3.26f, -53.895f), wingFrame));
        foreach (float lx in new[] { -2.20f, -1.10f, 0.00f })
        {
            group.AddChild(GeometryKit.Box("Vis_TeachLinkFrameV", new Vector3(0.08f, 1.06f, 0.05f),
                new Vector3(lx, 3.83f, -53.895f), wingFrame));
        }
        // 顶板 + 檐底暗线：读作「有过道顶」，不是一块悬空玻璃
        group.AddChild(GeometryKit.Box("Vis_TeachLinkRoof", new Vector3(2.90f, 0.22f, 3.00f),
            new Vector3(-1.10f, 4.55f, -55.40f), linkDeck));
        group.AddChild(GeometryKit.Box("Vis_TeachLinkRoofLine", new Vector3(2.90f, 0.035f, 3.00f),
            new Vector3(-1.10f, 4.425f, -55.40f), wingSeam));

        // ── E1 夜景亮玻璃：两翼（M7BH）──────────────────────────────────────────
        // 旧做法是 4 张固定覆盖片：夜间整栋教学楼只有 2 块偏移的发光矩形，20% 抽亮规则
        // 只落在覆盖片上、没落到窗阵（M7BD 记录的欠账）。这里把规则接进真实窗格：
        // 逐格问 WindowLightRules.IsCellLit(salt, row, col)，点到哪格就在那格窗里嵌一块
        // 与玻璃同尺寸的发光面（前于玻璃、框条仍在外侧压边），夜里读作「这间教室开着灯」。
        // 主楼那 14 格在 BuildFacadeWindows 里落（那边的窗是用 MultiMesh 批的）。
        Material litGlass = WindowGlowLitMaterial();
        int litSeq = 0;
        void WingLitPane(float x, float y, float frontZ, int salt, int row, int col)
        {
            if (!Core.WindowLightRules.IsCellLit(salt, row, col))
                return;
            var pane = new MeshInstance3D
            {
                Name = $"WGlowT_W{litSeq}",
                Mesh = new BoxMesh { Size = new Vector3(1.26f, 1.36f, 0.012f) },
                MaterialOverride = litGlass,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Position = new Vector3(x, y, frontZ + 0.092f),
            };
            group.AddChild(pane);
            AttachWindowSpill(pane);
            litSeq++;
        }

        for (int row = 0; row < wingY.Length; row++)
        {
            for (int col = 0; col < leftX.Length; col++)
            {
                WingLitPane(leftX[col], wingY[row], -60f, WingLeftGlowSalt, row, col);
                WingLitPane(rightX[col], wingY[row], -54.4f, WingRightGlowSalt, row, col);
            }
        }

        // M7CE：这一组是「一窗一节点」建出来的（574 个 draw call，占全帧 20%），件又全是纯色基元。
        // 按材质合批后每组只剩一个 MeshInstance；亮窗 pane（挂灯）与钟面（Layers 32）自动跳过。
        // 桌面 A/B 用环境变量 P22_NOBATCH=1 关掉（手机上读不到，永远合批）。
        if (System.Environment.GetEnvironmentVariable("P22_NOBATCH") != "1")
        {
            VisualMeshBatcher.Batch(group);
        }
    }

    private void Building(Node3D parent, string name, Vector3 size, Vector3 basePos, Material mat)
    {
        Vector3 center = basePos + new Vector3(0, size.Y / 2f, 0);
        parent.AddChild(GeometryKit.Box(name, size, center, mat));
        parent.AddChild(GeometryKit.StaticBox(name + "_Collider", size, center));

        // 屋顶薄板（源仓 CampusBuilder.cs:480-482：宽+1.6、厚 0.6、板顶=楼体顶+0.6，
        // 女儿墙立在板顶边缘内侧 0.12）。此前 here 误写成 size+(0.4,0.5,0.4) 的罩顶大盒，
        // 把立面/女儿墙整段包住；按源仓尺寸改回薄板，不动楼体与立面既有尺寸。
        Vector3 trimSize = new Vector3(size.X + 1.6f, 0.6f, size.Z + 1.6f);
        Vector3 trimPos = center + new Vector3(0, size.Y / 2f + 0.3f, 0);
        parent.AddChild(GeometryKit.Box(name + "_RoofTrim", trimSize, trimPos,
            GeometryKit.Solid("RoofTrim", new Color(0.54f, 0.50f, 0.45f))));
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
        Material mat, float hallDepth = 3.2f, float hallDoorCenterX = float.NaN,
        Vector2? hallUpperOpenX = null)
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
        // 宿舍 2F 批次（阶段 1）：hallDoorCenterX 给值时在隔墙上开 1.2×2.4 门洞，
        // 通向楼梯前室；不给值（教学楼）保持原单段隔墙，既有行为不变。
        if (float.IsNaN(hallDoorCenterX))
        {
            AddBoxTris(tris, normals,
                new Vector3(x0, y0, zFront - hallDepth - wall),
                new Vector3(x1, y1, zFront - hallDepth));
        }
        else
        {
            const float hallDoorHalf = 0.6f;   // 门洞 1.2 宽
            const float hallDoorHeight = 2.4f; // 源仓 DoorHeight
            float d0 = hallDoorCenterX - hallDoorHalf, d1 = hallDoorCenterX + hallDoorHalf;
            if (hallUpperOpenX is Vector2 upper)
            {
                // 宿舍 2F（阶段 3）：门厅隔墙是 1F 的过渡墙，源仓室内隔墙逐层建；
                // 2F 水房正建在门厅上方，隔墙在 2F 层必须给水房净空，否则门洞后立刻撞墙。
                // 1F 段（y0..3.0）逐面复刻原门洞构造，1F 门厅行为不变。
                float upperY = y0 + 3.0f; // 宿舍 2F 楼板面（阶段 1）
                AddBoxTris(tris, normals,
                    new Vector3(x0, y0, zFront - hallDepth - wall),
                    new Vector3(d0, hallDoorHeight, zFront - hallDepth));
                AddBoxTris(tris, normals,
                    new Vector3(d1, y0, zFront - hallDepth - wall),
                    new Vector3(x1, hallDoorHeight, zFront - hallDepth));
                AddBoxTris(tris, normals,
                    new Vector3(x0, hallDoorHeight, zFront - hallDepth - wall),
                    new Vector3(x1, upperY, zFront - hallDepth));
                // 2F 以上仅在 hallUpperOpenX 区间开洞，其余保留作走廊南侧边界
                AddBoxTris(tris, normals,
                    new Vector3(x0, upperY, zFront - hallDepth - wall),
                    new Vector3(upper.X, y1, zFront - hallDepth));
                AddBoxTris(tris, normals,
                    new Vector3(upper.Y, upperY, zFront - hallDepth - wall),
                    new Vector3(x1, y1, zFront - hallDepth));
            }
            else
            {
                AddBoxTris(tris, normals,
                    new Vector3(x0, y0, zFront - hallDepth - wall),
                    new Vector3(d0, y1, zFront - hallDepth));
                AddBoxTris(tris, normals,
                    new Vector3(d1, y0, zFront - hallDepth - wall),
                    new Vector3(x1, y1, zFront - hallDepth));
                AddBoxTris(tris, normals,
                    new Vector3(d0, hallDoorHeight, zFront - hallDepth - wall),
                    new Vector3(d1, y1, zFront - hallDepth));
            }
        }

        // 双面材质按楼体名缓存一次（不逐实例克隆；AUD-541 静态几何共享材质判据）。
        // P9-B1：ShaderMaterial 自带 cull_disabled，直接共享，不再 Duplicate。
        Material shellMat = mat is StandardMaterial3D standard
            ? GeometryKit.DoubleSided(name + "Shell", standard)
            : mat;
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

        // 屋顶薄板（源仓 CampusBuilder.cs:480-482 同口径：宽+1.6、厚 0.6、板顶=楼体顶+0.6）
        Vector3 trimSize = new Vector3(size.X + 1.6f, 0.6f, size.Z + 1.6f);
        Vector3 trimPos = center + new Vector3(0, size.Y / 2f + 0.3f, 0);
        parent.AddChild(GeometryKit.Box(name + "_RoofTrim", trimSize, trimPos,
            GeometryKit.Solid("RoofTrim", new Color(0.54f, 0.50f, 0.45f))));
        BuiltCount += 3;
    }

    /// <summary>
    /// 宿舍 2F 室内·阶段 1（楼体与通行）：1F 门厅隔墙开门（门洞 x∈[7.4,8.6]，开在楼梯脚以西）
    /// → 1.5m 深楼梯前室 → 11 级直跑楼梯（第 12 级＝2F 楼板边缘，
    /// rise 0.25 / run 0.28 / 宽 1.2）→ 2F 楼板（楼梯井 1.4×3.08）→ 2F 走廊
    /// （z∈[-84,-82]，与提案一致）。
    /// 门洞不能开在楼梯东侧栏板正前方（栏板旋转后端部伸到 x≈8.93，开门即被挡），
    /// 故门洞中心取 8.0：进门后向南进前室、再折向东进梯，全程避开栏板端部。
    /// 楼板按内墙面满铺（x∈[6.3,25.7]、z∈[-90.7,-79.3]）：提案的 7..25 / -90..-80
    /// 会在西/东墙内侧各留 0.7m、南侧留 0.7m 无碰撞缝隙，玩家能从 2F 掉进 1F，
    /// 属功能必需扩边（非美术数值），已在审计文档写明。
    /// 楼梯可见踏步零碰撞，碰撞由一块与踏步鼻线重合的斜面承担（41.6°＜默认 45°），
    /// 避免逐级 0.25 直台阶对 CharacterBody3D 的卡阻。
    /// </summary>
    private void BuildDormInterior(Node3D parent)
    {
        var floorMat = GeometryKit.Solid("DormFloor", new Color("9a948c"));
        var stairMat = GeometryKit.Solid("DormStair", new Color("8d8781"));
        var railMat = GeometryKit.Textured("DormRail", SurfaceTextures.GreenPaint, new Vector3(2, 2, 1));
        // P12-2 走廊内景：踢脚线与西端公告板，纯视觉件（无碰撞、不计入 BuiltCount）
        var skirtMat = GeometryKit.Solid("DormSkirting", new Color(0.30f, 0.27f, 0.24f));
        var boardFrameMat = GeometryKit.Solid("DormNoticeFrame", new Color(0.34f, 0.26f, 0.20f));
        var boardPaperMat = GeometryKit.Solid("DormNoticePaper", new Color(0.86f, 0.83f, 0.74f));

        var interior = new Node3D { Name = "Dorm2F_Interior" };
        parent.AddChild(interior);

        // ── 2F 楼板：四块围出 1.4×3.08 的楼梯井（x∈[9.6,12.68]、z∈[-84,-82.6]）
        const float slabTop = 3.0f, slabThick = 0.2f, slabY = slabTop - slabThick / 2f;
        (string name, Vector3 size, Vector3 pos)[] slabs =
        {
            ("Dorm2F_Slab_N", new Vector3(19.4f, slabThick, 6.7f), new Vector3(16, slabY, -87.35f)),
            ("Dorm2F_Slab_S", new Vector3(19.4f, slabThick, 3.3f), new Vector3(16, slabY, -80.95f)),
            ("Dorm2F_Slab_W", new Vector3(3.3f, slabThick, 1.4f), new Vector3(7.95f, slabY, -83.3f)),
            ("Dorm2F_Slab_E", new Vector3(13.02f, slabThick, 1.4f), new Vector3(19.19f, slabY, -83.3f)),
        };
        // 2F 楼板面：与 1F 统一到同一水磨石口径（T_Terrazzo + tint 0.92/0.90/0.86）。
        // 终版复验 #8：只换材质，不改板厚/标高/碰撞；按每块板自身 XZ 尺寸给 2m/砖 UV，
        // 材质仍走 GeometryKit.Textured 共享缓存（AUD-541 应合批集合）。
        var slabTint = new Color(0.92f, 0.90f, 0.86f);
        foreach (var (name, size, pos) in slabs)
        {
            var slabMat = GeometryKit.Textured(name + "_Mat", SurfaceTextures.Terrazzo,
                new Vector3(size.X / 2f, size.Z / 2f, 1), slabTint);
            interior.AddChild(GeometryKit.Box(name, size, pos, slabMat));
            interior.AddChild(GeometryKit.StaticBox(name + "_Body", size, pos));
        }
        BuiltCount++;

        // ── P12-2 走廊内景细节（视觉件，无碰撞）
        // 走廊 z∈[-84,-82]、x 从 6.3（西端内墙）到 25.7；西端是楼梯井与墙面，
        // 所以踢脚线只铺 x∈[6.6,20.3]（203 寝室与水房门口以西），避免横穿门洞。
        var corridorTrim = new Node3D { Name = "Dorm2F_CorridorTrim" };
        interior.AddChild(corridorTrim);
        corridorTrim.AddChild(GeometryKit.Box("CorridorSkirt_N", new Vector3(13.7f, 0.12f, 0.03f),
            new Vector3(13.45f, 3.06f, -83.985f), skirtMat));
        corridorTrim.AddChild(GeometryKit.Box("CorridorSkirt_S", new Vector3(13.7f, 0.12f, 0.03f),
            new Vector3(13.45f, 3.06f, -82.015f), skirtMat));
        // 西端公告板：木框 + 纸面，贴在 x=6.3 内墙面朝 +X
        corridorTrim.AddChild(GeometryKit.Box("CorridorBoard_Frame", new Vector3(0.04f, 1.0f, 1.5f),
            new Vector3(6.33f, 4.45f, -83.1f), boardFrameMat));
        corridorTrim.AddChild(GeometryKit.Box("CorridorBoard_Paper", new Vector3(0.02f, 0.86f, 1.36f),
            new Vector3(6.36f, 4.45f, -83.1f), boardPaperMat));

        // ── 1F 楼梯前室（门厅隔墙后 1.5m 深，正对隔墙门洞 x 7.4~8.6）
        interior.AddChild(GeometryKit.Box("Dorm1F_Vestibule_N", new Vector3(6.9f, 2.8f, 0.2f),
            new Vector3(9.75f, 1.4f, -84.1f), floorMat));
        interior.AddChild(GeometryKit.StaticBox("Dorm1F_Vestibule_N_Body",
            new Vector3(6.9f, 2.8f, 0.2f), new Vector3(9.75f, 1.4f, -84.1f)));
        interior.AddChild(GeometryKit.Box("Dorm1F_Vestibule_E", new Vector3(0.2f, 2.8f, 1.5f),
            new Vector3(13.3f, 1.4f, -83.25f), floorMat));
        interior.AddChild(GeometryKit.StaticBox("Dorm1F_Vestibule_E_Body",
            new Vector3(0.2f, 2.8f, 1.5f), new Vector3(13.3f, 1.4f, -83.25f)));
        BuiltCount += 2;

        // ── 直跑楼梯：11 级可见踏步（第 12 级由 2F 楼板边缘充当）
        var stair = new Node3D { Name = "Dorm2F_Stair" };
        interior.AddChild(stair);
        const float stepRun = 0.28f, stepRise = 0.25f, stairX0 = 9.6f, stairZ = -83.3f,
            stairWidth = 1.2f;
        for (int i = 1; i <= 11; i++)
        {
            float h = stepRise * i;
            stair.AddChild(GeometryKit.Box($"Step_{i}", new Vector3(stepRun, h, stairWidth),
                new Vector3(stairX0 + (i - 0.5f) * stepRun, h / 2f, stairZ), stairMat));
        }

        // 斜面碰撞：踏步鼻线 (9.6,0.25)→(12.68,3.0)，向前接 0.3m 落地引坡
        const float rampX0 = 9.3f, rampX1 = 12.68f, rampY0 = 0f, rampY1 = 3.0f;
        float rampDx = rampX1 - rampX0, rampDy = rampY1 - rampY0;
        float rampLen = Mathf.Sqrt(rampDx * rampDx + rampDy * rampDy);
        float rampAngle = Mathf.RadToDeg(Mathf.Atan2(rampDy, rampDx));
        float sin = rampDy / rampLen, cos = rampDx / rampLen;
        var rampRot = new Vector3(0, 0, rampAngle);
        var rampCenter = new Vector3((rampX0 + rampX1) / 2f + sin * 0.1f,
            (rampY0 + rampY1) / 2f - cos * 0.1f, stairZ);
        var rampBody = GeometryKit.StaticBox("Dorm2F_StairRamp",
            new Vector3(rampLen, 0.2f, stairWidth), rampCenter);
        rampBody.RotationDegrees = rampRot;
        stair.AddChild(rampBody);
        var rampVis = GeometryKit.Box("StairRampVis",
            new Vector3(rampLen, 0.2f, stairWidth), rampCenter, stairMat);
        rampVis.RotationDegrees = rampRot;
        rampVis.Visible = false; // 仅碰撞面，踏步本身已给视觉
        stair.AddChild(rampVis);

        // 双侧栏板（沿斜面，0.06 厚 × 1.0 高，立于踏步边缘）
        // 只覆盖踏步段（9.6,0.25 → 12.68,3.0）：若从斜面引坡底 (9.3,0) 起，
        // 旋转后的栏板左上角会伸到 x≈8.3，正好横在隔墙 1.2m 门洞通道上，
        // 玩家一进门就被挡（实测走点停在 z=-82.32）。
        const float railX0 = stairX0, railX1 = rampX1;
        float railY0 = stepRise, railY1 = rampY1;
        float railDx = railX1 - railX0, railDy = railY1 - railY0;
        float railLen = Mathf.Sqrt(railDx * railDx + railDy * railDy);
        float railAngle = Mathf.RadToDeg(Mathf.Atan2(railDy, railDx));
        float railSin = railDy / railLen, railCos = railDx / railLen;
        var railRot = new Vector3(0, 0, railAngle);
        for (int side = 0; side < 2; side++)
        {
            float z = stairZ + (side == 0 ? -0.6f : 0.6f);
            var railCenter = new Vector3((railX0 + railX1) / 2f - 0.5f * railSin,
                (railY0 + railY1) / 2f + 0.5f * railCos, z);
            var railVis = GeometryKit.Box($"Dorm2F_Rail_{side}", new Vector3(railLen, 1.0f, 0.06f),
                railCenter, railMat);
            railVis.RotationDegrees = railRot;
            stair.AddChild(railVis);
            var railBody = GeometryKit.StaticBox($"Dorm2F_Rail_{side}_Body",
                new Vector3(railLen, 1.0f, 0.06f), railCenter);
            railBody.RotationDegrees = railRot;
            stair.AddChild(railBody);
        }
        BuiltCount += 3; // 楼梯本体 + 双栏板

        // ── 203 寝室（阶段 2）：房壳 5.3×3.4、1.0×2.1 门洞、床与外部床覆层
        BuildDormRoom203(interior);
        // ── 水房与盥洗台（阶段 3）
        BuildDormWaterRoom(interior);
        // ── 走廊语义区与走廊灯在 BuildSceneRegistration / BuildLightingProps（阶段 4）

        GD.Print($"DORM2F_BUILT slabs=4 steps=11 ramp=1 rails=2 " +
                 $"opening=(9.6..12.68, -84..-82.6) corridor=[7..25, -84..-82] " +
                 $"room203=[20.55..25.85, -88.1..-84.7] door=1.0x2.1 bed=(21.30,-87.02) " +
                 $"water=[20.4..25.7, -82.7..-79.3] door=1.8x2.4 basins=3 tub=(25.05,-79.6) " +
                 $"area=DormitoryCorridor/1 bulbs=2");
    }

    /// <summary>
    /// 1F 室内可见地板（终版复验 #6）：源仓 `InteriorKit.BuildFloor` 为每层铺一块满铺楼板
    /// （0.1m 厚、面层 `T_Terrazzo`、tint 0.92/0.90/0.86、源仓 `hasCollider:true`）。
    /// spike 的 1F 站立面已由 `Ground`（顶 y=0）承担，故这里**只补可见地板面、不加碰撞体**：
    /// 再叠一层 0.10m 高的楼板碰撞会让门洞与楼梯引坡各多出一道台阶，与既有 DORM2F_WALK 冲突。
    /// 板顶取 0.01（草地顶 +1cm）避免与 Ground 共面 z-fighting；2F 楼板面沿用既有 3.0 口径。
    /// 宿舍/教学楼同属 `BuildingWithDoor` 只建壳的漏底位置，一并补；材质走 `GeometryKit.Textured`
    /// 共享缓存（AUD-541 应合批集合；`T_Terrazzo` 已由广场砖覆盖，不新增贴图）。
    /// </summary>
    private void BuildGroundFloorInterior(Node3D campus)
    {
        const float slabThick = 0.1f, slabTop = 0.01f;
        float slabY = slabTop - slabThick / 2f;
        var floorTint = new Color(0.92f, 0.90f, 0.86f);

        // 宿舍楼 1F：内墙面满铺 x∈[6.3,25.7]、z∈[-90.7,-79.3]（与 2F 楼板同 footprint）
        campus.AddChild(GeometryKit.Box("Dorm1F_Floor", new Vector3(19.4f, slabThick, 11.4f),
            new Vector3(16f, slabY, -85f),
            GeometryKit.Textured("Dorm1FFloor", SurfaceTextures.Terrazzo,
                new Vector3(9.7f, 5.7f, 1), floorTint)));

        // 教学楼 1F：同类漏底（同样只建壳），内墙面满铺 x∈[-25.7,-2.3]、z∈[-65.7,-54.3]
        // M7X：地板挂教学楼缩放根，x/y 随楼体放大；门厅/室内进深 z 不变。
        _teachingScaleRoot.AddChild(GeometryKit.Box("Teach1F_Floor", new Vector3(23.4f, slabThick, 11.4f),
            new Vector3(-14f, slabY, -60f),
            GeometryKit.Textured("Teach1FFloor", SurfaceTextures.Terrazzo,
                new Vector3(11.7f, 5.7f, 1), floorTint)));

        BuiltCount += 2;
    }

    /// <summary>
    /// 宿舍 2F·阶段 2（203 房与床位）。
    /// 房壳数值按提案（`reports/scene-props-placement-proposal-2026-11-05.md`）：
    /// 内空 5.3×3.4（x∈[20.55,25.85]、z∈[-88.1,-84.7]）、门洞 1.0×2.1（中心 x=23.2）。
    /// 床位/床头柜/外部床覆层坐标逐项照提案：
    /// 床 (21.30,3.41,-87.02)、床边站位 (22.58,3.05,-87.02) yaw90、
    /// 床头柜 (21.30,3.225,-85.75) yaw90、外部床 (21.23,3.00,-87.02) yaw180 scale(0.95,1,1.95)。
    /// 床覆层（ExtBed_Kenney）**零碰撞**——源仓同样剥掉全部 collider，只作视觉覆层。
    /// 床体内部构造照 Unity `CampusBuilder.cs:1086-1206`：床框 0.95×0.08×1.95、
    /// 四条腿 0.06×0.37×0.06、床垫 0.85×0.15×1.85、被褥 0.91×0.12×1.17、枕头 0.55×0.08×0.35。
    /// </summary>
    private void BuildDormRoom203(Node3D interior)
    {
        var wallMat = GeometryKit.Textured("DormWall2F", SurfaceTextures.Plaster, new Vector3(2, 2, 1));
        var trimMat = GeometryKit.Solid("DormDoorTrim", new Color("8a6a4e"));
        var ironMat = GeometryKit.Solid("BedIron", new Color("4a4d52"));
        var linenMat = GeometryKit.Solid("BedLinen", new Color("eae4d6"));
        var quiltMat = GeometryKit.Solid("BedQuiltMat", new Color("5d7a8c"));
        var woodMat = GeometryKit.Solid("ExtBedWood", new Color("7a5a3c"));

        var room = new Node3D { Name = "宿舍楼_F2_RoomL0" };
        interior.AddChild(room);

        const float cx = 23.2f, cz = -86.4f, floorY = 3.0f, roomH = 3.0f;
        const float roomW = 5.3f, roomD = 3.4f, wallT = 0.1f;
        const float doorW = 1.0f, doorH = 2.1f;
        float x0 = cx - roomW / 2f, x1 = cx + roomW / 2f;
        float zN = cz - roomD / 2f, zS = cz + roomD / 2f;
        float wallY = floorY + roomH / 2f;

        // 两侧墙（内表面 = 房间边界）
        room.AddChild(GeometryKit.Box("Dorm2F_RoomL0_WA", new Vector3(wallT, roomH, roomD),
            new Vector3(x0 - wallT / 2f, wallY, cz), wallMat));
        room.AddChild(GeometryKit.StaticBox("Dorm2F_RoomL0_WA_Body", new Vector3(wallT, roomH, roomD),
            new Vector3(x0 - wallT / 2f, wallY, cz)));
        room.AddChild(GeometryKit.Box("Dorm2F_RoomL0_WB", new Vector3(wallT, roomH, roomD),
            new Vector3(x1 + wallT / 2f, wallY, cz), wallMat));
        room.AddChild(GeometryKit.StaticBox("Dorm2F_RoomL0_WB_Body", new Vector3(wallT, roomH, roomD),
            new Vector3(x1 + wallT / 2f, wallY, cz)));

        // 里墙（房间北侧，床头顶墙）
        room.AddChild(GeometryKit.Box("Dorm2F_RoomL0_WN", new Vector3(roomW + wallT * 2f, roomH, wallT),
            new Vector3(cx, wallY, zN - wallT / 2f), wallMat));
        room.AddChild(GeometryKit.StaticBox("Dorm2F_RoomL0_WN_Body",
            new Vector3(roomW + wallT * 2f, roomH, wallT), new Vector3(cx, wallY, zN - wallT / 2f)));

        // 走廊侧墙：1.0×2.1 门洞（中心 x=cx），两侧墙垛 + 门楣
        float pierY = floorY + doorH / 2f;
        float pW0 = (doorW == 0f) ? 0f : (cx - doorW / 2f) - (x0 - wallT);
        float pW1 = (x1 + wallT) - (cx + doorW / 2f);
        float pier0X = (x0 - wallT + (cx - doorW / 2f)) / 2f;
        float pier1X = ((cx + doorW / 2f) + x1 + wallT) / 2f;
        room.AddChild(GeometryKit.Box("Dorm2F_RoomL0_WS_P0", new Vector3(pW0, doorH, wallT),
            new Vector3(pier0X, pierY, zS + wallT / 2f), wallMat));
        room.AddChild(GeometryKit.StaticBox("Dorm2F_RoomL0_WS_P0_Body", new Vector3(pW0, doorH, wallT),
            new Vector3(pier0X, pierY, zS + wallT / 2f)));
        room.AddChild(GeometryKit.Box("Dorm2F_RoomL0_WS_P1", new Vector3(pW1, doorH, wallT),
            new Vector3(pier1X, pierY, zS + wallT / 2f), wallMat));
        room.AddChild(GeometryKit.StaticBox("Dorm2F_RoomL0_WS_P1_Body", new Vector3(pW1, doorH, wallT),
            new Vector3(pier1X, pierY, zS + wallT / 2f)));
        float lintelH = roomH - doorH;
        room.AddChild(GeometryKit.Box("Dorm2F_RoomL0_WS_Lintel",
            new Vector3(roomW + wallT * 2f, lintelH, wallT),
            new Vector3(cx, floorY + doorH + lintelH / 2f, zS + wallT / 2f), wallMat));
        room.AddChild(GeometryKit.StaticBox("Dorm2F_RoomL0_WS_Lintel_Body",
            new Vector3(roomW + wallT * 2f, lintelH, wallT),
            new Vector3(cx, floorY + doorH + lintelH / 2f, zS + wallT / 2f)));

        // 门套 4 件（源仓 AuditProps 口径：楣/柱×2/把手；视觉件零碰撞，不缩门洞净宽）
        float trimZ = zS + wallT / 2f;
        room.AddChild(GeometryKit.Box("Dorm2F_RoomL0_DoorTrim_0", new Vector3(doorW + 0.16f, 0.08f, 0.12f),
            new Vector3(cx, floorY + doorH + 0.04f, trimZ), trimMat));
        room.AddChild(GeometryKit.Box("Dorm2F_RoomL0_DoorTrim_1", new Vector3(0.08f, doorH, 0.12f),
            new Vector3(cx - doorW / 2f - 0.04f, floorY + doorH / 2f, trimZ), trimMat));
        room.AddChild(GeometryKit.Box("Dorm2F_RoomL0_DoorTrim_2", new Vector3(0.08f, doorH, 0.12f),
            new Vector3(cx + doorW / 2f + 0.04f, floorY + doorH / 2f, trimZ), trimMat));
        room.AddChild(GeometryKit.Box("Dorm2F_RoomL0_DoorTrim_3", new Vector3(0.05f, 0.08f, 0.05f),
            new Vector3(cx + doorW / 2f - 0.1f, floorY + 1.0f, trimZ + 0.07f),
            GeometryKit.Solid("DoorHandle", new Color("b8a06a"))));

        // 踢脚线（源仓 `_SkirtA` 一件/间：三面墙贴地 0.08 高、0.02 厚）
        var skirt = new Node3D { Name = "Dorm2F_RoomL0_SkirtA" };
        room.AddChild(skirt);
        skirt.AddChild(GeometryKit.Box("SkirtN", new Vector3(roomW - 0.04f, 0.08f, 0.02f),
            new Vector3(cx, floorY + 0.04f, zN + 0.01f), trimMat));
        skirt.AddChild(GeometryKit.Box("SkirtW", new Vector3(0.02f, 0.08f, roomD - 0.04f),
            new Vector3(x0 + 0.01f, floorY + 0.04f, cz), trimMat));
        skirt.AddChild(GeometryKit.Box("SkirtE", new Vector3(0.02f, 0.08f, roomD - 0.04f),
            new Vector3(x1 - 0.01f, floorY + 0.04f, cz), trimMat));

        // ── 玩家床（交互体）：床心 (21.30,3.41,-87.02)，床边站位 (22.58,3.05,-87.02) yaw90
        var bed = new DormBed { Name = "DormBed", Position = new Vector3(21.30f, 3.41f, -87.02f) };
        bed.AddChild(GeometryKit.Box("BedFrame", new Vector3(0.95f, 0.08f, 1.95f),
            Vector3.Zero, ironMat));
        bed.AddChild(GeometryKit.StaticBox("BedFrame_Body", new Vector3(0.95f, 0.08f, 1.95f),
            Vector3.Zero));
        for (int sx = 0; sx < 2; sx++)
            for (int sz = 0; sz < 2; sz++)
                bed.AddChild(GeometryKit.Box($"BedLeg_{sx * 2 + sz}", new Vector3(0.06f, 0.37f, 0.06f),
                    new Vector3(sx == 0 ? -0.40f : 0.40f, -0.225f, sz == 0 ? -0.90f : 0.90f),
                    ironMat));
        // 床垫：框顶 y=3.45，垫 0.15 厚 → 中心 3.525（局部 +0.115）
        bed.AddChild(GeometryKit.Box("BedMattress", new Vector3(0.85f, 0.15f, 1.85f),
            new Vector3(0, 0.115f, 0), linenMat));
        bed.AddChild(GeometryKit.StaticBox("BedMattress_Body", new Vector3(0.85f, 0.15f, 1.85f),
            new Vector3(0, 0.115f, 0)));
        // 被褥：源仓中心 y=floor+0.45+0.21=3.66（局部 +0.25），铺在床尾侧
        bed.AddChild(GeometryKit.Box("BedQuilt", new Vector3(0.91f, 0.12f, 1.17f),
            new Vector3(0, 0.25f, 0.32f), quiltMat));
        bed.AddChild(GeometryKit.Box("BedPillow", new Vector3(0.55f, 0.08f, 0.35f),
            new Vector3(0, 0.23f, -0.725f), linenMat));
        var wake = new Node3D
        {
            Name = "BedWakeSpot",
            Position = new Vector3(1.28f, -0.36f, 0f),
            RotationDegrees = new Vector3(0, 90f, 0),
        };
        bed.AddChild(wake);
        bed.SetPromptText("上床睡觉");
        room.AddChild(bed);
        bed.Configure(wake);

        // ── 外部床覆层（Kenney 视觉件，零碰撞）：(21.23,3.00,-87.02) yaw180 scale(0.95,1,1.95)
        var ext = new Node3D
        {
            Name = "ExtBed_Kenney",
            Position = new Vector3(21.23f, 3.00f, -87.02f),
            RotationDegrees = new Vector3(0, 180f, 0),
            Scale = new Vector3(0.95f, 1f, 1.95f),
        };
        ext.AddChild(GeometryKit.Box("KenneyBase", new Vector3(0.88f, 0.10f, 0.94f),
            new Vector3(0, 0.05f, 0), woodMat));
        ext.AddChild(GeometryKit.Box("KenneyMattress", new Vector3(0.84f, 0.16f, 0.90f),
            new Vector3(0, 0.18f, 0), linenMat));
        ext.AddChild(GeometryKit.Box("KenneyPillow", new Vector3(0.50f, 0.08f, 0.22f),
            new Vector3(0, 0.30f, -0.32f), GeometryKit.Solid("ExtBedPillow", new Color("d8d3c6"))));
        room.AddChild(ext);

        // ── 外部 Kit 床头柜（(21.30,3.225,-85.75) yaw90；源仓剥碰撞）
        var stand = new Node3D
        {
            Name = "ExtFurniture_Nightstand_1",
            Position = new Vector3(21.30f, 3.225f, -85.75f),
            RotationDegrees = new Vector3(0, 90f, 0),
        };
        stand.AddChild(GeometryKit.Box("NightstandBody", new Vector3(0.45f, 0.45f, 0.38f),
            Vector3.Zero, woodMat));
        stand.AddChild(GeometryKit.Box("NightstandDrawer", new Vector3(0.36f, 0.16f, 0.02f),
            new Vector3(0, -0.06f, 0.20f), GeometryKit.Solid("NightstandDrawerMat", new Color("5c4532"))));
        room.AddChild(stand);

        // ── P7 批 2 段 6（2026-11-17）：玩家房间家具补齐（源仓 BuildPlayerRoomInterior
        // 的 V27/V28/V29 细件逐值直译，坐标按 spike 203 房几何映射——spike 建床即用
        // Unity 公式（床心=距西墙 0.28+0.475、距北墙 0.1+0.975），书桌/凳/值日角沿用
        // 同一局部映射：书桌贴东墙右中、凳在桌床之间、值日角在东北墙角；门/前=南 +z
        // 与源仓 +z 前向同构，无镜像）。床细件挂 DormBed（局部 y 以床架顶 3.41 起算），
        // 其余挂 room 绝对坐标。V28 口径：桌面/凳面收薄但顶面高度一字不变（0.75/0.45）；
        // V29：暖瓶木塞盖+白搪瓷缸；全件除标注外无碰撞（源仓 hasCollider 逐件照抄）。
        // 值日角挂 DutyStation（"扫地擦地（值日）"，仅内务时段可扫，先例口径）。
        var ironFrame = GeometryKit.Solid("IronFrame", new Color(0.26f, 0.27f, 0.28f));
        bed.AddChild(GeometryKit.Box("BedRail_L", new Vector3(0.05f, 0.12f, 1.75f),
            new Vector3(-0.445f, -0.09f, 0), ironFrame));
        bed.AddChild(GeometryKit.Box("BedRail_R", new Vector3(0.05f, 0.12f, 1.75f),
            new Vector3(0.445f, -0.09f, 0), ironFrame));
        bed.AddChild(GeometryKit.Box("BedHeadBoard", new Vector3(0.95f, 0.35f, 0.06f),
            new Vector3(0, 0.365f, -0.915f), ironFrame));
        bed.AddChild(GeometryKit.Box("BedFootBoard", new Vector3(0.95f, 0.30f, 0.06f),
            new Vector3(0, 0.19f, 0.93f), ironFrame));
        var quiltFoldMat = GeometryKit.Solid("QuiltFold", new Color(0.32f, 0.40f, 0.50f));
        bed.AddChild(GeometryKit.Box("QuiltFold_Side", new Vector3(0.03f, 0.26f, 1.10f),
            new Vector3(0.47f, 0.14f, 0.32f), quiltFoldMat));
        bed.AddChild(GeometryKit.Box("QuiltFold_Top", new Vector3(0.87f, 0.03f, 0.14f),
            new Vector3(0, 0.325f, -0.19f), quiltFoldMat));
        bed.AddChild(GeometryKit.Box("UnderBedCase", new Vector3(0.55f, 0.26f, 0.80f),
            new Vector3(0, -0.28f, 0.35f),
            GeometryKit.Solid("UnderBedCase", new Color(0.30f, 0.31f, 0.36f))));

        var deskWood = wallMat;
        float deskX = 25.4f;
        room.AddChild(GeometryKit.Box("Desk", new Vector3(0.7f, 0.05f, 1.2f),
            new Vector3(deskX, floorY + 0.725f, cz), deskWood));
        room.AddChild(GeometryKit.StaticBox("Desk_Body", new Vector3(0.7f, 0.05f, 1.2f),
            new Vector3(deskX, floorY + 0.725f, cz)));
        for (int lx = 0; lx < 2; lx++)
        {
            for (int lz = 0; lz < 2; lz++)
            {
                room.AddChild(GeometryKit.Box("DeskLeg_" + (lx * 2 + lz + 1),
                    new Vector3(0.05f, 0.70f, 0.05f),
                    new Vector3(deskX + (lx == 0 ? -0.30f : 0.30f), floorY + 0.35f,
                        cz + (lz == 0 ? -0.53f : 0.53f)), deskWood));
            }
        }
        room.AddChild(GeometryKit.Box("DeskApron", new Vector3(0.60f, 0.12f, 0.04f),
            new Vector3(deskX, floorY + 0.64f, cz + 0.55f), deskWood));
        var darkMat6 = GeometryKit.Solid("DoorDark", new Color(0.03f, 0.03f, 0.04f));
        room.AddChild(GeometryKit.Box("DeskDrawer", new Vector3(0.45f, 0.40f, 0.50f),
            new Vector3(deskX + 0.125f, floorY + 0.20f, cz - 0.30f), darkMat6));
        room.AddChild(GeometryKit.Box("DeskDrawerFace", new Vector3(0.03f, 0.34f, 0.44f),
            new Vector3(deskX - 0.115f, floorY + 0.20f, cz - 0.30f), darkMat6));
        room.AddChild(GeometryKit.Box("DeskDrawerKnob", new Vector3(0.04f, 0.05f, 0.06f),
            new Vector3(deskX - 0.15f, floorY + 0.20f, cz - 0.30f), ironFrame));
        float stoolX = deskX - 0.9f;
        room.AddChild(GeometryKit.Box("Stool", new Vector3(0.4f, 0.05f, 0.4f),
            new Vector3(stoolX, floorY + 0.425f, cz), deskWood));
        room.AddChild(GeometryKit.StaticBox("Stool_Body", new Vector3(0.4f, 0.05f, 0.4f),
            new Vector3(stoolX, floorY + 0.425f, cz)));
        for (int lx = 0; lx < 2; lx++)
        {
            for (int lz = 0; lz < 2; lz++)
            {
                room.AddChild(GeometryKit.Box("StoolLeg_" + (lx * 2 + lz + 1),
                    new Vector3(0.045f, 0.40f, 0.045f),
                    new Vector3(stoolX + (lx == 0 ? -0.155f : 0.155f), floorY + 0.20f,
                        cz + (lz == 0 ? -0.155f : 0.155f)), deskWood));
            }
        }

        // 暖水瓶 + 木塞盖 + 搪瓷缸（V29；坐床头柜台面 y=3.45，源仓 floorY+0.61→柜顶口径）
        float nsZ = -85.75f;
        var thermosMat = GeometryKit.Solid("Thermos", new Color(0.55f, 0.18f, 0.12f));
        room.AddChild(GeometryKit.Cylinder("Thermos", 0.32f, 0.14f,
            new Vector3(21.30f, floorY + 0.61f, nsZ), thermosMat));
        room.AddChild(GeometryKit.Cylinder("ThermosCap", 0.06f, 0.05f,
            new Vector3(21.30f, floorY + 0.80f, nsZ), darkMat6));
        room.AddChild(GeometryKit.Cylinder("ThermosCup", 0.07f, 0.045f,
            new Vector3(21.43f, floorY + 0.485f, nsZ - 0.13f),
            GeometryKit.Solid("EnamelCup", new Color(0.94f, 0.94f, 0.92f))));

        // 值日工具角（B3）：东北墙角——扫帚（柄带碰撞供交互射线）+ 刷头 + 簸箕
        // （带碰撞交互命中体）+ DutyStation 交互件（"扫地擦地（值日）"）。
        var dutyCorner = new Node3D { Name = "DutyCorner", Position = new Vector3(25.4f, floorY, -87.65f) };
        room.AddChild(dutyCorner);
        var broomStick = GeometryKit.Solid("BroomStick", new Color(0.62f, 0.48f, 0.30f));
        dutyCorner.AddChild(GeometryKit.Cylinder("BroomHandle", 1.20f, 0.04f,
            new Vector3(-0.12f, 0.62f, 0), broomStick));
        dutyCorner.AddChild(GeometryKit.Cylinder("BroomHandle_Body", 1.20f, 0.04f,
            new Vector3(-0.12f, 0.62f, 0), broomStick));
        dutyCorner.AddChild(GeometryKit.Box("BroomBrush", new Vector3(0.30f, 0.10f, 0.22f),
            new Vector3(-0.02f, 0.05f, 0), GeometryKit.Solid("BroomHead", new Color(0.80f, 0.68f, 0.35f))));
        dutyCorner.AddChild(GeometryKit.Box("Dustpan", new Vector3(0.34f, 0.12f, 0.30f),
            new Vector3(0.16f, 0.06f, 0.16f), GeometryKit.Solid("Dustpan", new Color(0.42f, 0.46f, 0.50f))));
        dutyCorner.AddChild(GeometryKit.StaticBox("Dustpan_Body", new Vector3(0.34f, 0.12f, 0.30f),
            new Vector3(0.16f, 0.06f, 0.16f)));
        var duty = new World.DutyStation { Name = "DutyStation_203" };
        duty.Position = new Vector3(0, 0.6f, 0);
        duty.SetPromptText("扫地擦地（值日）");
        dutyCorner.AddChild(duty);

        BuiltCount += 6 + 6 + 2 + 6 + 3 + 7 + 1; // 家具补齐批（床细件/书桌凳/暖瓶/值日角）
    }

    /// <summary>
    /// 宿舍 2F·阶段 3（水房与盥洗台）。
    /// 房壳 5.3×3.0×3.4：内空 x∈[20.4,25.7]（5.3）、z∈[-82.7,-79.3]（3.4，南侧以楼体前墙为界）、
    /// 走廊侧墙 z=-82.75 开 1.8×2.4 常开门洞（源仓 InteriorKit L691-711：openWidth 1.8、DoorHeight 2.4）。
    /// 水房建在 1F 门厅正上方：`BuildingWithDoor` 给宿舍楼的 2F 开口（x∈[20.3,25.8]）
    /// 让 1F 门厅尽头隔墙不再横穿水房内部（源仓室内隔墙逐层建，隔墙只属 1F）。
    /// 三台盥洗柜 + 洗衣盆 + 三段瓷砖墙裙尺寸照 Unity `InteriorKit.cs:714-770` 直译：
    /// 柜 1.1×0.75×0.5、台面 1.2×0.06×0.6、盆 Box 0.6×0.06×0.3、水嘴 ⌀0.05×0.16；
    /// 洗衣盆 直径 0.92×高 0.42；墙裙 高 1.5×厚 0.04（背墙 5.1 宽，左右各 3.1 深）。
    /// 台面中心 z=-79.6（源仓 farZ=房心−走廊侧 1.4m，距前墙内表面 0.05m）。
    /// 无贴图资源：瓷砖墙裙用纯色材质（源仓纹理在 spike 无对应资产，按「不引资源」纪律）。
    /// </summary>
    private void BuildDormWaterRoom(Node3D interior)
    {
        var wallMat = GeometryKit.Textured("DormWall2F", SurfaceTextures.Plaster, new Vector3(2, 2, 1));
        // D16：源仓水房墙裙＝ambientCG Tiles038（2048×1024，2m×1m 一铺，横纵分开换算）。
        // 五个 Box 墙裙共用同一共享材质；Uv1Scale 按背墙 5.1×1.5 的代表尺寸取 2.55×1.5。
        var tileMat = GeometryKit.TexturedAsset("WashTile", Cc0SurfaceTextures.Tiles038,
            new Vector3(2.55f, 1.5f, 1f), Colors.White);
        var ceramicMat = GeometryKit.Solid("WashCeramic", new Color("f2f2ee"));
        var steelMat = GeometryKit.Solid("WashSteel", new Color("9aa0a6"));
        var tubMat = GeometryKit.Solid("LaundryTubMat", new Color("8f9aa3"));

        var room = new Node3D { Name = "宿舍楼_F2_WaterRoom" };
        interior.AddChild(room);

        const float floorY = 3.0f, roomH = 3.0f;
        const float x0 = 20.4f, x1 = 25.7f;     // 内空 5.3
        const float zN = -82.7f, zS = -79.3f;   // 内空 3.4（zS = 楼体前墙内表面）
        const float cx = (x0 + x1) / 2f;        // 23.05
        const float cz = (zN + zS) / 2f;        // -81.0
        const float farZ = -79.6f;              // 源仓 farZ
        const float doorW = 1.8f, doorH = 2.4f, wallT = 0.1f; // 源仓 InteriorKit L691-711：1.8 常开门洞、DoorHeight 2.4
        float wallY = floorY + roomH / 2f;

        // 西侧墙（其余三面由楼体墙承当）
        room.AddChild(GeometryKit.Box("Dorm2F_Water_WA", new Vector3(wallT, roomH, zS - zN),
            new Vector3(x0 - wallT / 2f, wallY, cz), wallMat));
        room.AddChild(GeometryKit.StaticBox("Dorm2F_Water_WA_Body",
            new Vector3(wallT, roomH, zS - zN), new Vector3(x0 - wallT / 2f, wallY, cz)));

        // 走廊侧墙：1.8×2.4 门洞（中心 x=cx；源仓 InteriorKit L691-711）
        float pierY = floorY + doorH / 2f;
        float p0W = (cx - doorW / 2f) - (x0 - wallT);
        float p1W = x1 - (cx + doorW / 2f);
        float p0X = ((x0 - wallT) + (cx - doorW / 2f)) / 2f;
        float p1X = ((cx + doorW / 2f) + x1) / 2f;
        room.AddChild(GeometryKit.Box("Dorm2F_Water_WS_P0", new Vector3(p0W, doorH, wallT),
            new Vector3(p0X, pierY, zN - wallT / 2f), wallMat));
        room.AddChild(GeometryKit.StaticBox("Dorm2F_Water_WS_P0_Body", new Vector3(p0W, doorH, wallT),
            new Vector3(p0X, pierY, zN - wallT / 2f)));
        room.AddChild(GeometryKit.Box("Dorm2F_Water_WS_P1", new Vector3(p1W, doorH, wallT),
            new Vector3(p1X, pierY, zN - wallT / 2f), wallMat));
        room.AddChild(GeometryKit.StaticBox("Dorm2F_Water_WS_P1_Body", new Vector3(p1W, doorH, wallT),
            new Vector3(p1X, pierY, zN - wallT / 2f)));
        float lintelH = roomH - doorH;
        room.AddChild(GeometryKit.Box("Dorm2F_Water_WS_Lintel",
            new Vector3(x1 - (x0 - wallT), lintelH, wallT),
            new Vector3((x0 - wallT + x1) / 2f, floorY + doorH + lintelH / 2f, zN - wallT / 2f), wallMat));
        room.AddChild(GeometryKit.StaticBox("Dorm2F_Water_WS_Lintel_Body",
            new Vector3(x1 - (x0 - wallT), lintelH, wallT),
            new Vector3((x0 - wallT + x1) / 2f, floorY + doorH + lintelH / 2f, zN - wallT / 2f)));

        // 三段瓷砖墙裙（源仓 `_TileBand_` 口径：背墙 + 左右各一）
        room.AddChild(GeometryKit.Box("Dorm2F_Water_TileBand_Back",
            new Vector3(x1 - x0 - 0.2f, 1.5f, 0.04f),
            new Vector3(cx, floorY + 0.75f, zS + 0.02f), tileMat));
        room.AddChild(GeometryKit.Box("Dorm2F_Water_TileBand_L",
            new Vector3(0.04f, 1.5f, zS - zN - 0.3f),
            new Vector3(x0 + 0.02f, floorY + 0.75f, cz), tileMat));
        room.AddChild(GeometryKit.Box("Dorm2F_Water_TileBand_R",
            new Vector3(0.04f, 1.5f, zS - zN - 0.3f),
            new Vector3(x1 - 0.02f, floorY + 0.75f, cz), tileMat));

        // 门洞侧（走廊侧）墙裙：跳过 1.8m 开口，只贴左右墙垛内表面（高 1.5 定稿）
        float openL = cx - doorW / 2f, openR = cx + doorW / 2f;
        room.AddChild(GeometryKit.Box("Dorm2F_Water_TileBand_Front_L",
            new Vector3(openL - x0, 1.5f, 0.04f),
            new Vector3((x0 + openL) / 2f, floorY + 0.75f, zN + 0.02f), tileMat));
        room.AddChild(GeometryKit.Box("Dorm2F_Water_TileBand_Front_R",
            new Vector3(x1 - openR, 1.5f, 0.04f),
            new Vector3((openR + x1) / 2f, floorY + 0.75f, zN + 0.02f), tileMat));

        // 门套 4 件（照 203 口径：横件宽 +0.16、侧件 0.08、小件 0.05、深 0.12）；
        // 纯视觉件零碰撞，侧件内表面正好落在开口边界，不缩净宽/净高。
        var trimMat = GeometryKit.Solid("DormDoorTrim", new Color("8a6a4e"));
        float trimZ = zN - wallT / 2f; // 走廊侧墙面（与 203 门套同口径）
        room.AddChild(GeometryKit.Box("Dorm2F_Water_DoorTrim_0",
            new Vector3(doorW + 0.16f, 0.08f, 0.12f),
            new Vector3(cx, floorY + doorH + 0.04f, trimZ), trimMat));
        room.AddChild(GeometryKit.Box("Dorm2F_Water_DoorTrim_1",
            new Vector3(0.08f, doorH, 0.12f),
            new Vector3(cx - doorW / 2f - 0.04f, floorY + doorH / 2f, trimZ), trimMat));
        room.AddChild(GeometryKit.Box("Dorm2F_Water_DoorTrim_2",
            new Vector3(0.08f, doorH, 0.12f),
            new Vector3(cx + doorW / 2f + 0.04f, floorY + doorH / 2f, trimZ), trimMat));
        room.AddChild(GeometryKit.Box("Dorm2F_Water_DoorTrim_3",
            new Vector3(0.05f, 0.08f, 0.05f),
            new Vector3(cx + doorW / 2f - 0.1f, floorY + 1.0f, trimZ - 0.07f),
            GeometryKit.Solid("DoorHandle", new Color("b8a06a"))));

        // 三台盥洗柜：x=21.75/23.05/24.35（源仓 ±1.3 间距，整组居中于房心）
        for (int i = 0; i < 3; i++)
        {
            float bx = cx + (i - 1) * 1.3f;
            var basin = new World.Washbasin { Name = $"Dorm2F_Water_Cabinet_{i}" };
            basin.Position = new Vector3(bx, floorY + 0.375f, farZ);
            basin.SetPromptText("洗漱");
            basin.AddChild(GeometryKit.Box("CabinetBody", new Vector3(1.1f, 0.75f, 0.5f),
                Vector3.Zero, ceramicMat));
            basin.AddChild(GeometryKit.Box("CabinetCounter", new Vector3(1.2f, 0.06f, 0.6f),
                new Vector3(0, 0.435f, 0), ceramicMat));
            basin.AddChild(GeometryKit.Box("CabinetBowl", new Vector3(0.6f, 0.06f, 0.3f),
                new Vector3(0, 0.47f, 0), steelMat));
            basin.AddChild(GeometryKit.Cylinder("CabinetTap", 0.16f, 0.05f,
                new Vector3(0, 0.575f, 0.18f), steelMat));
            basin.AddChild(GeometryKit.StaticBox("CabinetBody_Body", new Vector3(1.1f, 0.75f, 0.5f),
                Vector3.Zero));
            room.AddChild(basin);
        }

        // 洗衣盆：源仓 Cylinder(直径 0.92, 高 0.42)，中心 (房心+2.0, floor+0.21, farZ)
        var tub = new World.LaundryTub { Name = "Dorm2F_Water_LaundryTub" };
        tub.Position = new Vector3(cx + 2.0f, floorY + 0.21f, farZ);
        tub.SetPromptText("手洗衣服、晾晒");
        tub.AddChild(GeometryKit.Cylinder("TubBody", 0.42f, 0.92f, Vector3.Zero, tubMat));
        var tubBody = new StaticBody3D { Name = "TubBody_Body" };
        var tubShape = new CollisionShape3D
        {
            Name = "TubBody_Shape",
            Shape = new CylinderShape3D { Radius = 0.46f, Height = 0.42f },
        };
        tubBody.AddChild(tubShape);
        tub.AddChild(tubBody);
        room.AddChild(tub);

        // 晾衣绳（源仓 InteriorKit L765-781，阶段 3 漏掉的可见件）：
        // 两根立柱 x=房心−2.1、z=房心/房心+1.1，绳 y=floor+1.55，布 0.5×0.6×0.02
        var lineMat = steelMat;
        room.AddChild(GeometryKit.Cylinder("Dorm2F_Water_LinePost_L", 1.6f, 0.06f,
            new Vector3(cx - 2.1f, floorY + 0.8f, cz), lineMat));
        room.AddChild(GeometryKit.Cylinder("Dorm2F_Water_LinePost_R", 1.6f, 0.06f,
            new Vector3(cx - 2.1f, floorY + 0.8f, cz + 1.1f), lineMat));
        room.AddChild(GeometryKit.Box("Dorm2F_Water_LineRope",
            new Vector3(0.03f, 0.03f, 1.2f), new Vector3(cx - 2.1f, floorY + 1.55f, cz + 0.55f), lineMat));
        room.AddChild(GeometryKit.Box("Dorm2F_Water_LineCloth",
            new Vector3(0.5f, 0.6f, 0.02f), new Vector3(cx - 2.1f, floorY + 1.15f, cz + 0.55f), ceramicMat));

        // 水房门牌（源仓 InteriorKit L713-718：`水房`、字号 0.42、暖白、贴走廊侧墙面朝外）
        var waterSign = new Label3D
        {
            Name = "Dorm2F_Water_Sign",
            Text = "水房",
            Position = new Vector3(cx, floorY + doorH / 2f + 0.24f, zN - wallT / 2f - 0.12f),
            RotationDegrees = new Vector3(0, 180, 0),
            FontSize = 48,
            PixelSize = 0.004f, // ≈0.19m 字高（源仓 characterSize 0.14，门宽 1.2 可辨）
            Modulate = new Color(0.9f, 0.88f, 0.8f),
        };
        room.AddChild(waterSign);

        BuiltCount += 17; // 房壳 + 墙裙(5) + 3 台盥洗柜 + 洗衣盆 + 门套 4 件 + 晾衣绳 4 + 门牌 1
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

    /// <summary>
    /// 单盏路灯（源仓 PropBuilder.BuildStreetlight 直译关键量）：
    /// 杆高 4.2（源仓柱 4m）、灯头/点光朝路心偏（源仓 1.15 按路宽比 2/3 缩到 0.767）、
    /// 点光 range=10（P14 收尾口径，源仓 range=9）、色 (1,0.88,0.68)、无阴影（Unity 点光默认 shadowType=None）；
    /// 白天 Intensity=0，夜间由 DayNightLighting 按距离分层写回（峰值 1.6，P14 收尾口径）。
    /// 灯下光斑：非坏灯挂 &lt;名&gt;_Pool 水平光斑面片（P15 返工：Quad+加色 shader，只打地面；
    /// Decal 路线废弃——投影盒会把灯杆/告示牌等竖直件一起刷亮）。
    /// </summary>
    /// <remarks>
    /// 光斑材质全灯共享同一 ShaderMaterial 实例（AUD-541 应合批材质账；逐灯 new 会被审计记
    /// 19 件非共享克隆）。逐灯强度走 instance uniform（存在 MeshInstance3D 上），与材质共享不冲突。
    /// </remarks>
    private static ShaderMaterial? _lightPoolMaterial;

    private static ShaderMaterial LightPoolMaterial() =>
        _lightPoolMaterial ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://src/Shaders/LampPool.gdshader") };

    private Node3D? _lampPoolRoot;

    /// <summary>
    /// P15 灯下光斑容器：挂在 spike 根下、Campus 子树之外。光斑是运行期逐灯调强度的
    /// 加色 FX（instance uniform 每 0.2s 随距离分层刷新，硬件合批本就不可用），与
    /// AUD-541「应合批静态几何」不是一类东西（同 WGlow 动态发光网格被排除的口径）；
    /// 20 盏灯共享同一 ShaderMaterial。Campus 为恒等变换，此处坐标与灯位一致。
    /// </summary>
    private Node3D LampPoolRoot()
    {
        if (_lampPoolRoot != null) return _lampPoolRoot;
        var root = new Node3D { Name = "LampPoolFX" };
        AddChild(root);
        _lampPoolRoot = root;
        return root;
    }
    private void Lamp(Node3D parent, string name, Vector3 basePos, float faceSign,
        bool broken = false)
    {
        parent.AddChild(GeometryKit.Cylinder(name + "_Post", 4.2f, 0.25f, basePos + new Vector3(0, 2.1f, 0),
            GeometryKit.MetalWear("LampMetal", Colors.White, sampleIronPaint: true,
                wearStrength: 0.42f, roughness: 0.62f, metallic: 0.15f)));
        // 源仓 BuildStreetlight 的 Post Cylinder hasCollider:true（∅0.18×4m）；
        // spike 同款细圆柱碰撞，半径 0.125 与杆几何同径，贴杆不挡走道。
        var postBody = new StaticBody3D
        {
            Name = name + "_PostBody",
            Position = basePos + new Vector3(0, 2.1f, 0),
        };
        postBody.AddChild(new CollisionShape3D
        {
            Name = "PostShape",
            Shape = new CylinderShape3D { Height = 4.2f, Radius = 0.125f },
        });
        parent.AddChild(postBody);
        // 源仓灯头中心朝路心偏 0.6，按 2/3 缩到 0.4；发光色取源仓 LampGlow (1,0.93,0.75)
        Vector3 headOffset = new Vector3(faceSign * 0.4f, 0, 0);
        // P9-A1 灯臂：源仓灯头不是悬空，杆顶到灯头有横臂；顺带承载 D16 的
        // PaintedMetal003（4m 重复铺，近看是旧漆金属而不是大块蓝白大理石）。
        parent.AddChild(GeometryKit.Box(name + "_Arm",
            new Vector3(0.50f, 0.07f, 0.08f),
            basePos + new Vector3(faceSign * 0.20f, 4.18f, 0f),
            GeometryKit.MetalWear("LampMetal", Colors.White, sampleIronPaint: true,
                wearStrength: 0.42f, roughness: 0.62f, metallic: 0.15f)));
        // 灯帽：PaintedMetal003 的真实落点（材质缓存名沿用 LampGlow，AUD-402/552 的
        // 材质账与「实际使用」仍成立）；0.05m 薄帽不会把蓝白纹放大成大理石。
        parent.AddChild(GeometryKit.Box(name + "_Cap",
            new Vector3(0.54f, 0.05f, 0.54f),
            basePos + new Vector3(0, 4.51f, 0) + headOffset,
            GeometryKit.TexturedAsset("LampGlow", Cc0SurfaceTextures.PaintedMetal003,
                new Vector3(2f, 1f, 2f), new Color(0.35f, 0.36f, 0.38f))));
        var head = GeometryKit.Box(name + "_Head", new Vector3(0.5f, 0.3f, 0.5f),
            basePos + new Vector3(0, 4.35f, 0) + headOffset,
            // P9-A1 灯头改白瓷底 + 暖自发光：D16 贴图在 0.5m 灯头上会被放大成
            // 蓝白大理石纹理（V2 实拍），故底材改为中性白瓷；PaintedMetal003 转由
            // 灯帽承载。坏灯仍用旧漆底、无自发光。
            broken
                ? GeometryKit.TexturedAsset("LampHeadDead", Cc0SurfaceTextures.PaintedMetal003,
                    new Vector3(4f, 4f, 4f), new Color(0.92f, 0.93f, 0.95f))
                : GeometryKit.GlowWithBase("LampEnamel",
                    new Color(0.93f, 0.92f, 0.88f), new Color("ffedbf"), 1.2f));
        parent.AddChild(head);

        // P1f A 块：路灯点光（灯头下挂 Light3D 名 "Light"——DayNightLighting 收集口径）。
        // 坏灯按源仓改名 "LightOff"：Unity 侧 transform.Find("Light") 精确名找不到它，
        // 夜里真不亮；Godot 收集同步改为精确名匹配（见 DayNightLighting.CollectChildLights）。
        var light = new OmniLight3D
        {
            Name = broken ? "LightOff" : "Light",
            Position = new Vector3(faceSign * 0.3667f, -0.15f, 0), // 1.15×2/3 − 灯头 0.4 = 0.367
            LightColor = new Color("ffe0ad"), // 源仓 light.color (1,0.88,0.68)
            OmniRange = 10f,                   // 源仓 light.range=9；P14 灯池强化 9→10（11 掉帧）
            LightEnergy = 0f,                  // 昼夜开关与距离分层由 DayNightLighting 写回
            ShadowEnabled = false,             // 源仓点光默认无阴影
        };
        head.AddChild(light);
        // P15 返工：灯下地面光斑改为水平面片 + 加色 shader（Decal 投影盒会把盒内
        // 竖直件一起刷亮，主控看图否决）。Quad 贴地 0.03m、7×7 径向渐隐，只画地面；
        // 白天 Visible=false，夜间由 DayNightLighting 按对应灯的分层系数写
        // instance uniform pool_strength。坏灯不加。
        if (!broken)
        {
            var pool = new MeshInstance3D
            {
                Name = name + "_Pool",
                Mesh = new QuadMesh { Size = new Vector2(5.0f, 5.0f) }, // P15 复核：6.5 的面片把整条路抬平，收 5.0（帧率梯子仍留余量）
                Position = basePos + new Vector3(0f, 0.14f, 0f), // P15 复核：主路板顶 0.06、漆面 0.071；0.09 在远处被深度精度切出横条 → 抬到 0.14
                RotationDegrees = new Vector3(-90f, 0f, 0f),
                MaterialOverride = LightPoolMaterial(),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Visible = false,
            };
            pool.SetInstanceShaderParameter("pool_strength", 0f);
            LampPoolRoot().AddChild(pool);
        }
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
        // P10 组 4：FOV 75→68，收紧视野换电影感构图；中心交互射线不变。
        var camera = new Camera3D { Name = "Camera3D", Position = new Vector3(0, 0.6f, 0), Current = true, Fov = 68f };

        player.AddChild(shape);
        player.AddChild(camera);
        // 试玩缺陷 5（源仓偏离）：源仓 SceneSetupTool:691 在玩家 body 上 AddComponent<Flashlight>()，
        // spike 漏挂——F 键无从响应、电量 100% 永不变、夜间楼梯间无光源。按源仓挂到 Player 根；
        // 光锥由 Flashlight._Ready 从父节点找到相机后挂到 Camera3D 下（同源仓 GetComponentInChildren<Camera>）。
        player.AddChild(new Flashlight { Name = "Flashlight" });
        player.Position = new Vector3(0, 1.0f, 4); // 南门外起步，面向 -Z
        AddChild(player);
        BuiltCount++;

        // M3：自建主角（默认隐藏；--third-person 或取证脚本显式开启）
        PlayerAvatar.Attach(player);

        // M6：安卓真机触屏操作层（桌面端不挂，键鼠路径不变）
        if (DisplayServer.GetName() == "android" || OS.HasFeature("mobile"))
        {
            var mobileLayer = new CanvasLayer { Name = "MobileControlsLayer", Layer = 20 };
            var mobile = new MobileControls { Name = "MobileControls", Player = player };
            mobileLayer.AddChild(mobile);
            AddChild(mobileLayer);
        }
    }
}

