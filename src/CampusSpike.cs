using Godot;
using System.Collections.Generic;
using System.Linq;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;
using DormitoryNotes.NPC;
using DormitoryNotes.Player;
using DormitoryNotes.UI;
using DormitoryNotes.World;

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

    /// <summary>注册一个通用一次性叙述场（第二批 day4–9 五场共用）。</summary>
    private void AddStoryScene(Node3D campus, DialogueSystem dialogue, ContentLibrary library,
        string dialogueId, int day, TimePeriod period, string displayName, string nodeName)
    {
        var scene = new DormitoryNotes.World.StorySceneDirector { Name = nodeName };
        scene.Configure(dialogue, library.DialogueById(dialogueId), dialogueId, day, period, displayName);
        campus.AddChild(scene);
    }

    /// <summary>
    /// 传达室内部（P0-18 第一步，2026-12-15）：门卫室壳体（gate_house.glb）早就有了，
    /// 里面是空的。这里补柜台、信箱格、窗台、灯泡与门牌，让"家书在传达室窗台上"成立。
    /// 只加家具，不建墙——壳体、门洞、碰撞都归既有 GuardRoom 那套。
    /// P2-1（2026-12-30 校园重排）：随 GuardRoom 迁到东门侧 CampusLayout.Gatehouse* 非冻结
    /// 派生锚点（图上无传达室，属语义锚）；旧 (12,-3) 世界坐标作废。节点名/BuiltCount 不变。
    /// </summary>
    private void BuildGatehouseFurniture(Node3D campus)
    {
        var group = new Node3D { Name = "GatehouseFurniture" };
        campus.AddChild(group);

        // 门卫室家具（新址由 CampusLayout.Gatehouse* 派生）：x 51.1~55.1、z 32.5~35.5、高 2.6
        // site_gatehouse_furniture.glb 顶点烘死旧传达室世界坐标（旧室心 12,-3）：实例根按
        // 「新室心 − 旧烘焙原点」平移；其余件按旧室心相对位移落到新址。
        Vector3 furnitureOrigin = new(
            CampusLayout.GatehouseCenterX - CampusLayout.GatehouseFurnitureBakedOriginX, 0f,
            CampusLayout.GatehouseCenterZ - CampusLayout.GatehouseFurnitureBakedOriginZ);
        var woodMat = GeometryKit.Solid("GatehouseWood", new Color(0.42f, 0.32f, 0.22f));

        // 柜台：贴北墙内侧，老陈坐里头；柜台/9 格信箱/窗台/灯泡在
        // site_gatehouse_furniture.glb（P0-18 资产化，节点名按原名），碰撞照旧在代码里。
        group.AddChild(GeometryKit.StaticBox("Gatehouse_Counter_Body",
            new Vector3(CampusLayout.GatehouseCounterWidth, CampusLayout.GatehouseCounterHeight,
                CampusLayout.GatehouseCounterDepth),
            new Vector3(CampusLayout.GatehouseCounterX, CampusLayout.GatehouseCounterY, CampusLayout.GatehouseCounterZ)));
        InstantiateNamedAsset(SiteAssetDir, "site_gatehouse_furniture", group,
            "GatehouseFurnitureKit", furnitureOrigin,
            ("Gatehouse_Bulb", GeometryKit.Glow("GatehouseBulbGlow", new Color("ffe7bd"), 1.4f)),
            ("*", woodMat));
        group.AddChild(new OmniLight3D
        {
            Name = "Gatehouse_Light",
            Position = new Vector3(CampusLayout.GatehouseCenterX, CampusLayout.GatehouseLightY, CampusLayout.GatehouseCenterZ),
            LightColor = new Color("ffe0b0"),
            LightEnergy = 0.9f,
            OmniRange = 3.8f,
            ShadowEnabled = false,
        });

        // 门牌：挂在南墙门外（朝校门）——与小房门牌（医务室/广播室/高三办公室）统一口径：
        // FontSize 40 / PixelSize 0.004 / 同一种墨色（2026-12-19 外观审查「三套标识风格」）。
        var sign = new Label3D
        {
            Name = "Gatehouse_Sign",
            Text = "传达室",
            Position = new Vector3(CampusLayout.GatehouseSignX, CampusLayout.GatehouseSignY, CampusLayout.GatehouseSignZ),
            FontSize = 40,
            PixelSize = 0.004f,
            Modulate = new Color(0.26f, 0.30f, 0.28f),
        };
        group.AddChild(sign);

        BuiltCount += 5;
    }
    // _Ready 的本地截图门控需要传给稍后执行的 MountRuntimeSystems（跳过开机启动画面）。
    private bool _screenshotRun;

    // P7 批 3b：人群组（BuildCampus 建群、MountRuntimeSystems 接线调度器）
    private NPC.StudentNPC[] _queueStudents = System.Array.Empty<NPC.StudentNPC>();
    private NPC.StudentNPC[] _strollStudents = System.Array.Empty<NPC.StudentNPC>();

    // PERF-01：只读命令行诊断开关，不写玩家配置；用于同机位拆阴影/后期/雾/辉光成本。
    private readonly bool _perfNoShadows = HasPerfFlag("--perf-no-shadows");
    private readonly bool _perfNoPostGrade = HasPerfFlag("--perf-no-postgrade");
    private readonly bool _perfNoFog = HasPerfFlag("--perf-no-fog");
    private readonly bool _perfNoGlow = HasPerfFlag("--perf-no-glow");
    private readonly bool _perfNoSsao = HasPerfFlag("--perf-no-ssao");

    private static bool HasPerfFlag(string flag)
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == flag)
                return true;
        }
        return false;
    }

    // M7BY：人群近档 v2 模型。PackedScene 只加载一次，22 个实例共享网格与材质源；
    // 配色/校服变体靠 UniformVariants（按 RID×variant 缓存，5 份重建）。
    private PackedScene? _crowdV2Scene;
    private bool _crowdV2Tried;
    private int _crowdVisualIndex;
    private CrowdLod? _crowdLod;

    // WO-10d（2026-12-19）：人群 26m 外远档低模 crowd_far.glb（与 v5 同源同槽名的 1,620 面）。
    private PackedScene? _crowdFarScene;
    private bool _crowdFarTried;

    // WO-10：人群 v3（主角 v3 半身 + 程序化裤腿/球鞋，16k tris / 顶点色烘焙 / 无骨骼）。
    private PackedScene? _crowdV3Scene;
    private bool _crowdV3Tried;
    private readonly Dictionary<int, StandardMaterial3D> _crowdV3Mats = new();
    private StandardMaterial3D? _crowdSkinMat;

    // P1-1：具名 rigged NPC 的近档 HQ（ai_hero_v4_hq）切换器；远档仍是 StudentModel=npc_lod_v1。
    private NpcRiggedLod? _npcRiggedLod;

    // M7X：参考图的教学楼在画面里占高约 35%，当前 16.2m 楼体在 54m 前庭后只有 24%。
    // 不搬楼、不缩前庭（会连带碰撞/室内/任务），只把教学楼视觉簇绕自身中线做
    // S10：1.25× 缩放根已撤销（红线「禁止保留 1.25×」）。教学楼外壳/内隔墙/
    // 主楼梯/门厅吊顶改由 teach_*.glb 按真实尺寸承担，资产坐标即世界坐标
    // （楼体 x∈[-26,-2]、z∈[-66,-54]、y∈[0,16.2]）。本节点保留但变换为单位阵，
    // 仅为兼容既有子级路径（P1f 的走廊灯/WGlowT/地板断言）与按名查询。
    private Node3D _teachingScaleRoot = null!;
    private const float TeachingScale = 1f;
    private const float TeachingScaleOffsetX = 0f;

    private static float TeachWorldX(float x) => TeachingScaleOffsetX + TeachingScale * x;
    private static float TeachWorldY(float y) => TeachingScale * y;

    // ── S11 教学楼立面窗模块（teach_window_module.glb / _open.glb）──
    // 锚点 G0 = 模块局部原点（洞口下沿中心）在 glb 里的坐标，由 build_teach.py 打印
    // （S11_ANCHOR 行）。落位：instance = Translation(target - R*G0) * R。
    private static readonly Vector3 TeachWindowAnchor = new(0f, 0.05f, 0f);
    private static readonly Vector3 TeachWindowOpenAnchor = new(0f, 0.05f, 0.139247f);

    // M7BH：夜景抽亮的散列 salt（WindowLightRules 的「楼号×3」口径：教学楼=3，
    // 左翼/右翼各 4/5，让三段立面不至于亮出同一列形状）。
    private const int TeachGlowSalt = 3;
    private const int WingLeftGlowSalt = 4;
    private const int WingRightGlowSalt = 5;

    /// <summary>
    /// 宿舍 4F 走廊东端那扇锁着的门（P0-02 / P0-18）。原来"404"只活在文案里，玩家按提示走到
    /// 走廊尽头只看见一面光墙。这里补三件：门板 + 门牌「404」+ 门缝下的一条旧毛巾，
    /// 让"门缝里晾着毛巾"这句话有东西可看。
    ///
    /// v0.2（2026-12-15）：楼层建到 4F 了，门从 2F 搬到 4F（y=9.0），线索点一起搬；
    /// 玩家要沿着楼梯上三层才看得到它——"走廊尽头那扇门"终于名副其实。
    /// </summary>
    private void Build404Door(Node3D campus)
    {
        const float floorY = 9.0f;
        const float doorX = 51.075f;      // P2-5：迁 4F 东翼新走廊东端（净空东缘 51.135 内 6cm）
        const float doorZ = -34.45f;      // 2F/3F/4F 走廊中心线
        const float doorH = 2.15f;

        // P0-2：门板暗木、门楣/门套暗木、旧毛巾布料——同走 DormAtlas 共享实例
        // （分区已烘进 dorm_404_door.glb UV：darkwood / linen）。
        // 门板/门框/旧毛巾在 dorm_404_door.glb（节点名与局部坐标照旧：门板 y=10.075
        // 供 P1a 反查 4F 落位）；门框纯视觉，不给碰撞——门本来就进不去。
        // P2-5：复用原 baked GLB（不重导），父节点平移 (+25.455,0,+48.55) 从旧位 (25.62,-83.0) 迁到新位 (51.075,-34.45)；
        // 门板局部 Y 仍为 10.075，门/牌/灯/线索整体新址。
        var kitRoot = new Node3D
        {
            Name = "Dorm404DoorKitRoot",
            Position = new Vector3(doorX - 25.62f, 0f, doorZ - (-83.0f)),
        };
        campus.AddChild(kitRoot);
        InstantiateNamedAsset(DormAssetDir, "dorm_404_door", kitRoot, "Dorm404DoorKit",
            Vector3.Zero, ("*", DormAtlas()));

        var sign = new Label3D
        {
            Name = "Dorm404_Sign",
            Text = "404",
            Position = new Vector3(doorX - 0.1f, floorY + doorH + 0.3f, doorZ),
            RotationDegrees = new Vector3(0, -90, 0),
            FontSize = 42,
            PixelSize = 0.004f,
            Modulate = new Color(0.72f, 0.68f, 0.58f),
        };
        campus.AddChild(sign);

        // 4F 东头只有走廊主灯，门口一片黑；补一盏贴着门框的弱光，
        // 让"走廊尽头那扇门"能被看见，又不至于把恐怖气氛照亮。
        campus.AddChild(new OmniLight3D
        {
            Name = "Dorm404_Light",
            Position = new Vector3(doorX - 1.2f, floorY + 2.6f, doorZ),
            LightColor = new Color("ffd9a8"),
            LightEnergy = 0.55f,
            OmniRange = 3.6f,
            ShadowEnabled = false,
        });

        BuiltCount += 4;
    }

    /// <summary>
    /// 安宁之物的地面投放（P0-08）。四件旧物原来只有物品表，没有投放点：
    /// 压抑值能降、文案说"握着有点温度"，玩家却一件也捡不到。
    /// 位置按"东西本来会在哪儿"摆，不按"哪里方便捡"摆：
    /// 童年照片在 203 书桌抽屉、家书在传达室、旧票根在图书馆门口、护身符在校门口。
    /// </summary>
    private void BuildComfortItems(Node3D campus)
    {
        var group = new Node3D { Name = "ComfortItems" };
        campus.AddChild(group);

        (string ItemId, string NodeName, string Prompt, string Notice,
            Vector3 Pos, Color Tint, string Asset)[] items =
        {
            ("childhood_photo", "Comfort_ChildhoodPhoto", "翻开抽屉里的相片",
                "一张旧照片，背面写着“七岁生日”。照片里的人笑得毫无防备。",
                new Vector3(27.65f, 3.95f, -34.68f), new Color(0.86f, 0.82f, 0.70f),
                "prop_comfort_photo"),
            ("family_letter", "Comfort_FamilyLetter", "取走窗台上的信",
                "母亲的字迹。末尾“家里都好，不用惦记”——那一处的墨洇开了。",
                new Vector3(CampusLayout.GatehouseLetterX, CampusLayout.GatehouseLetterY,
                    CampusLayout.GatehouseLetterZ), new Color(0.88f, 0.86f, 0.78f),
                "prop_comfort_letter"),
            ("old_ticket", "Comfort_OldTicket", "捡起夹在旧刊里的票根",
                "一张电影票根，场次早就散场了。座位号被指甲掐进了纸里。",
                new Vector3(-44.1f, 0.45f, -55.8f), new Color(0.80f, 0.74f, 0.62f),
                "prop_comfort_ticket"),
            ("cloth_armulet", "Comfort_ClothAmulet", "捡起地上的护身符",
                "庙里求来的红布护身符，边角磨得发白。握在手里有点温度。",
                new Vector3(2.6f, 0.35f, 47.5f), new Color(0.62f, 0.20f, 0.18f),
                "prop_comfort_amulet"),
        };

        foreach (var item in items)
        {
            var node = new World.PickupItemNode { Name = item.NodeName, Position = item.Pos };
            node.Configure(Library.ItemById(item.ItemId), item.Prompt, item.Notice, item.ItemId);
            group.AddChild(node);

            var body = new StaticBody3D { Name = item.NodeName + "_Body" };
            body.AddChild(new CollisionShape3D
            {
                Shape = new BoxShape3D { Size = new Vector3(0.45f, 0.45f, 0.45f) },
            });
            node.AddChild(body);

            Node3D? itemRoot = InstantiateSiteAsset(PropAssetDir, item.Asset, node,
                item.NodeName + "_Mesh", Vector3.Zero);
            if (itemRoot != null)
            {
                OverrideAllSiteAssetMaterials(itemRoot,
                    GeometryKit.Solid(item.NodeName + "_Mat", item.Tint));
            }
            BuiltCount += 2;
        }
    }

    /// <summary>
    /// 环境线索观察点 ×4（GDD §7.2 环境通道）：湖畔反光 / 走廊尽头那扇门 / 公告栏 /
    /// 教学楼天台影。交互即收集，全部是"可现实解释"的假线索；真线索走深交对话。
    /// P0-02：四个点都挪到了它描述的那件东西前面（原来 404 在 40m 外的教学楼下、
    /// 公告栏在南门口），玩家按提示走到点位必须看得见对应的物件。
    /// </summary>
    private void BuildEnvironmentClues(Node3D campus)
    {
        var group = new Node3D { Name = "EnvironmentClues" };
        campus.AddChild(group);

        Build404Door(campus);
        BuildGatehouseFurniture(campus);

        (string Id, string Name, string Prompt, string Notice, Vector3 Pos)[] spots =
        {
            ("clue_fake_lake", "湖面的反光", "查看湖面",
                "夜里的湖面偶尔亮一下，像手电。走近了看，只是对岸路灯的倒影。",
                new Vector3(-6f, 0.3f, -88.6f)),
            ("clue_fake_404", "走廊尽头的门", "查看尽头那扇门",
                "那扇门总关着。周晚说那屋不住学生——可门缝里明明晾着毛巾。",
                new Vector3(50.45f, 9.0f, -34.45f)),
            ("clue_fake_roster", "公告栏的成绩单", "查看公告栏",
                "成绩单上好像多了一个名字。凑近再看，纸面只有墨渍。",
                new Vector3(8.35f, 0.3f, -46f)),
            ("clue_fake_shadow", "操场边的天台", "望向教学楼天台",
                "头顶好像有人影掠过。抬头只有云，和一只过路的鸟。",
                new Vector3(-14f, 0.3f, -53.2f)),
        };

        foreach (var spot in spots)
        {
            var node = new World.EnvClueNode { Name = "EnvClue_" + spot.Id, Position = spot.Pos };
            node.Configure(spot.Id, spot.Prompt, spot.Notice);
            group.AddChild(node);
            var body = new StaticBody3D { Name = "EnvClueBody_" + spot.Id };
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.2f, 2.0f, 1.2f) } });
            node.AddChild(body);
            // S18b：原来是一块 0.5×0.9 的代码盒悬在 +1.2m，实拍读成"浮空黑牌"（没有立柱）。
            // 换成 Blender 资产 site_clue_stake：插地木牌 1.56m，pivot 在地面。
            // P0-02：404 那条不插木牌——门本身就是那件东西，走廊里插块牌子反而假。
            if (spot.Id != "clue_fake_404")
            {
                MeshInstance3D? marker = InstantiateSiteMesh("site_clue_stake", node,
                    "EnvClueMark_" + spot.Id, Vector3.Zero);
                if (marker != null)
                    ApplySharedKitMaterial(marker, "clue_stake");
                BuiltCount += 1;
            }
            BuiltCount += 2;
        }
    }

    /// <summary>场景内容库（27 资产，P2 物化；headless 自检与 GUI 运行期共用）。</summary>
    public ContentLibrary Library { get; private set; } = null!;

    /// <summary>
    /// 自检走点（P1-4 校园重排新主线：出生点 → 东门内 → 龙门路 → 校友广场 → 蓝田路 →
    /// 图书馆 → 三栋教学楼南侧步道 → 田径场），y=地面；数值取 World.CampusLayout / 冻结表 v1.1。
    /// 旧 5 点表（南门→主干道→教学楼→回主干道→宿舍）已随校园重排作废。
    /// </summary>
    public Vector3[] Waypoints { get; } = new Vector3[]
    {
        new(47.80f, 0, 34.60f),   // 东门内（龙门路南段，东门门线 z=36.89 内侧约 2.3 m；开口 x[45.42,50.66]）
        new(46.98f, 0, 20.00f),   // 龙门路中段（中心线 x=46.98，带 x[45.425,48.535]）
        new(46.98f, 0, 4.90f),    // 龙门路北端（z 4.28 抵校友广场）
        new(40.08f, 0, 0.69f),    // 校友广场中心（椭圆环 10.68×7.57）
        new(34.50f, 0, -0.50f),   // 校友广场西侧／桂花园北侧（转入蓝田路）
        new(2.14f, 0, -4.46f),    // 蓝田路中点（中心线 z=-4.46，带 x[-41.15,45.42]）
        new(-23.58f, 0, -5.00f),  // 图书馆南门廊前（蓝田路北缘，门廊 x[-26.78,-20.38]）
        new(-17.44f, 0, -4.46f),  // 蓝田路→鸿文楼/腾文楼间通道口（gap x[-18.30,-16.58] 中线）
        new(-17.44f, 0, 0.00f),   // 鸿文/腾文楼间通道北口（桂花园带，避开楼角）
        new(-17.44f, 0, 6.02f),   // 三栋教学楼南侧步道（中心线 z=6.02，宽 2.72）
        new(-17.44f, 0, 10.00f),  // 田径场北缘（田径场 z[7.38,32.62] 内）
    };

    public override void _Ready()
    {
        // 输入动作先注册：移动/跳跃/蹲/交互不再依赖硬编码物理键（可改键/手柄的前置）
        Core.InputActions.EnsureRegistered();

        // PERF-02：移动端锁 60fps。RMX5010 是 120Hz 屏，不锁时 GPU/CPU 会按 120
        // 帧空转，5 分钟即 Thermal 3；120Hz 原生刷新留到 PERF-03 单独做。
        if (OS.HasFeature("mobile"))
            Engine.MaxFps = 60;

        // P9-D3（2026-11-18）：GUI 启动时在 HUD 建造前读入字号档/高对比/动效；
        // headless 自检与审计不读，保持 100%/标准/动效开的可复现基线。
        // 截图门控（--p1e-shot/--p9-shot）同样跳过，否则玩家本地设置会污染对照图。
        bool screenshotRun = false;
        if (Core.DevMode.Enabled)
        {
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--p1e-shot" || arg == "--p9-shot" || arg == "--p1g-shot" || arg == "--p1d-dorm"
                    || arg == "--p1h-hall" || arg == "--p1i-uniform" || arg == "--p1lib-shot"
                    || arg == "--p1site-shot" || arg == "--s21-shot" || arg == "--s22-shot"
                    || arg == "--hero-closeup-shot" || arg == "--art01-shot")
                {
                    screenshotRun = true;
                    _screenshotRun = true;
                    break;
                }
            }
        }
        if (DisplayServer.GetName() != "headless" && !screenshotRun)
        {
            UI.HudTheme.LoadPersistedAccessibility();
            UI.UiSettings.LoadView();
            UI.UiSettings.LoadAudio();
            // CTL-04：改键表在建场景/接玩家之前生效，首帧起就用玩家键位。
            UI.UiSettings.LoadKeyBindings();
            Core.InputActions.ApplyKeyBindings(Core.KeyBindingRules.Snapshot());
            World.AudioSettings.Apply();
            // HQ-10：GUI 建造环境前读画质档；缺配置回退 Medium，截图/自检不读玩家档。
            // VIS-01：允许 `--quality=Low|Medium|High` 临时覆盖，做同机位 A/B 基准，
            // 不改玩家持久化配置。
            string? qualityOverride = null;
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                const string prefix = "--quality=";
                if (arg.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
                    qualityOverride = arg[prefix.Length..];
            }

            bool qualityLoaded = UI.UiSettings.TryLoadQuality(
                out World.VisualQuality savedQuality);
            if (qualityOverride != null)
            {
                World.VisualQualitySettings.Current = World.VisualQualitySettings.Parse(
                    qualityOverride, World.VisualQualitySettings.Default);
                GD.Print($"[HQ-10] quality={World.VisualQualitySettings.Current} source=cli");
            }
            else
            {
                if (qualityLoaded)
                    World.VisualQualitySettings.Current = savedQuality;
                GD.Print($"[HQ-10] quality={World.VisualQualitySettings.Current} " +
                         $"persisted={qualityLoaded}");
            }
        }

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
            // 发布构建的 headless 启动不跑任何自检/审计入口（截图参数也走不到这里）
            if (!Core.DevMode.Enabled)
            {
                GD.Print("[Dev] release 构建：跳过 headless 自检入口");
                return;
            }

            // 自检/审计进程绝不触碰玩家真档：存档根目录重定向到独立沙箱。
            string selftestSaves = System.IO.Path.Combine(
                ProjectSettings.GlobalizePath("user://"), "selftest_saves");
            if (System.IO.Directory.Exists(selftestSaves))
                System.IO.Directory.Delete(selftestSaves, true);
            System.IO.Directory.CreateDirectory(selftestSaves);
            SaveSystem.DebugRootOverride = selftestSaves;

            if (!DevToolLoader.TryDispatchHeadless(this, MountRuntimeSystems,
                    OS.GetCmdlineUserArgs()))
            {
                GD.PrintErr("[Dev] DevTools 入口不可用；headless 自检/审计退出。");
                GetTree().Quit(2);
            }
        }
        else if (!Core.DevMode.Enabled)
        {
            // 发布构建：只装正式运行栈，不认任何取证/自检参数
            MountRuntimeSystems();
        }
        else if (!DevToolLoader.TryDispatchGui(this, MountRuntimeSystems,
                     OS.GetCmdlineUserArgs()))
        {
            // 无 dev 参数或 DevTools 未构建：纯 GUI 运行态装配（Unity CreateSystems/CreateUI
            // 的 spike 子集；GameManager/Time/压力/理智 + 背包/交互 + HUD）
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
    /// 前——对话跑腿选项恒不可见不可选（候批注记路径）；后——周晚/李笑/赵蕾的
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

        // v0.2 序章：新开局第一次进 Playing 播一次（校门→教务处→203→第一夜）
        var prologue = new DormitoryNotes.World.PrologueDirector { Name = "PrologueDirector" };
        prologue.Configure(dialogue, Library.DialogueById("dlg_prologue"));
        AddChild(prologue);

        // T7 #2（2026-12-16）：「领被褥」场从自动播的叙述场改为宿舍楼前 NPC_Logistics（后勤老师）交互——
        // 默认对话 dlg_issue_supplies，原 SuppliesSceneDirector 已删；播完由 HookRewards 记钩子。
        // v0.2 第六天放学：传达室接家里电话（T7 并入通用一次性叙述场导演，原 PhoneHomeSceneDirector 已删）
        AddStoryScene(this, dialogue, Library, "dlg_phone_home", 6, TimePeriod.FreeTime, "老陈", "PhoneHomeScene");

        // v0.2 第二批 day4–9 其余五场（通用一次性叙述场）
        AddStoryScene(this, dialogue, Library, "dlg_midterm_day", 4, TimePeriod.FreeTime, "陈晨", "MidtermScene");
        AddStoryScene(this, dialogue, Library, "dlg_score_board", 5, TimePeriod.FreeTime, "周晚", "ScoreBoardScene");
        AddStoryScene(this, dialogue, Library, "dlg_term_end_night", 7, TimePeriod.LightsOut, "周晚", "TermEndNightScene");
        AddStoryScene(this, dialogue, Library, "dlg_winter_leave", 8, TimePeriod.Dawn, "赵蕾", "WinterLeaveScene");
        AddStoryScene(this, dialogue, Library, "dlg_winter_return", 9, TimePeriod.Dawn, "周晚", "WinterReturnScene");
        AddStoryScene(this, dialogue, Library, "dlg_term_start", 10, TimePeriod.Dawn, "周晚", "TermStartScene");
        AddStoryScene(this, dialogue, Library, "dlg_blackout", 11, TimePeriod.EveningStudy, "周晚", "BlackoutScene");
        AddStoryScene(this, dialogue, Library, "dlg_first_mock", 12, TimePeriod.MorningClass, "监考老师", "FirstMockScene");
        AddStoryScene(this, dialogue, Library, "dlg_mock_score", 13, TimePeriod.FreeTime, "孙玉梅", "MockScoreScene");
        AddStoryScene(this, dialogue, Library, "dlg_knee", 14, TimePeriod.AfternoonClass, "赵蕾", "KneeScene");
        AddStoryScene(this, dialogue, Library, "dlg_parent_meeting", 15, TimePeriod.AfternoonClass, "老陈", "ParentMeetingScene");
        AddStoryScene(this, dialogue, Library, "dlg_graduation_photo", 17, TimePeriod.AfternoonClass, "周晚", "GraduationPhotoScene");
        AddStoryScene(this, dialogue, Library, "dlg_second_mock", 16, TimePeriod.FreeTime, "孙玉梅", "SecondMockScene");
        AddStoryScene(this, dialogue, Library, "dlg_gaokao_day1", 19, TimePeriod.Dawn, "老陈", "GaokaoDay1Scene");
        AddStoryScene(this, dialogue, Library, "dlg_gaokao_day2", 20, TimePeriod.AfternoonClass, "周晚", "GaokaoDay2Scene");
        AddStoryScene(this, dialogue, Library, "dlg_last_day", 21, TimePeriod.MorningClass, "孙玉梅", "LastDayScene");

        // P0-19 每日一事件：每天清晨播一条"今天学校里有什么事"（内容见 DailyEventRules）
        AddChild(new DormitoryNotes.World.DailyEventDirector { Name = "DailyEventDirector" });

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

        // 开机启动画面（2026-12-07）：静帧主视觉 + 引擎内缓推，盖在主菜单上方播一遍后自毁。
        // headless 自检/审计与截图门控不装——五门禁读数与对照图不受影响。
        if (DisplayServer.GetName() != "headless" && !_screenshotRun)
            UI.BootSplash.Attach(panels);

        // 玩家快捷键面板：J 任务 / M 地图 / O 设置 / F1 操作说明。
        // 建在 PausePanel 之后，保证从暂停/主菜单打开时压在最上层。
        var mapPanel = new UI.MapPanel { Name = "MapPanelNode" };
        mapPanel.Build(panels, quest);
        var questLog = new UI.QuestLogPanel { Name = "QuestLogPanelNode" };
        questLog.Build(panels, quest);
        var helpPanel = new UI.HelpPanel { Name = "HelpPanelNode" };
        helpPanel.Build(panels);
        AddChild(new UI.HudHotkeys
        {
            Name = "HudHotkeys",
            QuestLog = questLog,
            Map = mapPanel,
            Settings = settings,
            Help = helpPanel,
        });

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
        if (_perfNoShadows)
            sun.ShadowEnabled = false;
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

        // WO-02：校门/广场黄昏填光。参考图前景地面与门柱有暖色落光，
        // 只靠立面填光时越肩机位前 40m 全黑。无阴影、能量由 warm 驱动，白天为 0。
        var duskPlazaFill = new OmniLight3D
        {
            Name = "DuskPlazaFill",
            Position = new Vector3(0f, 7f, 18f),
            LightColor = new Color(1.00f, 0.62f, 0.38f),
            LightEnergy = 0f,
            ShadowEnabled = false,
            OmniRange = 60f,
            LightSpecular = 0f,
        };
        AddChild(duskPlazaFill);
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
        if (_perfNoFog)
        {
            environment.FogEnabled = false;
            environment.VolumetricFogEnabled = false;
        }
        if (_perfNoGlow)
            environment.GlowEnabled = false;
        if (_perfNoSsao)
        {
            environment.SsaoEnabled = false;
            environment.SsilEnabled = false;
        }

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
        // WO-03 / VIS-02：PC Medium/High 挂全屏后期（调色/暗角/颗粒/色差）；
        // Low 只留天空/tonemap。HUD 在 CanvasLayer 1，不受影响。
        if (World.VisualQualitySettings.PostGradeEnabled
            && !_perfNoPostGrade
            && !OS.HasFeature("mobile"))
            AddChild(new World.PostGradeOverlay { Name = "PostGradeOverlay" });
        GD.Print($"[P9] sky={(sky != null ? "shader" : "fallback")} " +
                 $"background={worldEnv.Environment.BackgroundMode} " +
                 $"tonemap={worldEnv.Environment.TonemapMode}");
    }

    // —— 校园（纯色盒/柱 + 同尺寸静态碰撞，随建随挂） ——

    private void BuildCampus()
    {
        var campus = new Node3D { Name = "Campus" };
        AddChild(campus);

        // S10：教学楼视觉簇容器；缩放已撤销（见字段注释），变换为单位阵。
        _teachingScaleRoot = new Node3D
        {
            Name = "TeachingScaleRoot",
            Position = new Vector3(TeachingScaleOffsetX, 0f, 0f),
            Scale = new Vector3(TeachingScale, TeachingScale, 1f),
        };
        campus.AddChild(_teachingScaleRoot);

        // 地表与主干道
        // S15（2026-11-30）：视觉几何换成 Blender 模块（assets/art/models/site/），
        // 代码只保留碰撞盒（Ground_Collider 仍是 P1a 行走唯一真源）与按网格铺装。
        // P1-2（2026-12-30 校园重排）：碰撞按真源 CampusLayout 扩界到 x∈[-112,76]、z∈[-135,44]
        // （188×179 m，中心 (-18,-45.5)）；y 厚度/位置保持原逻辑（0.2 厚 @ y=-0.1，顶面 0.00）。
        // P3-1（2027-01-01）：视觉地面同步铺满 188×179（4m 地砖 47×45=2115 件，顶 y=0），
        // 补齐原 120×170 之外的东侧 x60–76、南侧 z35–44 缺口；P2-1 临时补丁 EastGateGroundPatch
        // （仅 z[35,36.89]）被全幅 Ground 同高覆盖（会 z-fight）→ 删除，由 Ground 一体承担。
        campus.AddChild(GeometryKit.StaticBox("Ground_Collider",
            new Vector3(CampusLayout.GroundWidth, 0.2f, CampusLayout.GroundDepth),
            new Vector3(CampusLayout.GroundCenterX, -0.1f, CampusLayout.GroundCenterZ)));
        Material groundGrass = GeometryKit.GroundGrass("GroundGrass");
        // P3-1：草地世界空间 shader 的「主路两侧踩踏带」参数从旧主轴(x=0,z[−87,2])改到新龙门路；
        // 不换材质实例、不改 shader（AUD-715/401 仍认同一共享实例 + albedo/macro_noise uniform）。
        if (groundGrass is ShaderMaterial groundShader)
        {
            CampusRect lmGrass = CampusLayout.LongMenRoad.Bounds;
            groundShader.SetShaderParameter("road_center_x", CampusLayout.LongMenRoad.CenterLine);
            groundShader.SetShaderParameter("road_half_width", lmGrass.Width * 0.5f);
            groundShader.SetShaderParameter("road_wear_width", 1.8f);
            groundShader.SetShaderParameter("road_z_min", lmGrass.MinZ);
            groundShader.SetShaderParameter("road_z_max", lmGrass.MaxZ);
        }
        CampusRect groundRect = CampusLayout.GroundBounds;
        SiteTiles.Field(campus, "Ground", "site_ground_tile",
            new Rect2(groundRect.MinX, groundRect.MinZ, groundRect.Width, groundRect.Depth),
            0f, 4f, 4f, groundGrass);
        BuiltCount += 1;
        // ── P1-3（2026-12-30 校园重排）：旧主轴碰撞 / 旧主轴路面停用 + 龙门路主段碰撞 ──
        // 「名沿用、语义已变」：MainRoad_Collider 节点名保留（审计 AUD-726 / 场景接线按名取用），
        // 语义由旧「南门→主干道 6×89 @ (0,0.03,-42.5)」改为 CampusLayout.LongMenRoad（龙门路主段：
        // x=46.98、z 4.28→36.89、宽 3.11；顶面 0.06 沿用旧主路口径，厚 0.06，仍直挂 Campus）。
        // 旧主轴碰撞（x∈[-3,3]、z∈[-87,2]）随本行替换停用。
        // P3-1：旧主轴路面视觉（MainRoad 铺装 / 路面天气化 / 标线 / 路缘石与篦子）按新路网重铺，
        // 见 BuildRelayoutRoads（龙门路同名节点 `MainRoad` 沿用，语义已变为龙门路主段）。
        CampusRect longMenRoad = CampusLayout.LongMenRoad.Bounds;
        campus.AddChild(GeometryKit.StaticBox("MainRoad_Collider",
            new Vector3(longMenRoad.Width, CampusLayout.RoadColliderThickness, longMenRoad.Depth),
            new Vector3(longMenRoad.CenterX,
                CampusLayout.RoadColliderTopY - CampusLayout.RoadColliderThickness * 0.5f,
                longMenRoad.CenterZ)));
        BuildRelayoutSkeleton(campus);
        BuildRelayoutRoads(campus);

        // D16：主干道按源仓改用 CC0 Asphalt009。源仓 4 个停车场（-22,-44 / -52,-14 /
        // 22,-44 / 52,-14）在 spike 未建几何；保留西侧最近一处（源 -52,-14 线性映射到
        // -34.7,-58.8）的 10×7m 停车坪，承载程序化 T_Asphalt，保证 AUD-401 的 11 张贴图
        // 仍全部有真实 Mesh 使用（不是空挂材质）。
        // B4e（2026-12-24）：停车坪 + 另 6 件铺地（二三号步道 / 停车场沥青面 / 校门地坪 /
        // 前庭垫层）改 Blender 真模套件 paving_real_s67.glb；根名/坐标/共享材质不变。
        // 停车坪碰撞仍由 Slab 的 StaticBox（ParkingPad_Collider）承担。
        StandardMaterial3D parkingPadMat = GeometryKit.Textured("ParkingAsphalt",
            SurfaceTextures.Asphalt, new Vector3(10f / 3f, 7f / 3f, 1f));
        Slab(campus, "ParkingPad", new Vector3(10, 0.06f, 7), new Vector3(-34.7f, 0.03f, -58.8f));
        var pavingKit = InstantiateKitAsset(SiteAssetDir, campus, "paving_real_s67",
            "PavingRealKit");
        if (pavingKit == null)
        {
            GD.PushError("B4e paving_real_s67 glb 未导入：停车坪/步道/地坪缺失");
        }
        else
        {
            AdoptKitMesh(pavingKit, "ParkingPad", campus, parkingPadMat,
                new Vector3(-34.7f, 0.03f, -58.8f));
        }

        // 南门（门柱×2 + 横梁）——参考图的校门不是横梁门，而是右侧一整块
        // 石质竖碑「第一中学」+ 左侧铁栅。横梁只保留节点名与碰撞（AUD-431），
        // 不建可见网格；右门柱视觉由竖碑取代，左柱保留但改石质。
        // P2-1（2026-12-30 校园重排）：整组（含石帽/石座/灯头/铁栅/冷天光/字位）随东门迁至
        // CampusLayout.EastGate* 派生新址（门线 z=36.89、开口 x[45.42,50.66]、朝南门外 +z）；
        // 门柱/柱脚全部落在开口净宽之外，旧南门 x≈0 / z≈0 坐标作废。
        StandardMaterial3D gateConcrete = GeometryKit.TexturedAsset("GateConcrete",
            Cc0SurfaceTextures.Concrete030, new Vector3(2.7f, 0.8f, 0.2f),
            new Color(0.96f, 0.97f, 1f));

        // ART-02：门柱原先用 Cement 6×10 平铺，近景读成电视雪花；
        // 改成带粗糙度的平滑石色，保留轻微冷灰差，不再用高频噪声贴图。
        StandardMaterial3D granite = GeometryKit.Solid("SouthGateGraniteSmooth",
            new Color(0.47f, 0.48f, 0.49f));
        granite.Roughness = 0.92f;
        granite.Metallic = 0f;

        StandardMaterial3D postStone = GeometryKit.Solid("SouthGatePostStoneSmooth",
            new Color(0.45f, 0.46f, 0.47f));
        postStone.Roughness = 0.94f;
        postStone.Metallic = 0f;

        StandardMaterial3D gateCap = GeometryKit.Solid("SouthGateCapStoneSmooth",
            new Color(0.43f, 0.44f, 0.45f));
        gateCap.Roughness = 0.90f;
        gateCap.Metallic = 0f;

        Pillar(campus, "SouthGate_PostL", new Vector3(0.82f, 3.30f, 0.82f),
            new Vector3(CampusLayout.SouthGatePostLX, 1.65f, CampusLayout.SouthGatePostLZ));
        // S29：左柱柱帽/柱础 + 名碑压顶/碑座收进 site_south_gate_stone.glb（4 mesh）。
        // 整组以 campus 原点为 pivot；节点名保持 SouthGate_*，layer 32 隔离在下面统一设置。
        // P2-1：GLB 四件柱帽/柱基烘死旧南门坐标（PostL −8,1.5 / 名碑 6.2,0，相对旧门原点）；
        // 新东门 PostL↔名碑间距（9.50 m）≠ 旧间距（14.20 m），按件平移对齐到新柱位/碑位
        // （只改子节点 Position，不改资产/网格/节点名；材质与 layer 32 口径不变）。
        var gateStone = InstantiateSiteAsset(SiteAssetDir, "site_south_gate_stone", campus,
            "Vis_SouthGateStone", Vector3.Zero);
        if (gateStone != null)
        {
            OverrideSiteAssetMaterial(gateStone, "SouthGate_PostL_Cap", gateCap);
            OverrideSiteAssetMaterial(gateStone, "SouthGate_PostL_Base", gateCap);
            OverrideSiteAssetMaterial(gateStone, "SouthGate_NameCap", granite);
            OverrideSiteAssetMaterial(gateStone, "SouthGate_NameBase", granite);
            RelocateGateStonePiece(gateStone, "SouthGate_PostL_Cap",
                CampusLayout.SouthGatePostLX, CampusLayout.SouthGatePostLZ,
                CampusLayout.SouthGateStoneBakedPostLX, CampusLayout.SouthGateStoneBakedPostLZ);
            RelocateGateStonePiece(gateStone, "SouthGate_PostL_Base",
                CampusLayout.SouthGatePostLX, CampusLayout.SouthGatePostLZ,
                CampusLayout.SouthGateStoneBakedPostLX, CampusLayout.SouthGateStoneBakedPostLZ);
            RelocateGateStonePiece(gateStone, "SouthGate_NameCap",
                CampusLayout.SouthGateNamePylonX, CampusLayout.SouthGateNamePylonZ,
                CampusLayout.SouthGateStoneBakedNameX, CampusLayout.SouthGateStoneBakedNameZ);
            RelocateGateStonePiece(gateStone, "SouthGate_NameBase",
                CampusLayout.SouthGateNamePylonX, CampusLayout.SouthGateNamePylonZ,
                CampusLayout.SouthGateStoneBakedNameX, CampusLayout.SouthGateStoneBakedNameZ);
        }
        // 参考图左侧是较矮的灯柱式门柱：柱顶一盏暖灯，不参与主体剪影。
        // B4d（2026-12-24）：左门柱 / 名碑 / 灯头 3 件可见盒改 Blender 真模套件
        // south_gate_real_s66.glb（先入树后摘 kit；碰撞仍由 Pillar 同名 StaticBox 承担，
        // 灯头保留 layer 32 + 不投影 + 共享 GatePostLampGlow 常亮材质，P1a 4227 读它）。
        var gateKit = InstantiateKitAsset(SiteAssetDir, campus, "south_gate_real_s66",
            "SouthGateRealKit");
        if (gateKit == null)
        {
            GD.PushError("B4d south_gate_real_s66 glb 未导入：门柱/名碑/灯头缺失");
        }
        else
        {
            AdoptKitMesh(gateKit, "SouthGate_PostL", campus, postStone,
                new Vector3(CampusLayout.SouthGatePostLX, 1.65f, CampusLayout.SouthGatePostLZ));
            AdoptKitMesh(gateKit, "SouthGate_NamePylon", campus, GeometryKit.Solid("SouthGatePylonBoard", new Color(1f, 1f, 1f)),
                new Vector3(CampusLayout.SouthGateNamePylonX, 2.45f, CampusLayout.SouthGateNamePylonZ));
            MeshInstance3D? lampHead = AdoptKitMesh(gateKit, "SouthGate_PostL_Lamp", campus,
                GeometryKit.Glow("GatePostLampGlow", new Color("ffe2ae"), 1.7f),
                new Vector3(CampusLayout.SouthGatePostLX, 3.60f, CampusLayout.SouthGatePostLZ));
            if (lampHead != null)
            {
                lampHead.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                lampHead.Layers = 32;
            }
            ReleaseKitRoot(gateKit);
        }
        campus.AddChild(new OmniLight3D
        {
            Name = "SouthGate_PostL_Light",
            Position = new Vector3(CampusLayout.SouthGatePostLX, 3.48f, CampusLayout.SouthGatePostLZ),
            LightColor = new Color("ffd9a4"),
            LightEnergy = 1.1f,
            OmniRange = 5.5f,
            ShadowEnabled = false,
        });
        // 右柱隐藏视觉、仅碰撞：P2-1 贴东门开口东缘外（开口净宽内不设任何碰撞）。
        campus.AddChild(new Node3D
        {
            Name = "SouthGate_PostR",
            Position = new Vector3(CampusLayout.SouthGatePostRX, 1.6f, CampusLayout.SouthGatePostRZ),
        });
        campus.AddChild(GeometryKit.StaticBox("SouthGate_PostR_Collider",
            new Vector3(0.8f, 3.2f, 0.8f),
            new Vector3(CampusLayout.SouthGatePostRX, 1.6f, CampusLayout.SouthGatePostRZ)));

        campus.AddChild(new Node3D
        {
            Name = "SouthGate_Beam",
            Position = new Vector3(CampusLayout.SouthGateBeamX, CampusLayout.SouthGateBeamY, CampusLayout.SouthGateBeamZ),
        });
        campus.AddChild(GeometryKit.StaticBox("SouthGate_Beam_Collider",
            new Vector3(10.8f, 0.6f, 0.8f),
            new Vector3(CampusLayout.SouthGateBeamX, CampusLayout.SouthGateBeamY, CampusLayout.SouthGateBeamZ)));
        // GateConcrete 贴图必须仍有一张 MeshInstance 账（AUD-402/552）；参考图无横梁，
        // 用不可见梁体承载材质，可见网格保持为空。
        var beamMesh = GeometryKit.Box("SouthGate_BeamMesh", new Vector3(10.8f, 0.6f, 0.8f),
            new Vector3(CampusLayout.SouthGateBeamX, CampusLayout.SouthGateBeamY, CampusLayout.SouthGateBeamZ), gateConcrete);
        beamMesh.Visible = false;
        campus.AddChild(beamMesh);

        // M7X：参考图右侧竖碑是近景框柱，但碑顶低于人物头顶；当前 5.6m 会顶到画面上沿，
        // 收到 4.9m，加宽到 1.7×1.7，字面同步缩小，保留“近景大碑”而不抢人物。
        Pillar(campus, "SouthGate_NamePylon", new Vector3(1.70f, 4.90f, 1.70f),
            new Vector3(CampusLayout.SouthGateNamePylonX, 2.45f, CampusLayout.SouthGateNamePylonZ));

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
        // S29：四件石作与门柱/名碑一样只吃冷天光（layer 32）。
        if (gateStone != null)
        {
            foreach (Node stoneNode in gateStone.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (stoneNode is GeometryInstance3D stone)
                    stone.Layers = 32;
            }
            if (gateStone is GeometryInstance3D gateStoneMesh)
                gateStoneMesh.Layers = 32;
        }
        campus.AddChild(new OmniLight3D
        {
            Name = "SouthGateCoolFill",
            Position = new Vector3(CampusLayout.SouthGateCoolFillX, CampusLayout.SouthGateCoolFillY, CampusLayout.SouthGateCoolFillZ),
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
            Position = new Vector3(CampusLayout.SouthGateNamePylonX, 2.43f, CampusLayout.SouthGateVerticalNameZ),
            FontSize = 76,
            PixelSize = 0.0054f,
            Modulate = new Color(0.19f, 0.18f, 0.17f),
            Billboard = BaseMaterial3D.BillboardModeEnum.Disabled, Visible = false, // V5e：「第一中学」竖排字形由名碑 +Z 面凹刻承担；节点/文案保留（无 AUD/P1a 锁）
        };
        campus.AddChild(pylonSign);

        // 左侧铁栅（视觉件，不给碰撞；开口留在中央 x[45.42,50.66]）。
        // S28：11 根立杆 + 上下横挡合成 site_south_gate_iron.glb（单 mesh），
        // 运行时换回共享 SouthGateIron；根名仍为 SouthGate_IronPanel。
        // P2-1：改贴门楼西柱外侧（CampusLayout.SouthGateIron*，不侵入开口净宽）。
        var iron = GeometryKit.Solid("SouthGateIron", new Color(0.11f, 0.12f, 0.13f));
        iron.Metallic = 0.72f;
        iron.Roughness = 0.52f;
        var ironPanel = InstantiateSiteAsset(SiteAssetDir, "site_south_gate_iron", campus,
            "SouthGate_IronPanel", new Vector3(CampusLayout.SouthGateIronX, 0f, CampusLayout.SouthGateIronZ));
        if (ironPanel != null)
            OverrideAllSiteAssetMaterials(ironPanel, iron);

        // 教学楼（西）+ 食堂（东）+ 宿舍楼（东北）
        // 第三轮 B3：教学楼/宿舍楼按源仓 InteriorKit 补正面门洞（1.2×2.4）+ 贴墙内侧
        // 3.2m 门厅过渡；原先 Building() 的整箱碰撞把门洞做成实心，门厅语义区不可达。
        // M7CG（教室样板间）：1F 西端两跨切真窗洞（旧主楼局部 x=-22/-19.4，已随 P2-2 压薄壳 / P2-3 重钉作废，
        // 现行两跨见 CampusLayout.TeachClassroomWindowOffsets）。
        // S10：visualFromAsset=true——外壳视觉三角面跳过（由 teach_shell_*.glb 承担），
        // 碰撞三角面逐面不动；内隔墙/楼梯/吊顶另由 MountTeachInteriorAssets 落位。
        // P2-2（2026-12-31）：主楼按冻结表落位汇文楼（24.00×4.23 @(21.68,2.51)）；碰撞随冻结 AABB
        // 压到 4.23m 进深、不再留旧 12m。
        // P2-3（2026-12-31）：1F 室内迁入新薄壳——
        //   · hallDepth: 0 → 停建 P2-2 遗留的 3.2m 全宽门厅隔墙（把 4.23m 薄壳堵成 2.9m 门厅 + 1m 死角）；
        //     门厅改用 teach_partition.glb 的 0.9m 小门厅 + ClassroomPilot 碰撞（净 2.0×0.9，北隔墙 1.0×2.1 内门）；
        //   · frontOpenings：南立面 1F 切教室两跨真窗洞（新窗阵最西两跨 x 11.08 / 13.68，1.9×1.6，窗台 1.6）。
        var huiWen = CampusLayout.HuiWen;
        float[] huiWinXs = ClassroomWindowCenterX;
        var huiOpenings = new (float X, float Width, float Sill, float Height)[huiWinXs.Length];
        for (int i = 0; i < huiWinXs.Length; i++)
            huiOpenings[i] = (huiWinXs[i], ClassroomWindowWidth, ClassroomWindowSillY, ClassroomWindowHeight);
        BuildingWithDoor(_teachingScaleRoot, "TeachingBuilding",
            new Vector3(huiWen.Width, CampusLayout.TeachShellHeight, huiWen.Depth),
            new Vector3(huiWen.CenterX, 0f, huiWen.CenterZ),
            GeometryKit.BuildingWall("BuildingTeaching", new Color("8f9698"), 1.5f, 3.0f, 0.35f),
            hallDepth: 0f, frontOpenings: huiOpenings, visualFromAsset: true);
        MountTeachShellKit(campus);
        MountTeachInteriorAssets(campus);
        // S13：食堂外壳改 glb（cant_shell.glb）；P2-6（2027-01-01）服务大楼按图放大：
        // 14×4.2×10 @(18,0,-45) → 冻结 14.75×12.03 L 形 @(64.64,0,-15.91)、2 层 8.0m（高度不冻结）。
        // 墙体仍由 cant_shell_wall 改名的 "Canteen" 挂共享 BuildingWall shader（AUD-706）；
        // 碰撞改 BuildCanteenCollider（L 形 6 面外墙 + 南墙正门 1.6×2.4 真洞，BuiltCount +3 沿用）。
        var canteenWall = GeometryKit.BuildingWall("BuildingCanteen", new Color("6e6a60"), 1.2f);
        BuildCanteenCollider(campus);
        MountCanteenShell(campus, canteenWall);
        BuildCanteenDining(campus);
        // E（2026-12-20）外墙观感：宿舍楼开 3m 预制板分缝（panel_scale/strength，
        // 原 WO-05 默认关）并抬高灰泥细节/雨痕权重，打破 20×12m 纯粉平墙。
        var dormWall = GeometryKit.BuildingWall("BuildingDormitory", new Color("bfa99e"), 1.7f,
            panelScale: 3.0f, panelStrength: 0.45f);
        if (dormWall is ShaderMaterial dormWallShader)
        {
            dormWallShader.SetShaderParameter("detail_strength", 0.26f);
            dormWallShader.SetShaderParameter("streak_strength", 0.24f);
            dormWallShader.SetShaderParameter("grain_strength", 0.09f);
        }
        // B1（2026-12-22）：宿舍外壳换 Blender 真模 GLB（dorm_shell_real_s57）。
        // P2-4（2026-12-31）：外壳/碰撞整体迁到冻结新址（CampusLayout.GuangMing：中心 (39.11,-34.45)、
        // 24.65×12×2.52，4 层 12m 沿用 D7）：dorm_shell_real_s57 由 art/src/dorm/build_dorm_compact_p24.py
        // 以 --no-tex 重导——DormitoryBuilding 24.65×12×2.52（墙板内缩 0.08 + 四角壁柱到冻结包络；
        // 南立面正中 1.2×2.4 门洞；20 樘真窗洞：南/北长边各 4 跨×2 排、东西山墙各 1 跨×2 排；不再含旧 3.2m 门厅隔墙），
        // 屋面板 DormitoryBuilding_RoofTrim 24.65×0.6×2.52 @(39.11,12.3,-34.45) footprint = 冻结 AABB；
        // 视觉外壳仍挂共享 BuildingWall shader（AUD-541/706 与 AUD-731 GetAabb() 口径不变），
        // 碰撞三角面仍由 BuildingWithDoor 代码生成：size 24.65×12×2.52 @(39.11,0,-34.45)，墙厚 0.30 →
        // 1F/2F/3F/4F 净空 24.05×1.92（x[27.085,51.135] z[-35.41,-33.49]）；
        // hallDepth=0：停建旧 3.2m 全宽门厅隔墙（新净深仅 1.92m，3.2m 隔墙会穿出北墙并堵死室内；
        // 1F 门厅细分/隔墙/门锚点留 P2-5 按新净深重做，同 P2-3 汇文楼 hallDepth=0 先例）。
        var dormShellKit = InstantiateDormKit(campus, "dorm_shell_real_s57", "DormShellKit");
        Mesh? dormShellMesh = null;
        if (dormShellKit != null)
        {
            foreach (Node shellNode in dormShellKit.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (shellNode is MeshInstance3D shellMi && shellMi.Name.ToString() == "DormitoryBuilding")
                {
                    dormShellMesh = shellMi.Mesh;
                    break;
                }
            }
        }
        if (dormShellMesh == null)
            GD.PushError("B1 dorm_shell_real_s57.glb 缺 DormitoryBuilding mesh（外壳将无视觉）");
        BuildingWithDoor(campus, "DormitoryBuilding",
            new Vector3(CampusLayout.GuangMing.Width, CampusLayout.DormShellHeight, CampusLayout.GuangMing.Depth),
            new Vector3(CampusLayout.GuangMing.CenterX, 0f, CampusLayout.GuangMing.CenterZ),
            dormWall, hallDepth: 0f, visualShellMesh: dormShellMesh);
        var dormRoofTrim = AdoptDormKitMesh(dormShellKit, "DormitoryBuilding_RoofTrim", campus,
            GeometryKit.Solid("RoofTrim", new Color(0.54f, 0.50f, 0.45f)));
        if (dormRoofTrim != null)
            BuiltCount++;
        ReleaseDormKit(dormShellKit);
        BuildDormInterior(campus);
        BuildGroundFloorInterior(campus);
        BuildClassroomPilot(campus);   // M7CG：教学楼 1F 西端教室样板间（世界坐标）
        BuildClinic(campus);           // P0-18：医务室（操场东侧独立小平房）
        BuildBroadcastRoom(campus);    // P0-18：广播室（主干道东侧，屋顶挂喇叭）
        BuildTeachersOffice(campus);   // P0-18：高三办公室（食堂北侧，班主任站位旁）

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
            Vector3 westPos = new Vector3(-6.5f * xScale, 0, westZ);
            if (i == 3)
            {
                // S10b 复看二轮：原映射落点 (-4.333,0,-60.27) 在教学楼 footprint
                // （x[-26,-2]·z[-66,-54]）内，即室内竖了根路灯。按相邻 Lamp_07
                // （同排东侧 z=-68.16）推回室外原设计排布：落到同排西侧步道口
                // （贴 Path_TB2 入口、主体外），节点名/坏灯态/碰撞随件平移。
                westPos = new Vector3(-6.5f * xScale, 0, eastZ);
            }
            // 源仓 BuildStreetlight 手挑 2 盏坏灯（西段 i=3 + 停车场侧）：坏灯只灭灯子物体、
            // 发光片换死灰，杆/灯头/横臂几何与碰撞照旧（P5 补齐坏灯态，判据见 AUD-616）。
            Lamp(campus, $"Lamp_{(i * 2):00}", westPos, 1f,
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
        // B4e：两件改 paving_real_s67.glb（挂 Campus，锚点/材质/计数不变），摘完释放套件根。
        var pathCement2 = GeometryKit.Textured("PathCement2", SurfaceTextures.Cement,
            new Vector3(5, 1, 1));
        var pathCement3 = GeometryKit.Textured("PathCement3", SurfaceTextures.Cement,
            new Vector3(5, 1, 1));
        // P2-2：门口步道接驳新址（三栋薄壳南侧，z 止于步道外缘内 2cm，不越田径场 7.38）。
        AdoptKitMesh(pavingKit, "Path_TB2", campus, pathCement2,
            new Vector3(CampusLayout.HongWen.CenterX, -0.01f, CampusLayout.TeachPathCenterZ));
        Node3D? pathTb3 = AdoptKitMesh(pavingKit, "Path_TB3", campus, pathCement3,
            new Vector3(CampusLayout.TengWen.CenterX, -0.01f, CampusLayout.TeachPathCenterZ));
        if (pathTb3 != null)
            pathTb3.Scale = new Vector3(CampusLayout.TeachTb3PathScaleX, 1f, 1f);
        ReleaseKitRoot(pavingKit);
        BuiltCount += 2;

        // P1f A 块：昼夜光照渲染写回的可见灯件（路灯点光/教学楼走廊灯/夜景窗光覆盖片）
        BuildLightingProps(campus);

        // P1f B 块：判定件生产登记（门锚点/区域体积/区域注册表，不改判定逻辑）
        BuildSceneRegistration(campus);

        // P1f 余项（第 22 批）：OSS-05 雾粒子 GPUFog → GPUParticles3D 重做
        BuildFogParticles(campus);

        // P2 场景接线：六名命名 NPC 按 Unity 摆位数据映射落位（T7 #2 起 + 后勤老师 = 7 名）
        BuildNamedStudents(campus);
        // T7 #2（2026-12-16）：宿舍楼前「领被褥」摊位（长桌 + 被褥捆），配合 NPC_Logistics
        BuildDormSuppliesStation(campus);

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
        // S11：立面装饰资产落位（腰线/壁柱/钟/空调外机/屋顶天线）。
        MountTeachFacadeTrimAssets(campus);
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
        BuildComfortItems(campus);
        BuildSceneContent(campus);
        BuildLake(campus);
        // D16：源仓 BuildTrees 位置表第 5 棵 (-35,0,3) 的旧版直译树（Bark004 的唯一
        // 源仓挂载点；当前源仓已升级外部模型，旧 BuildTree 路径仍保留，按它落一棵）。
        BuildLegacyBarkTree(campus);
        BuildCampusTrees(campus);
        BuildCc0Nature(campus);
        BuildTreeKitV2(campus);
        BuildCc0NatureDetail(campus);
        BuildV1Environment(campus);
        // P1-3：最后统一停用与新骨架冲突的旧布局碰撞（节点/视觉保留，仅清碰撞层+禁形状；见方法注释）
        DisableConflictingOldColliders(campus);
    }

    // ──────────────────────────────────────────────
    // P1-3（2026-12-30 校园重排）：骨架碰撞（仅碰撞与占位；视觉面 P3-1 再接）
    //   数值一律取 CampusLayout（冻结表 v1.1 §3/§9），本文件不写坐标魔法数；非冻结占位尺寸
    //   集中在 CampusLayout（RoadCollider* / BuildingPlaceholder* / GateJambPlaceholder*）。
    //   节点命名（审计 / P1-4 测试按名取用）：
    //     Campus/MainRoad_Collider                     龙门路主段（名沿用、语义已变；原位替换旧主轴）
    //     Campus/RelayoutSkeleton/LanTianRoad_Collider          蓝田路（扣孔子底座北东角）
    //     Campus/RelayoutSkeleton/LanTianRoad_North_Collider    蓝田路北条（扣角后余段）
    //     Campus/RelayoutSkeleton/TeachingSouthWalk_Collider    三栋教学楼南侧步道（按图 2.72 m）
    //     Campus/RelayoutSkeleton/RingRoad_Placeholder          示意环线参考点（无碰撞；0.78 m 缝隙不设通道）
    //     Campus/RelayoutSkeleton/EastGate_Placeholder/EastGate_JambWest_Collider, EastGate_JambEast_Collider
    //     Campus/RelayoutSkeleton/WestGate_Placeholder/WestGate_JambWest_Collider, WestGate_JambEast_Collider
    //     Campus/RelayoutSkeleton/RelayoutBld/RelayoutBld_<Id>_Collider（单块 19 栋）
    //                                         RelayoutBld_Library_Collider_0/_1、RelayoutBld_ServiceBuilding_Collider_0/_1（L 形）
    // ──────────────────────────────────────────────

    /// <summary>P1-3 碰撞板：按 CampusRect 生成 xz 轴对齐 StaticBox（底/顶 y 显式给定）。</summary>
    private static StaticBody3D SkeletonPlate(string name, CampusRect rect, float bottomY, float topY)
        => GeometryKit.StaticBox(name,
            new Vector3(rect.Width, topY - bottomY, rect.Depth),
            new Vector3(rect.CenterX, (bottomY + topY) * 0.5f, rect.CenterZ));

    /// <summary>P1-3 骨架碰撞：龙门路主段（在 BuildCampus 原位替换 MainRoad_Collider）+ 蓝田路 /
    /// 教学南步道 / 示意环线参考点 / 东西门洞占位 / 21 栋建筑占位。只建碰撞，不建视觉几何。</summary>
    private void BuildRelayoutSkeleton(Node3D campus)
    {
        var skeleton = new Node3D { Name = "RelayoutSkeleton" };
        skeleton.SetMeta("note", "P1-3 骨架碰撞（视觉面 P3-1 再接；数值真源 CampusLayout）");
        campus.AddChild(skeleton);
        float roadBottom = CampusLayout.RoadColliderTopY - CampusLayout.RoadColliderThickness;

        // 蓝田路（z=−4.46，x −41.15→45.42，宽 3.11）：扣北东角（与孔子雕像底座相叠角不入道路碰撞）
        CampusLayout.GetLanTianRoadCollisionRects(out CampusRect lanTianMain, out CampusRect lanTianNorth);
        skeleton.AddChild(SkeletonPlate("LanTianRoad_Collider", lanTianMain,
            roadBottom, CampusLayout.RoadColliderTopY));
        if (lanTianNorth.Width > 0f && lanTianNorth.Depth > 0f)
            skeleton.AddChild(SkeletonPlate("LanTianRoad_North_Collider", lanTianNorth,
                roadBottom, CampusLayout.RoadColliderTopY));

        // 三栋教学楼南侧步道（z=6.02，x −42.32→33.78，按图宽 2.72 m；U4 不套 ≥3 m 线）
        skeleton.AddChild(SkeletonPlate("TeachingSouthWalk_Collider", CampusLayout.TeachingSouthWalk.Bounds,
            roadBottom, CampusLayout.RoadColliderTopY));

        // 示意环线（冻结表 §3.4 折线）：仅占位/参考点，不建碰撞——U3：服务大楼与东北水体 0.78 m 缝隙不设通道
        var ring = new Node3D { Name = "RingRoad_Placeholder" };
        ring.SetMeta("note", "示意环线（冻结表 §3.4）仅占位/参考，无碰撞；0.78 m 缝隙不设通行（U3）");
        IReadOnlyList<CampusPoint> ringPts = CampusLayout.RingRoad.Points;
        for (int i = 0; i < ringPts.Count; i++)
        {
            var pt = new Node3D
            {
                Name = $"RingRoad_Ref_{i:00}",
                Position = new Vector3(ringPts[i].X, 0f, ringPts[i].Z),
            };
            pt.SetMeta("index", i);
            ring.AddChild(pt);
        }
        skeleton.AddChild(ring);

        // 东门 / 西门洞口占位：侧柱占位只在开口之外，洞口内净空不挡人（视觉与最终墙体 P2-1 / P3-6）
        BuildGateOpeningPlaceholder(skeleton, CampusLayout.EastGate, "EastGate_Placeholder");
        BuildGateOpeningPlaceholder(skeleton, CampusLayout.WestGate, "WestGate_Placeholder");

        // 21 栋建筑占位碰撞（冻结表 §3.1 AABB；L 形：图书馆 2 块、服务大楼 2 块；高度占位 20 m 非冻结）
        // P2-3（2026-12-31）：三栋教学楼已由 P2-2 真壳碰撞（TeachingBuilding*_Collider，墙厚 0.30 + 真门窗洞）
        // 接管，P1-3 的 20m 实心占位盒会把 1F 教室/门厅/走廊整间堵死 → 按 P1-3「停用旧布局碰撞」口径停用
        // （节点留在 RelayoutBld 下按名可查，CollisionLayer/Mask=0、CollisionShape3D.Disabled=true）。
        // P2-4（2026-12-31）：光明院（GuangMing）真壳碰撞 DormitoryBuilding_Collider 已落冻结位
        // （24.65×12×2.52 @(39.11,0,-34.45)，墙厚 0.30 + 正中 1.2×2.4 门洞）→ P1-3 的 20m 实心占位盒
        // RelayoutBld_GuangMing_Collider 同法停用（层/掩码 0、形状 Disabled、节点留树），不留双碰撞。
        var bldGroup = new Node3D { Name = "RelayoutBld" };
        skeleton.AddChild(bldGroup);
        int boxCount = 0;
        foreach (CampusBuilding b in CampusLayout.Buildings)
        {
            StaticBody3D plate;
            if (b.SubRects != null && b.SubRects.Count > 0)
            {
                for (int i = 0; i < b.SubRects.Count; i++)
                {
                    plate = SkeletonPlate($"RelayoutBld_{b.Id}_Collider_{i}", b.SubRects[i],
                        CampusLayout.BuildingPlaceholderBaseY, CampusLayout.BuildingPlaceholderTopY);
                    // P2-6（2027-01-01）：服务大楼（L 形 2 块 20m 实心占位）已由 Canteen_Collider
                    // （14.75×12.03×8.0 L 形外墙 + 南墙正门洞）接管 → 占位盒同法停用（节点留树可查）。
                    // P2-7（2027-01-01）：图书馆（L 形 2 块 20m 实心占位）已由 Library_Collider
                    // （20.77×6.79 L 形外墙 + 南墙正门洞 3.2×3.7 + 楼面/台阶坡道）接管 → 占位盒同法停用。
                    if (b.Id == BuildingId.ServiceBuilding || b.Id == BuildingId.Library)
                    {
                        plate.CollisionLayer = 0;
                        plate.CollisionMask = 0;
                        foreach (Node child in plate.GetChildren())
                        {
                            if (child is CollisionShape3D cs)
                                cs.Disabled = true;
                        }
                    }
                    bldGroup.AddChild(plate);
                    boxCount++;
                }
                continue;
            }
            plate = SkeletonPlate($"RelayoutBld_{b.Id}_Collider", b.Bounds,
                CampusLayout.BuildingPlaceholderBaseY, CampusLayout.BuildingPlaceholderTopY);
            if (b.Id == BuildingId.HuiWen || b.Id == BuildingId.HongWen || b.Id == BuildingId.TengWen
                || b.Id == BuildingId.GuangMing)
            {
                plate.CollisionLayer = 0;
                plate.CollisionMask = 0;
                foreach (Node child in plate.GetChildren())
                {
                    if (child is CollisionShape3D cs)
                        cs.Disabled = true;
                }
            }
            bldGroup.AddChild(plate);
            boxCount++;
        }
        GD.Print($"[P1-3] skeleton built: road_boxes=3 building_boxes={boxCount} ({CampusLayout.Buildings.Count} buildings) " +
                 $"gate_jambs=4 ring_ref={ringPts.Count}");
    }

    /// <summary>P1-3 门洞占位：holder 在门线中心（带开口元数据），两个孩子碰撞盒为开口两侧侧柱
    /// （宽/深/高 = CampusLayout.GateJambPlaceholder*，非冻结占位）；开口 [MinX,MaxX] 内不设任何碰撞。</summary>
    private static void BuildGateOpeningPlaceholder(Node3D parent, CampusGate gate, string nodeName)
    {
        var holder = new Node3D
        {
            Name = nodeName,
            Position = new Vector3(gate.CenterX, 0f, gate.LineZ),
        };
        holder.SetMeta("gate_id", gate.Id.ToString());
        holder.SetMeta("opening_min_x", gate.MinX);
        holder.SetMeta("opening_max_x", gate.MaxX);
        holder.SetMeta("opening_width", gate.Width);
        holder.SetMeta("line_z", gate.LineZ);
        holder.SetMeta("note", "P1-3 门洞占位：洞口内不设碰撞；视觉与最终墙体 P2-1 / P3-6 定稿");
        parent.AddChild(holder);

        float jw = CampusLayout.GateJambPlaceholderWidth;
        float jd = CampusLayout.GateJambPlaceholderDepth;
        float jh = CampusLayout.GateJambPlaceholderHeight;
        // 子盒用相对 holder 的局部坐标（holder 原点 = 门线中心）
        holder.AddChild(GeometryKit.StaticBox($"{gate.Id}Gate_JambWest_Collider",
            new Vector3(jw, jh, jd),
            new Vector3(gate.MinX - jw * 0.5f - gate.CenterX, jh * 0.5f, 0f)));
        holder.AddChild(GeometryKit.StaticBox($"{gate.Id}Gate_JambEast_Collider",
            new Vector3(jw, jh, jd),
            new Vector3(gate.MaxX + jw * 0.5f - gate.CenterX, jh * 0.5f, 0f)));
    }

    /// <summary>
    /// P1-3（2026-12-30）：停用与新骨架冲突的旧布局碰撞（节点/视觉保留，仅清碰撞层 + 禁形状，不改节点名，
    /// 便于后续阶段按名迁移 / 重建）。清单与理由：
    ///  · 旧西 / 东围墙及翻墙残墙（WallCollider_West_* / WallCollider_East_* / LowWallCollider_West / East）：
    ///    旧边界 x=±60 纵切扩界后的校园（x∈[−112,76]），既挡住西门—校园动线（西门 x=−76.38），
    ///    又压在服务大楼（x 57.26→72.02）、体育馆 / 报告厅（x −70.46→−45.42）、红专院 1/2 等新占位上；
    ///    新围墙 P3-6 按 CampusLayout 边界折线与门洞重建（旧围墙视觉留 P3-6 清）。
    ///    旧南 / 北墙（z=51 / z=−135）与南界隐形墙 SouthBoundary 不切新校园主区、不挡东 / 西门洞
    ///    （门线 z=36.89 / 35.72），本阶段保留作世界边缘兜底（P3-6 一并重建）。
    ///  · P1-3 曾把旧南门传达室组（GuardRoom_Collider / Gatehouse_Counter_Body）与家书拾取体
    ///    （Comfort_FamilyLetter_Body）、包裹立柱（T5bErrandSources/HelpSource_MailParcel/Post）一并停用
    ///    （当时落在蓝田路走廊内）。P2-1 已把它们随东门/传达室迁到 CampusLayout.Gatehouse* 新址并
    ///    恢复碰撞，不再在本清单内——本清单只剩旧西 / 东墙 6 体（P3-6 复位）。
    /// 旧主轴 MainRoad_Collider 不在此表：已在 BuildCampus 原位替换为龙门路主段（名沿用、语义已变）。
    /// 旧主轴视觉（"MainRoad" 铺装 / 天气化 / 标线 / 路缘石）已在 BuildCampus 停用调用，交 P3-1。
    /// </summary>
    private void DisableConflictingOldColliders(Node3D campus)
    {
        var disabled = new List<string>();
        int shapes = 0;

        void DisableBody(StaticBody3D body)
        {
            body.CollisionLayer = 0;
            body.CollisionMask = 0;
            foreach (Node child in body.GetChildren())
            {
                if (child is CollisionShape3D cs)
                {
                    cs.Disabled = true;
                    shapes++;
                }
            }
            disabled.Add(campus.GetPathTo(body).ToString());
        }

        void Walk(Node node)
        {
            foreach (Node child in node.GetChildren())
            {
                if (child is StaticBody3D body)
                {
                    string n = body.Name.ToString();
                    bool oldWestEastWall = n.StartsWith("WallCollider_West_", System.StringComparison.Ordinal)
                                           || n.StartsWith("WallCollider_East_", System.StringComparison.Ordinal)
                                           || n == "LowWallCollider_West"
                                           || n == "LowWallCollider_East";
                    if (oldWestEastWall)
                    {
                        DisableBody(body);
                        continue; // 子节点只有 CollisionShape3D；不再递归
                    }
                }
                Walk(child);
            }
        }

        Walk(campus);
        // P2-6（2027-01-01）：旧东围墙视觉（x=60 墙段 Wall_East_-78 / Wall_East_16、东侧柱列 Pillar_E_Field、
        // 东侧翻墙残墙 BreachShell_East）正好纵穿服务大楼（x 57.265→72.015）1F 室内与南立面——
        // 碰撞已由 P1-3 停用，此处仅把视觉 Visible=false（节点/实例计数不动，AUD-620c/727/728 仍绿），
        // 待 P3-6 按 CampusLayout 新边界折线重建围墙时统一复位。
        var p26HiddenPerimeter = new List<string>();
        foreach (string visName in new[]
                 {
                     "Wall_East_-78", "Wall_East_16", "Pillar_E_Field", "BreachShell_East",
                 })
        {
            if (campus.FindChild(visName, true, false) is Node3D p26Vis)
            {
                p26Vis.Visible = false;
                p26HiddenPerimeter.Add(visName);
            }
        }
        GD.Print($"[P1-3] old-layout colliders disabled bodies={disabled.Count} shapes={shapes} [{string.Join(", ", disabled)}]");
        GD.Print($"[P2-6] old east perimeter visuals hidden count={p26HiddenPerimeter.Count} [{string.Join(", ", p26HiddenPerimeter)}]");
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
    /// 沿墙 z 由 Unity 门 z=26 ↔ spike 墙中心 z=−45 推得（22→−41、16→−35）。
    /// 2026-12-29 任务指引审查·阶段 4（文案-位置冲突）改四处立柱摆位：
    ///   • 占座条 / 作业纸：原沿主干道西缘 (−4.5,−46.2 / −32.2)，文案却写"教学楼步道 /
    ///     讲台抽屉"；改立教学楼南门前步道 Path_Teaching（x −24..−4、z −54..−50）内：
    ///     占座条 (−5.6,−52.0)、作业纸 (−17.6,−52.4)，避开活动点 Rec_Reading (−22,−51.5)、
    ///     配电箱 (−14,−53.4) 与南门 (x≈−14)；提示语由"讲台抽屉 / 作业本"改为"步道柜格"
    ///     （模型是钢柱+木柜 help_source_kit_s61，不是讲台/作业本）。
    ///   • 值日表：文案写"教导处门口"，原柱却在主干道 (−4.5,−24.2)；教导处=二号楼（序章
    ///     "进门左手第二栋楼"），新柱 (−12.2,−66.8) 立二号楼南门口（南墙 z=−68.5 外 1.7m、
    ///     门廊东柱 (−10.75,−67.1) 西 1.4m、门洞东 2m）。
    ///   • 包裹：文案写"去传达室领"，原柱却在宿舍广场 (20,−73.5)（离传达室约 71m）；新柱
    ///     (12.9,−5.4) 贴传达室北墙外（北墙 z=−4.5 外 0.9m、北门洞 x 10.55..11.45 东侧
    ///     1.5m，柜台/领件窗一侧）。
    /// 提示语/时段门控/关闭文案其余逐字（见各行）；构造=Unity 各 Box 尺寸/颜色直译。
    /// </summary>
    private void BuildErrandSources(Node3D campus)
    {
        var library = Library;

        // ── 早餐窗口（食堂西墙，Breakfast 时段；Unity BuildErrandSources 直译）──
        var sources = new Node3D { Name = "ErrandSources" };
        campus.AddChild(sources);

        var window = new Player.ErrandItemSource { Name = "ErrandSource_CanteenWindow" };
        // 源仓 Unity 组 (35.3,0,22)：Frame 0.3 厚占 x 35.15..35.45，食堂墙外表面 35.5
        // （5cm 缝，整体在墙外）。P2-6（2027-01-01）：迁服务大楼西墙（西立面 x=57.265）南段真洞口
        // （局部 z=+4.4 → 世界 z=-11.51；洞 1.4×1.85）；组落 (57.065,0,-11.51)，Frame 占
        // x 56.915..57.215，距墙皮 5cm，命中体在 Canteen_Collider 墙盒(x≥57.265)之外。
        window.Position = new Vector3(CampusLayout.ServiceBreakfastWindowX, 0f,
            CampusLayout.ServiceBreakfastWindowZ);
        window.Configure(library.ItemById("canteen_breakfast")!, 1,
            Core.Data.ContentAssets.ErrandBreakfastId);
        window.SetPromptText("从窗口要一份早餐");
        window.SetAvailablePeriods(new[] { TimePeriod.Breakfast },
            GameConstants.MealTailMinutes); // 与打饭窗口同口径（单源常量）：07:30–07:49 尾巴
        window.SetClosedNotice("窗口收了，餐盘都摞起来了。明天早起再来。");
        window.SetHideAfterCompleted(false);
        sources.AddChild(window); // 先进树再摘 kit：AdoptKitMesh 靠 GlobalTransform 保锚点，未入树会丢位移
        // B3b（2026-12-23）：8 个 BoxMesh 改 Blender 真模套件 errand_breakfast_window_s60
        // （真洞口/叠级窗套/圆角台面/镶板窗扇/暗色内衬背板/菜单牌/卷边纸张/夹子）。
        // 材质仍取 GeometryKit 共享实例；Frame 的 StaticBody3D + BoxShape3D 碰撞语义不动。
        var frame = GeometryKit.Solid("CanteenWindowFrame", new Color(0.44f, 0.42f, 0.38f));
        var tray = GeometryKit.Solid("CanteenWindowTray", new Color(0.72f, 0.7f, 0.64f));
        var dark = GeometryKit.Textured("DoorDark", SurfaceTextures.WindowGlass, new Vector3(1, 1, 1));
        var board = GeometryKit.Solid("BoardFrame", new Color(0.3f, 0.25f, 0.18f));
        var windowBody = new StaticBody3D { Name = "Frame", Position = new Vector3(0, 0.9f, 0) };
        windowBody.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.3f, 1.8f, 2.4f) } });
        window.AddChild(windowBody);

        var windowKit = InstantiateKitAsset(SiteAssetDir, window, "errand_breakfast_window_s60",
            "BreakfastWindowKit");
        if (windowKit != null)
        {
            // FrameMesh 原挂 Frame（局部 0）；其余语义件各自保留原局部锚点直接挂 window。
            AdoptKitMesh(windowKit, "FrameMesh", windowBody, frame);
            AdoptKitMesh(windowKit, "Counter", window, tray);
            AdoptKitMesh(windowKit, "SvcWin_Open_A", window, dark);
            AdoptKitMesh(windowKit, "SvcWin_Jamb_A_L", window, frame);
            AdoptKitMesh(windowKit, "SvcWin_Jamb_A_R", window, frame);
            AdoptKitMesh(windowKit, "SvcWin_Menu_Board", window, GeometryKit.Solid("CanteenWindowBoard", new Color(1f, 1f, 1f)));
            AdoptKitMesh(windowKit, "SvcWin_Menu_Paper1", window, tray);
            AdoptKitMesh(windowKit, "SvcWin_Menu_Paper2", window, tray);
            AdoptKitMesh(windowKit, "SvcWin_Menu_Clips", window, board);
            ReleaseKitRoot(windowKit);
        }
        else
        {
            GD.PushError("B3b 早餐窗口 GLB 缺失，未挂载可见真模：errand_breakfast_window_s60");
        }

        var sign = new Label3D { Name = "WindowSign" }; // 牌匾（Unity GeometryKit.Sign 直译）
        sign.Text = "早餐窗口";
        sign.Position = new Vector3(-0.3f, 2.15f, 0);
        sign.RotationDegrees = new Vector3(0, -90, 0); // 面向 -x=朝主干道（Unity 同向）
        sign.FontSize = 96;
        sign.PixelSize = 0.005f; // ≈0.48m 字高，远处可辨
        sign.Modulate = new Color(0.94f, 0.92f, 0.86f); sign.Visible = false; // V5e：字形由 errand_breakfast_window_s60.glb 内「早餐窗口」字牌承担；节点/文案保留
        window.AddChild(sign);

        BuiltCount++;

        // ── 便当柜（食堂西墙同侧，Lunch 时段；Unity BuildHelpErrandSources 直译）──
        var help = new Node3D { Name = "HelpErrandSources" };
        campus.AddChild(help);
        BuildOneHelpSource(help, "HelpSource_LunchBox",
            new Vector3(CampusLayout.ServiceLunchBoxX, 0f, CampusLayout.ServiceLunchBoxZ),
            library.ItemById("lunch_box")!, 1, Core.Data.ContentAssets.ErrandBringMealId,
            TimePeriod.Lunch, "从柜台上拿一份便当", "便当柜收了。明天午休再来。");
        // 2026-12-29 阶段 4：占座条/作业纸移到教学楼前步道（见方法注释），提示语从讲台/作业本改为步道柜格
        BuildOneHelpSource(help, "HelpSource_SeatTag", new Vector3(-5.6f, 0, -52.0f),
            library.ItemById("seat_tag")!, 1, Core.Data.ContentAssets.ErrandReserveSeatId,
            TimePeriod.NoonBreak, "从步道柜格里抽一张占座条", "占座条发完了。明天午休再来。");
        BuildOneHelpSource(help, "HelpSource_Homework", new Vector3(-17.6f, 0, -52.4f),
            library.ItemById("homework_sheet")!, 1, Core.Data.ContentAssets.ErrandCopyHomeworkId,
            TimePeriod.FreeTime, "从步道柜格里抽一叠空白纸", "作业纸用完了。明天自由活动再来。");

        // ── T5b 两柱（值日表 Dawn / 包裹 EveningStudy；Unity BuildT5bErrandSources 直译）──
        var t5b = new Node3D { Name = "T5bErrandSources" };
        campus.AddChild(t5b);
        // 2026-12-29 阶段 4：值日表回二号楼南门口、包裹回传达室北墙外（与文案"教导处/传达室"一致）
        BuildOneHelpSource(t5b, "HelpSource_DutyRoster", new Vector3(-12.2f, 0, -66.8f),
            library.ItemById("duty_roster")!, 1, Core.Data.ContentAssets.ErrandRosterId,
            TimePeriod.Dawn, "从教导处门口的夹板上抽一沓空白值日表", "表领完了。明儿早起再来。");
        // P2-1：包裹柱随传达室迁到东门新址北墙外（CampusLayout.GatehouseParcel*，非冻结语义锚）；
        // 旧 (12.9,0,-5.4) 落旧南门北墙外 → 作废。
        BuildOneHelpSource(t5b, "HelpSource_MailParcel",
            new Vector3(CampusLayout.GatehouseParcelX, 0f, CampusLayout.GatehouseParcelZ),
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
        post.Position = new Vector3(0, 0.9f, 0);
        node.AddChild(post);

        var cab = GeometryKit.Textured("CabWood", SurfaceTextures.Wood, new Vector3(2, 2, 1));

        // B3c（2026-12-23）：3 个 BoxMesh 改 Blender 真模套件 help_source_kit_s61
        // （倒角钢柱 + 箍环/嵌板、框架木柜、台面板）。先入树再摘 kit：AdoptKitMesh 靠
        // GlobalTransform 保锚点；Post/碰撞与提示/时段/关闭文案语义不动。
        group.AddChild(node); // 先进树再摘 kit
        var helpKit = InstantiateKitAsset(SiteAssetDir, node, "help_source_kit_s61", "HelpSourceKit");
        if (helpKit != null)
        {
            AdoptKitMesh(helpKit, "PostMesh", post, postFrame);
            AdoptKitMesh(helpKit, "Cab_Skirt", node, cab);
            AdoptKitMesh(helpKit, "Cab_Cap", node, cab);
            ReleaseKitRoot(helpKit);
        }
        else
        {
            GD.PushError("B3c 取物立柱 GLB 缺失，未挂载可见真模：help_source_kit_s61");
        }

        BuiltCount++;
    }

    // ──────────────────────────────────────────────
    // 场景件摆位批（2026-11-05 提案逐件落地）
    // ──────────────────────────────────────────────

    /// <summary>
    /// 场景件摆位组。摆位坐标全部来自 reports/archive/legacy/scene-props-placement-proposal-2026-11-05.md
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
        var postFootMat = GeometryKit.Solid("RecSpotPostFoot", new Color(0.40f, 0.39f, 0.36f));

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

            // B3c（2026-12-23）：PostMesh 的 BoxMesh 改 Blender 真模套件 rec_spot_post_s61
            // （倒角木柱 + 箍环/叠级柱帽 + 四面嵌板 + 混凝土柱礅）。先入树再摘 kit 保锚点；
            // SpotPost StaticBody/PostShape 0.3×2.0×0.3 碰撞与招牌/提示语义不动。
            group.AddChild(spot); // 先进树再摘 kit
            var spotKit = InstantiateKitAsset(SiteAssetDir, spot, "rec_spot_post_s61", "RecSpotPostKit");
            if (spotKit != null)
            {
                AdoptKitMesh(spotKit, "PostMesh", post, postMat);
                AdoptKitMesh(spotKit, "SpotPost_Foot", post, postFootMat);
                ReleaseKitRoot(spotKit);
            }
            else
            {
                GD.PushError("B3c 活动点立柱 GLB 缺失，未挂载可见真模：rec_spot_post_s61");
            }
            BuiltCount++;
        }
    }

    /// <summary>
    /// 公共电话（AUD-203；源仓 PropBuilder.BuildPhone 直译）。
    /// 源仓：组 (3,0,37.6) yaw0，Shell 0.9×2.2×0.9 @ 局部 (0,1.1,0)（唯一碰撞体），
    /// 招牌「公共电话」@ (0,2.5,0.46)，组件 World.PhoneBooth，提示「给家里打个电话」。
    /// 提案落位：宿舍门锚 (16,-78.5) 的局部系 Δx=+1、Δz=−5.4（门前 5.4m、东偏 1m）
    /// → (17,0,-73.1)，在广场水磨石内盘（装饰层无碰撞）。
    /// （2026-12-29：包裹柱已从宿舍广场迁回传达室门口，与本亭不再相邻。）
    /// </summary>
    private void BuildPhoneBooth(Node3D group)
    {
        var booth = new World.PhoneBooth { Name = "PhoneBooth" };
        booth.Position = new Vector3(17, 0, -73.1f);
        booth.SetPromptText("给家里打个电话");

        var shellMat = GeometryKit.Solid("PhoneBoothShell", new Color(0.36f, 0.50f, 0.44f));
        // 2026-12-19：23:00 的 p9-v5 里壳体是纯黑剪影（只吃环境光）。给一点自发光把
        // 2006 县中那种「墨绿铁皮电话亭」的色相留在夜色里；量级与窗框自发光同档。
        shellMat.EmissionEnabled = true;
        shellMat.Emission = new Color(0.30f, 0.42f, 0.37f);
        shellMat.EmissionEnergyMultiplier = 0.16f;
        var shell = new StaticBody3D { Name = "Shell" }; // 壳体即碰撞体（源仓唯一碰撞）
        shell.Position = new Vector3(0, 1.1f, 0);
        shell.AddChild(new CollisionShape3D
        {
            Name = "ShellCollider",
            Shape = new BoxShape3D { Size = new Vector3(0.9f, 2.2f, 0.9f) },
        });
        booth.AddChild(shell);

        // D2（2026-12-20）真模电话亭：原 ShellMesh 0.9×2.2×0.9 方盒换成 Blender 真模
        // phone_booth.glb（四角立柱/侧围板+上亮子玻璃/额枋挑檐/招牌板/话机+听筒+按键+螺旋线/
        // 写字台/踢脚板）。碰撞仍由 Shell/ShellCollider（0.9×2.2×0.9）承担，PhoneSign 不动。
        var boothKit = InstantiateSiteAsset(SiteAssetDir, "phone_booth", booth, "PhoneBoothKit",
            Vector3.Zero);
        if (boothKit != null)
        {
            StandardMaterial3D signMat = GeometryKit.Solid("PhoneBoothSignMat",
                new Color(1f, 1f, 1f)); // V5d：白底 + COLOR_0，凹刻字面写浅色墨（原 0.20/0.32/0.28 由顶点色还原）
            StandardMaterial3D phoneMat = GeometryKit.Solid("PhoneBoothPhoneMat",
                new Color(0.23f, 0.25f, 0.26f));
            phoneMat.MetallicSpecular = 0.35f;
            phoneMat.Roughness = 0.55f;
            Material boothGlass = BuildWindowGlass();
            foreach (Node bn in boothKit.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (bn is not MeshInstance3D boothMesh)
                    continue;
                string bname = boothMesh.Name.ToString();
                boothMesh.MaterialOverride = bname.StartsWith("PhoneBooth_Glass") ? boothGlass
                    : bname.StartsWith("PhoneBooth_Sign") ? signMat
                    : bname.StartsWith("PhoneBooth_Phone") ? phoneMat
                    : shellMat;
                boothMesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
            }
        }

        // 招牌（无碰撞）：源仓 fontSize 1.0 / characterSize 0.16 → 世界字高 0.16m
        // （FontSize×PixelSize=32×0.005），4 字总宽 0.64m < 亭宽 0.9m。
        // 2026-12-19：源仓坐标 (0,2.5,0.46) 比壳体顶 (y=2.2) 还高 0.3m，夜里读成
        // 「空中飘着一行字」（p9-v5-dorm-2300）。压回正面上沿：贴 y=2.02（字顶 2.10
        // < 壳体顶 2.20），z=0.47 仍在正面 2cm 外；加描边让浅字在深绿铁皮上立得住。
        var sign = new Label3D
        {
            Name = "PhoneSign",
            Text = "公共电话",
            Position = new Vector3(0, 2.02f, 0.47f),
            FontSize = 32,
            PixelSize = 0.005f,
            OutlineSize = 10,
            OutlineModulate = new Color(0.08f, 0.14f, 0.12f),
            Modulate = new Color(0.94f, 0.92f, 0.86f), Visible = false, // V5d：字形由 phone_booth.glb 的 PhoneBooth_Sign 凹刻承担；节点/文案保留（AUD-207/P1a 只查 Text）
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
        // P2-6（2027-01-01）：打饭窗口迁服务大楼西竖腿南墙（冻结 14.75×12.03 L 形）——
        // 局部 x=-2.4 → 世界 (62.24,0,-10.095)；组 yaw +90（贴南墙，局部 -X 朝南/外），
        // 招牌局部 yaw -90 → 世界 yaw 0 朝 +Z（南侧广场）。台体仍外挑 0.68、命中体仍在墙外 0.10..0.40。
        window.Position = new Vector3(CampusLayout.ServiceDiningWindowX, 0f,
            CampusLayout.ServiceDiningWindowZ);
        window.RotationDegrees = new Vector3(0f, CampusLayout.ServiceDiningWindowYaw, 0f);
        window.SetPromptText("在食堂打饭");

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
        // S13：原 7 个盒体 + 3 个圆柱（Frame/Counter/SvcWin_Open_B/两衬板/两饭盆/汤桶）
        // 换 cant_counter.glb（台体/不锈钢台面/双饭盆/汤桶/玻璃挡板/立柱）。
        // pivot = 底面·贴墙面中心：落位 x 取墙面 11.0，台体朝 -x 外伸 0.68；
        // 洞口由 cant_shell 的外壳墙真开洞提供（宽 1.9 高 1.85），不再是贴墙假窗。
        var counterRoot = InstantiateSiteAsset(CantAssetDir, "cant_counter", window,
            "SvcWin_Counter", new Vector3(-0.2f, 0f, 0f));
        if (counterRoot != null)
            ApplySharedCantMaterial(counterRoot, "cant_counter"); // P2-6：--no-tex 重导，运行期挂共享 CantAtlas

        // 招牌（无碰撞）：源仓 characterSize 0.2 → 世界字高 0.2m（40×0.005），朝向 −90（朝西/主干道）
        var sign = new Label3D
        {
            Name = "WindowSign",
            Text = "食堂打饭",
            Position = new Vector3(-0.3f, 2.15f, 0),
            RotationDegrees = new Vector3(0, -90, 0),
            FontSize = 40,
            PixelSize = 0.005f,
            Modulate = new Color(0.94f, 0.92f, 0.86f), Visible = false, // V8：字面由 cant_shell_sign 回刻字牌承担；节点/文案/位置/朝向保留（AUD-223/P1a）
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
        // S21：木件色值在 prop 图集 wood 区（0.45/0.34/0.24），代码不再建材质。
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
            (new Vector3(CampusLayout.CanteenBenchX, 0, CampusLayout.CanteenBenchZ),
                CampusLayout.CanteenBenchYaw), // P2-6：服务大楼（食堂）前南侧广场空位
        };

        for (int i = 0; i < placements.Length; i++)
        {
            var bench = new SitInteractable { Name = $"Bench_{i}", Position = placements[i].pos };
            bench.RotationDegrees = new Vector3(0, placements[i].yaw, 0);
            bench.SetPromptText("坐下");

            // S21：座板 4 条 / 靠背 3 条 / 木扶手 / 铸铁侧架全在 prop_bench.glb 里。
            // 铁件节点名沿用 LegL/LegR/BenchArm_L/BenchArm_R，材质仍取 MetalWear
            // 的同一个共享实例（P9-B3 按名找铁件、AUD-541 判共享）。
            InstantiatePropAsset("prop_bench", bench, "BenchBody", Vector3.Zero, 0f,
                metal, BenchMetalPrefixes);
            // 坐面碰撞：唯一碰撞体，坐高口径不变（AUD-527 按名计数）。
            bench.AddChild(GeometryKit.StaticBox("SeatBody", new Vector3(1.8f, 0.06f, 0.5f),
                new Vector3(0, 0.42f, 0)));

            group.AddChild(bench);
            BuiltCount++;
        }

        // WO-09d 坐地版（sit clip）：湖岸步道上的两处「席地而坐」。
        // 不新造资产——两张湖岸长凳之间的步道空地，学生本来就坐那儿。
        // 试过挪到湖侧草坡（-9.5,-88 / -3,-90）：坐点本身成立（髋 0.145、踝 0.073），
        // 但那里紧贴驳岸立面，3/4 取证机位被墙挡住整半身，复核不出接触关系，已退回步道。
        // 碰撞体只是一块贴地隐形盒，让射线能瞄上即可（口径同 EnvClue 的 Body）。
        (Vector3 pos, float yaw)[] groundSpots =
        {
            (new Vector3(-2.5f, 0f, -84f), 180f),   // 两张湖岸长凳之间，面向湖
            (new Vector3(5.5f, 0f, -84f), 180f),    // 同上，东侧避让宿舍楼 x≥6 的界线
        };
        for (int i = 0; i < groundSpots.Length; i++)
        {
            var spot = new SitInteractable
            {
                Name = $"SitSpot_{i}",
                Position = groundSpots[i].pos,
            };
            spot.RotationDegrees = new Vector3(0, groundSpots[i].yaw, 0);
            spot.SetGroundMode(true);
            spot.SetPromptText("席地坐下");
            // 0.9×0.5×0.9 贴地盒：中心 0.25，上沿 0.7——低头就能瞄到，又不会挡路。
            // 名字不能沿用 SeatBody：审计 AUD-527 按这个名字数「坐面 = 6 张长凳」，
            // 席地是另一类接触面，单独命名才对得上账。
            spot.AddChild(GeometryKit.StaticBox("SitSpotBody",
                new Vector3(0.9f, 0.5f, 0.9f), new Vector3(0f, 0.25f, 0f)));
            group.AddChild(spot);
            BuiltCount++;
        }
    }

    /// <summary>
    /// 垃圾桶 ×5（源仓 PropBuilder.BuildTrashCans L472-501 数值直译）。Body 0.46×0.86×0.46
    /// 是唯一碰撞，盖/箍/投口零碰撞。
    /// </summary>
    private void BuildTrashCans(Node3D group)
    {
        // S21：桶身/箍色值在 prop 图集 paint/iron 区，代码不再建材质。


        Vector3[] positions =
        {
            new(3.5f, 0, -2), new(-3.5f, 0, -2), new(12.5f, 0, -72),
            new(CampusLayout.CanteenTrashCanX, 0, CampusLayout.CanteenTrashCanZ),
            new(-24, 0, -50),
        };

        for (int i = 0; i < positions.Length; i++)
        {
            var can = new Node3D { Name = $"TrashCan_{i}", Position = positions[i] };
            // S21：桶身/盖/投口/两道箍在 prop_trashcan.glb 里（上口外扩 + 倒角）。
            InstantiatePropAsset("prop_trashcan", can, "CanBody", Vector3.Zero, 0f);
            // 桶身碰撞：唯一碰撞体（AUD-527 按名计数）。
            can.AddChild(GeometryKit.StaticBox("TrashBody", new Vector3(0.46f, 0.86f, 0.46f),
                new Vector3(0, 0.43f, 0)));

            group.AddChild(can);
            BuiltCount++;
        }
    }

    /// <summary>
    /// 旗杆 ×1（源仓 PropBuilder.BuildFlagpole L503-533 数值直译）。B3d 起 Pole/FlagBall/FlagRope
    /// 为 Blender 真模套件 flagpole_real_s62；唯一碰撞仍是 FlagPoleBody r0.16×h11
    /// （含杆顶球/旗绳/7 片旗布全零碰撞）。
    /// </summary>
    private void BuildFlagpole(Node3D group)
    {
        var poleMat = GeometryKit.Solid("FlagPole", new Color(0.75f, 0.76f, 0.78f));

        // S16 修正：原 (-24.5,-30) 正好立在东球门（x=-23.3，z −31.66..−24.34）网后 1.2m，
        // 镜头里是「旗杆插在球门里」。移到跑道东侧草地 (-17.5,-30)，与球门脱开 5.8m。
        var pole = new Node3D { Name = "Flagpole", Position = new Vector3(-17.5f, 0, -30) };
        group.AddChild(pole); // 先进树再摘 kit：AdoptKitMesh 靠 GlobalTransform 保锚点

        var body = new StaticBody3D { Name = "FlagPoleBody", Position = new Vector3(0, 5.5f, 0) };
        body.AddChild(new CollisionShape3D
        {
            Name = "FlagPoleShape",
            Shape = new CylinderShape3D { Radius = 0.16f, Height = 11f },
        });
        pole.AddChild(body);
        // S21：基座（方台 + 压条 + 钢护圈）与旗面都换成 prop kit 资产。
        InstantiatePropAsset("prop_flag_base", pole, "FlagBaseMesh", Vector3.Zero, 0f);

        // 旗面：旧 7 条 0.32 宽盒体按 yaw 摆动，条与条之间露缝；换成整幅波纹布
        // （贴杆边 x=0.16、自由边 2.20，顶 10.65 / 底 9.35，与旧段落位同包络）。
        InstantiatePropAsset("prop_flag", pole, "FlagCloth", Vector3.Zero, 0f);

        // B3d（2026-12-23）：Pole / FlagBall / FlagRope 三个代码基元改 Blender 真模套件
        // flagpole_real_s62（锥形杆身 + 节段箍/滑轮/羊角/检修口、顶球、绞股旗绳）。
        // 碰撞仍由唯一 FlagPoleBody（CylinderShape3D r0.16×h11）承担；AUD-526 与
        // P1a 6191-6196 同步改为「ArrayMesh + 等价包络 0.32×11×0.32」断言。
        var flagKit = InstantiateKitAsset(PropAssetDir, pole, "flagpole_real_s62", "FlagpoleKit");
        if (flagKit != null)
        {
            AdoptKitMesh(flagKit, "Pole", pole, poleMat);
            AdoptKitMesh(flagKit, "FlagBall", pole, poleMat);
            AdoptKitMesh(flagKit, "FlagRope", pole, poleMat);
            ReleaseKitRoot(flagKit);
        }
        else
        {
            GD.PushError("B3d 旗杆 GLB 缺失，未挂载可见真模：flagpole_real_s62");
        }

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
        // T7 #2（2026-12-16）：「领东西」场后勤老师实体化——站宿舍楼前领被褥长桌后东端（桌 z≈-75.6、
        // 他在 z=-76.35 朝南，正对桌东头的签字本，不被桌上被褥卷挡住上身）。
        // NpcId=logistics，默认对话 dlg_issue_supplies；长桌与被褥卷见 BuildDormSuppliesStation。
        // 位置在广场东侧，不挡正门动线（x=16）与三室友站位。
        BuildNamedStudent(group, "NPC_Logistics", new Vector3(45.65f, 0.85f, -29.65f), 180f,
            Library.NpcById("logistics")!);

        BuiltCount += 7;
    }

    /// <summary>
    /// 宿舍楼前「领被褥」摊位（T7 #2 遗留补齐，2026-12-16）：dlg_issue_supplies 开场
    /// 「（宿舍楼前摆着几张长桌，桌上堆着被褥、床单、枕头，用麻绳捆着。）」的实体落点。
    /// 位置在楼前广场东侧（x 20.2..23.4、z≈-75.6，距广场圆心 (16,-70) ≈8.6m 仍在广场内），
    /// 避开正门动线（x=16）、三室友站位（12/18/15）与末走点 (16,-78)。
    /// 长桌桌面带碰撞（不穿桌），桌腿/被褥捆/签字本纯视觉无碰撞。
    /// </summary>
    private void BuildDormSuppliesStation(Node3D campus)
    {
        // P2-5：整套摊位从旧楼前 (21/22.6,-75.6) 平移到光明院新南门外广场东侧：
        // 局部坐标全部保留，group 平移 (+22.2,0,+45.2) → 桌心 (43.2/44.8,-30.4)，不堵新南门 x≈39。
        var group = new Node3D { Name = "DormSuppliesStation", Position = new Vector3(22.2f, 0f, 45.2f) };
        campus.AddChild(group);

        var woodMat = GeometryKit.Solid("DormSuppliesDeskWood", new Color(0.55f, 0.47f, 0.36f));
        var steelMat = GeometryKit.Solid("DormSuppliesDeskSteel", new Color(0.22f, 0.25f, 0.26f));
        var cottonMat = GeometryKit.Solid("DormSuppliesCotton", new Color(0.82f, 0.80f, 0.72f));
        var sheetMat = GeometryKit.Solid("DormSuppliesSheet", new Color(0.74f, 0.78f, 0.80f));
        var ropeMat = GeometryKit.Solid("DormSuppliesRope", new Color(0.42f, 0.33f, 0.22f));
        var paperMat = GeometryKit.Solid("DormSuppliesPaper", new Color(0.88f, 0.86f, 0.80f));

        // 两张长桌并排（桌心 x=21.0 / 22.6，z=-75.6；桌面 1.6×0.7、高 0.76）。
        // 桌面/8 条桌腿/签字本视觉在 dorm_supplies_station.glb（11 mesh，节点名与
        // world 坐标同旧代码盒，DormSupplies_Desk_0_Top 等名供 P1a 查在位）；
        // 桌面碰撞照旧在下面。P0-2：桌面接 HouseAtlas wood 分区、桌腿接 DormAtlas iron 分区、
        // 签字本接 DormAtlas linen 分区（UV 分区已烘进 glb）。
        InstantiateNamedAsset(DormAssetDir, "dorm_supplies_station", group,
            "DormSuppliesStationKit", Vector3.Zero,
            ("DormSupplies_Desk_*_Top", HouseAtlas()),
            ("DormSupplies_Desk_*_Leg_*", DormAtlas()),
            ("DormSupplies_SignSheet", DormAtlas()));
        for (int t = 0; t < 2; t++)
        {
            float tx = 21.0f + t * 1.6f;
            const float tz = -75.6f;
            group.AddChild(GeometryKit.StaticBox($"DormSupplies_Desk_{t}_TopBody",
                new Vector3(1.6f, 0.06f, 0.7f), new Vector3(tx, 0.73f, tz)));
        }

        // 被褥卷：桌上 4 卷 + 叠 1 卷（圆筒卷铺盖，两道麻绳箍；卷轴沿 X）
        (float x, float y, float z, float yaw, bool sheet)[] bundles =
        {
            (20.55f, 0.93f, -75.70f, 4f, false),
            (21.25f, 0.93f, -75.62f, -3f, true),
            (22.05f, 0.93f, -75.68f, 6f, false),
            (22.75f, 0.93f, -75.58f, -5f, true),
            (20.90f, 1.27f, -75.65f, 2f, false),
        };
        // B3d（2026-12-23）：5 个 CylinderMesh + 10 个 TorusMesh 改 Blender 真模套件
        // dorm_supplies_bundles_s62（15 mesh：卷层端面/布褶/压痕 + 绞股麻绳环）。
        // 节点名/锚点/朝向与旧代码几何一致（GLB 内含原 yaw），纯视觉零碰撞；
        // 材质仍用 GeometryKit 共享实例（DormSuppliesCotton / Sheet / Rope）。
        var bundlesKit = InstantiateKitAsset(DormAssetDir, group, "dorm_supplies_bundles_s62",
            "DormSuppliesBundlesKit");
        if (bundlesKit != null)
        {
            for (int b = 0; b < bundles.Length; b++)
            {
                var bundle = bundles[b];
                AdoptKitMesh(bundlesKit, $"DormSupplies_Bundle_{b}", group,
                    bundle.sheet ? sheetMat : cottonMat);
                for (int r = 0; r < 2; r++)
                {
                    AdoptKitMesh(bundlesKit, $"DormSupplies_Bundle_{b}_Rope_{r}", group, ropeMat);
                }
            }
            ReleaseKitRoot(bundlesKit);
        }
        else
        {
            GD.PushError("B3d 被褥卷 GLB 缺失，未挂载可见真模：dorm_supplies_bundles_s62");
        }

        BuiltCount += 28;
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
            // P2-4R（2026-12-31，用户拍板 1A）：Car_4/5/6 是南排（slot1/2/5），车身 z[-34.65,-30.35] 侵入
            // 光明院 1F 净空 z[-35.41,-33.49]。先期停用（隐藏 + 关碰撞），保留节点名/层级待 P3-5 统一清 7 辆/改车棚；
            // Car_0..3 与 ParkingLot 沥青/车位线原样保留。
            bool clearedCar = i >= 4;
            if (clearedCar)
                car.Visible = false;
            // 确定性朝向（源仓 Random.value<0.5 → 索引奇偶替代）
            car.RotationDegrees = new Vector3(0, i % 2 == 0 ? 0 : 180, 0);
            group.AddChild(car);
            // S25：15 个盒体/圆柱 → site_car.glb（车身/玻璃/铁件/车牌 4 mesh）。
            // 车身按 CarBody{i} 换共享色，玻璃/铁件/车牌仍用旧 Solid 实例；AUD-541 口径不变。
            Node3D? carKit = InstantiateSiteAsset(SiteAssetDir, "site_car", car,
                "CarKit_" + i, Vector3.Zero);
            if (carKit != null)
            {
                ApplyCarMaterials(carKit, i, carColors[i % carColors.Length], glass, tire, line);
            }
            var carBody = GeometryKit.StaticBox("Body_Body", new Vector3(1.85f, 0.55f, 4.3f),
                new Vector3(0, 0.55f, 0));
            if (clearedCar)
            {
                carBody.CollisionLayer = 0;
                carBody.CollisionMask = 0;
                if (carBody.GetChild(0, false) is CollisionShape3D carShape)
                    carShape.Disabled = true;
            }
            car.AddChild(carBody);
            BuiltCount += 5;
        }

        // 宣传栏 @ (9,-46)（源仓同坐标；主路东侧、南门内侧）
        var board = new Node3D { Name = "AnnouncementBoard", Position = new Vector3(9f, 0, -46f) };
        group.AddChild(board);
        var frameMat = GeometryKit.Solid("BoardFrame", new Color(0.3f, 0.25f, 0.18f));
        var faceMat = GeometryKit.Solid("BoardFace", new Color(0.16f, 0.2f, 0.24f));
        var paperW = GeometryKit.Solid("NoticePaperWhite", new Color(0.93f, 0.92f, 0.88f));
        var paperY = GeometryKit.Solid("NoticePaperAged", new Color(0.87f, 0.83f, 0.70f));
        // S25：8 个盒体 → site_board.glb（面/框/纸白/纸旧 4 mesh），组名保持 AnnouncementBoard
        // 供 P22GateShot / ParityBaselineShot 的取景断言直取。
        Node3D? boardKit = InstantiateSiteAsset(SiteAssetDir, "site_board", board,
            "BoardKit", Vector3.Zero);
        if (boardKit != null)
        {
            // S55：板框接 site_props steel 分区，板面/两张纸接 board 分区；同一 SitePropsAtlas 实例。
            StandardMaterial3D boardAtlas = SitePropsAtlas();
            OverrideSiteAssetMaterial(boardKit, "BoardFace", boardAtlas);
            OverrideSiteAssetMaterial(boardKit, "BoardFrame", boardAtlas);
            OverrideSiteAssetMaterial(boardKit, "BoardPaperWhite", boardAtlas);
            OverrideSiteAssetMaterial(boardKit, "BoardPaperAged", boardAtlas);
        }
        BuiltCount += 4;

        // 体育器材·单杠（源仓场东南角坐标）
        var steel = GeometryKit.Solid("SportsSteel", new Color(0.36f, 0.38f, 0.40f));
        // S25：两柱一横杆 → site_bars.glb（单 mesh），pivot 落在 (−25,0,−36.5)
        var barsRack = new Node3D { Name = "Bars_Rack", Position = new Vector3(-25f, 0f, -36.5f) };
        group.AddChild(barsRack);
        Node3D? barsKit = InstantiateSiteAsset(SiteAssetDir, "site_bars", barsRack,
            "BarsKit", Vector3.Zero);
        if (barsKit != null)
            // S55：单杠接 site_props steel 分区（共享 SitePropsAtlas 实例）。
            OverrideAllSiteAssetMaterials(barsKit, SitePropsAtlas());
        BuiltCount += 1;

        // 体育器材·篮球架（批 3 续件，2026-11-20）：源仓逐值不在本机——按篮球活动点
        // (23,0,-34) 语义位替位（其招牌「篮球架」所指），残差注记候源仓核对销账（D14 先例）。
        // S16 起立柱/斜撑/篮板/筐圈在 `site_hoop.glb`（torus 筐圈 r0.225，替代旧 r0.46 圆盘）。
        // 归 SceneContent 子树（AUD-723 子树计数）。
        var hoop = InstantiateSiteAsset(SiteAssetDir, "site_hoop", group, "Hoop_Rack",
            new Vector3(23.5f, 0f, -36f), 0f);
        if (hoop != null)
            ApplySharedKitMaterial(hoop, "hoop");
        BuiltCount += 1;

        // 电池 ×4（校内三处+墙外西窄道；源仓 CreateBattery 直译：横放圆柱+拾取交互）
        var batteryMetal = GeometryKit.Solid("BatteryMetal", new Color(0.7f, 0.72f, 0.75f));
        (string Name, Vector3 Pos)[] batteries =
        {
            ("Battery_Parking", new Vector3(52f, 0.45f, -32f)),
            ("Battery_Playground", new Vector3(-52f, 0.45f, -14f)),
            // S18b：原 (-14, 0.45, -92) 正落在湖盆里（湖心 -6,-102 / r13，离湖心 13.0m），
            // 13:00 湖岸实拍里被读成"半沉混凝土管"——射线认领：命中 Battery_Plaza_Body。
            // 挪到宿舍前广场铺装东缘，仍在"校内三处"口径内。
            ("Battery_Plaza", new Vector3(14f, 0.45f, -66f)),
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
            // B3d（2026-12-23）：Body_Mesh 横放圆柱改 Blender 真模套件 battery_real_s62
            // （标签套筒环槽/端盖/正极极柱/负极凹环；包络 0.40×0.24×0.24 等价旧圆柱）。
            // 先入树再摘 kit：node 已在 group 下，保留原节点名 Battery_*_Body_Mesh。
            var batteryKit = InstantiateKitAsset(SiteAssetDir, node, "battery_real_s62", "BatteryKit");
            if (batteryKit != null)
            {
                MeshInstance3D? batteryMesh = AdoptKitMesh(batteryKit, "Body_Mesh", node, batteryMetal);
                if (batteryMesh != null)
                    batteryMesh.Name = battery.Name + "_Body_Mesh";
                ReleaseKitRoot(batteryKit);
            }
            else
            {
                GD.PushError("B3d 电池 GLB 缺失，未挂载可见真模：battery_real_s62");
            }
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
            // 环湖 3（S17 订正：水面与 22 件驳岸落地后，原三点 (-6,-91)/(5,-102)/(-6,-113)
            // 全落在 r<=11 的湖里，人会踩水走。改沿南岸草坡 r=18.5 的三点折返（距湖心 18.5m，
            // 在驳岸外缘 15.9m 之外、散石 r16.9 与芦苇 r17.4 之外，且避开长椅 (-6,-86)）。
            new[] { new Vector3(-20.17f, 0.1f, -90.11f), new Vector3(-12.33f, 0.1f, -84.62f), new Vector3(-2.79f, 0.1f, -83.78f) },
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

        var simple = new Node3D { Name = "Simple", Visible = false };
        root.AddChild(simple);
        // WO-10d（2026-12-19）：远档用 crowd_far.glb（与近档同源的 1,620 面低模）。
        // B5d（2026-12-24）：删除「胶囊 + 球头 + 方块背包」代码兜底；资产缺失时远档留空并告警，
        // 不再回退代码几何（与 B5a/B5b 口径一致）。
        if (!TryAddCrowdFarVisual(simple, _crowdVisualIndex))
            GD.PushWarning("[CampusSpike] crowd_far.glb 缺失：人群远档无兜底视觉（B5d 已删代码三件套）");

        Node3D? detail = TryBuildCrowdVisual(_crowdVisualIndex)
                      ?? TryBuildCrowdV2Visual(_crowdVisualIndex);
        _crowdVisualIndex++;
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
    /// WO-10：人群 v5/v4/v3。v5 = 带头颈的主角 v4 静态减面 1.6 万面，头颈单独走
    /// CrowdV5Skin 槽，染色只压衣物，脸不会跟着变；v4 = 无脸全身版；
    /// v3 = 半身 + 程序化裤腿的过渡版。资产缺失时退回 v2。
    /// 朝向/身高/色调按序号错开，避免整队同向。
    /// </summary>
    /// <summary>
    /// WO-10d（2026-12-19 外观审查）：远档从「胶囊 + 球头 + 方块背包」换成 crowd_far.glb
    /// —— 与近档 crowd_v5 同源（ai_hero_v4_all 的 idle 帧、同双色图顶点色、同两个材质槽名
    /// CrowdV5Clothes / CrowdV5Skin），body 1,200 + head 420 = 1,620 面（v5 的 1/10）。
    /// 旋转/身高抖动/6 套衣物变体与近档同一套规则，切档只是掉面数，不是换人。
    /// 资产缺失返回 false，调用方回退原胶囊三件套。
    /// </summary>
    private bool TryAddCrowdFarVisual(Node3D simple, int index)
    {
        if (!_crowdFarTried)
        {
            _crowdFarTried = true;
            const string path = "res://assets/art/models/nature/crowd_far.glb";
            if (ResourceLoader.Exists(path))
                _crowdFarScene = ResourceLoader.Load<PackedScene>(path);
            if (_crowdFarScene == null)
                GD.PushWarning($"WO-10d: 人群远档资产缺失（{path}），退回胶囊三件套");
        }
        if (_crowdFarScene?.Instantiate() is not Node3D model)
            return false;

        model.Name = "FarModel";
        model.RotationDegrees = new Vector3(0f, 270f + (index % 7) * 3f, 0f);
        model.Scale = Vector3.One * (0.94f + (index % 5) * 0.022f);
        StandardMaterial3D clothes = CrowdV3Material(index % 6);
        StandardMaterial3D skin = CrowdSkinMaterial();
        foreach (Node node in model.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (node is not MeshInstance3D mesh)
                continue;
            mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            mesh.Layers = 3;
            if (!TryApplyCrowdSurfaces(mesh, clothes, skin))
                mesh.MaterialOverride = clothes;
        }
        simple.AddChild(model);
        return true;
    }

    private Node3D? TryBuildCrowdVisual(int index)
    {
        if (!_crowdV3Tried)
        {
            _crowdV3Tried = true;
            // P1-1：近档优先 crowd_near.glb（36.5k 面，减面携带 COLOR_0 插值、无 KD 投影碎斑）；
            // 缺失时退回 crowd_v5/v4/v3（既有 16k 低模链路）。
            string[] paths =
            {
                "res://assets/art/models/nature/crowd_near.glb",
                "res://assets/art/models/nature/crowd_v5.glb",
                "res://assets/art/models/nature/crowd_v4.glb",
                "res://assets/art/models/nature/crowd_v3.glb",
            };
            foreach (string path in paths)
            {
                if (!ResourceLoader.Exists(path))
                    continue;
                _crowdV3Scene = ResourceLoader.Load<PackedScene>(path);
                if (_crowdV3Scene != null)
                {
                    GD.Print($"WO-10: 人群使用 {path}");
                    break;
                }
            }
            if (_crowdV3Scene == null)
                GD.PushWarning("WO-10: 人群资产缺失（crowd_v5/v4/v3），退回 v2");
        }
        if (_crowdV3Scene == null || _crowdV3Scene.Instantiate() is not Node3D model)
            return null;

        model.Name = "Detail";
        // Tripo rig 正面朝 +X：转 270° 对齐节点前向 -Z，再按序号错开 3° 避免整队同向。
        model.RotationDegrees = new Vector3(0f, 270f + (index % 7) * 3f, 0f);
        float heightBias = 0.94f + (index % 5) * 0.022f;
        model.Scale = Vector3.One * heightBias;
        StandardMaterial3D clothes = CrowdV3Material(index % 6);
        StandardMaterial3D skin = CrowdSkinMaterial();
        foreach (Node node in model.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (node is not MeshInstance3D mesh)
                continue;
            mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            mesh.Layers = 3;
            // 整mesh 覆盖会连皮肤槽一起染色，所以 v5 必须逐表面配材；旧资产才走 override。
            if (!TryApplyCrowdSurfaces(mesh, clothes, skin))
                mesh.MaterialOverride = clothes;
        }
        return model;
    }

    /// <summary>
    /// v5 人群逐表面配材：任一表面认不出槽名就整体放弃（交回整mesh 覆盖），
    /// 避免半套材质、旧资产行为不变。
    /// </summary>
    private static bool TryApplyCrowdSurfaces(
        MeshInstance3D mesh, StandardMaterial3D clothes, StandardMaterial3D skin)
    {
        Mesh? res = mesh.Mesh;
        if (res == null || res.GetSurfaceCount() == 0)
            return false;
        bool any = false;
        for (int i = 0; i < res.GetSurfaceCount(); i++)
        {
            string name = res.SurfaceGetMaterial(i)?.ResourceName ?? string.Empty;
            bool isSkin = name.StartsWith("CrowdV5Skin", System.StringComparison.Ordinal);
            if (!isSkin && !name.StartsWith("CrowdV5Clothes", System.StringComparison.Ordinal))
                return false;
            mesh.SetSurfaceOverrideMaterial(i, isSkin ? skin : clothes);
            any = true;
        }
        return any;
    }

    private static readonly Color[] CrowdV3Tints =
    {
        new(1.00f, 1.00f, 1.00f),
        new(0.82f, 0.88f, 1.00f),
        new(0.98f, 1.00f, 0.86f),
        new(0.74f, 0.80f, 0.92f),
        new(0.90f, 0.90f, 0.92f),
        new(1.00f, 0.90f, 0.86f),
    };

    /// <summary>人群 v3 的 6 套衣物色调：共享网格，材质按变体进 GeometryKit 缓存（AUD-541 口径）。</summary>
    private StandardMaterial3D CrowdV3Material(int variant)
    {
        if (_crowdV3Mats.TryGetValue(variant, out StandardMaterial3D? cached))
            return cached;
        var template = new StandardMaterial3D
        {
            AlbedoColor = CrowdV3Tints[variant % CrowdV3Tints.Length],
            VertexColorUseAsAlbedo = true,
            Metallic = 0f,
            MetallicSpecular = 0.18f,
            Roughness = 0.84f,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
        };
        StandardMaterial3D material = GeometryKit.SharedClone("CrowdV3Body" + variant, template);
        _crowdV3Mats[variant] = material;
        return material;
    }

    /// <summary>人群 v5 皮肤槽：不参与变体染色，只吃烘焙顶点色。</summary>
    private StandardMaterial3D CrowdSkinMaterial()
    {
        if (_crowdSkinMat != null)
            return _crowdSkinMat;
        var template = new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true,
            Metallic = 0f,
            MetallicSpecular = 0.08f,
            Roughness = 0.68f,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
        };
        _crowdSkinMat = GeometryKit.SharedClone("CrowdV5Skin", template);
        return _crowdSkinMat;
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

        float bodyRadius = 0.18f;
        float bodyHeight = 1.7f;

        PackedScene? modelScene = LoadNamedCrowdModel(out string crowdId);
        bool crowdModel = modelScene != null;
        if (!crowdModel)
            modelScene = LoadStudentModel(nodeName, out crowdId);
        if (modelScene != null)
        {
            // 主分支：真模型实例化。ufbx 实测 0 碰撞件（探针 2026-11-17），
            // 源仓「剥 Collider/marker」在本侧为无对应件（注记，不臆造）。
            var model = modelScene.Instantiate<Node3D>();
            model.Name = "StudentModel";
            student.AddChild(model);

            // 自适应缩放：渲染包围盒高度 → 目标身高 1.45m（对齐原胶囊系，源仓同款门限）
            Aabb aabb = ComputeSubtreeAabb(model);
            if (crowdModel)
            {
                // ART-01（2026-12-19 修）：rigged 资产（npc_lod_v1.glb = ai_hero_v4_hq 减面版）
                // 蒙皮网格顶点已是米制 0..1.70m，而 Skeleton3D 节点自带 1.70× 骨架缩放；
                // ComputeSubtreeAabb 会把两者相乘量出 2.89m → 1.45/2.89 = 0.50× →
                // 实渲染只有 0.85m（半身高），碰撞胶囊却按 1.45m 生成（比人高 0.6m）。
                // rigged 路径按原生 1.70m 立人（与主角同高），胶囊同步 1.70m / r0.29。
                model.Scale = Vector3.One;
                bodyHeight = RiggedNpcHeight;
                float riggedWidth = Mathf.Max(aabb.Size.X, aabb.Size.Z) / 1.700085f;
                bodyRadius = Mathf.Clamp(riggedWidth * 0.5f, 0.22f, 0.34f);
            }
            else
            {
                float rawHeight = aabb.Size.Y;
                if (rawHeight > 0.01f)
                {
                    float s = 1.45f / rawHeight;
                    model.Scale = new Vector3(s, s, s);
                    // ART-01：碰撞胶囊按视觉体宽/身高重算（不再固定 0.18×1.7）。
                    bodyHeight = rawHeight * s;
                    bodyRadius = Mathf.Clamp(Mathf.Max(aabb.Size.X, aabb.Size.Z) * s * 0.5f,
                        0.22f, 0.34f);
                }
            }

            // 落位：ufbx 实测 FBX 原点=脚底（vmin_y=0、身高 2.7，探针 2026-11-17）→
            // 缩放后脚底在 model 局部 0；根系约定根=胶囊中心（y0.85），脚底贴地取
            // Position.y=-BodyY。源仓 localPosition=0 的落位依赖其导入器原点约定，
            // 「学生站立贴地」语义目标一致，根系换算差异如实注记（验收报告 §二十一）。
            model.Position = new Vector3(0, -0.85f, 0);

            if (crowdModel)
            {
                // ART-01：用已验收的主角 v4 HQ 骨架/动作实例化（67 骨、7 动作、1.70m），
                // 按表面换材质：hero_head 走头部贴图，其余走身体图集 + 六套制服乘色。
                model.RotationDegrees = new Vector3(0, 270f, 0);
                // 六名具名 NPC 固定占满六套外观（哈希会撞色：实测 A/C/Homeroom/Subject 都落 5）。
                int variant = nodeName switch
                {
                    "NPC_Roommate_A" => 0,
                    "NPC_Roommate_B" => 1,
                    "NPC_Roommate_C" => 2,
                    "NPC_ClassRep" => 3,
                    "NPC_Homeroom" => 4,
                    "NPC_Subject" => 5,
                    _ => System.Math.Abs(StableNameHash(nodeName)) % 6,
                };
                NPC.NpcRiggedVisual.Apply(model, variant);

                var crowdAnim = model.FindChild("AnimationPlayer", true, false) as AnimationPlayer;
                student.BindAnimation(crowdAnim);
                if (crowdAnim != null)
                {
                    if (crowdAnim.HasAnimation("idle"))
                        crowdAnim.Play("idle");
                    GD.Print($"[ART-01] {nodeName} rigged npc variant={variant} clips=" +
                             $"{crowdAnim.GetAnimationList().Length} skeleton=" +
                             $"{model.FindChildren("*", "Skeleton3D", true, false).Count}");
                }

                // P1-1 近档：10.5m 内换全量 HQ 模型（ai_hero_v4_hq，与主角同源同贴图），
                // 11.5m 外仍用 StudentModel=npc_lod_v1（AUD-257..261 / P1a 的路径口径不变）。
                // 两档同变换（Position/Rotation 与 model 一致）、同材质、同 idle 循环（同一时刻起播）→ 切换无跳变。
                var nearScene = ResourceLoader.Exists(NPC.NpcRiggedVisual.NearModelPath)
                    ? ResourceLoader.Load<PackedScene>(NPC.NpcRiggedVisual.NearModelPath)
                    : null;
                if (nearScene?.Instantiate() is Node3D nearModel)
                {
                    nearModel.Name = "StudentModelNear";
                    nearModel.RotationDegrees = model.RotationDegrees;
                    nearModel.Position = model.Position;
                    student.AddChild(nearModel);
                    NPC.NpcRiggedVisual.Apply(nearModel, variant);
                    var nearAnim = nearModel.FindChild("AnimationPlayer", true, false) as AnimationPlayer;
                    if (nearAnim != null && nearAnim.HasAnimation("idle"))
                        nearAnim.Play("idle");
                    if (_npcRiggedLod == null)
                    {
                        _npcRiggedLod = new NpcRiggedLod { Name = "NpcRiggedLod" };
                        group.AddChild(_npcRiggedLod);
                    }
                    _npcRiggedLod.Register(root, nearModel, model);
                }
            }
            else
            {
                // FBX 自带动画库解扣：走行态 walk 循环、待立态 idle。
                student.BindAnimation(model.FindChild("AnimationPlayer", true, false)
                    as AnimationPlayer);
            }
        }
        else
        {
            // B5d（2026-12-24）：删除胶囊/球头/方块背包代码兜底；缺盘时只告警，不回退代码几何。
            GD.PushError("[CampusSpike] 盘上无命名 NPC 模型（M-5a 资产缺失）：" + crowdId
                + "（B5d 起不再回退胶囊拼装）");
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
            Shape = new CapsuleShape3D { Radius = bodyRadius, Height = bodyHeight },
        });
        root.AddChild(colliderBody);

        group.AddChild(root);

        // S08：校服三套（Blender 贴壳资产）——命名学生是 Kenney 骨架，骨骼名一致可直接
        // 复用 walk/idle；挂在真模型分支，降级胶囊分支无 Skeleton3D 自动跳过。
        // 款式按名稳定轮换（夏/秋/体育），换名不改变既有分配。
        if (modelScene != null && !crowdModel)
        {
            UniformMeshes.Attach(student.GetNodeOrNull<Node3D>("StudentModel"),
                UniformMeshes.StyleFor(nodeName));
        }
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

    /// <summary>
    /// ART-01 rigged 具名 NPC（npc_lod_v1.glb）的原生渲染身高：蒙皮顶点 0..1.70m ×
    /// 骨架单位 1.0 → 1.70m；BuildNamedStudent 不再对 rigged 资产做 AABB 自适应缩放
    /// （会重复计入 Skeleton3D 的 1.70× 得到 2.89m → 0.50× 半身，2026-12-19 修）。
    /// AUD-261 按此值校验骨架全局缩放与碰撞胶囊。
    /// </summary>
    internal const float RiggedNpcHeight = 1.70f;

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

    /// <summary>
    /// ART-01：六名命名 NPC 用主角 v4 HQ 的 25% 减面版（67 骨/7 动作/双材质），
    /// 按名换制服/发色；缺盘回 Kenney。全量 HQ 六件同屏会把 Medium 拖到 41fps。
    /// </summary>
    private static PackedScene? LoadNamedCrowdModel(out string modelId)
    {
        const string path = "res://assets/art/models/npc/npc_lod_v1.glb";
        modelId = "npc_lod_v1";
        if (!ResourceLoader.Exists(path))
            return null;
        return ResourceLoader.Load<PackedScene>(path);
    }

    /// <summary>子树合并 AABB（局部系；transform 累乘 × mesh.GetAabb，探针算法搬正）。</summary>
    private static Aabb ComputeSubtreeAabb(Node3D root)
    {
        Aabb merged = default;
        bool first = true;
        var skeleton = root.FindChildren("*", "Skeleton3D", true, false)
            .OfType<Skeleton3D>().FirstOrDefault();
        WalkAabb(root, new Transform3D(Basis.Identity, Vector3.Zero), skeleton,
            ref merged, ref first);
        return merged;
    }

    /// <summary>
    /// 子树包围盒。带 Skeleton3D 的模型（Kenney FBX 开 import_as_skeleton_bones 后）
    /// 各件挂在 BoneAttachment3D 下、该节点导入态 Transform 是单位阵，直接沿父链乘会把
    /// head 的 8 m 局部 AABB 当成真人大小（实测整体高度 9 m、缩放成 0.16）。
    /// 这里遇到 BoneAttachment3D 就换成对应骨骼的 global rest（含 head 骨的 0.1 缩放的
    /// bind pose），再继续累乘子节点——量到的即 bind 姿态真实尺寸。
    /// </summary>
    private static void WalkAabb(Node3D node, Transform3D parentXf, Skeleton3D? skeleton,
        ref Aabb merged, ref bool first)
    {
        if (skeleton != null && node is BoneAttachment3D
            && skeleton.FindBone(node.Name.ToString()) is int boneIndex && boneIndex >= 0)
        {
            parentXf = BoneGlobalRest(skeleton, boneIndex);
        }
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
                WalkAabb(n3, xf, skeleton, ref merged, ref first);
        }
    }

    /// <summary>骨骼 global rest = 沿父链累乘 local rest（Godot 无现成 GetBoneGlobalRest）。</summary>
    private static Transform3D BoneGlobalRest(Skeleton3D skeleton, int boneIndex)
    {
        var chain = new List<int>();
        for (int i = boneIndex; i >= 0; i = skeleton.GetBoneParent(i))
            chain.Add(i);
        chain.Reverse();
        Transform3D xf = new Transform3D(Basis.Identity, Vector3.Zero);
        foreach (int i in chain)
            xf = xf * skeleton.GetBoneRest(i);
        return xf;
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
        // P2-5：光明院新南门外广场（原旧 1F 门厅位置）
        door.Position = new Vector3(39.11f, 0f, -32.70f);
        campus.AddChild(door);
        Core.SpawnAnchors.Register(Core.SpawnAnchors.DoorKey, door);

        // 任务目标锚点（源仓 SceneSetupTool 写进 QuestManager 的四个 Transform）：
        // 教学楼南面门洞（P2-3：汇文楼新址南门外侧 0.52m → (21.68, 0, 5.15)，CampusLayout.TeachClassroomEntrance，
        // 仍在新楼冻结 AABB maxZ 4.63 之外、教学南步道内）；食堂西脸（朝主干道一侧）门外 0.5m (10.5,-45)，
        // 与早餐窗口同侧（BuildErrandSources 的“食堂西墙 x=11”口径）；
        // 操场中心 = 源仓 result.TrackCenter（=Playground 组心）语义，P7 批 2 段 1
        // 操场落地后改指真操场 (-36,-28)（此前为替位 (6,-30)，判据销账注记 §二十二；
        // 宿舍门→操场 72m 步行 18s，仍在 30s 早操时段余量内）。
        var classroomDoor = new Node3D { Name = "ClassroomEntrance" };
        CampusPoint classroomEntrance = CampusLayout.TeachClassroomEntrance;
        classroomDoor.Position = new Vector3(classroomEntrance.X, 0f, classroomEntrance.Z);
        campus.AddChild(classroomDoor);
        // M7CG：ClassroomDoorKey 已由 1F 真教室门登记（BuildClassroomPilot），
        // 楼外南门改挂具名 key，避免后建的这一句把教室门锚点抢回去。
        Core.SpawnAnchors.Register(Core.SpawnAnchors.ClassroomEntranceKey, classroomDoor);

        var canteenDoor = new Node3D { Name = "CanteenDoor" };
        // P2-6：服务大楼（食堂）南墙正门（局部 x=-5.5）外 0.50m 广场侧。
        canteenDoor.Position = new Vector3(CampusLayout.ServiceDoorAnchorX, 0f,
            CampusLayout.ServiceDoorAnchorZ);
        campus.AddChild(canteenDoor);
        Core.SpawnAnchors.Register(Core.SpawnAnchors.CanteenDoorKey, canteenDoor);

        var trackCenter = new Node3D { Name = "TrackCenter" };
        trackCenter.Position = new Vector3(-36, 0, -28);
        campus.AddChild(trackCenter);
        Core.SpawnAnchors.Register(Core.SpawnAnchors.TrackCenterKey, trackCenter);

        // 宿舍楼楼前广场触发盒（DormitoryZone 兼容层）
        var dormZoneArea = new Area3D { Name = "DormitoryZone" };
        // P2-5：覆盖光明院新南门外广场至新南门内侧（y 3±3，z -34.5..-24.5，x 25.1..53.1）
        dormZoneArea.Position = new Vector3(39.11f, 3f, -29.5f);
        dormZoneArea.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(28f, 6f, 10f) },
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
        // P2-5：1F 南带走道东段（x[37.0,40.9] z[-34.31,-33.49] y[0,3]），西侧 3m 衔接楼梯前室。
        var dormHallArea = new Area3D { Name = "Area_Dorm1F_Hall" };
        dormHallArea.Position = new Vector3(38.95f, 1.5f, -33.90f);
        dormHallArea.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(3.90f, 3f, 0.82f) },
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
        // P2-5：1F 西段+梯段/梯前区（x[29.9,37.0] z[-35.41,-33.49] y[0,3]），东接 1F 门厅语义区。
        var dormStairArea = new Area3D { Name = "Area_Dorm1F_Stairwell" };
        dormStairArea.Position = new Vector3(33.45f, 1.475f, -34.45f);
        dormStairArea.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(7.10f, 2.95f, 1.92f) },
        });
        var dormStair = new World.AreaVolume { Name = "Dorm1FStairwellVolume" };
        dormStairArea.AddChild(dormStair);
        dormStair.Configure(Core.AreaKind.DormitoryStairwell, 0, "宿舍楼");
        campus.AddChild(dormStairArea);

        // 宿舍 2F·阶段 2：203 寝室语义区（DormitoryRoom / floor=1）
        // 与房壳内空严格对齐：x∈[20.55,25.85]、z∈[-88.1,-84.7]、y∈[3,6]。
        // P2-5：203 新址内空 x[27.085,30.385] z[-35.41,-33.49] y[3,6]。
        var dormRoomArea = new Area3D { Name = "Area_Dorm2F_Room203" };
        dormRoomArea.Position = new Vector3(28.735f, 4.5f, -34.45f);
        dormRoomArea.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(3.30f, 3f, 1.92f) },
        });
        var dormRoom = new World.AreaVolume { Name = "Dorm2FRoom203Volume" };
        dormRoomArea.AddChild(dormRoom);
        dormRoom.Configure(Core.AreaKind.DormitoryRoom, 1, "宿舍楼");
        campus.AddChild(dormRoomArea);

        // 宿舍 2F·阶段 3：水房语义区（DormitoryShared / floor=1）
        // 与房壳内空对齐：x∈[20.4,25.7]、z∈[-82.7,-79.3]、y∈[3,6]。
        // P2-5：水房新址内空 x[45.900,51.135] z[-35.41,-33.49] y[3,6]。
        var waterArea = new Area3D { Name = "Area_Dorm2F_WaterRoom" };
        waterArea.Position = new Vector3(48.5175f, 4.5f, -34.45f);
        waterArea.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(5.235f, 3f, 1.92f) },
        });
        var waterVolume = new World.AreaVolume { Name = "Dorm2FWaterRoomVolume" };
        waterArea.AddChild(waterVolume);
        waterVolume.Configure(Core.AreaKind.DormitoryShared, 1, "宿舍楼");
        campus.AddChild(waterArea);

        // 宿舍 2F·阶段 4：走廊语义区（DormitoryCorridor / floor=1）
        // 与阶段 1 走廊对齐：x∈[7,25]、z∈[-84,-82]、y∈[3,6]；
        // 存档判定按 AreaKind 生效（IsInDormitorySaveZone 与楼层无关），1F 门厅语义不变。
        // P2-5：2F 东翼+平台+南带（x[30.385,45.900] z[-35.41,-33.49] y[3,6]）通长走廊语义。
        var dormCorridorArea = new Area3D { Name = "Area_Dorm2F_Corridor" };
        dormCorridorArea.Position = new Vector3(38.1425f, 4.5f, -34.45f);
        dormCorridorArea.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(15.515f, 3f, 1.92f) },
        });
        var dormCorridor = new World.AreaVolume { Name = "Dorm2FCorridorVolume" };
        dormCorridorArea.AddChild(dormCorridor);
        dormCorridor.Configure(Core.AreaKind.DormitoryCorridor, 1, "宿舍楼");
        campus.AddChild(dormCorridorArea);

        // 教学楼 1F 门厅（P2-3）：汇文楼薄壳净空南缘居中的 0.9m 小门厅（净 2.0×0.9，x[20.68,22.68] z[2.88,3.78]，
        // 高 2.85 = 吊顶底），由 teach_partition.glb 的门厅隔墙围出；面积 5.13 → Priority≈194931，
        // 在 AreaStack 里胜过整层教室盒（≈5192）与脊线走廊（≈79904）。
        // 旧 14.53×3×3.2 东段门厅（旧主楼 (‑9.615,1.5,‑55.6)）作废。
        var teachHallArea = new Area3D { Name = "Area_Teach1F_Hall" };
        CampusPoint hallAnchor = CampusLayout.TeachHallCenter;
        float hallH = CampusLayout.TeachInteriorCeilingBottomY;   // 2.85
        teachHallArea.Position = new Vector3(hallAnchor.X, hallH * 0.5f, hallAnchor.Z);
        teachHallArea.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D
            {
                Size = new Vector3(CampusLayout.TeachHallHalfWidth * 2f, hallH, CampusLayout.TeachHallDepth),
            },
        });
        var teachHall = new World.AreaVolume { Name = "TeachHallVolume" };
        teachHallArea.AddChild(teachHall);
        teachHall.Configure(Core.AreaKind.TeachingBuildingHall, 0, "教学楼");
        // M7X：门厅语义体积随楼体缩放根；P2-2/P2-3 起缩放根单位阵（P1a 断言 root_identity）。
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
            CampusPoint lampAnchor = CampusLayout.TeachCorridorLampAnchor(i);
            lamp.Position = new Vector3(lampAnchor.X, 4.5f, lampAnchor.Z);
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
            AddBulbGlobe(bulb);
            campus.AddChild(bulb);
            BuiltCount++;
        }

        // 宿舍楼 F2 走廊灯 ×2（阶段 4）——源仓数值直译（同 F1 门厅灯口径）：
        // `InteriorKit.BuildCorridorLighting` 宿舍 2F 由 `CampusBuilder.cs:943` 调用；
        // 强度 0.85、范围 7、颜色 (1,0.9,0.7)、不投射阴影、y = 2×3.0 + 3.0 - 0.34 = 5.66、
        // 灯泡发光体 0.16×0.22×0.16 / 自发光 (1,0.93,0.72) / 下挂 0.1。
        // P2-4（2026-12-31）：迁到新薄壳 2F 东段走廊（x[34.185,51.135] 长 16.95、中心 42.66、z=-34.45），
        // 仍按源仓比例 ±0.31×走廊长 = ±5.2545 沿长轴布点（x=37.405 / 47.915），y 保持 5.66（AUD-495/P1a）。
        // 灯名不含 Lamp/教学楼，不进 DayNightLighting 收集组 → 保持常亮（源仓宿舍室内灯白昼不熄）。
        float dormF2BulbOffset = CampusLayout.DormCorridorBulbOffset;
        for (int i = 0; i < 2; i++)
        {
            var bulb = new Node3D { Name = $"宿舍楼_F2_Bulb_{i:00}" };
            bulb.Position = new Vector3(
                CampusLayout.DormCorridorCenterX + (i == 0 ? -dormF2BulbOffset : dormF2BulbOffset),
                CampusLayout.DormFloor2BulbY, CampusLayout.GuangMing.CenterZ);
            var light = new OmniLight3D
            {
                Name = "Light",
                LightColor = new Color(1f, 0.9f, 0.7f),
                OmniRange = 7f,
                LightEnergy = 0.85f,
                ShadowEnabled = false,
            };
            bulb.AddChild(light);
            AddBulbGlobe(bulb);
            campus.AddChild(bulb);
            BuiltCount++;
        }

        // 教学楼门厅/走廊吸顶灯（S10b）：口径对齐 S07 宿舍水房/走廊灯泡——强度 1.2、范围 7、
        // 颜色 (1,0.9,0.7)、不投影阴影、常亮。节点名不含 Lamp/教学楼，
        // 因此不进 DayNightLighting 的走廊灯收集组（含"教学楼"的节点会被白天写 0）。
        // P2-3（2026-12-31）：从旧主楼 (z=-55.6/-58.8) 迁入汇文楼新薄壳 1F 室内：
        //   · 门厅两盏贴门厅吊顶底 2.62 − 0.01 = 2.61，在门厅净空 (x 20.68..22.68, z 2.88..3.78) 中线上 x=center±0.45；
        //   · 走廊三盏贴 1F 吊顶底 2.85 − 0.01 = 2.84，沿脊线中轴 x=21.68 三等分在 z 1.19 / 1.77 / 2.35。
        float teachLampY = CampusLayout.TeachInteriorCeilingBottomY - 0.01f;   // 2.84
        float hallLampY = CampusLayout.TeachHallSoffitBottomY - 0.01f;         // 2.61
        CampusRect hallInner = CampusLayout.TeachHallInnerRect;
        CampusRect spineRect = CampusLayout.TeachHuiWenSpineRect;
        var teachBulbs = new (string name, float x, float y, float z)[]
        {
            ("Teach1F_HallBulb_00", hallInner.CenterX - 0.45f, hallLampY, hallInner.CenterZ),
            ("Teach1F_HallBulb_01", hallInner.CenterX + 0.45f, hallLampY, hallInner.CenterZ),
            ("Teach1F_CorridorBulb_00", spineRect.CenterX, teachLampY, spineRect.MinZ + 0.34f),
            ("Teach1F_CorridorBulb_01", spineRect.CenterX, teachLampY, spineRect.MinZ + 0.92f),
            ("Teach1F_CorridorBulb_02", spineRect.CenterX, teachLampY, spineRect.MinZ + 1.50f),
        };
        foreach (var b in teachBulbs)
        {
            var bulb = new Node3D { Name = b.name };
            bulb.Position = new Vector3(b.x, b.y, b.z);
            var light = new OmniLight3D
            {
                Name = "Light",
                LightColor = new Color(1f, 0.9f, 0.7f),
                OmniRange = 7f,
                LightEnergy = 1.2f,
                ShadowEnabled = false,
            };
            bulb.AddChild(light);
            AddBulbGlobe(bulb);
            campus.AddChild(bulb);
            BuiltCount++;
        }

        // 教学楼南立面窗光：M7BH 起不在这里建固定覆盖片——改为 BuildFacadeWindows 里按
        // WindowLightRules 的 20% 抽亮，把「亮玻璃」逐格嵌进真实窗框（WGlowT_0..13）。
        // 旧的两片固定片（x=-19/-9、y=5.5、1.45×1.30）在 M7X 楼体放大 1.25× 后与窗格
        // 错位 0.4–0.5m，21:30 整栋楼只有两块偏着的发光矩形，等于抽亮规则没落地。

        // 宿舍楼南立面窗光 ×2（P2-4：迁到新薄壳南立面 3F 排 y=6.4 的两跨窗（x=36.66/41.56），
        // 贴窗玻璃前 4.65cm（DormGlowPaneZ=-33.3575，仍收在冻结包络 -33.19 内 0.167m）；
        // 节点名/共享 WindowGlowDorm 材质/真模 GlowPaneDorm 网格与 Spill 口径不变（AUD-411/412）。）
        Material dormLit = GlowUnshaded("WindowGlowDorm", new Color("ffdca8"), 1.2f);
        // B6（2026-12-24）：两片换 facade_residual_s72.glb 的 GlowPaneDorm 真模
        // （ArrayMesh；AUD-412 已升级为「ArrayMesh + 共享 WindowGlowDorm 材质 + 等价包络」）。
        float dormGlowX0 = CampusLayout.GuangMing.CenterX + CampusLayout.DormWindowOffsetsX[1]; // 36.66
        float dormGlowX1 = CampusLayout.GuangMing.CenterX + CampusLayout.DormWindowOffsetsX[2]; // 41.56
        float dormGlowY = CampusLayout.DormWindowRowY[1];                                        // 6.4
        float dormGlowZ = CampusLayout.DormGlowPaneZ;                                             // -33.3575
        var dormPane0 = new MeshInstance3D
        {
            Name = "WGlowD_0",
            Mesh = GlowPaneDormMesh(),
            MaterialOverride = dormLit,
            Position = new Vector3(dormGlowX0, dormGlowY, dormGlowZ),
        };
        AttachWindowSpill(dormPane0);
        campus.AddChild(dormPane0);
        var dormPane1 = new MeshInstance3D
        {
            Name = "WGlowD_1",
            Mesh = GlowPaneDormMesh(),
            MaterialOverride = dormLit,
            Position = new Vector3(dormGlowX1, dormGlowY, dormGlowZ),
        };
        AttachWindowSpill(dormPane1);
        campus.AddChild(dormPane1);
        BuiltCount += 2;
    }

    /// <summary>
    /// S44：灯泡发光体（0.16×0.22×0.16、下挂 0.1、自发光 InteriorBulb）改
    /// `prop/prop_bulb_globe.glb`（1 mesh，单 mesh 件收回根）。灯节点名与 OmniLight3D
    /// 不动，BuiltCount 口径不变（只数灯节点）。
    /// </summary>
    private static void AddBulbGlobe(Node3D bulb)
    {
        var globe = InstantiateSiteAsset(PropAssetDir, "prop_bulb_globe", bulb, "BulbGlobe",
            new Vector3(0, -0.1f, 0));
        if (globe != null)
            OverrideAllSiteAssetMaterials(globe, InteriorBulbMaterial);
    }

    /// <summary>S44：三处灯泡共用的 InteriorBulb 自发光（原为每个调用点各建一份）。</summary>
    private static Material? _interiorBulbMaterial;

    private static Material InteriorBulbMaterial => _interiorBulbMaterial ??=
        GeometryKit.Glow("InteriorBulb", new Color(1f, 0.93f, 0.72f), 1f);

    // ──────────────────────────────────────────────
    // 场景几何复刻批（P0 简化构件）
    // ──────────────────────────────────────────────

    /// <summary>
    /// 立面细件（AUD-421 转真判据）。数值/命名照 Unity 仓
    /// `CampusBuilder.BuildFacadeTrim`（CampusBuilder.cs:1368-1495）：
    /// 女儿墙 0.7×0.24、压顶 0.06 厚每侧外挑 0.07、勒脚 0.6×0.12（正立面拆两段让门洞）、
    /// 雨水管直径 0.16 背侧两角、屋顶水箱 9 件/座。屋面天线只有教学楼有，且 S11 起
    /// 整件由 `teach_roof_equip.glb` 承担（AUD-426 要求代码路径不再产 `RoofAntenna_*`）。
    /// 门头雨棚照 `CampusBuilder.cs:1039-1052`（3 件：顶板+两撑）；门头压梁照
    /// `CampusBuilder.cs:626-631`；楼名匾照 `CampusBuilder.cs:571-577`（板宽按字数推导）。
    ///
    /// spike 适配（逐条注记，不发明新数值）：
    /// - spike 只有 3 栋楼体（教学/食堂/宿舍）→ 计数按 3 栋派生：女儿墙 12、压顶 12、
    ///   勒脚 14（教学/宿舍各 5 段=拆门洞，食堂无门 4 段）、雨水管 6、水箱 9；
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
        // S11：教学楼女儿墙/压顶/勒脚/屋面天线改由外壳资产（teach_slab_edges / teach_canopy /
        // teach_roof_equip）承担，压梁改 teach_trim_lintel 资产；其余代码路径不动。
        // S39：`roofAntenna` 形参删除——三处调用要么传 false（食堂/宿舍），
        // 要么 `visualFromAsset:true`（教学楼），代码天线分支早已不可达。
        // B2b（2026-12-23）：6 根真模雨水管套件（DrainPipe_{Teach,Canteen,Dorm}_{L,R}）；
        // 三处 BuildFacadeTrim 按名摘到各自 parent（teachDetails / details），原位置/高度/共享 DrainPipe 材质不变。
        var drainPipeKit = InstantiateKitAsset(SiteAssetDir, campus, "facade_drainpipes_s59", "FacadeDrainPipeKit");
        // P2-6：食堂落水管改用随服务大楼 8m 重导的 cant_drainpipes.glb（DrainPipe_Canteen_L/R，贴北墙 flush）。
        var cantDrainPipeKit = InstantiateKitAsset(CantAssetDir, campus, "cant_drainpipes", "CantDrainPipeKit");
        // P2-2：教学楼细件按汇文楼冻结锚点派生（薄壳视觉主体 23.74×3.53；楼名匾/压梁/雨水管随新址）。
        CampusRect huiBody = CampusLayout.TeachingBodyBounds(CampusLayout.HuiWen);
        BuildFacadeTrim(teachDetails, "Teach",
            new Vector3(CampusLayout.HuiWen.CenterX, 0f, huiBody.CenterZ),
            new Vector3(huiBody.Width, CampusLayout.TeachShellHeight, huiBody.Depth),
            0.6f, true, false, "教学楼", 3.6f, ClassroomLintelSkipLocalX(), visualFromAsset: true,
            drainPipeKit: drainPipeKit);
        // 食堂（P2-6：服务大楼冻结 L 形 14.75×12.03×8.0 @(64.64,-15.91)；楼名匾在南墙正门上方 3.50m）
        BuildFacadeTrim(details, "Canteen",
            new Vector3(CampusLayout.ServiceBuilding.CenterX, 0f, CampusLayout.ServiceBuilding.CenterZ),
            new Vector3(CampusLayout.ServiceBuilding.Width, CampusLayout.ServiceShellHeight,
                CampusLayout.ServiceBuilding.Depth),
            0f, false, false, "食堂", CampusLayout.ServicePlaqueY,
            drainPipeKit: drainPipeKit, cantDrainPipeKit: cantDrainPipeKit);
        // 宿舍楼（P2-4：冻结新址 24.65×12×2.52 @(39.11,-34.45)，门洞 1.2×2.4 居中）——源仓 roofTank:true
        CampusRect dormFoot = CampusLayout.DormFootprintRect;
        BuildFacadeTrim(details, "Dorm",
            new Vector3(CampusLayout.GuangMing.CenterX, 0f, CampusLayout.GuangMing.CenterZ),
            new Vector3(dormFoot.Width, CampusLayout.DormShellHeight, dormFoot.Depth),
            0.6f, true, true, "宿舍楼", 5.1f, drainPipeKit: drainPipeKit);
        ReleaseKitRoot(drainPipeKit);
        ReleaseKitRoot(cantDrainPipeKit);

        // S33：三块楼名匾背板收进 facade_name_plaques.glb（campus 世界坐标），
        // Label3D 仍由 BuildFacadeTrim 创建。教学楼节点移到 teachDetails 以保持既有路径。
        var plaques = InstantiateSiteAsset(SiteAssetDir, "facade_name_plaques", campus,
            "Vis_FacadeNamePlaques", Vector3.Zero);
        if (plaques != null)
        {
            Material board = GeometryKit.Solid("BoardFrame", new Color(0.30f, 0.25f, 0.18f)), dormBoard = GeometryKit.Solid("DormPlaqueBoard", new Color(1f, 1f, 1f)); // V5d：仅宿舍匾白底+COLOR_0
            foreach (string tag in new[] { "Teach", "Canteen", "Dorm" })
                OverrideSiteAssetMaterial(plaques, "NamePlaque_" + tag, tag == "Dorm" ? dormBoard : board);
            if (FindSiteMesh(plaques, "NamePlaque_Teach") is Node3D teachPlaque)
            {
                Transform3D global = teachPlaque.GlobalTransform;
                // GLB 内部还有一层 facade_name_plaques 根，实际父级不是 plaques。
                // 对真实父级 RemoveChild，才能建立 FacadeDetailsTeach/NamePlaque_Teach 路径。
                teachPlaque.GetParent()?.RemoveChild(teachPlaque);
                ClearOwnership(teachPlaque);
                teachDetails.AddChild(teachPlaque);
                teachPlaque.GlobalTransform = global;
                // P2-2：facade_name_plaques.glb 的 NamePlaque_Teach 烘死在旧主楼正面
                // (x=-14, 板心 z=-53.96)；按 delta 平移到汇文楼新门面（x=21.68, z=body.MaxZ+0.04）。
                CampusRect plaqueBody = CampusLayout.TeachingBodyBounds(CampusLayout.HuiWen);
                teachPlaque.GlobalPosition += new Vector3(
                    CampusLayout.HuiWen.CenterX - CampusLayout.LegacyTeachPlaqueBakedX,
                    0f,
                    (plaqueBody.MaxZ + 0.04f) - CampusLayout.LegacyTeachPlaqueBakedZ);
            }
            // P2-4（2026-12-31）：facade_name_plaques.glb 的 NamePlaque_Dorm 烘死在旧正立面
            // (x=16, 板心 z=-78.96, y 4.675..5.525)；按 delta 平移到光明院新南立面门头正上方
            // (x=39.11, 板背贴主墙面 DormSouthFaceZ=-33.27 → 板心 z=-33.24，板身 0.06 厚收在冻结包络内)。
            if (FindSiteMesh(plaques, "NamePlaque_Dorm") is Node3D dormPlaque)
            {
                dormPlaque.GlobalPosition += new Vector3(
                    CampusLayout.GuangMing.CenterX - CampusLayout.LegacyDormPlaqueBakedX,
                    0f,
                    (CampusLayout.DormSouthFaceZ + 0.03f) - CampusLayout.LegacyDormPlaqueBakedZ);
            }
            // P2-6（2027-01-01）：NamePlaque_Canteen 烘死旧正立面 (18,1.6,-39.96)；按 delta 平移到
            // 服务大楼南墙正门上方 (ServicePlaqueX, ServicePlaqueY, SouthFaceZ+0.04)（板厚 0.06 贴墙）。
            if (FindSiteMesh(plaques, "NamePlaque_Canteen") is Node3D canteenPlaque)
            {
                canteenPlaque.GlobalPosition += new Vector3(
                    CampusLayout.ServicePlaqueX - CampusLayout.LegacyCanteenPlaqueBakedX,
                    CampusLayout.ServicePlaqueY - CampusLayout.LegacyCanteenPlaqueBakedY,
                    CampusLayout.ServicePlaqueBoardZ - CampusLayout.LegacyCanteenPlaqueBakedZ);
            }
        }

        // C 近景细作（2026-12-20）：宿舍正立面外露线槽/接线盒/电表箱、入口台阶、入口扶手栏杆
        BuildDormDressing(campus);
    }

    /// <summary>
    /// C 近景细作（2026-12-20）→ D 真模重做 → P2-4（2026-12-31）紧凑重导：
    /// 旧 dorm_dressing.glb（assets/art/models/site/，world 坐标烘死在旧正立面 z=-79，含台阶/栏杆/外挑
    /// 线槽/落水管/空调位等外挑 0.1~2.2m 的件）在新 2.52m 进深冻结包络（墙皮 = 冻结 AABB 边界，无外挑余量）
    /// 下放不下 → 以 art/src/dorm/build_dorm_compact_p24.py 重导到 assets/art/models/dorm/dorm_dressing.glb
    /// （14 个 mesh 名逐字保留：石门套/门槛/内开双扇格栅门/执手/1F 走廊明线电表箱+接线盒+落水管/1F 楼梯扶手），
    /// 全部收在冻结 AABB 内；纯视觉零碰撞；按名前缀换回 GeometryKit 共享材质；不动 BuiltCount。
    /// 旧 site/dorm_dressing.glb 文件留盘未动（P5-1 统一销账）。
    /// </summary>
    private void BuildDormDressing(Node3D campus)
    {
        var kit = InstantiateSiteAsset(DormAssetDir, "dorm_dressing", campus, "Vis_DormDressing", Vector3.Zero);
        if (kit == null)
            return;
        // S51：石材/木门/金属件接 house 共享图集（同一 HouseAtlas 实例，UV 分区取材质）；
        // 黄铜把手/电表旋钮、门玻璃/表玻璃仍用纯色或玻璃材质。
        StandardMaterial3D houseAtlas = HouseAtlas();
        StandardMaterial3D brass = GeometryKit.Solid("DormDressBrass", new Color(0.69f, 0.55f, 0.27f));
        brass.MetallicSpecular = 0.78f;
        brass.Roughness = 0.30f;
        StandardMaterial3D meterGlass = GeometryKit.Solid("DormDressMeterGlass", new Color(0.08f, 0.11f, 0.14f));
        meterGlass.MetallicSpecular = 0.65f;
        meterGlass.Roughness = 0.12f;
        Material doorGlass = BuildWindowGlass();
        foreach (Node node in kit.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (node is not MeshInstance3D mesh)
                continue;
            string n = mesh.Name.ToString();
            Material m = n.StartsWith("DormDress_DoorHandle") ? brass
                : n.StartsWith("DormDress_MeterKnob") ? brass
                : n.StartsWith("DormDress_DoorGlass") ? doorGlass
                : n.StartsWith("DormDress_MeterGlass") ? meterGlass
                : houseAtlas;
            mesh.MaterialOverride = m;
            mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
        }
    }

    private void BuildFacadeTrim(Node3D parent, string tag, Vector3 basePos, Vector3 size,
        float doorHalf, bool hasPlinth, bool roofTank, string plaqueText, float plaqueY,
        (float A, float B)[]? lintelSkipX = null, bool visualFromAsset = false,
        Node3D? drainPipeKit = null, Node3D? cantDrainPipeKit = null)
    {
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
        // 女儿墙立在板顶边缘内侧 0.12（尺寸已烘焙进 S34 资产）。
        float parapetBase = topY + 0.6f;
        float roofTop = topY + 0.6f;

        // ── 女儿墙 + 压顶（源仓 1386-1410）──
        // S11：教学楼由 teach_slab_edges 承担；S34：食堂/宿舍 16 件进
        // facade_parapets.glb，节点 translation 保留（AUD-430 读 cap.Position.Y）。
        if (!visualFromAsset && (tag == "Canteen" || tag == "Dorm"))
        {
            // P2-4：宿舍女儿墙/压顶改用紧凑重导件 dorm/dorm_parapets（8 mesh）。
            // P2-6：食堂改用随服务大楼 L 形 14.75×12.03 重导的 cant/cant_parapets（9 mesh：
            // 8 件 Parapet*_Canteen_* + Canteen_RoofTrim 屋面板，节点 translation=(64.64,y,-15.91)）。
            var parapets = tag == "Dorm"
                ? InstantiateSiteAsset(DormAssetDir, "dorm_parapets", parent, "Vis_Parapets_" + tag, Vector3.Zero)
                : InstantiateSiteAsset(CantAssetDir, "cant_parapets", parent, "Vis_Parapets_" + tag, Vector3.Zero);
            if (parapets != null)
            {
                string suffix = "_" + tag + "_";
                bool keepPart;
                // glTF 可能再包一层 Node3D：递归收集真正的 mesh 节点，
                // 只保留本栋 8 件（食堂另保留 Canteen_RoofTrim），并把它们提升为 parent 的直接子级
                // （AUD-430 按 parent/ParapetCap_<tag>_F / Canteen_RoofTrim 直接路径取值）。
                var parts = new System.Collections.Generic.List<MeshInstance3D>();
                CollectSiteMeshes(parapets, parts);
                foreach (MeshInstance3D part in parts)
                {
                    string n = part.Name.ToString();
                    keepPart = n.Contains(suffix)
                        || (tag == "Canteen" && n == "Canteen_RoofTrim");
                    // GLB 内部还有一层根，实际父级不是 parapets。
                    // 从真实父级摘下，才能把 mesh 提升为 parent 的直接子级。
                    Node? holder = part.GetParent();
                    if (holder == null)
                        continue;
                    if (!keepPart)
                    {
                        // 同帧审计：不能 QueueFree，否则另一栋仍在树里被计数/判材质。
                        holder.RemoveChild(part);
                        part.Free();
                        continue;
                    }
                    Transform3D global = part.GlobalTransform;
                    holder.RemoveChild(part);
                    ClearOwnership(part);
                    parent.AddChild(part);
                    part.GlobalTransform = global;
                    OverrideSiteAssetMaterial(part, n,
                        n == "Canteen_RoofTrim"
                            ? GeometryKit.Solid("RoofTrim", new Color(0.54f, 0.50f, 0.45f))
                            : parapetMat);
                }
                parapets.QueueFree();
            }
        }
        if (!visualFromAsset)
            BuiltCount += 4 + 2 + 2 + 2;

        // ── 勒脚（源仓 1412-1429）：正立面拆两段让门洞；无门楼体整段 ──
        // S11：教学楼五段勒脚已含在 teach_canopy.glb。S32：visualFromAsset 时
        // 整条代码分支（含旧 else if 的整段 F/B/L/R）都不再执行——旧 else if
        // 会在教学楼重复建 4 段，且正面整段横跨门洞。
        // S36：宿舍 5 段与门头压梁一起收进 dorm_plinth_lintel.glb，节点名保留，
        // AUD-423/427/429 仍按前缀计数；当前宿舍断点表只切出 1 段压梁。
        if (hasPlinth && !visualFromAsset && tag == "Dorm")
        {
            // P2-4：5 段勒脚按新 24.65×2.52 薄壳重导（dorm/ dorm_plinth_lintel，0.08 厚贴主墙面、
            // 段间止于四角壁柱、外皮 = 冻结包络）；PorchLintel_Dorm 占位仍隐藏（AUD-427 计 2）。
            var dormTrim = InstantiateSiteAsset(DormAssetDir, "dorm_plinth_lintel", parent,
                "Vis_DormPlinthLintel", Vector3.Zero);
            if (dormTrim != null)
            {
                foreach (string node in new[]
                {
                    "PlinthBand_Dorm_F1", "PlinthBand_Dorm_F2", "PlinthBand_Dorm_B",
                    "PlinthBand_Dorm_L", "PlinthBand_Dorm_R",
                })
                {
                    OverrideSiteAssetMaterial(dormTrim, node, plinthMat);
                }
                OverrideSiteAssetMaterial(dormTrim, "PorchLintel_Dorm", parapetMat);
                // D（2026-12-20）真模门套：门楣/檐口/拱心石由 dorm_dressing.glb 承担；
                // 原 12.4m 通长门头压梁（y 2.40..2.68）会横穿 1F 真模窗中上部，改只隐藏视觉、
                // 节点保留（AUD-427 仍按前缀计 2、AUD-429 零碰撞）。
                if (dormTrim is VisualInstance3D rootVi && rootVi.Name.ToString() == "PorchLintel_Dorm")
                    rootVi.Visible = false;
                foreach (Node n in dormTrim.FindChildren("*", "VisualInstance3D", true, false))
                {
                    if (n is VisualInstance3D vi && vi.Name.ToString() == "PorchLintel_Dorm")
                        vi.Visible = false;
                }
            }
        }
        if (!visualFromAsset)
            BuiltCount += 5;

        // ── 雨水管两根（源仓 1432-1439）：背侧两角，高到楼顶 ──
        // B2b（2026-12-23）：GeometryKit.Cylinder 换真模 facade_drainpipes_s59（圆管+底部弯头+雨水斗+
        // 3 道卡箍支臂）；节点名 DrainPipe_<tag>_L/R（AUD-424 计 6）、原中心位置/高度 H、共享 DrainPipe 材质。
        float pipeY = size.Y * 0.5f;
        float pipeX = size.X * 0.5f - 0.45f;
        float pipeZ = z0 - 0.06f;
        Node3D? kitForTag = drainPipeKit;
        if (tag == "Canteen")
        {
            // P2-6：服务大楼高 8m → 落水管用 cant_drainpipes（局部 y±4.0、z±0.10）贴北墙外皮
            // z0=-21.925：管心 z=z0+0.10 使管身收在冻结包络内（z[-21.925,-21.725]），管顶 y=8.0。
            kitForTag = cantDrainPipeKit;
            pipeY = CampusLayout.ServiceShellHeight * 0.5f;
            pipeZ = CampusLayout.ServiceNorthFaceZ + 0.10f;
        }
        if (tag == "Dorm")
        {
            // P2-4：新薄壳墙皮即冻结包络（北墙外无外挑余量）→ 两根落水管从旧北墙外移到南立面两端
            // 贴墙：管心距两端 0.50m（x=27.285 / 50.935，避开四角壁柱），管身局部 z∈[-0.24,+0.12] 以 +0.12
            // 贴南墙皮 z1=-33.19 → 全部落在冻结 AABB 内（z[-33.55,-33.19]）。
            pipeX = size.X * 0.5f - 0.50f;
            pipeZ = z1 - 0.12f;
        }
        if (kitForTag != null)
        {
            AdoptKitMesh(kitForTag, "DrainPipe_" + tag + "_L", parent, pipeMat,
                new Vector3(cx - pipeX, pipeY, pipeZ));
            AdoptKitMesh(kitForTag, "DrainPipe_" + tag + "_R", parent, pipeMat,
                new Vector3(cx + pipeX, pipeY, pipeZ));
        }
        else
        {
            GD.PushError($"B2 落水管套件缺失：{tag} 雨水管未挂载");
        }
        BuiltCount += 2;

        // ── 屋顶水箱 9 件（源仓 1446-1475）：S27 收进 site_dorm_roof_tank.glb，
        // 节点名保持 RoofTank*（AUD-425 按前缀计 9），运行期统一换 RoofEquip。
        if (roofTank)
        {
            var tank = InstantiateSiteAsset(SiteAssetDir, "site_dorm_roof_tank", parent,
                "Vis_RoofTank_Dorm", new Vector3(cx - size.X * 0.2f, roofTop, cz));
            if (tank != null)
                OverrideAllSiteAssetMaterials(tank, equipMat);
            BuiltCount += 9;
        }

        // ── 屋顶天线：S11 起只有教学楼有天线，且整件在 teach_roof_equip.glb 里；
        // S39 删掉原 `roofAntenna && !visualFromAsset` 代码分支——三处调用要么传
        // roofAntenna:false，要么 visualFromAsset:true，分支永不执行（AUD-426
        // 本就要求运行时 `RoofAntenna_` 计数为 0）。

        // ── 宿舍门头雨棚 3 件（源仓 1039-1052）：S27 收进 site_dorm_door_canopy.glb，
        // 节点名保持 DoorCanopy_*（AUD-427 按前缀计 3），运行期统一换 Parapet。
        if (tag == "Dorm")
        {
            // P2-4：门头雨棚按新 24.65×2.52 薄壳重导为门口檐口 3 件（dorm/ dorm_door_canopy：
            // DoorCanopy_Slab 2.20×0.16×0.08 + Brace_L/R，world 坐标已烘在新门洞正上方、外挑 0.08 贴冻结包络）；
            // 旧 site_dorm_door_canopy（3.08×0.172×1.187 @z1+0.55 外挑 1.18m）放不进冻结包络，留盘销账 P5-1。
            var canopy = InstantiateSiteAsset(DormAssetDir, "dorm_door_canopy", parent,
                "Vis_DoorCanopy_Dorm", Vector3.Zero);
            if (canopy != null)
                // S51：雨棚板接 house 图集抹灰分区，斜撑接 steel 分区；同一 HouseAtlas 共享实例。
                OverrideAllSiteAssetMaterials(canopy, HouseAtlas());
            BuiltCount += 3;
        }

        // ── 门头压梁（源仓 626-631）：spike 无门廊，按门洞上沿 2.4+0.14 贴墙 ──
        // M7CG：这根本来按 size.X*0.62（教学楼 14.88m 局部＝18.6m 世界）通长压在 1F 窗腰上。
        // 原先 1F 窗是贴墙假玻璃，横梁只当立面装饰；现在教学楼西端两格切了真窗洞，
        // 18.6m 的横梁会正对穿在两扇窗中间（G4 从外面看是"一道灰梁横穿窗"）。
        // 口径：压梁照旧只做门头，遇到真窗洞按洞宽切断——墙上有洞，贴墙件就得让洞。
        if (doorHalf > 0f)
        {
            float lx0 = cx - size.X * 0.31f, lx1 = cx + size.X * 0.31f;
            var cuts = new List<(float A, float B)>();
            if (lintelSkipX != null)
            {
                foreach (var (a, b) in lintelSkipX)
                {
                    float ca = Mathf.Clamp(a, lx0, lx1), cb = Mathf.Clamp(b, lx0, lx1);
                    if (cb > ca)
                        cuts.Add((ca, cb));
                }
            }
            cuts.Sort((p, q) => p.A.CompareTo(q.A));

            // 分段表（断点不变）：S11 起教学楼按这份分段落 teach_trim_lintel 资产。
            var segs = new List<(float A, float B)>();
            float cursor = lx0;
            foreach (var (a, b) in cuts)
            {
                if (a - cursor > 1.20f)
                    segs.Add((cursor, a));
                cursor = Mathf.Max(cursor, b);
            }
            if (lx1 - cursor > 1.20f)
                segs.Add((cursor, lx1));

            if (visualFromAsset && segs.Count == 1)
            {
                // 当前数据（教室两跨断点）只切出 1 段；资产即按这一段建模。
                InstantiateTeachAsset("teach_trim_lintel", parent,
                    "PorchLintel_" + tag, new Vector3((segs[0].A + segs[0].B) / 2f, 2.40f, z1 + 0.04f));
            }
            else
            {
                // S36：当前调用只剩 Dorm（门头压梁已随 dorm_plinth_lintel 生成）；
                // Canteen 的 doorHalf=0，不进入本分支。保留计数口径。
                BuiltCount += segs.Count;
            }
        }

        // ── 楼名匾（源仓 571-577）：板宽按字数推导，贴墙面 4cm ──
        // S33：背板由 BuildFacadeDetails 统一实例化 facade_name_plaques.glb，
        // 这里只保留 Label3D（AUD-428 同时要求 NamePlaque_* 节点与文字）。
        Vector3 plaquePos = tag == "Canteen"
            ? new Vector3(CampusLayout.ServicePlaqueX, CampusLayout.ServicePlaqueY,
                CampusLayout.ServicePlaqueZ)
            : new Vector3(cx, plaqueY, z1 + 0.09f);
        var label = new Label3D
        {
            Name = "PlaqueText_" + tag,
            Text = plaqueText,
            Position = plaquePos,
            FontSize = 64,
            PixelSize = 0.006f,
            Modulate = new Color(0.94f, 0.92f, 0.86f), Visible = tag != "Dorm", // V5d：宿舍匾字形由 facade_name_plaques.glb 的 NamePlaque_Dorm 凹刻承担（教学/食堂不动）；节点/文案保留（AUD-428 只查 Text）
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

        // 土带 4 条（源仓 1765-1772，带碰撞）；B5b 起视觉盖片换 Blender 真模。
        float czMid = (zMin + zMax) * 0.5f;
        var edgeKit = InstantiateKitAsset(SiteAssetDir, outside, "south_edge_real_s69",
            "SouthEdgeKit");
        Mesh? bandS = FindKitMesh(edgeKit, "Outside_S_Mesh");
        Mesh? bandN = FindKitMesh(edgeKit, "Outside_N_Mesh");
        Mesh? bandW = FindKitMesh(edgeKit, "Outside_W_Mesh");
        Mesh? bandE = FindKitMesh(edgeKit, "Outside_E_Mesh");
        if (bandS == null || bandN == null || bandW == null || bandE == null)
            GD.PushError("B5b south_edge_real_s69.glb 缺 Outside_*_Mesh（不回退代码几何）");
        AddBand(outside, "Outside_S", new Vector3(0f, -0.1f, zMax + band / 2f),
            new Vector3(spanX, 0.06f, band), dirt, bandS);
        AddBand(outside, "Outside_N", new Vector3(0f, -0.1f, zMin - band / 2f),
            new Vector3(spanX, 0.06f, band), dirt, bandN);
        AddBand(outside, "Outside_W", new Vector3(xMin - band / 2f, -0.1f, czMid),
            new Vector3(band, 0.06f, depth), dirt, bandW);
        AddBand(outside, "Outside_E", new Vector3(xMax + band / 2f, -0.1f, czMid),
            new Vector3(band, 0.06f, depth), dirt, bandE);
        ReleaseKitRoot(edgeKit);
        BuiltCount += 4 + 2 + 2 + 2;

        // B5a（2026-12-24）：环带可见件换 Blender 真模套件 outside_ring_real_s68.glb。
        // Tread/Apron 逐件摘取（保名/保父级/保旧节点中心）；杂草与碎石取套件内
        // BladeProto/PebbleProto 原型网格，仍按旧随机种子与缩放实例化，计数/零碰撞不变。
        var ringKit = InstantiateKitAsset(SiteAssetDir, outside, "outside_ring_real_s68",
            "OutsideRingKit");
        AdoptKitMesh(ringKit, "Tread_S", outside, tread, new Vector3(0f, -0.0625f, zMax + 1.6f));
        AdoptKitMesh(ringKit, "Tread_N", outside, tread, new Vector3(0f, -0.0625f, zMin - 1.6f));
        AdoptKitMesh(ringKit, "Tread_W", outside, tread, new Vector3(xMin - 1.6f, -0.0625f, czMid));
        AdoptKitMesh(ringKit, "Tread_E", outside, tread, new Vector3(xMax + 1.6f, -0.0625f, czMid));
        AdoptKitMesh(ringKit, "Apron_S", outside, apron, new Vector3(0f, -0.0525f, zMax + 0.25f));
        AdoptKitMesh(ringKit, "Apron_N", outside, apron, new Vector3(0f, -0.0525f, zMin - 0.25f));
        AdoptKitMesh(ringKit, "Apron_W", outside, apron, new Vector3(xMin - 0.25f, -0.0525f, czMid));
        AdoptKitMesh(ringKit, "Apron_E", outside, apron, new Vector3(xMax + 0.25f, -0.0525f, czMid));
        Mesh? bladeProto = FindKitMesh(ringKit, "BladeProto");
        Mesh? pebbleProto = FindKitMesh(ringKit, "PebbleProto");
        if (bladeProto == null || pebbleProto == null)
            GD.PushError("B5a outside_ring_real_s68.glb 缺 BladeProto/PebbleProto（不回退代码几何）");
        ReleaseKitRoot(ringKit);
        BuiltCount += 4 + 2 + 2 + 2;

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
                    Mesh = bladeProto,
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
            var pebble = new MeshInstance3D
            {
                Name = "Pebble_" + i,
                Mesh = pebbleProto,
                Position = pos,
                Scale = new Vector3(sx, sy, sz),
                MaterialOverride = pebbleMat,
            };
            outside.AddChild(pebble);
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
        // B5b（2026-12-24）：南缘土台/土坎换 Blender 真模（同一套件两段共享网格）。
        var southKit = InstantiateKitAsset(SiteAssetDir, campus, "south_edge_real_s69",
            "SouthEdgeKit");
        Mesh? shelfMesh = FindKitMesh(southKit, "SouthEdgeShelf");
        Mesh? bermMesh = FindKitMesh(southKit, "SouthEdgeBerm");
        if (shelfMesh == null || bermMesh == null)
            GD.PushError("B5b south_edge_real_s69.glb 缺 SouthEdgeShelf/Berm（不回退代码几何）");
        ReleaseKitRoot(southKit);
        foreach (float sign in new[] { -1f, 1f })
        {
            float cx = sign * (gateClear + segW / 2f);
            campus.AddChild(new MeshInstance3D
            {
                Name = "SouthEdgeShelf",
                Mesh = shelfMesh,
                Position = new Vector3(cx, -0.1f, 52.5f),
                MaterialOverride = edgeDirt,
            });
            campus.AddChild(new MeshInstance3D
            {
                Name = "SouthEdgeBerm",
                Mesh = bermMesh,
                Position = new Vector3(cx, 0.3f, 52.2f),
                MaterialOverride = edgeDirt,
            });
        }
        BuiltCount += 2;
    }

    private void AddBand(Node3D parent, string name, Vector3 pos, Vector3 size,
        StandardMaterial3D mat, Mesh? visual)
    {
        // 土带节点本体＝带碰撞的 StaticBody3D（与 Unity 侧「墙外带 transform 持碰撞」同构）；
        // 视觉盖片作为独立 MeshInstance3D 兄弟节点（Outside_S_Mesh），B5b 起由
        // south_edge_real_s69.glb 提供（visual 为空只告警，不回退代码盒）。
        var body = new StaticBody3D { Name = name, Position = pos };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        parent.AddChild(body);
        if (visual != null)
            parent.AddChild(new MeshInstance3D
            {
                Name = name + "_Mesh",
                Mesh = visual,
                Position = pos,
                MaterialOverride = mat,
            });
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
        var group = new Node3D { Name = "UtilityPoles" };
        campus.AddChild(group);

        const float poleX = -68f;
        const int poleCount = 6;
        const float wireY = 6.85f;
        float[] poleZ = new float[poleCount];

        for (int i = 0; i < poleCount; i++)
        {
            poleZ[i] = -45f + i * 18f;
            // S17：杆身 + 横担 + 三只绝缘子 + 拉线整体一件 glb（pivot = 地面中心，
            // 横担沿本地 +x = 横跨线路走向）。旧 Box/Cylinder 六件套全部删除。
            MeshInstance3D? pole = InstantiateSiteMesh("site_utility_pole", group,
                "UtilityPole_" + i, new Vector3(poleX, 0f, poleZ[i]));
            if (pole != null)
                ApplySharedKitMaterial(pole, "utility_pole");
        }
        BuiltCount += poleCount;

        // 电线：单跨悬链 glb（18m、跨中下垂 3% = 0.54m、方截面 3.5cm），
        // 一跨一件、pivot 在起点挂点，yaw −90° 让本地 +x 对齐 +z 走向。
        for (int s = 0; s < poleCount - 1; s++)
        {
            MeshInstance3D? wire = InstantiateSiteMesh("site_wire", group,
                "UtilityWire_" + s, new Vector3(poleX, wireY, poleZ[s]), -90f);
            if (wire != null)
                ApplySharedKitMaterial(wire, "utility_wire");
        }
        BuiltCount += poleCount - 1;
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
        // 地面（Ground）顶面 y=0；源仓三层顶面 -0.01/+0.005/+0.015 相对草地顶 -0.05，
        // 这里整体抬到 0 基准：顶面 +0.01/+0.025/+0.035（层序与间距照源仓）
        float apronTop = 0.01f, ringTop = 0.025f, innerTop = 0.035f;
        // B4b（2026-12-23）：三个 GeometryKit.Cylinder 改 Blender 真模套件
        // plaza_terrazzo_s64（每件含倒角/伸缩缝，AABB 与旧圆柱逐值等价）。
        // 先入树再摘 kit：AdoptKitMesh 靠 GlobalTransform 保锚点。
        // 材质仍取 GeometryKit 共享实例（PlazaApron / PlazaRing / PlazaTerrazzo）；
        // 节点名/直径/高度/顶面标高/零碰撞语义不变，AUD-611~613 同步改为
        // ArrayMesh + AABB 等价判据。
        var plazaKit = InstantiateKitAsset(SiteAssetDir, plaza, "plaza_terrazzo_s64",
            "PlazaTerrazzoKit");
        if (plazaKit != null)
        {
            AdoptKitMesh(plazaKit, "PlazaApron", plaza, apronMat,
                new Vector3(cx, apronTop - 0.02f, cz));
            AdoptKitMesh(plazaKit, "PlazaRing", plaza, ringMat,
                new Vector3(cx, ringTop - 0.0225f, cz));
            AdoptKitMesh(plazaKit, "PlazaTerrazzoInner", plaza, terrazzo,
                new Vector3(cx, innerTop - 0.02f, cz));
            ReleaseKitRoot(plazaKit);
        }
        else
        {
            GD.PushError("B4b 广场水磨石 GLB 缺失，未挂载可见真模：plaza_terrazzo_s64");
        }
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

        // 水面：派工单红线——shader 与水位都不动（旧 TexturedTiled(LakeWater, 7 tiles) 直译）。
        // 2026-12-19 外观审查「湖面像黑沥青」：默认 Roughness=1/无高光，低角度阳光全无反射；
        // 只调材质镜面项（不改贴图/水位/shader）：roughness 0.22 + specular 0.6，留一点水光。
        StandardMaterial3D water = GeometryKit.Textured("LakeWater", SurfaceTextures.Water,
            new Vector3(7, 7, 1), new Color(0.95f, 0.98f, 1f));
        water.Roughness = 0.22f;
        water.MetallicSpecular = 0.60f;

        StandardMaterial3D rock = GeometryKit.Solid("LakeRock", new Color(0.32f, 0.32f, 0.34f));
        StandardMaterial3D reed = GeometryKit.Solid("ReedGreen", new Color(0.3f, 0.36f, 0.22f));

        // B4c（2026-12-24）：水面 / 3 汀步石 / 18 芦苇改 Blender 真模套件 lake_real_s65.glb
        // （先入树后摘 kit；零碰撞；材质仍覆盖共享 GeometryKit 实例，P1a 水面 UV 漂移读
        // MaterialOverride 不变）。缺失只报错，不回退代码几何。
        var lakeKit = InstantiateKitAsset(SiteAssetDir, lake, "lake_real_s65", "LakeRealKit");
        if (lakeKit == null)
        {
            GD.PushError("B4c lake_real_s65 glb 未导入：水面/汀步石/芦苇缺失");
        }
        else
        {
            AdoptKitMesh(lakeKit, "WaterSurface", lake, water, new Vector3(0f, 0.3f, 0f));
        }

        // 湖底：24 边浅碗（单面朝上 + 裙边），顶 0.16 → 0.02，压在水面 0.35 之下。
        // 贴图用既有 CC0 河泥（ShoreWet / AC_brown_mud_03）——原「水位线湿带」那圈 Box 被岸线
        // 模块取代后这个材质会空转（AUD-402/552 要求 6 张 CC0 全在用），落点改到湖底最合适。
        StandardMaterial3D wet = GeometryKit.TexturedAsset("ShoreWet",
            Cc0SurfaceTextures.BrownMud03,
            new Vector3(5.6f / 2f, 0.22f / 0.35f, 0.03f / 2f),
            new Color(0.9f, 0.91f, 0.93f));
        MeshInstance3D? bed = InstantiateSiteMesh("site_lake_bed", lake, "LakeBed", Vector3.Zero);
        if (bed != null)
            bed.MaterialOverride = wet;


        // 岸线：22 件 1/22 圆周模块（弦长 4.07m）。**pivot 在湖心**——模块几何按
        // 半径 14.05..15.90 建好，代码只给 yaw，22 件首尾天然共点，不用算切向偏移。
        // 三个变体按 (i*7)%3 轮转，相邻模块不同型，破"22 件一模一样"的节奏感。
        var banks = new Node3D { Name = "ShoreBanks" };
        lake.AddChild(banks);
        string[] bankAssets = { "site_lake_bank_a", "site_lake_bank_b", "site_lake_bank_c" };
        const int bankCount = 22;
        for (int i = 0; i < bankCount; i++)
        {
            MeshInstance3D? bank = InstantiateSiteMesh(bankAssets[(i * 7) % 3], banks,
                $"ShoreBank_{i:00}", Vector3.Zero, i * 360f / bankCount);
            if (bank != null)
                ApplySharedKitMaterial(bank, bankAssets[(i * 7) % 3]);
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
            AdoptKitMesh(lakeKit, "Rock_" + i, lake, rock, rocks[i]);
        }

        // 驳岸外坡散石 10 块——S17 二审：原来 10 只 SpherePart 灰团在 09:00 逆光下
        // 读成"环湖一圈黑方块"（取证图 s17-lakewide 实拍），换成 S14 已入库的
        // veg_rock_a/b/c 三块 Blender 景石，按角位分 3 个 MultiMesh 批（4/3/3 共 10）。
        // 落位口径不变：r≥16.9（草坡/芦苇之外），pivot 在石底，压 0.78 sy 半沉。
        // S18b：原来借 S14 的 veg_rock_a/b/c（subdiv 3、低频起伏），放大到 1m 级读成
        // "低模灰团"；改用 site_boulder_a/b/c（subdiv 4 + 两层高频，立地 pivot）。
        string[] rockVariants = { "site_boulder_a", "site_boulder_b", "site_boulder_c" };
        int[] rockPerVariant = { 4, 3, 3 };
        var rockBatches = new MultiMesh[rockVariants.Length];
        for (int k = 0; k < rockVariants.Length; k++)
        {
            Mesh? rockMesh = LoadSiteMesh(rockVariants[k]);
            if (rockMesh == null)
                continue;
            rockBatches[k] = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = rockMesh,
                InstanceCount = rockPerVariant[k],
                CustomAabb = campusFoliageBounds,
            };
        }

        int[] rockCursor = new int[rockVariants.Length];
        for (int i = 0; i < 10; i++)
        {
            int k = i % 3;
            MultiMesh? batch = rockBatches[k];
            if (batch == null)
                continue;
            float ang = i * 36f + 14f;
            float rad = Mathf.DegToRad(ang);
            float rr = 16.9f + (i % 3) * 0.35f;
            float s = 0.95f - (i % 4) * 0.10f;
            Basis rot = Basis.FromEuler(new Vector3(0f,
                Mathf.DegToRad((i * 47) % 360), 0f));
            var basis = new Basis(rot.X * s, rot.Y * s * 0.78f, rot.Z * s * 1.05f);
            var pos = new Vector3(Mathf.Cos(rad) * rr, 0f, -Mathf.Sin(rad) * rr);
            batch.SetInstanceTransform(rockCursor[k]++, new Transform3D(basis, pos));
        }

        for (int k = 0; k < rockBatches.Length; k++)
        {
            if (rockBatches[k] == null)
                continue;
            lake.AddChild(new MultiMeshInstance3D
            {
                Name = "SlopeRocks_" + k,
                Multimesh = rockBatches[k],
                // 材质仍走湖岸共享石料（LakeRock 0.32）。试过用资产自带 bankstone 图集：
                // 石面 UV 落在图集的浅灰勾缝上，出图是"白石头+黑顶"，比纯灰更糟，已回退。
                MaterialOverride = rock,
            });
        }

        // 芦苇 6 簇×3 秆（细秆无碰撞）——留在草坡外的滩地上（r=17.4）
        for (int i = 0; i < 6; i++)
        {
            float ang = 150f + i * 36f;
            float rad = Mathf.DegToRad(ang);
            float rr = 17.4f;
            Vector3 basePos = new Vector3(Mathf.Cos(rad) * rr, 0f, -Mathf.Sin(rad) * rr);
            for (int j = 0; j < 3; j++)
            {
                float h = 0.95f + ((i + j) % 3) * 0.22f;
                Vector3 reedPos = basePos + new Vector3(j * 0.14f - 0.14f, h * 0.5f,
                    -((j % 2) * 0.12f - 0.06f));
                AdoptKitMesh(lakeKit, "Reed_" + i + "_" + j, lake, reed, reedPos);
            }
        }
        ReleaseKitRoot(lakeKit);

        // 入水台阶三件已删：岸线模块自带 0.52~0.60m 石驳岸 + 水位线，
        // 原来那三级 0.07/0.16/0.22 的薄台阶会被驳岸石整体埋掉（S17 记账，见报告 §六）。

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

        BuiltCount += 3 + bankCount + 1 + rocks.Length + 10 + 6 * 3;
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
            // M6Y：原 9.5,-48 正好挡住教学楼右半 → 先挪到 16,-46，落进了 S13 食堂壳体内；
            // S13 食堂开真窗后从室内能看见这棵树，再东移到食堂东山墙外 4.5m 的草坪。
            (29.5f, -46f, 0.86f, "TreeLeafDark"),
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
    /// <summary>
    /// WO-07 树 kit v2：Blender 生成的近景树（plane/pine/bush/dead），
    /// 叶面走 TreeLeaf 风摆 shader，树干复用 CC0 树皮共享材质；按树种各一批 MultiMesh。
    /// 只补校门—主干道—教学楼前的近景天际线，远处仍用 CC0 原树。
    /// </summary>
    private void BuildTreeKitV2(Node3D campus)
    {
        var group = new Node3D { Name = "TreeKitV2" };
        campus.AddChild(group);

        StandardMaterial3D barkNormal = GeometryKit.Cc0Nature("TreeV2BarkNormal",
            Cc0NatureDir + "Bark_NormalTree.png", cutout: false,
            normalPath: Cc0NatureDir + "Bark_NormalTree_Normal.png");
        StandardMaterial3D barkDead = GeometryKit.Cc0Nature("TreeV2BarkDead",
            Cc0NatureDir + "Bark_DeadTree.png", cutout: false,
            normalPath: Cc0NatureDir + "Bark_DeadTree_Normal.png");
        barkNormal.AlbedoColor = new Color(0.38f, 0.33f, 0.28f);
        barkDead.AlbedoColor = new Color(0.32f, 0.28f, 0.24f);
        ShaderMaterial leafPlane = GeometryKit.TreeLeaf("TreeV2LeafPlane",
            Cc0NatureDir + "Leaves_NormalTree_C.png", new Color(0.36f, 0.50f, 0.24f));
        ShaderMaterial leafPine = GeometryKit.TreeLeaf("TreeV2LeafPine",
            Cc0NatureDir + "Leaf_Pine_C.png", new Color(0.26f, 0.40f, 0.23f));
        // Leaves_TwistedTree_C.png 是纯红叶片剪影（RGB 167/23/23），TreeLeaf 再乘绿色 tint
        // 只会得到近黑/暗红块（校门 TreeV2_Bush_02/03 贴地即呈黑紫椭圆碎片）。
        // 灌木改用正常绿叶图集 + 轻微提亮 tint，与 tree_plane_v2 同一绿色族。
        ShaderMaterial leafBush = GeometryKit.TreeLeaf("TreeV2LeafBush",
            Cc0NatureDir + "Leaves_NormalTree_C.png", new Color(0.38f, 0.54f, 0.25f));

        (string Model, string Name, Vector3 Pos, float Yaw, float Scale, bool Collider)[] specs =
        {
            ("tree_plane_v2", "TreeV2_Plane_00", new Vector3(-11f, 0f, 2f), 15f, 1.05f, true),
            ("tree_plane_v2", "TreeV2_Plane_01", new Vector3(17f, 0f, 2f), 200f, 1.00f, true),
            ("tree_plane_v2", "TreeV2_Plane_02", new Vector3(-12f, 0f, -18f), 80f, 0.95f, true),
            ("tree_plane_v2", "TreeV2_Plane_03", new Vector3(12f, 0f, -22f), 300f, 1.08f, true),
            ("tree_plane_v2", "TreeV2_Plane_04", new Vector3(-23.5f, 0f, -40f), 45f, 1.00f, true),
            ("tree_plane_v2", "TreeV2_Plane_05", new Vector3(8f, 0f, -60f), 130f, 0.92f, true),
            ("tree_pine_v2", "TreeV2_Pine_00", new Vector3(-16f, 0f, -10f), 0f, 0.95f, true),
            // P0-18：原 (16,−28) 的松树正堵在高三办公室门口（树冠穿门、进不去人），南移到草坪空档
            ("tree_pine_v2", "TreeV2_Pine_01", new Vector3(12.5f, 0f, -31.5f), 90f, 1.00f, true),
            ("tree_pine_v2", "TreeV2_Pine_02", new Vector3(-17f, 0f, -48f), 180f, 0.90f, true),
            ("bush_v2", "TreeV2_Bush_00", new Vector3(-8f, 0f, 12f), 0f, 1.00f, false),
            ("bush_v2", "TreeV2_Bush_01", new Vector3(8f, 0f, 14f), 70f, 0.90f, false),
            ("bush_v2", "TreeV2_Bush_02", new Vector3(-7f, 0f, 4f), 140f, 0.85f, false),
            ("bush_v2", "TreeV2_Bush_03", new Vector3(7f, 0f, 2f), 220f, 1.00f, false),
            ("tree_dead_v2", "TreeV2_Dead_00", new Vector3(-20f, 0f, -72f), 25f, 1.00f, true),
        };

        foreach (var modelGroup in specs.GroupBy(s => s.Model))
        {
            PackedScene? packed = GD.Load<PackedScene>(Cc0NatureDir + modelGroup.Key + ".glb");
            if (packed == null)
            {
                GD.PushWarning($"[WO-07] tree kit missing: {modelGroup.Key}");
                continue;
            }

            var inst = packed.Instantiate<Node3D>();
            MeshInstance3D? mi = FindFirstMeshInstance(inst);
            if (mi?.Mesh == null)
            {
                GD.PushWarning($"[WO-07] tree kit has no mesh: {modelGroup.Key}");
                inst.Free();
                continue;
            }

            Mesh mesh = (Mesh)mi.Mesh.Duplicate();
            Material bark = modelGroup.Key == "tree_dead_v2" ? barkDead : barkNormal;
            Material leaf = modelGroup.Key switch
            {
                "tree_pine_v2" => leafPine,
                "bush_v2" => leafBush,
                _ => leafPlane,
            };
            for (int i = 0; i < mesh.GetSurfaceCount(); i++)
            {
                string surfaceName = mesh.SurfaceGetMaterial(i)?.ResourceName ?? string.Empty;
                bool isLeaf = surfaceName.Contains("leaf", System.StringComparison.OrdinalIgnoreCase);
                mesh.SurfaceSetMaterial(i, isLeaf ? leaf : bark);
            }

            var list = modelGroup.ToList();
            var mm = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = mesh,
                InstanceCount = list.Count,
                CustomAabb = campusFoliageBounds,
            };
            for (int i = 0; i < list.Count; i++)
            {
                var s = list[i];
                Basis basis = Basis.FromEuler(new Vector3(0f, Mathf.DegToRad(s.Yaw), 0f))
                    .Scaled(new Vector3(s.Scale, s.Scale, s.Scale));
                mm.SetInstanceTransform(i, new Transform3D(basis, s.Pos));
            }

            group.AddChild(new MultiMeshInstance3D
            {
                Name = "TreeV2_" + modelGroup.Key,
                Multimesh = mm,
            });
            inst.Free();
        }

        foreach (var s in specs.Where(x => x.Collider))
        {
            var body = new StaticBody3D
            {
                Name = "TreeV2_Col_" + s.Name,
                Position = s.Pos + new Vector3(0f, 1.2f * s.Scale, 0f),
            };
            body.AddChild(new CollisionShape3D
            {
                Shape = new CylinderShape3D
                {
                    Radius = 0.35f * s.Scale,
                    Height = 2.4f * s.Scale,
                },
            });
            group.AddChild(body);
        }
    }

    private void BuildCc0Nature(Node3D campus)
    {
        var group = new Node3D { Name = "Cc0_Nature" };
        campus.AddChild(group);

        // S14：Model 列只留「源仓件名」作审计账；几何全部换成 veg kit 的 4 种树/灌木。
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

        StandardMaterial3D barkNormal = VegBark();
        StandardMaterial3D barkDead = VegBark(dead: true);
        StandardMaterial3D leafNormal = VegLeaves("VegLeavesCamphor",
            new Color(0.94f, 0.92f, 1.0f));
        StandardMaterial3D leafTwisted = VegLeaves("VegLeavesPlane",
            new Color(1.35f, 1.27f, 1.0f));

        foreach (var item in items)
        {
            string asset = item.Model switch
            {
                "TwistedTree_1" => "veg_tree_campus_b",
                "DeadTree_1" => "veg_tree_dead",
                "Bush_Common" => "veg_tree_bush",
                _ => "veg_tree_campus_a",
            };
            StandardMaterial3D bark = item.Model == "DeadTree_1" ? barkDead : barkNormal;
            StandardMaterial3D leaf = item.Model == "TwistedTree_1" ? leafTwisted : leafNormal;

            var root = InstantiateVegAsset(asset, group, item.Name, item.Pos, item.Yaw, 1f,
                bark, leaf);
            if (root == null)
                continue;

            // 按目标高度定比例（原 CC0 口径：item.Height = 整棵高度），pivot 已在地面。
            MeshInstance3D? mesh = FindFirstMeshInstance(root);
            if (mesh?.Mesh != null)
            {
                Aabb local = mesh.GetAabb();
                float nativeHeight = Mathf.Max(0.05f, local.Size.Y);
                float scale = item.Height / nativeHeight;
                root.Scale = new Vector3(scale, scale, scale);
            }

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

        StandardMaterial3D bark = VegBark();
        StandardMaterial3D leaf = VegPineLeaves();

        foreach (var item in pines)
        {
            var root = InstantiateVegAsset("veg_tree_pine", group, item.Name, item.Pos,
                item.Yaw, 1f, bark, leaf);
            if (root == null)
                continue;

            MeshInstance3D? mesh = FindFirstMeshInstance(root);
            if (mesh?.Mesh != null)
            {
                // 原 CC0 口径用「网格 AABB 高度」定比例；veg 松树 pivot 已在地面，只缩不挪。
                float scale = item.Height / Mathf.Max(0.05f, mesh.GetAabb().Size.Y);
                root.Scale = new Vector3(scale, scale, scale);
            }

            AddTrunkBody(group, item.Name, item.Pos, item.Height);
        }
    }

    /// <summary>
    /// 路缘/湖岸碎石（S14）：几何换 veg_rock_a/b/c 三块 Blender 景石，按原 8 簇 × 3 块
    /// 的落位口径分 3 个 MultiMesh 批（总数仍 24，AUD-722 计数不变）。
    /// 全部沉入地面（pivot 已在石底，实例再压 0.30×sy），不挂碰撞、不挡步行线。
    /// </summary>
    private void BuildCc0Rocks(Node3D detail)
    {
        var group = new Node3D { Name = "Cc0_Rocks" };
        detail.AddChild(group);

        StandardMaterial3D rockMat = GeometryKit.Cc0Nature("Cc0PathRock",
            Cc0NatureDir + "PathRocks_Diffuse.png", cutout: false);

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

        string[] variants = { "veg_rock_a", "veg_rock_b", "veg_rock_c" };
        var mats = new MultiMesh[variants.Length];
        for (int k = 0; k < variants.Length; k++)
        {
            Mesh? rockMesh = LoadVegMesh(variants[k]);
            if (rockMesh == null)
                continue;
            mats[k] = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = rockMesh,
                InstanceCount = clusters.Length,
                CustomAabb = campusFoliageBounds,
            };
        }

        for (int c = 0; c < clusters.Length; c++)
        {
            var (cx, cz, clusterScale) = clusters[c];
            for (int k = 0; k < 3; k++)
            {
                if (mats[k] == null)
                    continue;
                float angle = Mathf.DegToRad(c * 41f + k * 113f);
                float radius = 0.24f + k * 0.24f;
                float sx = clusterScale * (0.92f - k * 0.16f);
                // S14 二审：sy 从 0.55 抬到 0.74——0.55 把石头压成「绿饼」，AUD-722 只数实例
                float sy = sx * (0.74f + 0.08f * ((c + k) % 3));
                float sz = sx * (0.78f + 0.10f * ((c + 2 * k) % 3));
                Basis rot = Basis.FromEuler(new Vector3(0f,
                    Mathf.DegToRad((c * 47 + k * 83) % 360), 0f));
                var basis = new Basis(rot.X * sx, rot.Y * sy, rot.Z * sz);
                var pos = new Vector3(
                    cx + Mathf.Cos(angle) * radius,
                    0f,
                    cz + Mathf.Sin(angle) * radius);
                mats[k].SetInstanceTransform(c, new Transform3D(basis, pos));
            }
        }

        for (int k = 0; k < variants.Length; k++)
        {
            if (mats[k] == null)
                continue;
            group.AddChild(new MultiMeshInstance3D
            {
                Name = "Cc0_RockBatch_" + (char)('A' + k),
                Multimesh = mats[k],
                MaterialOverride = rockMat,
            });
        }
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
        // 2026-12-19：i=12 的西侧落点 (-5.35,-60.5) 在 1 号教学楼 footprint（x[-26,-2]·
        // z[-66,-54]）里 —— 从 s10-corridor-interior-0900 拍到的「走廊地上长花」就是它。
        // 同 z 翻到东侧草带，总数仍 18（AUD-722 花 36 不破坏）。
        for (int i = 0; i < 18; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * (5.35f + 0.25f * ((i * 5) % 3));
            float z = -6.5f - i * 4.5f;
            if (i == 12)
                x = 5.35f;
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
        // 2026-12-19：原 x=-45+i*2 的前两丛（-45/-43）落在图书馆 footprint
        // （x[-56.97,-42.5]·z[-61.97,-46.03]）里，整排东移到东墙外草坪 -40..-30。
        for (int i = 0; i < 6; i++)
        {
            float x = -40f + i * 2f;
            Place(new Vector3(x, 0.02f, -51.8f), 0.90f + 0.14f * (i % 3));
        }

        // S14：卡片几何换 veg_flower_card.glb（3 张高低错落的交叉面）。
        // 2026-12-19 外观审查「花卡无茎偏大」：三张 512² 贴图重出 —— Cowork 2D
        //（Seedream 5.5）白底带茎叶小野花 → PIL 去白底成 RGBA 覆盖
        // Cream/Pink/YellowFlowers.png（名字仍以 Flowers.png 结尾，AUD-722 判据不变）。
        var mesh = LoadVegMesh("veg_flower_card");
        if (mesh == null)
            return;
        (string Name, string TextureFile)[] variants =
        {
            ("Cc0_FlowersCream", "CreamFlowers.png"),
            ("Cc0_FlowersPink", "PinkFlowers.png"),
            ("Cc0_FlowersYellow", "YellowFlowers.png"),
        };
        for (int i = 0; i < variants.Length; i++)
        {
            var (name, textureFile) = variants[i];
            ShaderMaterial mat = GeometryKit.Cc0KeyedFoliage(name,
                Cc0NatureDir + textureFile, Vector2.One, Vector2.Zero, 0.99f);
            // 2026-12-19：原花贴图是橙底五瓣大花（无茎、占满卡片，读作大花球）；
            // 换成 Cowork 2D 出的白底带茎叶小野花（RGBA 512²，真 alpha）后不再需要
            // 橙底色键（key_tolerance=0），只按 alpha 裁切。
            mat.SetShaderParameter("key_tolerance", 0.0f);
            mat.SetShaderParameter("alpha_cutoff", 0.38f);
            // 小型交叉花卡不投影：alpha 裁切阴影在低机位容易形成碎黑块，且草丛也已关投影。
            AddFoliageBatch(group, name + "Batch", mesh, mat, transforms[i], false);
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
        // S14：草叶几何换 veg_grass_tuft.glb（16 片两段式草叶，UV 仍取 Grass.png 左侧色带）。
        Mesh? grassMesh = LoadVegMesh("veg_grass_tuft");
        if (grassMesh == null)
            return;
        AddFoliageBatch(group, "Cc0_GrassBatch", grassMesh, mat, transforms, false);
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

    /// <summary>
    /// S14：校园树从「圆柱 + 4 个球」换成 Blender kit（veg_tree_campus_a/b）。
    /// 叶名只决定树种与叶色：GateTreeLeaf/TreeLeafDark → 香樟型（墨绿），
    /// TreeLeafMid → 梧桐型（偏亮）。树干碰撞仍是原来那根 0.3×2.2 的 Box。
    /// </summary>
    private void BuildTree(Node3D parent, string name, Vector3 position, float scale,
        string leafMaterial)
    {
        bool plane = leafMaterial == "TreeLeafMid";
        Material leaf = plane
            ? VegLeaves("VegLeavesPlane", new Color(1.35f, 1.27f, 1.0f))
            : VegLeaves("VegLeavesCamphor", new Color(0.94f, 0.92f, 1.0f));
        float yaw = position.X * 7.3f + position.Z * 3.1f;
        var tree = InstantiateVegAsset(plane ? "veg_tree_campus_b" : "veg_tree_campus_a",
            parent, name, position, yaw, scale, VegBark(), leaf);
        if (tree == null)
            return;

        tree.AddChild(GeometryKit.StaticBox("TrunkBody", new Vector3(0.3f, 2.2f, 0.3f),
            new Vector3(0f, 1.1f, 0f)));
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
    /// 位置映射：源仓门卫室 (12,-52) 距右门柱 (4.4,-55) 东 7.6m、场内 3m。
    /// P2-1（2026-12-30 校园重排）：随东门迁到开口东侧内侧（CampusLayout.Gatehouse* 非冻结
    /// 派生锚点：图上无传达室，属语义锚；参考地图门楼图标点 (52.60,34.07) 一带）；旧 (12,0,-3)
    /// 作废。壳体三角面/门洞/碰撞仍为局部坐标，碰撞层随迁后恢复 active（不再被停用）。
    /// 窗光片 WGlowG 刻意不建：既有 AUD-411 已钉 WGlow 组=4，新窗光会改既有计数语义
    /// （用户纪律：不改既有计数语义），候窗光批单独拍板。
    /// </summary>
    private void BuildGatehouse(Node3D campus)
    {
        var hut = new Node3D
        {
            Name = "GuardRoom",
            Position = new Vector3(CampusLayout.GatehouseCenterX, 0f, CampusLayout.GatehouseCenterZ),
        };
        campus.AddChild(hut);

        StandardMaterial3D wallMat = GeometryKit.Solid("GuardWall", new Color(0.66f, 0.66f, 0.62f));
        _ = wallMat; // 墙体视觉已交 gate_house.glb；保留该共享材质名给 AUD-541 的收件表沿用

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

        var body = new StaticBody3D { Name = "GuardRoom_Collider" };
        body.AddChild(new CollisionShape3D
        {
            Shape = new ConcavePolygonShape3D { Data = tris.ToArray() },
        });
        hut.AddChild(body);

        // S13：门卫室视觉整件换 gate_house.glb（墙体真门洞/真窗洞 + 屋面板 + 挑檐 + 门扇 +
        // 窗框玻璃 + 门斗 + 台阶 + 室内岗台）。碰撞仍是上面那组三角面（ConcavePolygon），
        // 墙体 mesh 改名 GuardRoom_Shell —— AUD-433/434 判的就是这个节点（网格面 + 门洞净空）。
        var kit = InstantiateSiteAsset(GateAssetDir, "gate_house", hut, "GuardRoomKit",
            Vector3.Zero);
        if (kit != null)
        {
            ApplySharedKitMaterial(kit, "gate_house");
            MeshInstance3D? shellMesh = FindSiteMesh(kit, "gate_house");
            if (shellMesh != null)
            {
                shellMesh.Name = "GuardRoom_Shell";
                if (shellMesh.Mesh != null)
                {
                    // 玻璃 surface 走共享 WindowGlass，其余 surface 用共享 kit 材质。
                    Material glassMat = GeometryKit.WindowGlass();
                    for (int i = 0; i < shellMesh.Mesh.GetSurfaceCount(); i++)
                        if (i == 1)
                            shellMesh.Mesh.SurfaceSetMaterial(i, glassMat);
                }
            }
            else
            {
                GD.PushWarning("gate_house.glb 里找不到主 mesh，AUD-433 会红");
            }
        }
        hut.AddChild(new Node3D { Name = "GuardRoom_Interior", Position = new Vector3(0f, 1.3f, 0f) });
        // 计数沿用既有 +12（旧代码 12 件视觉盒体的口径），asset 化不改 BuiltCount 语义。
        BuiltCount += 12;
    }

    /// <summary>
    /// P3-1（2027-01-01）：主路网视觉（龙门路 / 蓝田路 / 继春路 / 风通路 / 校友广场铺装 /
    /// 示意环线步道）+ 路缘石/雨水篦子 + 路面标线/天气化（后三者沿用旧方法名，内容全部迁新路网）。
    /// 数值全部取 CampusLayout 冻结/派生字段；视觉面顶与 P1-3 碰撞顶同坐标（RoadVisualTopY=0.06），
    /// 无碰撞的示意路/广场/环线沿用 0.02 级薄铺装。龙门路节点名沿用 `MainRoad`（名沿用、语义已变：
    /// 旧主轴 6×89 → 龙门路 3.11×32.61），材质仍为共享 GroundAsphalt("MainRoadSurface")
    /// （CC0 Asphalt009 世界空间 shader）；其余沥青路共用第二份共享 shader
    /// GroundAsphalt("RelayoutRoadSurface")；步道/广场/环线/缘石/篦子共用 SiteTiles.Trim 图集材质。
    /// 不新增代码 Box/Cylinder 视觉几何（全部 site kit 模块 MultiMesh/GLB）。
    /// </summary>
    private void BuildRelayoutRoads(Node3D campus)
    {
        // ── 龙门路（NS）：x[45.425,48.535] z[4.28,36.89]，site_road_straight 6×6 → 1×5 件 ──
        Material mainRoadMat = GeometryKit.GroundAsphalt("MainRoadSurface");
        NeutralizeAsphaltShader(mainRoadMat);
        SiteTiles.Field(campus, "MainRoad", "site_road_straight", Rect2Of(CampusLayout.LongMenRoad.Bounds),
            CampusLayout.RoadVisualTopY, 6f, 6f, mainRoadMat);

        // ── 蓝田路（EW）：z[−6.015,−2.905] x[−41.15,45.42]，旋转 90° 铺 14 件 ──
        Material roadMat = GeometryKit.GroundAsphalt("RelayoutRoadSurface");
        NeutralizeAsphaltShader(roadMat);
        EastWestRoadField(campus, "LanTianRoad", CampusLayout.LanTianRoad.Bounds,
            CampusLayout.RoadVisualTopY, roadMat);

        // ── 继春路 / 风通路（示意图上次要道路，U5 不作 ≥3m 校验；无碰撞 → 薄铺装顶 0.02）──
        // 风通路：图上竖排绿字首字被红箭头遮挡（首字「风/凤」待核），按 U5 暂记「风通路」。
        EastWestRoadField(campus, "JiChunRoad", CampusLayout.JiChunRoad.Bounds,
            CampusLayout.SchematicRoadTopY, roadMat);
        SiteTiles.Field(campus, "FengTongRoad", "site_road_straight", Rect2Of(CampusLayout.FengTongRoad.Bounds),
            CampusLayout.SchematicRoadTopY, 6f, 6f, roadMat);

        // ── 校友广场铺装（无碰撞薄铺装，顶 0.022；2×2 石板 5×4=20 件，共享 SiteGroundTrim）──
        CampusRect plaza = CampusLayout.AlumniPlaza.Bounds;
        SiteTiles.Field(campus, "AlumniPlaza_Paving", "site_plaza_slab",
            new Rect2(plaza.MinX, plaza.MinZ, plaza.Width, plaza.Depth),
            CampusLayout.AlumniPlazaPavingTopY, 2f, 2f, SiteTiles.Trim());

        BuildRingRoadPath(campus);

        // 贴地装饰：路缘石 + 雨水篦子 / 路面天气化 / 东门标线（旧方法名保留、内容全部迁新路网）
        BuildSiteCurbsAndGrates(campus);
        BuildRoadWeathering(campus);
        BuildRoadMarkings(campus);

        GD.Print($"[P3-1] road network built: LongMen={CampusLayout.LongMenRoadCols * CampusLayout.LongMenRoadRows} " +
                 $"LanTian={CampusLayout.LanTianRoadCols} JiChun={CampusLayout.JiChunRoadCols} " +
                 $"FengTong={CampusLayout.FengTongRoadRows} plaza_slab={CampusLayout.AlumniPlazaSlabCols * CampusLayout.AlumniPlazaSlabRows} " +
                 $"ring_segments={CampusLayout.RingPathPavedSegmentStarts.Length} " +
                 $"ground_tiles={CampusLayout.GroundTileCols * CampusLayout.GroundTileRows}");
    }

    private static Rect2 Rect2Of(CampusRect r) => new(r.MinX, r.MinZ, r.Width, r.Depth);

    /// <summary>P3-1：世界空间沥青 shader（GroundAsphalt）原本按 x=0 对称画路缘磨白/轮迹带；
    /// 新路网不在 x=0（龙门路 x=46.98、蓝田路/继春路横贯全图），由调用方把 half_width 放大到
    /// ≥ 全图 |x| 并把 edge_strength 置 0，只保留 Asphalt009 世界坐标细节 + 大尺度补丁。</summary>
    private static void NeutralizeAsphaltShader(Material material)
    {
        if (material is not ShaderMaterial shader)
            return;
        shader.SetShaderParameter("half_width", 60f);
        shader.SetShaderParameter("edge_strength", 0f);
    }

    /// <summary>P3-1：东西向道路铺装（site_road_straight 局部 +z 为 6m 路长、+x 为 6m 路宽）：
    /// 绕 Y 转 +90° 使局部 +z→世界 +x（沿路长）、局部 +x→世界 −z（沿路宽），逐件按
    /// cols×rows 非等比缩放贴合冻结 rect（同 SiteTiles.Field 口径，只多一次旋转）。</summary>
    private static MultiMeshInstance3D? EastWestRoadField(Node3D parent, string name, CampusRect area,
        float topY, Material material)
    {
        Mesh? mesh = SiteTiles.Mesh("site_road_straight");
        if (mesh == null)
            return null;
        const float cellLen = 6f, cellWidth = 6f;
        int cols = Mathf.Max(1, Mathf.RoundToInt(area.Width / cellLen));
        int rows = Mathf.Max(1, Mathf.RoundToInt(area.Depth / cellWidth));
        float stepX = area.Width / cols;
        float stepZ = area.Depth / rows;
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = mesh,
            InstanceCount = cols * rows,
            CustomAabb = new Aabb(new Vector3(area.MinX, topY - 0.6f, area.MinZ),
                new Vector3(area.Width, 1.2f, area.Depth)),
        };
        Basis rot = new(Vector3.Up, Mathf.Pi * 0.5f);
        Basis basis = new(rot.X * (stepZ / cellWidth), rot.Y, rot.Z * (stepX / cellLen));
        int idx = 0;
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                var pos = new Vector3(area.MinX + (c + 0.5f) * stepX, topY,
                    area.MinZ + (r + 0.5f) * stepZ);
                mm.SetInstanceTransform(idx++, new Transform3D(basis, pos));
            }
        }
        var node = new MultiMeshInstance3D
        {
            Name = name,
            Multimesh = mm,
            MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.On,
        };
        parent.AddChild(node);
        return node;
    }

    /// <summary>P3-1 示意环线步道（冻结表 §3.4 折线 11 点）：沿折线铺 0.90m 宽透水砖
    /// （site_pave_walk，顶 0.022、无碰撞）；U3 不强行穿服务大楼西侧 0.78m 缝
    /// （跳过段 4），蓝田路重合段（段 8/9）已由蓝田路沥青覆盖不重铺。</summary>
    private void BuildRingRoadPath(Node3D campus)
    {
        Mesh? mesh = SiteTiles.Mesh("site_pave_walk");
        if (mesh == null)
            return;
        IReadOnlyList<CampusPoint> pts = CampusLayout.RingRoad.Points;
        var xfs = new List<Transform3D>();
        const float moduleLen = 2.5f, moduleWidth = 2.0f;
        float widthScale = CampusLayout.RingPathWidth / moduleWidth;
        foreach (int s in CampusLayout.RingPathPavedSegmentStarts)
        {
            if (s < 0 || s + 1 >= pts.Count)
                continue;
            Vector2 a = new(pts[s].X, pts[s].Z), b = new(pts[s + 1].X, pts[s + 1].Z);
            Vector2 d = b - a;
            float len = d.Length();
            if (len < 0.05f)
                continue;
            Vector2 dir = d / len;
            float yaw = Mathf.Atan2(-dir.Y, dir.X);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / moduleLen));
            float step = len / n;
            Basis rot = new(Vector3.Up, yaw);
            Basis basis = new(rot.X * (step / moduleLen), rot.Y, rot.Z * widthScale);
            for (int i = 0; i < n; i++)
            {
                Vector2 p = a + dir * ((i + 0.5f) * step);
                xfs.Add(new Transform3D(basis, new Vector3(p.X, CampusLayout.RingPathTopY, p.Y)));
            }
        }
        if (xfs.Count == 0)
            return;
        float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
        float minZ = float.PositiveInfinity, maxZ = float.NegativeInfinity;
        foreach (CampusPoint p in pts)
        {
            minX = Mathf.Min(minX, p.X); maxX = Mathf.Max(maxX, p.X);
            minZ = Mathf.Min(minZ, p.Z); maxZ = Mathf.Max(maxZ, p.Z);
        }
        const float pad = 1.5f;
        var bounds = new Aabb(new Vector3(minX - pad, CampusLayout.RingPathTopY - 0.3f, minZ - pad),
            new Vector3(maxX - minX + pad * 2f, 0.6f, maxZ - minZ + pad * 2f));
        SiteTiles.Row(campus, "RingRoad_Paving", "site_pave_walk", xfs, SiteTiles.Trim(), bounds, false);
    }

    /// <summary>
    /// P3-1：三栋教学楼南侧步道（冻结表 §3.3：z=6.02、宽 2.72、x −42.32→33.78，U4 不套 ≥3m）。
    /// 视觉面 `Path_Teaching`（名沿用；2.5×2 透水砖 30×1=30 件，顶 y=0.06 与
    /// TeachingSouthWalk_Collider 同高同 rect）；另按每栋楼补薄壳南墙脚→步道北缘的基座
    /// 草带收口铺装 TeachApron_&lt;Id&gt;_L/R（P2-3 遗留 z 4.08..4.66 草带；避 1.2m 门洞）。
    /// </summary>
    private void BuildTeachingPath(Node3D campus)
    {
        CampusRect tw = CampusLayout.TeachingSouthWalk.Bounds;
        _ = SiteTiles.Field(_teachingScaleRoot, "Path_Teaching", "site_pave_walk",
            new Rect2(tw.MinX, tw.MinZ, tw.Width, tw.Depth), CampusLayout.RoadVisualTopY,
            2.5f, 2.0f, SiteTiles.Trim());
        foreach (CampusBuilding b in new[] { CampusLayout.HuiWen, CampusLayout.HongWen, CampusLayout.TengWen })
        {
            CampusRect[] aprons = CampusLayout.TeachingApronRects(b);
            for (int i = 0; i < aprons.Length; i++)
            {
                CampusRect r = aprons[i];
                if (r.Width <= 0.01f || r.Depth <= 0.01f)
                    continue;
                SiteTiles.Field(_teachingScaleRoot, $"TeachApron_{b.Id}_{(i == 0 ? "L" : "R")}",
                    "site_pave_walk", new Rect2(r.MinX, r.MinZ, r.Width, r.Depth),
                    CampusLayout.RoadVisualTopY, 2.5f, 2.0f, SiteTiles.Trim());
            }
        }
        BuiltCount++;
    }

    /// <summary>
    /// P3-1：新路网路缘石 + 雨水篦子（节点名沿用 Site_CurbLine / Site_DrainGrates）。
    /// 路缘石：site_curb 1m 件（1.0×0.30×0.15，顶 0.075=路面顶+1.5cm）沿龙门路两侧
    /// （x=45.275 / 48.685）、蓝田路南缘整条 + 北缘两段（避图书馆门廊台阶与孔子底座扣角）。
    /// 雨水篦子：龙门路 3×2=6 + 蓝田路 7×2=14 = 20 件，落在路带内侧 0.20m 排水槽上（顶 0.061）。
    /// 两件均为共享 SiteGroundTrim、零碰撞（源仓同口径）。
    /// </summary>
    private void BuildSiteCurbsAndGrates(Node3D campus)
    {
        CampusRect lm = CampusLayout.LongMenRoad.Bounds;
        CampusRect lt = CampusLayout.LanTianRoad.Bounds;
        float halfCurb = CampusLayout.RoadCurbWidth * 0.5f;
        float curbTop = CampusLayout.RoadCurbTopY;
        var curbs = new List<Transform3D>();
        // 龙门路两侧（南北向，沿 z）
        SiteTiles.Along(curbs, new Vector2(lm.MinX - halfCurb, lm.MinZ),
            new Vector2(lm.MinX - halfCurb, lm.MaxZ), curbTop, 1f);
        SiteTiles.Along(curbs, new Vector2(lm.MaxX + halfCurb, lm.MinZ),
            new Vector2(lm.MaxX + halfCurb, lm.MaxZ), curbTop, 1f);
        // 蓝田路：北缘分段（避图书馆门廊台阶 + 孔子底座扣角）+ 南缘整条（东西向，沿 x）
        float northZ = lt.MinZ - halfCurb;
        float southZ = lt.MaxZ + halfCurb;
        foreach ((float x0, float x1) in CampusLayout.LanTianNorthCurbSpans())
            SiteTiles.Along(curbs, new Vector2(x0, northZ), new Vector2(x1, northZ), curbTop, 1f);
        SiteTiles.Along(curbs, new Vector2(lt.MinX, southZ), new Vector2(lt.MaxX, southZ), curbTop, 1f);
        float curbMinX = lt.MinX - 0.6f, curbMaxX = lm.MaxX + halfCurb + 0.25f;
        float curbMinZ = lt.MinZ - halfCurb - 0.25f, curbMaxZ = lm.MaxZ + 0.1f;
        SiteTiles.Row(campus, "Site_CurbLine", "site_curb", curbs, SiteTiles.Trim(),
            new Aabb(new Vector3(curbMinX, -0.1f, curbMinZ),
                new Vector3(curbMaxX - curbMinX, 0.35f, curbMaxZ - curbMinZ)));

        var grates = new List<Transform3D>();
        const float inset = 0.20f; // 篦子中心距路缘 0.20m（0.40 宽篦子外沿齐路缘）
        float lmXl = lm.CenterX - (lm.Width * 0.5f - inset);
        float lmXr = lm.CenterX + (lm.Width * 0.5f - inset);
        for (int i = 0; i < 3; i++)
        {
            float z = lm.MinZ + (i + 0.5f) * lm.Depth / 3f;
            grates.Add(new Transform3D(Basis.Identity, new Vector3(lmXl, CampusLayout.RoadGrateTopY, z)));
            grates.Add(new Transform3D(Basis.Identity, new Vector3(lmXr, CampusLayout.RoadGrateTopY, z)));
        }
        Basis grateRot = new(Vector3.Up, Mathf.Pi * 0.5f);
        float ltZn = lt.CenterZ - (lt.Width * 0.5f - inset);
        float ltZs = lt.CenterZ + (lt.Width * 0.5f - inset);
        for (int i = 0; i < 7; i++)
        {
            float x = lt.MinX + (i + 0.5f) * lt.Width / 7f;
            grates.Add(new Transform3D(grateRot, new Vector3(x, CampusLayout.RoadGrateTopY, ltZn)));
            grates.Add(new Transform3D(grateRot, new Vector3(x, CampusLayout.RoadGrateTopY, ltZs)));
        }
        float grateMinX = Mathf.Min(lt.MinX - 0.4f, lm.MinX - 0.3f);
        float grateMaxX = Mathf.Max(lt.MaxX + 0.4f, lm.MaxX + 0.3f);
        float grateMinZ = Mathf.Min(lt.MinZ - 0.25f, lm.MinZ - 0.35f);
        float grateMaxZ = Mathf.Max(lm.MaxZ + 0.35f, lt.MaxZ + 0.25f);
        SiteTiles.Row(campus, "Site_DrainGrates", "site_drain_grate", grates, SiteTiles.Trim(),
            new Aabb(new Vector3(grateMinX, -0.05f, grateMinZ),
                new Vector3(grateMaxX - grateMinX, 0.2f, grateMaxZ - grateMinZ)), false);
        BuiltCount += 2;
    }

    /// <summary>
    /// M5 湿前庭（参考图的“雨后排球场/前庭”）：校门内侧到教学楼南墙铺一整块
    /// 深色湿沥青，低粗糙度 + 微金属度让天空/夕阳在面上形成整片高光，而不是
    /// 画一条假反光条。视觉面顶 +2cm，真正站立面仍是 Ground 碰撞。
    /// </summary>
    private void BuildWetForecourt(Node3D campus)
    {
        // WO-06：前庭改用程序化石板铺装（世界坐标分格/错缝/湿斑），
        // 几何缝与 ReflectionProbe 保留，近景阴影与倒影仍由原管线提供。
        // S15（2026-11-30）：石板几何改由 Blender 模块 `site_plaza_slab` 铺（2×2m
        // 17×35=595 件，板缝做进几何），材质吃 site_ground 2K atlas 的 wetstone 区
        // （roughness 0.25 烘在 ORM 里），ReflectionProbe 原样保留。
        SiteTiles.Field(campus, "Vis_WetForecourt", "site_plaza_slab",
            new Rect2(-17f, -50f, 34f, 68f), 0.022f, 2f, 2f, SiteTiles.Trim(), true, 0.07f);

        // ART-02：2×2m 石板之间的缝会透出下面的草地绿线；在石板下 9mm 放一块
        // 深灰平面兜底（PlaneMesh 不是道具几何，code_geom 护栏只统计 Box），不参与碰撞。
        var seamUnderlay = GeometryKit.Solid("ForecourtSeamUnderlay",
            new Color(0.055f, 0.065f, 0.075f));
        seamUnderlay.Roughness = 0.96f;
        // B4e：前庭垫层 PlaneMesh 改 paving_real_s67.glb 的 Vis_ForecourtSeamUnderlay
        // （单面薄片，y 厚度 0，不投影；仍覆盖共享 ForecourtSeamUnderlay 实例）。
        var seamKit = InstantiateKitAsset(SiteAssetDir, campus, "paving_real_s67",
            "PavingRealKitSeam");
        if (seamKit == null)
        {
            GD.PushError("B4e paving_real_s67 glb 未导入：前庭垫层缺失");
        }
        else
        {
            MeshInstance3D? seamPlane = AdoptKitMesh(seamKit, "Vis_ForecourtSeamUnderlay",
                campus, seamUnderlay, new Vector3(0f, 0.009f, -16f));
            if (seamPlane != null)
                seamPlane.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            ReleaseKitRoot(seamKit);
        }
        // S15：4m/2m 假缝整组删除——板缝已做进 site_plaza_slab 模块几何（5mm 边降），\n        // 再留一层共面细条只会闪线。\n        // 湿地不是只靠天空高光：放一枚一次性 ReflectionProbe，把校门/教学楼/树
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

        // 2026-12-19 外观审查「跑道太艳」：原 (0.55,0.12,0.10) 正红在 AgX+对比下冲成荧光红；
        // 改成砖土红…旧跑道。V3c：白底共享材质 + GLB COLOR_0 顶点色分区（红道/绿草/白线）。
        var trackRed = GeometryKit.Solid("TrackRed", new Color(1f, 1f, 1f));
        trackRed.Roughness = 0.94f;
        var fieldGreen = GeometryKit.Solid("FieldGreen", new Color(1f, 1f, 1f));
        fieldGreen.Roughness = 0.94f;


        // B4a（2026-12-23）：4 直段 + 草皮共 5 个可见盒改 Blender 真模套件
        // playground_track_s63.glb（见下方弧段循环后的统一 AdoptKitMesh 接入），
        // 锚点/包络/共享材质口径不变；12 弧段同套件迁移。

        // 体育器材·足球门×2（S16 起 Blender 化）：门柱/横梁/后撑/斜撑/网全在
        // `site_goal.glb` 里，柱位 z=±3.66、梁高 2.44、门宽 7.44 与旧逐值一致，
        // 只换来源（源仓 BuildSportsEquipment 逐值仍不可得，残差注记不变）。
        // 归 Playground 子树落地（非 SceneContent），以入 AUD-617f 子树计数判据。
        var goalList = new List<Transform3D>
        {
            new(Basis.Identity, new Vector3(-12.7f, 0f, 0f)),
            new(Basis.Identity, new Vector3(12.7f, 0f, 0f)),
        };
        SiteTiles.Row(area, "Goal_Field", "site_goal", goalList, SiteTiles.Props(),
            new Aabb(new Vector3(-13.2f, -0.1f, -3.95f), new Vector3(26.4f, 2.95f, 7.9f)));
        BuiltCount += 2;

        // 跑道标线 6 条（3 道×南北）：3m 标准段 × 36 件，白漆+胶面基条在模块里。
        var trackLineList = new List<Transform3D>();
        for (int i = 1; i <= 3; i++)
        {
            for (int k = 0; k < 6; k++)
            {
                float lx = -7.5f + k * 3f;
                // S16 修正：3 道线落在 3.6m 胶面带（局部 11.2..14.8）内；
                // 旧值 13-i 把 i=1/2 两条甩到带外草地上。
                float lz = 13f - 0.8f * (i - 2f);
                trackLineList.Add(new Transform3D(Basis.Identity, new Vector3(lx, 0.06f, lz)));
                trackLineList.Add(new Transform3D(Basis.Identity, new Vector3(lx, 0.06f, -lz)));
            }
        }
        SiteTiles.Row(area, "TrackLine_Field", "site_track_line", trackLineList,
            SiteTiles.Props(), new Aabb(new Vector3(-9f, 0f, -12.1f), new Vector3(18f, 0.12f, 24.2f)),
            castShadow: false);
        BuiltCount += trackLineList.Count;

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
        // 四角弧段 12 旋转组保留（AUD-617c 按前缀计 TrackArcP_=12；弧心 (±9,±7)、
        // 每角 3 段 30° 不变），可见盒已交 B4a 真模套件。
        var arcPivots = new List<Node3D>();
        for (int c = 0; c < 4; c++)
        {
            for (int s = 0; s < 3; s++)
            {
                var pivot = new Node3D { Name = "TrackArcP_" + c + "_" + s };
                pivot.Position = arcCenters[c];
                pivot.RotationDegrees = new Vector3(0, -arcAngles[c][s], 0);
                area.AddChild(pivot);
                arcPivots.Add(pivot);
            }
        }

        // B4a 真模接入：area 与 12 个 TrackArcP_ 旋转组已入 SceneTree，先入树再摘
        // kit（AdoptKitMesh 依赖 GlobalTransform）；缺失只报错，不回退代码几何。
        // 17 件逐件钉回原语义名/局部锚点：4 直段 + Field 挂 Playground，12 弧段挂
        // 对应旋转组（局部 (6,0.02,0)），世界 AABB/角度/高度与旧盒等价。
        var trackKit = InstantiateKitAsset(SiteAssetDir, area, "playground_track_s63",
            "PlaygroundTrackKit");
        if (trackKit == null)
        {
            GD.PushError("B4a playground_track_s63 glb 未导入：操场跑道/草皮缺失");
        }
        else
        {
            var trackSlots = new (string Mesh, Vector3 Pos)[]
            {
                ("Track_North", new Vector3(0f, 0.02f, 13f)),
                ("Track_South", new Vector3(0f, 0.02f, -13f)),
                ("Track_West", new Vector3(-15f, 0.02f, 0f)),
                ("Track_East", new Vector3(15f, 0.02f, 0f)),
                ("Field", new Vector3(0f, 0.03f, 0f)),
            };
            foreach (var slot in trackSlots)
            {
                AdoptKitMesh(trackKit, slot.Mesh, area,
                    slot.Mesh == "Field" ? fieldGreen : trackRed, slot.Pos);
            }
            for (int c = 0; c < arcPivots.Count; c++)
            {
                int cc = c / 3, ss = c % 3;
                AdoptKitMesh(trackKit, "TrackArc_" + cc + "_" + ss, arcPivots[c], trackRed,
                    new Vector3(6f, 0.02f, 0f));
            }
            ReleaseKitRoot(trackKit);
        }

        // 源仓雾粒子挂 Playground 组心（ExtFog_Ground_Playground，BuildFogParticles 同值）
        BuiltCount += 4 + 1 + 12 + 1;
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

        // B4e：停车场沥青面 Surface 改 paving_real_s67.glb（挂 ParkingLot 子树，0.1 厚；
        // asphalt 仍按旧名取缓存，实际与停车坪共用 ParkingAsphalt 共享实例）。
        var lotPavingKit = InstantiateKitAsset(SiteAssetDir, area, "paving_real_s67",
            "PavingRealKitLot");
        if (lotPavingKit == null)
        {
            GD.PushError("B4e paving_real_s67 glb 未导入：停车场沥青面缺失");
        }
        else
        {
            AdoptKitMesh(lotPavingKit, "Surface", area, asphalt, new Vector3(0f, -0.02f, 0f));
            ReleaseKitRoot(lotPavingKit);
        }

        // S16：一个模块 = 一个车位（两侧端线拼 0.12 分割线 + 前后缘线 + 3.2m 挡车器），
        // 12 件 MultiMesh。模块 x=车宽 5.2（pivot 在西端）、y=车深 5.0、挡车器在本地 +y
        // （= Godot -z），故北排 yaw 180 把挡车器甩到外侧 z=+10.9、pivot 相应东移 5.2。
        var stalls = new List<Transform3D>();
        for (int k = 0; k < 6; k++)
        {
            float southX = -15.6f + k * 5.2f;
            stalls.Add(new Transform3D(Basis.Identity, new Vector3(southX, 0.03f, -8.5f)));
            stalls.Add(new Transform3D(new Basis(Vector3.Up, Mathf.Pi),
                new Vector3(southX + 5.2f, 0.03f, 8.5f)));
        }
        SiteTiles.Row(area, "ParkingStall_Field", "site_parking_stall", stalls,
            SiteTiles.Props(), new Aabb(new Vector3(-15.7f, 0.02f, -11.1f), new Vector3(31.4f, 0.2f, 22.2f)),
            castShadow: false);
        BuiltCount += stalls.Count;

        // 道闸（S21 资产化）：底座/立柱/机箱/抬杆/红条 + 两道红箍/配重都在
        // prop_park_gate.glb 里；ParkGate_ 前缀仍恰 4 个（AUD-618c 按前缀计数），
        // 抬杆态与旧代码同高（y=1.45，杆朝 -Z 伸 4m），碰撞一个没有（车辆动线本就开放）。
        InstantiatePropAsset("prop_park_gate", area, "ParkGate",
            new Vector3(-16.2f, 0f, 2.1f), 0f,
            GeometryKit.MetalWear("ParkGateMetalWear", new Color(0.22f, 0.23f, 0.24f),
                sampleIronPaint: false, wearStrength: 0.30f, roughness: 0.48f, metallic: 0.40f),
            GateMetalPrefixes);

        // 计数口径沿用旧账：道闸根 + 4 件（BuiltCount 与改造前同为 5）。
        BuiltCount += 5;
    }

    /// <summary>
    /// 图书馆（P7 批 2 段 3，2026-11-17：源仓 CampusBuilder.BuildLibrary 直译；P2-7 2027-01-01
    /// 按冻结轮廓重导为东西向 L 形 20.77×6.79 @(−30.77,−9.41)：主条 20.77×4.46 + 南门廊台阶
    /// 6.40×2.33，三层 9m 沿用；旧 11×14 南北向矩形壳 @(−50.5,−54) 已弃用）。
    /// 外壳 6 件（lib_shell_slab/north/south/east/west/canopy）与开门态 lib_door 由
    /// art/src/lib/build_lib_p27.py 以 export_kit.py --no-tex 重导 → 运行期挂共享 LibAtlas；
    /// 家具（双面/靠墙/转角书架、借阅台、阅览桌椅、台灯、吊灯）与 12 樘 lib_window 全部复用旧资产。
    /// 碰撞改 BuildLibraryCollider（Library_Collider：L 形外墙 + 正门洞 3.2×3.7 + 楼面 + 台阶坡道）。
    /// lib_name_plaque（楼名牌）+ LibrarySign「图书馆」Label3D 随门迁到南墙正门正上方。
    /// 「图书馆」楼名/招牌/占位壳名（AUD-619/619b/619c/619d）口径不动。
    /// </summary>
    private const string LibAssetDir = "res://assets/art/models/lib/";
    private const string LibTexDir = "res://assets/art/textures/lib/";

    // ── S13 食堂 / 门卫 / 校门资产 ───────────────────────────────────
    private const string CantAssetDir = "res://assets/art/models/cant/";
    private const string CantTexDir = "res://assets/art/textures/cant/";
    private const string GateAssetDir = "res://assets/art/models/gate/";

    /// <summary>实例化 S13 glb（单 root 或 root+多 mesh 都适用），返回实例根。</summary>
    private static Node3D? InstantiateSiteAsset(string dir, string asset, Node3D parent, string name,
        Vector3 position, float yawDegrees = 0f)
    {
        var packed = GD.Load<PackedScene>(dir + asset + ".glb");
        if (packed == null)
        {
            GD.PushError($"S13 site glb 未导入：{asset}");
            return null;
        }
        var inst = packed.Instantiate<Node3D>();
        inst.Name = name;
        inst.Position = position;
        inst.RotationDegrees = new Vector3(0f, yawDegrees, 0f);
        parent.AddChild(inst);
        return inst;
    }

    /// <summary>S25：按 mesh 名把 GLB 件换回既有共享 Solid（含「单 mesh 收进根」的件）。</summary>
    private static void OverrideSiteAssetMaterial(Node3D root, string meshName, Material mat)
    {
        if (root is MeshInstance3D rootMesh && rootMesh.Name.ToString() == meshName)
        {
            rootMesh.MaterialOverride = mat;
        }
        foreach (Node child in root.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (child is MeshInstance3D mesh && mesh.Name.ToString() == meshName)
            {
                mesh.MaterialOverride = mat;
            }
        }
    }

    /// <summary>S25：单 mesh 件（根/子层级随 Godot 导入器变）统一换一份共享材质。</summary>
    private static void OverrideAllSiteAssetMaterials(Node3D root, Material mat)
    {
        if (root is MeshInstance3D rootMesh)
        {
            rootMesh.MaterialOverride = mat;
        }
        foreach (Node child in root.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (child is MeshInstance3D mesh)
            {
                mesh.MaterialOverride = mat;
            }
        }
    }

    /// <summary>S25：site_car 的 4 个 mesh 分流——车身按序号换色，其余共用既有 Solid。</summary>
    private static void ApplyCarMaterials(Node3D root, int index, Color bodyColor,
        Material glass, Material tire, Material plate)
    {
        foreach (Node child in root.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (child is not MeshInstance3D mesh)
            {
                continue;
            }
            Material? mat = mesh.Name.ToString() switch
            {
                // S55：车身接 site_props paint 分区，车牌接 board 分区；同一 SitePropsAtlas 共享实例。
                "CarBody" => SitePropsAtlas(),
                "CarGlass" => glass,
                "CarTrim" => tire,
                "CarPlate" => SitePropsAtlas(),
                _ => null,
            };
            if (mat != null)
            {
                mesh.MaterialOverride = mat;
            }
        }
    }

    /// <summary>
    /// S17：单 mesh glb **提到根**——返回 MeshInstance3D 本身，节点名 = 传入名字。
    /// 与 InstantiateSiteAsset 的分工：那个保留 glb 场景根（S16 的 AUD-723/728 判「子树里有网格」，
    /// Hoop_Rack / BreachShell 都靠这层壳）；这个把 mesh 提上来当根，给「要直接读 mesh 尺寸/材质」
    /// 的件用（标线、岸线、井盖、修补块——AUD-703/717 读的就是 mesh AABB）。
    /// </summary>
    /// <summary>
    /// 运行期 reparent 前清 Owner（2026-12-12）：GLB 实例的 mesh/子节点带 Owner，
    /// 直接挂到新父节点会刷 "will make owner ... inconsistent"（每轮启动约 50 条），
    /// 且会让节点归属混乱。运行期不保存场景，清空即可。
    /// </summary>
    private static void ClearOwnership(Node node)
    {
        if (node.Owner != null)
            node.Owner = null;
        foreach (Node child in node.GetChildren())
            ClearOwnership(child);
    }

    private MeshInstance3D? InstantiateSiteMesh(string asset, Node3D parent, string name,
        Vector3 position, float yawDegrees = 0f)
    {
        var packed = GD.Load<PackedScene>(SiteAssetDir + asset + ".glb");
        if (packed == null)
        {
            GD.PushError($"S17 site glb 未导入：{asset}");
            return null;
        }
        var inst = packed.Instantiate<Node3D>();
        if (inst.GetChildCount() != 1 || inst.GetChild(0) is not MeshInstance3D mesh)
        {
            GD.PushError($"S17 资产不是单 mesh：{asset}");
            inst.QueueFree();
            return null;
        }
        inst.RemoveChild(mesh);
        inst.QueueFree();
        ClearOwnership(mesh);
        mesh.Name = name;
        mesh.Position = position;
        mesh.RotationDegrees = new Vector3(0f, yawDegrees, 0f);
        parent.AddChild(mesh);
        return mesh;
    }

    /// <summary>只取 site 资产里的 Mesh（给 MultiMesh 合批用，不进场景树）。</summary>
    private static Mesh? LoadSiteMesh(string asset)
    {
        var packed = GD.Load<PackedScene>(SiteAssetDir + asset + ".glb");
        if (packed == null)
        {
            GD.PushError($"S17 site glb 未导入：{asset}");
            return null;
        }
        var inst = packed.Instantiate<Node3D>();
        Mesh? mesh = null;
        if (inst.GetChildCount() == 1 && inst.GetChild(0) is MeshInstance3D mi)
            mesh = mi.Mesh;
        else
            GD.PushError($"S17 资产不是单 mesh：{asset}");
        inst.QueueFree();
        return mesh;
    }

    /// <summary>把资产各 surface 的材质换成 GeometryKit 共享实例（AUD-541 口径）。</summary>
    private static void ApplySharedKitMaterial(Node root, string tag)
    {
        if (root is MeshInstance3D mesh)
        {
            mesh.MaterialOverride = null;
            if (mesh.Mesh != null)
            {
                for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
                {
                    if (mesh.Mesh.SurfaceGetMaterial(i) is StandardMaterial3D std)
                        mesh.Mesh.SurfaceSetMaterial(i,
                            GeometryKit.SharedClone($"SiteAsset_{tag}_{i}", std));
                }
            }
        }
        foreach (Node child in root.GetChildren())
            ApplySharedKitMaterial(child, tag);
    }

    /// <summary>递归收集子树内的 MeshInstance3D（S34 用于拆出 GLB 内的单件）。</summary>
    private static void CollectSiteMeshes(Node node, System.Collections.Generic.List<MeshInstance3D> sink)
    {
        if (node is MeshInstance3D mesh)
            sink.Add(mesh);
        foreach (Node child in node.GetChildren())
            CollectSiteMeshes(child, sink);
    }

    /// <summary>按名字片段找资产里的 mesh（glb 子 mesh 名 = 建模端 mesh 名）。</summary>
    private static MeshInstance3D? FindSiteMesh(Node root, string token)
    {
        foreach (Node child in root.GetChildren())
        {
            if (child is MeshInstance3D mi && mi.Name.ToString().Contains(token))
                return mi;
            var nested = FindSiteMesh(child, token);
            if (nested != null)
                return nested;
        }
        return null;
    }

    // ── S14 植被资产（art/src/veg/veg.blend → assets/art/models/veg）────
    // 口径：几何全部 Blender 建 GLB；贴图沿用 CC0 自然资产（AUD-719/721/722 的判据
    // 钉在 StandardMaterial3D + 指定贴图族上，新造 atlas 会把这三条门禁打红）。
    private const string VegAssetDir = "res://assets/art/models/veg/";

    /// <summary>实例化植被 glb 并套共享材质（树高按 scale 倍缩放，pivot = 地面点）。</summary>
    private Node3D? InstantiateVegAsset(string asset, Node3D parent, string name,
        Vector3 position, float yawDegrees, float scale, Material bark, Material leaf)
    {
        var packed = GD.Load<PackedScene>(VegAssetDir + asset + ".glb");
        if (packed == null)
        {
            GD.PushError($"S14 veg glb 未导入：{asset}");
            return null;
        }

        var inst = packed.Instantiate<Node3D>();
        inst.Name = name;
        inst.Position = position;
        inst.RotationDegrees = new Vector3(0f, yawDegrees, 0f);
        inst.Scale = new Vector3(scale, scale, scale);
        parent.AddChild(inst);
        ApplyVegSurfaceMaterials(inst, bark, leaf);
        return inst;
    }

    /// <summary>
    /// 按 glb 里的材质名把 surface 换成共享实例（surface 0 = 树皮/石体，含 leaf/pine
    /// 字样的走叶片材质）。改的是共享 Mesh 的 surface 材质——与 CC0 自然资产同口径，
    /// AUD-719/721 的 SurfaceGetMaterial 判据才看得见。
    /// </summary>
    private static void ApplyVegSurfaceMaterials(Node root, Material bark, Material leaf)
    {
        if (root is MeshInstance3D mi && mi.Mesh != null)
        {
            for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
            {
                string name = mi.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? string.Empty;
                // 注意：同一个 glb 的 Mesh 资源在所有实例间共享，第一次调用就把 surface 材质
                // 换成了 VegBarkLive / VegLeavesCamphor，第二次进来读到的是「已替换后的名字」。
                // 因此判名必须对「原始 glTF 名(veg_bark/veg_leaf)」和「替换后名(VegBarkLive/
                // VegLeaves*)」都成立且幂等：先认 bark，再认 leaf/leaves/flower/grass。
                bool isBark = name.Contains("bark", System.StringComparison.OrdinalIgnoreCase);
                bool isLeaf = !isBark && (name.Contains("leaf", System.StringComparison.OrdinalIgnoreCase)
                    || name.Contains("leaves", System.StringComparison.OrdinalIgnoreCase)
                    || name.Contains("flower", System.StringComparison.OrdinalIgnoreCase)
                    || name.Contains("grass", System.StringComparison.OrdinalIgnoreCase));
                mi.Mesh.SurfaceSetMaterial(i, isLeaf ? leaf : bark);
            }
        }

        foreach (Node child in root.GetChildren())
            ApplyVegSurfaceMaterials(child, bark, leaf);
    }

    /// <summary>只取 glb 的 Mesh（给 MultiMesh 用），节点立刻释放。</summary>
    private static Mesh? LoadVegMesh(string asset)
    {
        var packed = GD.Load<PackedScene>(VegAssetDir + asset + ".glb");
        if (packed == null)
        {
            GD.PushError($"S14 veg glb 未导入：{asset}");
            return null;
        }

        var inst = packed.Instantiate<Node3D>();
        MeshInstance3D? mi = FindFirstMeshInstance(inst);
        Mesh? mesh = mi?.Mesh;
        inst.Free();
        return mesh;
    }

    /// <summary>活树/枯树树皮：带法线，共享（AUD-721 判 pine 树皮必须有法线）。</summary>
    private static StandardMaterial3D VegBark(bool dead = false) =>
        GeometryKit.Cc0Nature(dead ? "VegBarkDead" : "VegBarkLive",
            Cc0NatureDir + (dead ? "Bark_DeadTree.png" : "Bark_NormalTree.png"), cutout: false,
            normalPath: Cc0NatureDir + (dead ? "Bark_DeadTree_Normal.png"
                : "Bark_NormalTree_Normal.png"));

    /// <summary>
    /// 叶片材质：材质名必须含 "Leaves"（AUD-719/721 按名判叶面 + AlphaScissor）。
    /// tint 是 AlbedoTexture（CC0 单色叶剪影，线性≈0.10/0.20/0）的「补偿倍率」：
    /// 2026-12-19 外观审查「树冠发黑」——原来的 0.3–0.5  tints 把本就暗的叶剪影再乘暗
    /// （线性 →0.02），树冠读成黑绿块；现改为以乘后落到自然叶绿为准（香樟≈0.8×、
    /// 梧桐≈2×）。Godot 的 AlbedoColor 按 sRGB 传再转线性，所以数值看起来 >1 或 ~1。
    /// </summary>
    private static StandardMaterial3D VegLeaves(string name, Color tint)
    {
        var mat = GeometryKit.Cc0Nature(name, Cc0NatureDir + "Leaves_NormalTree_C.png",
            cutout: true);
        mat.AlbedoColor = tint;
        // S14 二审：叶卡是双面平片，纯 Lambert 背光面会黑成剪影；给一点背透光+边缘光，
        // 冠内才有层次（Bark 不加，树皮要硬）。
        mat.BacklightEnabled = true;
        mat.Backlight = new Color(0.30f, 0.34f, 0.20f);
        return mat;
    }

    private static StandardMaterial3D VegPineLeaves()
    {
        var mat = GeometryKit.Cc0Nature("VegPineLeaves", Cc0NatureDir + "Leaf_Pine_C.png",
            cutout: true);
        // 松针图集更暗（线性≈0.03/0.10/0）：倍率 ≈1.4×/1.2× 才回到冷绿叶色。
        mat.AlbedoColor = new Color(1.17f, 1.10f, 1.0f);
        mat.BacklightEnabled = true;
        mat.Backlight = new Color(0.26f, 0.32f, 0.20f);
        return mat;
    }

    /// <summary>
    /// P2-6（2027-01-01）：服务大楼（食堂）L 形碰撞外壳（14.75×12.03×8.0 @(64.64,0,-15.91)）。
    /// 6 段外墙盒（厚 0.20，外皮=冻结包络；凹口 x[64.25,72.015]×z[-16.10,-9.895] 留空），
    /// 南墙西竖腿正门 1.6×2.4 @x=59.14 切三段（西垛/东垛/门楣）→ 1F 可穿门进入；
    /// 其余窗洞/打饭窗口保持墙盒实心（窗口由窗台/售卖台 + WindowBody/Frame 在外侧承担交互）。
    /// 父节点 Canteen_Collider（campus 原点单位阵，子碰撞盒坐标即世界坐标）；BuiltCount += 3 沿用
    /// 旧 Building() 的 collider+roof trim+语义计数口径（屋面真模 Canteen_RoofTrim 由 cant_parapets 提供）。
    /// </summary>
    private void BuildCanteenCollider(Node3D campus)
    {
        var body = new StaticBody3D { Name = "Canteen_Collider" };
        campus.AddChild(body);
        CampusRect foot = CampusLayout.ServiceFootprintRect;
        float x0 = foot.MinX, x1 = foot.MaxX, z0 = foot.MinZ, z1 = foot.MaxZ;
        float t = CampusLayout.ServiceWallThickness;
        float nx = CampusLayout.ServiceNotchX, nz = CampusLayout.ServiceNotchZ;
        float h = CampusLayout.ServiceShellHeight;
        float dx = CampusLayout.ServiceDoorCenterX, dhw = CampusLayout.ServiceDoorWidth * 0.5f;
        float dh = CampusLayout.ServiceDoorHeight;

        void Box(string name, float bx0, float bx1, float by0, float by1, float bz0, float bz1)
        {
            body.AddChild(new CollisionShape3D
            {
                Name = name,
                Shape = new BoxShape3D { Size = new Vector3(bx1 - bx0, by1 - by0, bz1 - bz0) },
                Position = new Vector3((bx0 + bx1) * 0.5f, (by0 + by1) * 0.5f, (bz0 + bz1) * 0.5f),
            });
        }

        Box("Wall_W", x0, x0 + t, 0f, h, z0, z1);                       // 西墙
        Box("Wall_N", x0, x1, 0f, h, z0, z0 + t);                       // 北墙
        Box("Wall_EN", x1 - t, x1, 0f, h, z0, nz);                      // 东横条东墙
        Box("Wall_SN", nx - t, x1, 0f, h, nz - t, nz);                  // 北横条南墙（凹口北）
        Box("Wall_ES", nx - t, nx, 0f, h, nz - t, z1);                  // 西竖腿东墙（凹口西）
        Box("Wall_SS_W", x0, dx - dhw, 0f, h, z1 - t, z1);              // 南墙西垛
        Box("Wall_SS_E", dx + dhw, nx, 0f, h, z1 - t, z1);              // 南墙东垛
        Box("Wall_SS_Lintel", dx - dhw, dx + dhw, dh, h, z1 - t, z1);   // 正门门楣
        BuiltCount += 3;
    }

    /// <summary>
    /// P2-6（2027-01-01）食堂外壳：cant_shell.glb（art/src/cant/build_cant_p26.py 重导，--no-tex）
    /// 挂到服务大楼冻结楼心 (64.64,0,-15.91)。L 形 14.75×12.03×8.0（2 层，屋面设备至 9.91），
    /// 墙体 mesh 改名 `Canteen` 并盖共享 BuildingWall shader（世界空间采样，不吃 UV）；
    /// 其余构件（楼板/内衬/屋面设备/窗台/门套等 cant_shell_trim）走共享 CantAtlas（--no-tex 后运行期挂回）。
    /// </summary>
    private void MountCanteenShell(Node3D campus, Material wallMat)
    {
        var root = new Node3D
        {
            Name = "CanteenShellRoot",
            Position = new Vector3(CampusLayout.ServiceBuilding.CenterX, 0f,
                CampusLayout.ServiceBuilding.CenterZ),
        };
        campus.AddChild(root);
        var inst = InstantiateSiteAsset(CantAssetDir, "cant_shell", root, "CanteenKit_Shell",
            Vector3.Zero);
        if (inst == null)
            return;
        ApplySharedCantMaterial(inst, "cant_shell");
        MeshInstance3D? wall = FindSiteMesh(inst, "wall");
        if (wall != null)
        {
            wall.Name = "Canteen";
            wall.MaterialOverride = wallMat;
        }
        else
        {
            GD.PushWarning("cant_shell.glb 里找不到墙体 mesh（token=wall），AUD-706 会红");
        }
        if (FindSiteMesh(inst, "sign") is MeshInstance3D signV8) { signV8.MaterialOverride = GeometryKit.Solid("CanteenSignMat", new Color(1f, 1f, 1f)); BuiltCount++; } BuiltCount++; // V8：cant_shell_sign 挂白底 VC 共享材质并计入 built
    }

    /// <summary>
    /// P2-6（2027-01-01）食堂就餐区：4 张餐桌（cant_table）+ 8 张连体凳（cant_bench）+ 3 盏室内吸顶光，
    /// 全部按相对楼心偏移重排进新 L 形 1F 净空（x∈[57.465,64.05]×z∈[-16.30,-10.095] 西竖腿 +
    /// x∈[57.465,71.815]×z∈[-21.725,-16.30] 北横条）。桌凳各挂独立 StaticBox 碰撞（CanteenTableBody_* /
    /// CanteenBenchBody_*，不叫 SeatBody，AUD-527 长椅坐面计数不变）；灯名沿用 CanteenFill_14/18/22。
    /// </summary>
    private void BuildCanteenDining(Node3D campus)
    {
        var root = new Node3D { Name = "CanteenDining" };
        campus.AddChild(root);
        float cx = CampusLayout.ServiceBuilding.CenterX, cz = CampusLayout.ServiceBuilding.CenterZ;
        float baseY = CampusLayout.ServiceFloorTopY;
        (float X, float Z)[] tables =
        {
            (cx - 2.2f, cz + 1.8f), (cx - 2.2f, cz + 4.4f),
            (cx - 2.8f, cz - 3.2f), (cx + 2.8f, cz - 3.2f),
        };
        int ti = 0;
        foreach (var (x, z) in tables)
        {
            var table = InstantiateSiteAsset(CantAssetDir, "cant_table", root,
                $"CanteenTable_{x:0.0}_{z:0.0}", new Vector3(x, baseY, z));
            if (table != null)
                ApplySharedCantMaterial(table, "cant_table");
            root.AddChild(GeometryKit.StaticBox($"CanteenTableBody_{ti}",
                new Vector3(1.2f, 0.75f, 0.6f), new Vector3(x, baseY + 0.375f, z)));
            for (int s = 0; s < 2; s++)
            {
                float bz = z + (s == 0 ? -0.62f : 0.62f);
                var bench = InstantiateSiteAsset(CantAssetDir, "cant_bench", root,
                    $"CanteenBench_{x:0.0}_{bz:0.0}", new Vector3(x, baseY, bz));
                if (bench != null)
                    ApplySharedCantMaterial(bench, "cant_bench");
                root.AddChild(GeometryKit.StaticBox($"CanteenBenchBody_{ti}_{s}",
                    new Vector3(1.2f, 0.45f, 0.35f), new Vector3(x, baseY + 0.225f, bz)));
            }
            ti++;
        }
        (string Name, Vector3 Pos)[] lights =
        {
            ("CanteenFill_14", new Vector3(cx - 4.5f, 3.4f, cz - 3.2f)),
            ("CanteenFill_18", new Vector3(cx + 2.8f, 3.4f, cz - 3.2f)),
            ("CanteenFill_22", new Vector3(cx - 3.9f, 3.4f, cz + 2.8f)),
        };
        foreach (var (name, pos) in lights)
        {
            root.AddChild(new OmniLight3D
            {
                Name = name,
                Position = pos,
                LightColor = new Color("ffe6c4"),
                LightEnergy = 2.6f,
                OmniRange = 9f,
                OmniAttenuation = 1.2f,
                ShadowEnabled = false,
                LightSpecular = 0.2f,
            });
        }
        BuiltCount += tables.Length * 3 + 3;
    }

    /// <summary>
    /// P2-7（2027-01-01）图书馆：按冻结轮廓重导的东西向 L 形馆（中心 (−30.77,−9.41)，
    /// 20.77×6.79 @ x[−41.155,−20.385] z[−12.805,−6.015]）。
    /// 旧 S12 落位 (−50.5,0,−54) 的 11×14 南北向矩形壳（旧 lib_shell_*）已按冻结表 §3.1 Library /
    /// §9 U2「可进入建筑外壳与室内按冻结轮廓重导/压缩，不保留旧 12/14m 进深」由
    /// art/src/lib/build_lib_p27.py 重导为 L 形：主条 20.77×4.46（local z −3.395..1.065）+
    /// 南门廊台阶 6.40×2.33（东段 local x 3.985..10.385、z 1.065..3.395）；
    /// 三层 9m 沿用旧馆（墙 0.3..9.3、2F/3F 楼板 3.225..3.375 / 6.225..6.375、屋面板 9.45..10.05、
    /// 女儿墙顶 10.75、压顶 10.81）；南墙东段正门洞 3.2×3.7（门廊中线 local x 7.185 →
    /// 世界 x −23.585）；lib_door 重导为开门态（外开 100°、无黑背板，门洞可通行）；
    /// 南北长墙各 6 樘高窗（2.2×2.4，洞 y 4.2..6.6，local x −8.15…8.15 步距 3.26）。
    /// 全部外壳/门几何已烘到 lib 局部坐标（GLB 原点 = 楼心地面），节点名/资产名沿用旧名
    /// （LibKit_Shell* / LibKit_Door / LibKit_WinF_i/WinB_i / 13 个占位壳名）。
    /// 碰撞由 BuildLibraryCollider（Library_Collider：L 形外墙 + 正门洞 + 楼面 + 台阶坡道）承担，
    /// 旧 P1-3 占位 RelayoutBld_Library_Collider_0/_1 已在 BuildRelayoutSkeleton 停用。
    /// 室内家具（书架/借阅台/阅览桌椅/台灯/吊灯/室内光）全部复用旧资产与旧节点名，按新净空
    /// 20.37×4.06 在 MountLibraryInterior 重排（局部坐标见 CampusLayout.Library* 派生）。
    /// </summary>
    private void BuildLibrary(Node3D campus)
    {
        BuildLibraryCollider(campus);
        var lib = new Node3D
        {
            Name = "Library",
            Position = new Vector3(CampusLayout.Library.CenterX, 0f, CampusLayout.Library.CenterZ),
        };
        campus.AddChild(lib);

        // ──────────────────────────────────────────────
        // 零三角面占位壳：AUD-619/619b/619c 按名前缀计数（名字/数量口径不动，位置按新 L 形更新）。
        // ──────────────────────────────────────────────
        float midZ = (CampusLayout.LibraryLocalMainMinZ + CampusLayout.LibraryLocalMainMaxZ) * 0.5f; // −1.165
        lib.AddChild(LibPlaceholder("Plinth", new Vector3(0f, 0.3f, midZ)));
        lib.AddChild(LibPlaceholder("Main", new Vector3(0f, 4.8f, midZ)));
        lib.AddChild(LibPlaceholder("Roof", new Vector3(0f, 9.75f, midZ)));

        // 女儿墙 4 + 压顶 4 + 落水管 4：视觉在 lib_shell_slab.glb 内。
        foreach (string n in new[] { "LibParapet_F", "LibParapet_B", "LibParapet_W", "LibParapet_E" })
            lib.AddChild(LibPlaceholder(n, new Vector3(0f, 10.4f, midZ)));
        foreach (string n in new[] { "LibCap_F", "LibCap_B", "LibCap_W", "LibCap_E" })
            lib.AddChild(LibPlaceholder(n, new Vector3(0f, 10.78f, midZ)));
        foreach (string n in new[] { "LibPipe_NW", "LibPipe_NE", "LibPipe_SW", "LibPipe_SE" })
            lib.AddChild(LibPlaceholder(n, new Vector3(0f, 5.03f, midZ)));

        // 门廊双柱（南门廊平台前缘两角）：柱在 lib_shell_canopy.glb 内。
        float porchCx = CampusLayout.LibraryDoorLocalX; // 7.185
        float pillarZ = CampusLayout.LibraryLocalPorchMaxZ - 0.35f;
        lib.AddChild(LibPlaceholder("Pillar_L",
            new Vector3(CampusLayout.LibraryLocalPorchMinX + 0.355f, 2.25f, pillarZ)));
        lib.AddChild(LibPlaceholder("Pillar_R",
            new Vector3(CampusLayout.LibraryLocalPorchMaxX - 0.35f, 2.25f, pillarZ)));

        // 门：lib_door.glb（开门态：门框三边 + 外开 100° 双扇 + 把手 + 嵌板，无黑背板）。
        float dcz = CampusLayout.LibraryDoorFrameCenterZ; // 1.02
        lib.AddChild(LibPlaceholder("Doorway", new Vector3(porchCx, 2.15f, dcz)));
        lib.AddChild(LibPlaceholder("DoorFrame_L", new Vector3(porchCx - 1.70f, 2.16f, dcz)));
        lib.AddChild(LibPlaceholder("DoorFrame_R", new Vector3(porchCx + 1.70f, 2.16f, dcz)));
        lib.AddChild(LibPlaceholder("DoorFrame_Top", new Vector3(porchCx, 3.90f, dcz)));
        lib.AddChild(LibPlaceholder("DoorLeaf_L", new Vector3(porchCx - 0.72f, 2.05f, dcz)));
        lib.AddChild(LibPlaceholder("DoorLeaf_R", new Vector3(porchCx + 0.72f, 2.05f, dcz)));
        lib.AddChild(LibPlaceholder("DoorHandle_L", new Vector3(porchCx - 0.18f, 2.0f, dcz)));
        lib.AddChild(LibPlaceholder("DoorHandle_R", new Vector3(porchCx + 0.18f, 2.0f, dcz)));

        // 高窗 12 樘（南 6 + 北 6）：lib_window.glb 落进南北长墙窗洞（洞底 y=4.2、墙中心面）。
        float zS = CampusLayout.LibraryLocalMainMaxZ - CampusLayout.LibraryWallThickness * 0.5f; // 0.965
        float zN = CampusLayout.LibraryLocalMainMinZ + CampusLayout.LibraryWallThickness * 0.5f; // −3.295
        for (int i = 0; i < CampusLayout.LibraryWindowLocalXs.Length; i++)
        {
            float wx = CampusLayout.LibraryWindowLocalXs[i];
            lib.AddChild(LibPlaceholder("LibWin_F_" + i,
                new Vector3(wx, CampusLayout.LibraryWindowCenterY, zS)));
            lib.AddChild(LibPlaceholder("LibWin_B_" + i,
                new Vector3(wx, CampusLayout.LibraryWindowCenterY, zN)));
        }

        // 楼名匾 + 「图书馆」招牌（Label3D 是审计 AUD-619d 的锚，保留代码件）。
        // 南墙外皮 z local 3.395，正门正上方：匾板 2.1×0.85×0.06 贴墙（3.395..3.455），字面再前 1cm。
        // lib_name_plaque.glb 旧烘死板心 (5.53,7.4,0)、沿 z 长 2.1：节点 yaw 90 → 长边转 x、
        // 节点平移 (7.185, 0, 3.425+5.53=8.955) → 板世界 x[−24.635,−22.535] z[−6.015,−5.955] y[6.975,7.825]。
        var boardFrame = GeometryKit.Solid("BoardFrame", new Color(0.3f, 0.25f, 0.18f));
        var libPlaque = InstantiateSiteAsset(SiteAssetDir, "lib_name_plaque", lib,
            "NamePlaque_Lib",
            new Vector3(CampusLayout.LibraryPlaqueNodeX, 0f, CampusLayout.LibraryPlaqueNodeZ), 90f);
        if (libPlaque != null)
            OverrideAllSiteAssetMaterials(libPlaque, boardFrame);
        var sign = new Label3D
        {
            Name = "LibrarySign",
            Text = "图书馆",
            Position = new Vector3(CampusLayout.LibraryPlaqueNodeX, CampusLayout.LibraryPlaqueY,
                CampusLayout.LibraryPlaqueLabelZ),
            FontSize = 96,
            PixelSize = 0.0057f, // ≈0.55m 字高（匾长 2.1 可容三字）
            Modulate = new Color(0.9f, 0.92f, 0.96f),
            Billboard = BaseMaterial3D.BillboardModeEnum.Disabled,
        };
        sign.RotationDegrees = new Vector3(0, 0, 0); // 字面朝 +z（南，蓝田路侧）
        lib.AddChild(sign);

        MountLibraryKit(lib);
        MountLibraryInterior(lib);
    }

    /// <summary>
    /// P2-7（2027-01-01）图书馆 L 形碰撞（campus 原点，世界坐标盒，厚 0.20 外墙外皮 = 冻结包络）：
    /// 西/东端墙（主条深 4.46）、北长墙、南长墙切正门洞 3.2×3.7（x[−25.185,−21.985]，y 0.3..4.0，
    /// 门楣 4.0..9.3）；楼面（主条净空 + 门槛带 + 门廊平台顶 0.6，实心 0..0.6）；
    /// 门廊台阶坡道（斜面盒 6.40×0.12×1.798 绕 X 轴 +19.50°，从门廊前缘地面 y=0 升到平台顶 0.6；
    /// 与四级可视台阶鼻线一致，CharacterBody3D 可沿坡面走上 0.6 平台入馆）；门廊双柱盒。
    /// BuiltCount += 3 沿用旧 Building() 的 collider+roof trim+语义计数口径。
    /// </summary>
    private void BuildLibraryCollider(Node3D campus)
    {
        var body = new StaticBody3D { Name = "Library_Collider" };
        campus.AddChild(body);
        CampusRect foot = CampusLayout.LibraryFootprintRect;
        float x0 = foot.MinX, x1 = foot.MaxX, z0 = foot.MinZ;
        float t = CampusLayout.LibraryWallThickness;
        float h = CampusLayout.LibraryWallTopY;
        float midZ = CampusLayout.LibraryMainBarSouthZ;   // −8.345 主条南墙外皮
        float floorY = CampusLayout.LibraryFloorTopY;      // 0.6
        float dx0 = CampusLayout.LibraryDoorHoleMinX, dx1 = CampusLayout.LibraryDoorHoleMaxX;
        float doorTop = CampusLayout.LibraryWallBaseY + CampusLayout.LibraryDoorHeight; // 4.0
        float porchX0 = CampusLayout.LibraryEastFaceX - CampusLayout.LibraryPorchWidth;
        float porchX1 = x1;
        float cx = CampusLayout.Library.CenterX, cz = CampusLayout.Library.CenterZ;

        void Box(string name, float bx0, float bx1, float by0, float by1, float bz0, float bz1)
        {
            body.AddChild(new CollisionShape3D
            {
                Name = name,
                Shape = new BoxShape3D { Size = new Vector3(bx1 - bx0, by1 - by0, bz1 - bz0) },
                Position = new Vector3((bx0 + bx1) * 0.5f, (by0 + by1) * 0.5f, (bz0 + bz1) * 0.5f),
            });
        }

        Box("Wall_W", x0, x0 + t, 0f, h, z0, midZ);                    // 西端墙
        Box("Wall_E", x1 - t, x1, 0f, h, z0, midZ);                    // 东端墙
        Box("Wall_N", x0, x1, 0f, h, z0, z0 + t);                      // 北长墙
        Box("Wall_S_W", x0, dx0, 0f, h, midZ - t, midZ);               // 南长墙西段
        Box("Wall_S_E", dx1, x1, 0f, h, midZ - t, midZ);               // 南长墙东段
        Box("Wall_S_Lintel", dx0, dx1, doorTop, h, midZ - t, midZ);    // 门楣 4.0..9.3
        // 楼面（顶 0.6）：主条净空 + 门槛带（穿南墙厚）+ 门廊平台（local z 1.065..1.700）
        Box("Floor_Main", x0 + t, x1 - t, 0f, floorY, z0 + t, midZ - t);
        Box("Floor_Threshold", dx0, dx1, 0f, floorY, midZ - t, midZ);
        Box("Floor_PorchLanding", porchX0, porchX1, 0f, floorY,
            midZ, midZ + CampusLayout.LibraryPorchLandingDepth);
        // 门廊台阶坡道：前缘 (local z=3.395, y=0) → 平台前沿 (local z=1.700, y=0.6)
        float rampRun = CampusLayout.LibraryPorchRampRun;     // 1.695
        float rampRise = CampusLayout.LibraryPorchRampRise;   // 0.6
        float rampLen = CampusLayout.LibraryPorchRampLength;  // 1.798
        float rampAng = CampusLayout.LibraryPorchRampAngleDeg; // 19.50°
        float rad = rampAng * Mathf.Pi / 180f;
        float rampCenterZLocal = CampusLayout.LibraryLocalPorchMinZ + 0.635f + rampRun * 0.5f; // 2.5475
        float rampCenterY = rampRise * 0.5f;
        float halfT = CampusLayout.LibraryPorchRampThickness * 0.5f;
        body.AddChild(new CollisionShape3D
        {
            Name = "PorchRamp",
            Shape = new BoxShape3D
            {
                Size = new Vector3(CampusLayout.LibraryPorchWidth, CampusLayout.LibraryPorchRampThickness, rampLen),
            },
            Position = new Vector3(cx + CampusLayout.LibraryDoorLocalX,
                rampCenterY - halfT * Mathf.Cos(rad),
                cz + rampCenterZLocal - halfT * Mathf.Sin(rad)),
            RotationDegrees = new Vector3(rampAng, 0f, 0f),
        });
        // 门廊前缘两根圆柱（Ø0.5×4.5）：与 lib_shell_canopy 的 sh_pillar_l/r 同位
        float pillarZ = CampusLayout.LibraryLocalPorchMaxZ - 0.35f;
        Box("PorchPillar_L", cx + CampusLayout.LibraryLocalPorchMinX + 0.105f,
            cx + CampusLayout.LibraryLocalPorchMinX + 0.605f,
            0f, 4.50f, cz + pillarZ - 0.25f, cz + pillarZ + 0.25f);
        Box("PorchPillar_R", cx + CampusLayout.LibraryLocalPorchMaxX - 0.60f,
            cx + CampusLayout.LibraryLocalPorchMaxX - 0.10f,
            0f, 4.50f, cz + pillarZ - 0.25f, cz + pillarZ + 0.25f);
        BuiltCount += 3;
    }

    /// <summary>同名空壳：只用 Node3D（不是 MeshInstance3D）——审计 AUD-541 的「应合批集合」
    /// 按 MeshInstance3D 收件，零面空壳若挂 MeshInstance 会被判成「非共享材质」假红。</summary>
    private static Node3D LibPlaceholder(string name, Vector3 local)
        => new() { Name = name, Position = local };

    /// <summary>
    /// P2-7 外壳/门窗落位：6 件 L 形外壳 + 开门态门 + 12 樘高窗（GLB 几何已烘成 lib 局部坐标，
    /// 全部在 Vector3.Zero 实例化；节点名沿用旧名）。6 件外壳 + lib_door 为 --no-tex 重导，
    /// 运行期由 ApplySharedLibMaterial 挂共享 LibAtlas（lib_kit 面）；lib_window 仍为旧资产（内嵌贴图）。
    /// </summary>
    private void MountLibraryKit(Node3D lib)
    {
        InstantiateLibAsset("lib_shell_slab", lib, "LibKit_ShellSlab", Vector3.Zero, 0f);
        InstantiateLibAsset("lib_shell_east", lib, "LibKit_ShellEast", Vector3.Zero, 0f);
        InstantiateLibAsset("lib_shell_west", lib, "LibKit_ShellWest", Vector3.Zero, 0f);
        InstantiateLibAsset("lib_shell_north", lib, "LibKit_ShellNorth", Vector3.Zero, 0f);
        InstantiateLibAsset("lib_shell_south", lib, "LibKit_ShellSouth", Vector3.Zero, 0f);
        InstantiateLibAsset("lib_shell_canopy", lib, "LibKit_Canopy", Vector3.Zero, 0f);

        InstantiateLibAsset("lib_door", lib, "LibKit_Door", Vector3.Zero, 0f);

        foreach (var w in CampusLayout.LibraryWindows())
            InstantiateLibAsset("lib_window", lib,
                w.Yaw > 90f ? $"LibKit_WinB_{WindowBackIndex(w.X)}" : $"LibKit_WinF_{WindowFrontIndex(w.X)}",
                new Vector3(w.X - CampusLayout.Library.CenterX, w.Y, w.Z - CampusLayout.Library.CenterZ), w.Yaw);

        BuiltCount += 6 + 1 + CampusLayout.LibraryWindowCount;
    }

    private static int WindowFrontIndex(float worldX)
    {
        for (int i = 0; i < CampusLayout.LibraryWindowLocalXs.Length; i++)
            if (Mathf.Abs(worldX - (CampusLayout.Library.CenterX + CampusLayout.LibraryWindowLocalXs[i])) < 1e-3f)
                return i;
        return 0;
    }

    private static int WindowBackIndex(float worldX) => WindowFrontIndex(worldX);

    /// <summary>
    /// P2-7 室内家具：全部复用旧资产（lib_shelf_double / lib_shelf_wall / lib_counter /
    /// lib_shelf_corner / lib_table_read / lib_chair_read / lib_lamp_desk / lib_lamp_pendant）
    /// 与旧节点名，按新净空（局部 x[−10.185,10.185] z[−3.195,0.865] = 20.37×4.06）重排：
    ///   · 双面书架 6：北墙一线 z=−2.885（x −8.2…−1.2 步距 1.4；W0..W2 + E0..E2）；
    ///   · 靠墙书架 2：北墙东段 x=1.0 / 2.6（z=−3.045）；
    ///   · 借阅台 1：东内墙 x=9.865、z=−1.165、yaw90（长 1.84 沿 z）；
    ///   · 转交书架 1：西南内角 (−9.785, 0.295) yaw180（背贴西/南内墙）；
    ///   · 阅览桌 4 ×(椅 2 + 台灯 1)：z=−1.15，x=−8.3/−6.3/−4.3/−2.3（南侧通道净宽 1.175）；
    ///   · 吊灯 6：z=−1.15，x=−8.3/−6.3/−4.3/−2.3/2.0/7.185（y=1.92 吊 2F 板底 3.225）；
    ///   · 室内补光 5。
    /// 书架/台/桌带 LibCollider 静态盒（尺寸不变，随位置平移）；椅/灯不挡。
    /// 节点名里的旧坐标标签（如 LibKit_Table_-3.6_3.2）按「不改节点名」硬规则原样保留，落位以本表为准。
    /// </summary>
    private void MountLibraryInterior(Node3D lib)
    {
        const float FloorY = 0.6f;
        const float LampY = 1.92f;

        // 双面书架 6：北墙一线
        string[] doubleNames =
        {
            "LibKit_ShelfDouble_W0", "LibKit_ShelfDouble_W1", "LibKit_ShelfDouble_W2",
            "LibKit_ShelfDouble_E0", "LibKit_ShelfDouble_E1", "LibKit_ShelfDouble_E2",
        };
        for (int i = 0; i < doubleNames.Length; i++)
        {
            float x = CampusLayout.LibraryShelfDoubleXs[i];
            float z = CampusLayout.LibraryShelfDoubleZ;
            string n = doubleNames[i];
            InstantiateLibAsset("lib_shelf_double", lib, n, new Vector3(x, FloorY, z), 0f);
            LibCollider(lib, n + "_Body", new Vector3(1.2f, 2.2f, 0.62f), new Vector3(x, FloorY + 1.1f, z));
        }

        // 靠墙书架 2：北墙（yaw180，背贴北内墙 −3.195）
        string[] wallNames = { "LibKit_ShelfWall_N-3.4", "LibKit_ShelfWall_N0.2" };
        for (int i = 0; i < wallNames.Length; i++)
        {
            float x = CampusLayout.LibraryShelfWallXs[i];
            float z = CampusLayout.LibraryShelfWallZ;
            InstantiateLibAsset("lib_shelf_wall", lib, wallNames[i], new Vector3(x, FloorY, z), 180f);
            LibCollider(lib, wallNames[i] + "_Body", new Vector3(1f, 2f, 0.3f), new Vector3(x, FloorY + 1f, z));
        }

        // 借阅台 1：东内墙（长 1.84 沿 z，yaw90 正面朝 −x 馆内）
        float counterX = CampusLayout.LibraryCounterX, counterZ = CampusLayout.LibraryCounterZ;
        InstantiateLibAsset("lib_counter", lib, "LibKit_Counter", new Vector3(counterX, FloorY, counterZ), 90f);
        LibCollider(lib, "LibKit_Counter_Body", new Vector3(0.64f, 1.1f, 1.84f),
            new Vector3(counterX, FloorY + 0.55f, counterZ));

        // 转角书架 1：西南内角（yaw180，背贴西/南内墙）
        float cornerX = CampusLayout.LibraryShelfCornerX, cornerZ = CampusLayout.LibraryShelfCornerZ;
        InstantiateLibAsset("lib_shelf_corner", lib, "LibKit_ShelfCorner",
            new Vector3(cornerX, FloorY, cornerZ), 180f);
        LibCollider(lib, "LibKit_ShelfCorner_Body", new Vector3(0.8f, 1.8f, 1.14f),
            new Vector3(cornerX, FloorY + 0.9f, cornerZ));

        // 阅览桌 4 + 椅 8 + 台灯 4：z=−1.15 一线、x=−8.3/−6.3/−4.3/−2.3（旧名标签保留）
        string[] tableLabels = { "-3.6_3.2", "-3.6_5.6", "3.6_3.2", "3.6_5.6" };
        float tz = CampusLayout.LibraryTableZ;
        for (int i = 0; i < tableLabels.Length; i++)
        {
            float x = CampusLayout.LibraryTableXs[i];
            string lbl = tableLabels[i];
            InstantiateLibAsset("lib_table_read", lib, $"LibKit_Table_{lbl}", new Vector3(x, FloorY, tz), 0f);
            LibCollider(lib, $"LibKit_Table_{lbl}_Body", new Vector3(1.4f, 0.75f, 0.8f),
                new Vector3(x, FloorY + 0.375f, tz));
            InstantiateLibAsset("lib_chair_read", lib, $"LibKit_Chair_{lbl}_N",
                new Vector3(x, FloorY, tz - 0.62f), 180f);
            InstantiateLibAsset("lib_chair_read", lib, $"LibKit_Chair_{lbl}_S",
                new Vector3(x, FloorY, tz + 0.62f), 0f);
            InstantiateLibAsset("lib_lamp_desk", lib, $"LibKit_LampDesk_{lbl}",
                new Vector3(x + 0.42f, FloorY + 0.75f, tz), 0f);
        }

        // 吊灯 6：2F 楼板底（3.225）吊下（旧名标签保留）
        string[] pendantNames =
        {
            "LibKit_Pendant_-2.6_-4.8", "LibKit_Pendant_-2.6_-1", "LibKit_Pendant_-2.6_3.2",
            "LibKit_Pendant_1_-4.8", "LibKit_Pendant_1_-1", "LibKit_Pendant_1_3.2",
        };
        for (int i = 0; i < pendantNames.Length; i++)
            InstantiateLibAsset("lib_lamp_pendant", lib, pendantNames[i],
                new Vector3(CampusLayout.LibraryPendantXs[i], LampY, CampusLayout.LibraryPendantZ), 0f);

        // 室内补光 5（沿长轴均匀布）
        (Vector3 Pos, float Energy, float Range)[] lights =
        {
            (new Vector3(-8.3f, 2.85f, -1.5f), 3.4f, 11f),
            (new Vector3(-4.3f, 2.85f, -1.5f), 3.2f, 11f),
            (new Vector3(-0.3f, 2.85f, -1.5f), 3.0f, 11f),
            (new Vector3(3.7f, 2.85f, -1.5f), 3.4f, 12f),
            (new Vector3(7.4f, 2.85f, -0.9f), 2.8f, 10f),
        };
        for (int i = 0; i < lights.Length; i++)
        {
            lib.AddChild(new OmniLight3D
            {
                Name = "LibKit_InteriorLight_" + i,
                Position = lights[i].Pos,
                LightEnergy = lights[i].Energy,
                OmniRange = lights[i].Range,
                LightColor = new Color(1f, 0.95f, 0.86f),
            });
        }

        BuiltCount += 6 + 2 + 1 + 1 + 4 + 8 + 4 + 6 + 5;
    }

    private void InstantiateLibAsset(string asset, Node3D parent, string name, Vector3 position, float yawDegrees)
    {
        var packed = GD.Load<PackedScene>(LibAssetDir + asset + ".glb");
        if (packed == null)
        {
            GD.PushError($"S12 lib glb 未导入：{asset}");
            return;
        }
        var inst = packed.Instantiate<Node3D>();
        while (inst is not MeshInstance3D && inst.GetChildCount() == 1
               && inst.GetChild(0) is Node3D onlyChild)
        {
            inst.RemoveChild(onlyChild);
            inst.Free();
            ClearOwnership(onlyChild);
            inst = onlyChild;
        }
        inst.Name = name;
        inst.Position = position;
        inst.RotationDegrees = new Vector3(0f, yawDegrees, 0f);
        parent.AddChild(inst);
        ApplySharedLibMaterial(inst, asset);
    }

    private static void ApplySharedLibMaterial(Node root, string asset)
    {
        ApplySharedLibMaterialRec(root, asset, true);
    }

    private static void ApplySharedLibMaterialRec(Node node, string asset, bool isRoot)
    {
        if (node is MeshInstance3D mesh)
        {
            mesh.MaterialOverride = null;
            if (mesh.Mesh != null)
            {
                // P2-7：共享材质缓存键按「资产 + 网格件名」区分（根 mesh 用资产名）——
                // lib_window 等多 mesh 件（glass + lib_window_frame）各拿各的克隆，
                // 不再因同名键互相覆盖（旧行为：glass 与 frame 撞键共用同一材质）。
                string tag = isRoot ? asset : mesh.Name.ToString();
                for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
                {
                    if (mesh.Mesh.SurfaceGetMaterial(i) is StandardMaterial3D std)
                    {
                        string srcName = std.ResourceName;
                        StandardMaterial3D shared = GeometryKit.SharedClone($"LibAsset_{asset}_{tag}_{i}", std);
                        // P2-7：外壳 6 件 + 开门态 lib_door 以 --no-tex 重导 → lib_kit 面运行期挂共享 LibAtlas
                        //（旧资产 lib_window/家具仍带内嵌贴图，AlbedoTexture 非空，不走此分支）。
                        if (srcName.StartsWith("lib_kit") && shared.AlbedoTexture == null)
                        {
                            StandardMaterial3D atlas = LibAtlas();
                            shared.AlbedoColor = Colors.White;
                            shared.AlbedoTexture = atlas.AlbedoTexture;
                            shared.OrmTexture = atlas.OrmTexture;
                            shared.NormalTexture = atlas.NormalTexture;
                        }
                        mesh.Mesh.SurfaceSetMaterial(i, shared);
                    }
                }
            }
        }
        foreach (Node child in node.GetChildren())
            ApplySharedLibMaterialRec(child, asset, false);
    }

    /// <summary>P2-7：图书馆 kit 共享图集材质（lib_trim/orm/normal 一套 2048²，SolidCache 身份）。</summary>
    private static StandardMaterial3D LibAtlas()
    {
        return GeometryKit.AtlasAsset("LibAtlas",
            LibTexDir + "lib_trim.png",
            LibTexDir + "lib_orm.png",
            LibTexDir + "lib_normal.png");
    }

    private static void LibCollider(Node3D parent, string name, Vector3 size, Vector3 center)
    {
        parent.AddChild(GeometryKit.StaticBox(name, size, center));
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
    /// <summary>S16：围墙标准段长度（Blender `site_wall_seg` 的模块长）。</summary>
    private const float WallSegLen = 3f;
    private const string SiteAssetDir = "res://assets/art/models/site/";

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

        // S16：墙身/勒脚/压顶/3m 分缝全在 `site_wall_seg.glb`（Blender）里，
        // 代码只留同名碰撞盒（AUD-620 仍按 9 段计）与按 run 铺模块。
        // `wall` 形参保留但不再用来建几何——材质由 props atlas 统一。
        _ = wall;
        parent.AddChild(GeometryKit.StaticBox(
            "WallCollider_" + side + "_" + middle.ToString("F0"), size, position));

        Vector2 a = horizontal ? new Vector2(from, fixedCoord) : new Vector2(fixedCoord, from);
        Vector2 b = horizontal ? new Vector2(to, fixedCoord) : new Vector2(fixedCoord, to);
        int segs = Mathf.Max(1, Mathf.RoundToInt(length / WallSegLen));
        SiteTiles.Strip(parent, "Wall_" + side + "_" + middle.ToString("F0"), "site_wall_seg",
            a, b, 0f, WallSegLen, WallThickness * 0.5f, SiteTiles.Props(), WallHeight + 0.9f);
        BuiltCount += segs + 1;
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

        // S16：残墙（阶梯断口 + 露砖 + 两块碎石 + 散砖）在 `site_wall_breach.glb`；
        // 碰撞仍是 LowWallCollider（1.1×0.9×0.5，E2 翻墙路径依赖，尺寸不动）。
        var breachShell = InstantiateSiteAsset(SiteAssetDir, "site_wall_breach", breach,
            "BreachShell_" + side, Vector3.Zero, horizontal ? 0f : 90f);
        if (breachShell != null)
            ApplySharedKitMaterial(breachShell, "breach");
        breach.AddChild(GeometryKit.StaticBox("LowWallCollider_" + side,
            horizontal ? new Vector3(1.1f, 0.9f, 0.5f) : new Vector3(0.5f, 0.9f, 1.1f),
            new Vector3(0, 0.45f, 0)));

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

        BuiltCount += 8;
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

    /// <summary>围墙正门：P22 的 `gate_campus.glb` 是唯一视觉（含刻字/折叠门）。
    /// S42 起删除 10 处程序化盒体 fallback；`SchoolSign` 仅保留为 AUD-620d 的
    /// 不可见文本标记（GLB 内已有实体刻字），不再承担可见校名。
    /// P2-1（2026-12-30 校园重排）：整组随东门迁至 CampusLayout.EastGate* 派生新址
    /// （门楼中心 (48.04, 36.89)、朝南门外 +z；旧南墙 z=51 / x=0 落位作废）。
    /// 围墙本体仍属 P3-6，本阶段不动墙段/墙碰撞。</summary>
    private void BuildSchoolGate(Node3D parent)
    {
        float gateZ = CampusLayout.EastGateLineZ;

        var sign = new Label3D
        {
            Name = "SchoolSign",
            Text = GameConstants.SchoolName,
            Position = new Vector3(CampusLayout.EastGateCenterX, 3.9f, gateZ - 0.45f),
            FontSize = 96,
            PixelSize = 0.016f, // ≈1.5m 字高（源仓 Sign fontSize:4）
            Modulate = new Color(0.95f, 0.85f, 0.55f),
            Billboard = BaseMaterial3D.BillboardModeEnum.Disabled,
            Visible = false, // 审计标记；可见校名由 gate_campus.glb 的刻字承担
        };
        sign.RotationDegrees = new Vector3(0, 180, 0); // 面朝门外 +z（考生进门视角，Unity 同向）
        parent.AddChild(sign);
        BuiltCount += 1;

        // P22 样板件：Blender 建模的花岗岩校门（刻字 + 折叠铁门）替换原程序化盒体。
        BuildGateModel(parent);
        BuildGateApron(parent);
        BuildGateLamps(parent);
    }

    /// <summary>
    /// P24 校门门灯：柱帽顶一对球形/方形灯具 + 灯下点光（名含 Lamp，
    /// 由 DayNightLighting 收集管理昼夜开关，不额外写一套时间逻辑）。
    /// 移动端灯预算：本处只加 2 盏，且夜间才亮。
    /// P2-1：改落在东门门楼两根石柱柱顶（开口中心 ±4.4，门线 z）。
    /// </summary>
    private void BuildGateLamps(Node3D parent)
    {
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0
                ? CampusLayout.EastGateCenterX - CampusLayout.EastGateLampOffsetX
                : CampusLayout.EastGateCenterX + CampusLayout.EastGateLampOffsetX;
            var holder = new Node3D { Name = i == 0 ? "GateLamp_L" : "GateLamp_R" };
            holder.Position = new Vector3(x, CampusLayout.EastGateLampY, CampusLayout.EastGateLineZ);
            parent.AddChild(holder);

            // S13：灯头两件盒体（Glow/Cap）换 gate_lamp.glb（灯座/发光面/灯帽/顶珠）；
            // surface 1 是自建 glow 材质，改挂共享 Glow shader（同一实例给左右两侧复用）。
            var lamp = InstantiateSiteAsset(GateAssetDir, "gate_lamp", holder, "GateLampKit",
                Vector3.Zero);
            if (lamp != null)
            {
                ApplySharedKitMaterial(lamp, "gate_lamp");
                MeshInstance3D? lampMesh = FindSiteMesh(lamp, "gate_lamp");
                if (lampMesh?.Mesh != null && lampMesh.Mesh.GetSurfaceCount() > 1)
                    lampMesh.Mesh.SurfaceSetMaterial(1,
                        GeometryKit.Glow("LampGlow", new Color("ffedbf"), 2.2f));
            }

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
        _ = asphalt; // 地坪视觉已交 gate_apron.glb；材质名保留给旧的引用口径
        // S13：28×0.10×18 的单块盒子换 gate_apron.glb（地坪 + 2 条盲道 + 3 道排水沟盖 +
        // 四周缘石）。glb 板体 0.14 厚（顶面在 pivot 上方 0.04），落位 y=-0.14 让板顶正好
        // 与校内地面 0 齐平；与既有 Vis_GateApronRoad（顶面 0.04）拉开 4cm 免 z-fighting。
        // P2-1：落位随东门（CampusLayout.EastGateApron*：地坪/路续接中心 z=门线+9；
        // 外侧地面中心 z=门线+98；不高于 Ground_Collider 顶面 0.00）。
        var apronKit = InstantiateSiteAsset(GateAssetDir, "gate_apron", parent, "GateApronKit",
            new Vector3(CampusLayout.EastGateApronCenterX, CampusLayout.EastGateApronY,
                CampusLayout.EastGateApronCenterZ));
        if (apronKit != null)
            ApplySharedKitMaterial(apronKit, "gate_apron");

        // 门前主路续接（与校内主路同宽 7m，一直铺到 z=69）
        var road = GeometryKit.Textured("GateApronRoad", SurfaceTextures.Asphalt,
            new Vector3(3.5f, 9, 1), new Color(0.94f, 0.94f, 0.94f));

        // 更远的校外地面：否则地坪尽头（z=69）会露出世界的"空洞"，
        // 在门洞里表现为一道横贯的深色带。用一块大面把视野垫到 200m 外，
        // 让轮廓落到地平线附近，颜色与校外泥土同族。
        var dirt = GeometryKit.Textured("GateOuterDirt", SurfaceTextures.Dirt,
            new Vector3(60, 60, 1));
        // B4e：两件改 paving_real_s67.glb（挂 PerimeterWalls parent，坐标/共享材质不变）。
        var gatePavingKit = InstantiateKitAsset(SiteAssetDir, parent, "paving_real_s67",
            "PavingRealKitGate");
        if (gatePavingKit == null)
        {
            GD.PushError("B4e paving_real_s67 glb 未导入：校门地坪缺失");
        }
        else
        {
            AdoptKitMesh(gatePavingKit, "Vis_GateApronRoad", parent, road,
                new Vector3(CampusLayout.EastGateApronCenterX, CampusLayout.EastGateApronRoadY,
                    CampusLayout.EastGateApronCenterZ));
            AdoptKitMesh(gatePavingKit, "Vis_GateOuterGround", parent, dirt,
                new Vector3(CampusLayout.EastGateApronCenterX, CampusLayout.EastGateOuterGroundY,
                    CampusLayout.EastGateOuterGroundCenterZ));
            ReleaseKitRoot(gatePavingKit);
        }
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
        // P2-1：随东门落东门中心/门线（CampusLayout.EastGateModel*，原 z=51 / x=0 作废）。
        // 门楼石材净开口 x±3.74（7.48 m）包住冻结开口 x[45.42,50.66]（5.24 m），石柱在开口外。
        inst.Position = new Vector3(CampusLayout.EastGateModelX, 0f, CampusLayout.EastGateModelZ);
        // 刻字面朝校内（+z 是南、门外无地面；玩家在校内活动，刻字要能被看到）
        inst.RotationDegrees = new Vector3(0f, 180f, 0f);
        parent.AddChild(inst);

        // P23：石材/铁件改用 Blender 侧烘好的贴图（三平面投影），
        // 程序化 shader 仅作贴图缺失时的备用。
        Material stoneMat = GeometryKit.GateTextured("P22_Stone",
            "res://assets/art/gate/granite_albedo.png",
            "res://assets/art/gate/granite_rough.png",
            "res://assets/art/gate/granite_normal.png", 1.15f, 0f, 0.95f,
            new Color(0.98f, 0.955f, 0.91f));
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

        // S42：程序化校门盒体已删；SchoolSign 在创建时即 Visible=false（AUD-620d 标记），
        // 这里不再需要隐藏列表。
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
    // P2-3（2026-12-31 校园重排）：上面 2026-11-17 批的旧坐标（二号楼 (−14,−74)、三号楼 (−40,−74)、
    // 一号楼走廊 x −25..−3 / z −60±1.2 等）已作废——三栋外壳/碰撞在 P2-2 落新薄壳，走廊体积 ×6 与
    // 室内门卫 ×6 在本阶段迁入 CampusLayout 派生净空（见 BuildTeachingExpansion 函数体内注释）。
    // ──────────────────────────────────────────────

    private void BuildTeachingExpansion(Node3D campus)
    {
        // ── 二号楼（高三）／三号楼（高二）：B2a（2026-12-23）整栋真模外壳 + 门廊柱身 ──
        // teach_tb23_real_s58.glb（8 mesh）：TeachingBuilding2/3（厚墙+真门窗洞+门厅隔墙+屋面女儿墙
        // +勒脚/腰线/壁柱/分格缝）+ Pillar_2/3_-1..1（6 根柱身，柱础/柱帽仍由 teach_porch_trim 提供）。
        var teachKit = InstantiateKitAsset(TeachAssetDir, campus, "teach_tb23_real_s58", "TeachTB23Kit");
        Mesh? tb2Shell = FindKitMesh(teachKit, "TeachingBuilding2");
        Mesh? tb3Shell = FindKitMesh(teachKit, "TeachingBuilding3");
        if (tb2Shell == null || tb3Shell == null)
            GD.PushError("B2 teach_tb23_real_s58.glb 缺 TeachingBuilding2/3 shell mesh（外壳将无视觉）");
        // P2-2：二/三号楼按冻结表落位（鸿文楼 24.43×4.31 @(-4.37,2.51)；腾文楼 23.99×4.23 @(-30.30,2.51)）；
        // 新包 teach_tb23_real_s58 另含 16 件门廊饰件（ColBase/ColCap/PorchRoof/NamePlaque）。
        BuildTeachingShell(campus, "TeachingBuilding2", "鸿文楼", "高三",
            CampusLayout.HongWen, 2, tb2Shell, teachKit);
        BuildTeachingShell(campus, "TeachingBuilding3", "腾文楼", "高二",
            CampusLayout.TengWen, 3, tb3Shell, teachKit);
        // B2a：二/三号楼 56 樘窗（复用 teach_window_module/_open/surround/backdrop 五档 MultiMesh）
        BuildTeachingExpansionWindows(campus);
        ReleaseKitRoot(teachKit);

        // ── 走廊语义体积 ×6（判据 AUD-501 载体：宽 2.4；P2-3 迁入三栋新薄壳内，中心/尺寸全部由 CampusLayout 派生）──
        // · 汇文楼 1F/2F：薄壳内「门厅外廓中轴走廊」脊线 rect = x[20.48,22.88] × z[0.85,2.68]（宽 2.4 × 深 1.83），
        //   1F 贴地 y 0..2.85，2F 叠在 2F 楼面 3.10 之上 y 3.10..5.95；不压 1F 门厅净空（z≥2.88）与教室两侧座区。
        // · 鸿文/腾文：沿各自 1F 净空长轴居中、宽 2.4、两端各缩 0.2（23.16×2.4 / 22.74×2.4），F1 0..2.85 / F2 3.10..5.95。
        float corH = CampusLayout.TeachInteriorCeilingBottomY;                       // 2.85
        float corF1Y = corH * 0.5f;                                                  // 1.425
        float corF2Y = CampusLayout.TeachInteriorCeilingTopY + corH * 0.5f;          // 4.525
        CampusRect spine = CampusLayout.TeachHuiWenSpineRect;
        CampusRect hongCor = CampusLayout.TeachCorridorRect(CampusLayout.HongWen);
        CampusRect tengCor = CampusLayout.TeachCorridorRect(CampusLayout.TengWen);
        BuildCorridorVolume(campus, "TB1Corridor_F1", new Vector3(spine.CenterX, corF1Y, spine.CenterZ),
            new Vector3(spine.Width, corH, spine.Depth), 0);
        BuildCorridorVolume(campus, "TB1Corridor_F2", new Vector3(spine.CenterX, corF2Y, spine.CenterZ),
            new Vector3(spine.Width, corH, spine.Depth), 1);
        BuildCorridorVolume(campus, "TB2Corridor_F1", new Vector3(hongCor.CenterX, corF1Y, hongCor.CenterZ),
            new Vector3(hongCor.Width, corH, hongCor.Depth), 0);
        BuildCorridorVolume(campus, "TB2Corridor_F2", new Vector3(hongCor.CenterX, corF2Y, hongCor.CenterZ),
            new Vector3(hongCor.Width, corH, hongCor.Depth), 1);
        BuildCorridorVolume(campus, "TB3Corridor_F1", new Vector3(tengCor.CenterX, corF1Y, tengCor.CenterZ),
            new Vector3(tengCor.Width, corH, tengCor.Depth), 0);
        BuildCorridorVolume(campus, "TB3Corridor_F2", new Vector3(tengCor.CenterX, corF2Y, tengCor.CenterZ),
            new Vector3(tengCor.Width, corH, tengCor.Depth), 1);

        // ── 室内门卫 6 名（每楼 2 层各 1；P2-3：waypoint 落各自新走廊体积 XZ 内，AUD-501 逐点判内）──
        // groundY = 楼面 + 0.85（胶囊半高；与 StudentNPC groundY=0.85 同口径），floorY = 楼面（1F 0 / 2F 3.10）。
        float g1 = CampusLayout.TeachGuardGroundOffset;                                                   // 0.85
        float g2 = CampusLayout.TeachInteriorCeilingTopY + CampusLayout.TeachGuardGroundOffset;           // 3.95
        float f2 = CampusLayout.TeachInteriorCeilingTopY;                                                  // 3.10
        // 汇文楼：两条沿脊线中轴（x 中心 ±0.75 = 20.93 / 22.43，z 1.765）
        BuildIndoorGuard(campus, "Guard_TB1_F1",
            new[] { new Vector3(spine.CenterX - 0.75f, g1, spine.CenterZ), new Vector3(spine.CenterX + 0.75f, g1, spine.CenterZ) }, g1, 0f);
        BuildIndoorGuard(campus, "Guard_TB1_F2",
            new[] { new Vector3(spine.CenterX - 0.75f, g2, spine.CenterZ), new Vector3(spine.CenterX + 0.75f, g2, spine.CenterZ) }, g2, f2);
        // 鸿文/腾文：沿走廊长轴中心 ±3.0（-7.37/-1.37 与 -33.30/-27.30）
        BuildIndoorGuard(campus, "Guard_TB2_F1",
            new[] { new Vector3(hongCor.CenterX - 3f, g1, hongCor.CenterZ), new Vector3(hongCor.CenterX + 3f, g1, hongCor.CenterZ) }, g1, 0f);
        BuildIndoorGuard(campus, "Guard_TB2_F2",
            new[] { new Vector3(hongCor.CenterX - 3f, g2, hongCor.CenterZ), new Vector3(hongCor.CenterX + 3f, g2, hongCor.CenterZ) }, g2, f2);
        BuildIndoorGuard(campus, "Guard_TB3_F1",
            new[] { new Vector3(tengCor.CenterX - 3f, g1, tengCor.CenterZ), new Vector3(tengCor.CenterX + 3f, g1, tengCor.CenterZ) }, g1, 0f);
        BuildIndoorGuard(campus, "Guard_TB3_F2",
            new[] { new Vector3(tengCor.CenterX - 3f, g2, tengCor.CenterZ), new Vector3(tengCor.CenterX + 3f, g2, tengCor.CenterZ) }, g2, f2);
    }

    private void BuildTeachingShell(Node3D campus, string name, string displayName,
        string gradeName, CampusBuilding b, int index,
        Mesh? shellMesh = null, Node3D? kit = null)
    {
        // P2-2：外壳视觉走真模 teach_tb23_real_s58（visualShellMesh 分支）；碰撞由
        // BuildingWithDoor 的 tris 按冻结全尺寸（24.43×4.31 / 23.99×4.23，高 16.2）生成；
        // 视觉壳内缩在冻结 AABB 内（不再留旧 12m 进深，也不再生成代码壳）。
        // P2-3：hallDepth: 0 停建 3.2m 全宽门厅隔墙（与汇文楼同口径：薄壳 1F 净深 3.0m，隔墙会把室内堵成
        // 2.9m 门厅 + 1m 死角；2F 走廊语义体积与门卫按 CampusLayout 净空派生）。
        Vector3 size = new(b.Width, CampusLayout.TeachShellHeight, b.Depth);
        Vector3 basePos = new(b.CenterX, 0f, b.CenterZ);
        CampusRect body = CampusLayout.TeachingBodyBounds(b);
        BuildingWithDoor(campus, name, size, basePos,
            shellMesh != null ? TeachAtlas() : GeometryKit.Solid("BuildingTeach" + index, new Color(0.67f, 0.7f, 0.66f)),
            hallDepth: 0f, visualShellMesh: shellMesh);
        if (shellMesh != null)
            BuiltCount++;

        // 门廊三柱（源仓 V22 配方逐值：柱顶 4.2、础 0..0.34、帽坐 4.04..4.22）；
        // 柱心比薄壳视觉正面外 0.15m，柱础（±0.36）最前缘仍收在冻结 AABB 内。
        var wallMat = GeometryKit.Textured("TBWall" + index, SurfaceTextures.Cement,
            new Vector3(4, 4, 1), new Color(0.72f, 0.68f, 0.6f));
        var roofMat2 = GeometryKit.Solid("TBRoof2", new Color(0.34f, 0.17f, 0.12f));
        var roofMat3 = GeometryKit.Solid("TBRoof3", new Color(0.34f, 0.17f, 0.12f));
        float porchZ = CampusLayout.TeachPorchColumnZ(b);
        for (int p = -1; p <= 1; p++)
        {
            float px = basePos.X + p * (size.X / 4f);
            AdoptKitMesh(kit, "Pillar_" + index + "_" + p, campus, wallMat,
                new Vector3(px, 2.1f, porchZ));
        }
        // 门廊石作（柱础/柱帽）+ 屋顶 + 楼名匾背板：P2-2 起随 teach_tb23_real_s58 新包
        // 收回 16 件同名子 mesh（不再实例化 site/teach_porch_trim.glb），index==2 时一次性
        // 摘到 Vis_TeachPorchTrim（两栋共用组，子件名不变）。
        if (index == 2)
        {
            var porchTrim = new Node3D { Name = "Vis_TeachPorchTrim" };
            campus.AddChild(porchTrim);
            for (int building = 2; building <= 3; building++)
            {
                CampusBuilding bb = building == 2 ? CampusLayout.HongWen : CampusLayout.TengWen;
                CampusRect bBody = CampusLayout.TeachingBodyBounds(bb);
                Material roofMaterial = building == 2 ? roofMat2 : roofMat3;
                float colZ = CampusLayout.TeachPorchColumnZ(bb);
                for (int p = -1; p <= 1; p++)
                {
                    float px = bb.CenterX + p * (bb.Width / 4f);
                    // 柱础/柱帽接 teach 共享图集（与旧 S53 口径一致）。
                    AdoptKitMesh(kit, $"ColBase_{building}_{p}", porchTrim, TeachAtlas(),
                        new Vector3(px, 0f, colZ));
                    AdoptKitMesh(kit, $"ColCap_{building}_{p}", porchTrim, TeachAtlas(),
                        new Vector3(px, 4.04f, colZ));
                }
                AdoptKitMesh(kit, $"PorchRoof_{building}", porchTrim, roofMaterial,
                    new Vector3(bb.CenterX, 4.22f, CampusLayout.TeachPorchRoofCenterZ(bb)));
                // 楼名匾木框接 house 共享图集（共享 HouseAtlas 实例）。
                AdoptKitMesh(kit, $"NamePlaque_TB{building}", porchTrim, HouseAtlas(),
                    new Vector3(bb.CenterX, 3.15f, bBody.MaxZ + 0.02f));
            }
        }

        // 楼名匾 + 年级牌（源仓 Sign → Label3D，先例 LibrarySign）
        var sign = new Label3D
        {
            Name = "TeachingSign_" + index,
            Text = displayName + " · " + gradeName,
            Position = new Vector3(basePos.X, 5.35f, body.MaxZ + 0.40f),
            FontSize = 96,
            PixelSize = 0.008f, // ≈0.77m 字高
            Modulate = new Color(0.9f, 0.92f, 0.96f),
            Billboard = BaseMaterial3D.BillboardModeEnum.Disabled,
        };
        campus.AddChild(sign);
    }

    /// <summary>
    /// B2a（2026-12-23）：教学楼二/三真模窗阵（共 56 樘：TB2 南 8 + 山墙 16；TB3 南 16 + 山墙 16）。
    /// 与 build_teach_tb23_s58.py 的洞口表逐值对账（1.9×1.6 真洞，窗心 y=1.7/4.7/7.7/10.7：
    /// 南 x=TB2 {-17.35,-10.65} / TB3 {-45.45,-42.95,-37.05,-34.55}；山墙 z={-76.2,-71.8}）。
    /// 复用主楼窗模块五档 MultiMesh（框/关玻璃/内倒玻璃/暗背板/窗套，共享 TeachAtlas 与玻璃/背板材质），
    /// 每樘 1 实例，不逐窗建 MeshInstance；套 TeachWindowAnchor / TeachWindowOpenAnchor。
    /// </summary>
    private void BuildTeachingExpansionWindows(Node3D campus)
    {
        var group = new Node3D { Name = "Vis_TBWin" };
        campus.AddChild(group);

        var frameXs = new List<Transform3D>();
        var closedGlassXs = new List<Transform3D>();
        var openGlassXs = new List<Transform3D>();
        var backdropXs = new List<Transform3D>();
        int seq = 0;

        // target = 洞口下沿中心（墙厚中面），与主楼同一口径；P2-2：山墙窗随 4.23/4.31m 薄壳
        // 等比收窄到 1.2m（局部 X scale=1.2/1.9），竖向仍 1.6m；56 樘/开合比逐项不变。
        void AddWindow(Vector3 target, float yawDeg, float scaleX = 1f)
        {
            Basis rot = Basis.FromEuler(new Vector3(0f, Mathf.DegToRad(yawDeg), 0f));
            Basis basis = Mathf.Abs(scaleX - 1f) < 1e-4f
                ? rot
                : new Basis(rot.X * scaleX, rot.Y, rot.Z);
            bool open = seq % 9 == 4;             // 6 樘内倒抽样
            Vector3 anchor = open ? TeachWindowOpenAnchor : TeachWindowAnchor;
            var xf = new Transform3D(basis, target - basis * anchor);
            frameXs.Add(xf);
            (open ? openGlassXs : closedGlassXs).Add(xf);
            backdropXs.Add(xf);
            seq++;
        }

        void AddBuildingShellWindows(CampusBuilding b)
        {
            CampusRect body = CampusLayout.TeachingBodyBounds(b);
            float[] offs = CampusLayout.TeachSouthWindowOffsets(b);
            float[] rows = CampusLayout.TeachWindowRowsY(b);
            foreach (float off in offs)
            {
                foreach (float y in rows)
                    AddWindow(new Vector3(b.CenterX + off, y - 0.8f, body.MaxZ - 0.15f), 0f);
            }
            float[] sideZ = CampusLayout.TeachingSideWindowZCenters(b);
            foreach (float z in sideZ)
            {
                foreach (float y in rows)
                {
                    AddWindow(new Vector3(body.MaxX - 0.15f, y - 0.8f, z), 90f,
                        CampusLayout.TeachTbSideWindowScaleX);
                    AddWindow(new Vector3(body.MinX + 0.15f, y - 0.8f, z), -90f,
                        CampusLayout.TeachTbSideWindowScaleX);
                }
            }
        }

        AddBuildingShellWindows(CampusLayout.HongWen);   // 南 2×4 + 山墙 2 列×4 层×2 = 24
        AddBuildingShellWindows(CampusLayout.TengWen);   // 南 4×4 + 山墙 2 列×4 层×2 = 32

        Mesh? frameMesh = LoadTeachSubMesh("teach_window_module", "_frame");
        Mesh? closedGlassMesh = LoadTeachSubMesh("teach_window_module", "glass");
        Mesh? openGlassMesh = LoadTeachSubMesh("teach_window_module_open", "glass_open");
        Mesh? backdropMesh = LoadTeachSubMesh("teach_window_backdrop", "teach_window_backdrop");
        Mesh? surroundMesh = LoadTeachSubMesh("teach_window_surround", "teach_window_surround");
        StandardMaterial3D frameMat = TeachAtlas();
        StandardMaterial3D backdropMat = TeachWindowBackdropMaterial();
        StandardMaterial3D glassMat = TeachWindowGlassMaterial();
        if (frameMesh != null)
            group.AddChild(BuildTeachWindowBatch("Vis_TBWinFrameBatch", frameMesh, frameMat, frameXs));
        if (closedGlassMesh != null)
            group.AddChild(BuildTeachWindowBatch("Vis_TBWinGlassBatch", closedGlassMesh, glassMat,
                closedGlassXs, castShadow: false));
        if (openGlassMesh != null)
            group.AddChild(BuildTeachWindowBatch("Vis_TBWinOpenGlassBatch", openGlassMesh, glassMat,
                openGlassXs, castShadow: false));
        if (backdropMesh != null)
            group.AddChild(BuildTeachWindowBatch("Vis_TBWinBackdropBatch", backdropMesh, backdropMat,
                backdropXs, castShadow: false));
        if (surroundMesh != null)
            group.AddChild(BuildTeachWindowBatch("Vis_TBWinSurroundBatch", surroundMesh, frameMat, frameXs));
        GD.Print($"B2_TBWIN batches frame={frameXs.Count} glassClosed={closedGlassXs.Count} " +
                 $"glassOpen={openGlassXs.Count} backdrop={backdropXs.Count}");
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

    /// <summary>室内门卫（B3a，2026-12-23 真模化）：SecurityGuardNPC root + npc_lod_v1 真模人体
    /// （NpcGuardVisual：藏青保安制服/头部/大檐帽/手持夜光警棍，全部共享材质/共享 GLB 资源）；
    /// Setup indoorGuard:true，Path 单点环巡；碰撞壳带（同命名 NPC）r0.18/h1.7 不动。
    /// <paramref name="floorY"/> 只用于把真模脚底对齐楼层地坪（0 / 3.0），
    /// SecurityGuardNPC 自身的 path / groundY 不入此参数、保持原值不动。</summary>
    private void BuildIndoorGuard(Node3D campus, string name, Vector3[] path, float groundY, float floorY)
    {
        var group = new Node3D { Name = "IndoorGuards" };
        campus.AddChild(group);
        var root = new NPC.SecurityGuardNPC { Name = name };
        root.Position = path[0];
        // 注意：root 必须等视觉件建好、Setup 之后再入树——_SecurityGuardNPC._Ready
        // 会 CollectVisualParts 后 SetVisualsVisible(false)（默认不在岗）。若在
        // AddChild 之后再挂网格，_Ready 时收集为空，白天非在岗门卫会整根露在走廊里
        // （且碰撞壳一直可用）。S10b 三轮复看修正这个构建顺序。

        // B3a：删 CapsuleMesh 身体 / SphereMesh 头 / CylinderMesh 帽 / BoxMesh 夜光棒四件套，
        // 换 npc_lod_v1 真模 + 共享 ShaderMaterial 保安制服 + Blender 配件小件（绑定 Head/Right_Hand 骨）。
        // root 尚未入树，骨骼/挂点/材质全部在挂 root 前建好，_Ready 能收集全部门卫网格与 AnimationPlayer。
        Node3D? model = NPC.NpcGuardVisual.CreateModel();
        if (model != null)
        {
            // 与具名 NPC 同口径：npc_lod_v1 面朝 +Z，yaw 270° 后对齐 Godot 根前向 -Z；
            // 脚底对齐 floorY（真模 1.70m，与旧胶囊 -0.85..+0.85 包络一致；TB2/3 的 groundY=0.1
            // 是历史值，只用于 root/碰撞/巡逻，视觉按楼层地坪站立）。
            model.RotationDegrees = new Vector3(0f, 270f, 0f);
            model.Position = new Vector3(0f, floorY - path[0].Y, 0f);
            root.AddChild(model);
        }

        var colliderBody = new StaticBody3D { Name = "BodyCollider" };
        colliderBody.AddChild(new CollisionShape3D
        {
            Shape = new CapsuleShape3D { Radius = 0.18f, Height = 1.7f },
        });
        root.AddChild(colliderBody);

        root.Setup(path, groundY, indoorGuard: true);
        group.AddChild(root);   // 入树在最后：_Ready 此刻才能收集到全部视觉件并隐藏非在岗者
        BuiltCount += 6;
    }

    /// <summary>围墙柱（源仓 BuildWallPillars 逐值：10m 间距、柱身 0.7×3.0×0.7
    /// （墙 2.6+露头 0.4）、压顶石 0.9×0.12 与墙压顶条同材质；柱身带碰撞（源仓默认），
    /// 柱帽无碰撞）。南/北墙沿 x=-76..74、西/东墙沿 z=-125..41（Unity 相对边距 10/9.9）。</summary>
    private void BuildWallPillars(Node3D parent)
    {
        // S16：柱础/柱身/柱帽/灯座全在 `site_wall_pillar.glb`（高 3.0，含 -0.2 埋深）。
        // 四面各一段 MultiMesh（柱是方柱，世界 yaw 对形体无影响）；计数仍按 16/16/17/17。
        var mat = SiteTiles.Props();
        var south = new List<Transform3D>();
        var north = new List<Transform3D>();
        var west = new List<Transform3D>();
        var east = new List<Transform3D>();

        for (float x = -76f; x <= 74.1f; x += 10f)
        {
            south.Add(new Transform3D(Basis.Identity, new Vector3(x, 0f, 51f)));
            north.Add(new Transform3D(Basis.Identity, new Vector3(x, 0f, -135f)));
        }
        for (float z = -125f; z <= 41.1f; z += 10f)
        {
            west.Add(new Transform3D(Basis.Identity, new Vector3(-60f, 0f, z)));
            east.Add(new Transform3D(Basis.Identity, new Vector3(60f, 0f, z)));
        }

        SiteTiles.Row(parent, "Pillar_S_Field", "site_wall_pillar", south, mat,
            new Aabb(new Vector3(-76.6f, -0.3f, 50.6f), new Vector3(151.2f, 3.4f, 0.8f)));
        SiteTiles.Row(parent, "Pillar_N_Field", "site_wall_pillar", north, mat,
            new Aabb(new Vector3(-76.6f, -0.3f, -135.4f), new Vector3(151.2f, 3.4f, 0.8f)));
        SiteTiles.Row(parent, "Pillar_W_Field", "site_wall_pillar", west, mat,
            new Aabb(new Vector3(-60.4f, -0.3f, -125.6f), new Vector3(0.8f, 3.4f, 168.2f)));
        SiteTiles.Row(parent, "Pillar_E_Field", "site_wall_pillar", east, mat,
            new Aabb(new Vector3(59.6f, -0.3f, -125.6f), new Vector3(0.8f, 3.4f, 168.2f)));
        BuiltCount += south.Count + north.Count + west.Count + east.Count;
    }

    // B4e（2026-12-24）：视觉盒已迁 paving_real_s67.glb；helper 只保留同名 StaticBox
    // 碰撞（ParkingPad_Collider）与 BuiltCount += 2 口径。
    private void Slab(Node3D parent, string name, Vector3 size, Vector3 pos)
    {
        parent.AddChild(GeometryKit.StaticBox(name + "_Collider", size, pos));
        BuiltCount += 2;
    }

    // B4d（2026-12-24）：视觉盒已迁 south_gate_real_s66.glb；helper 只保留同名 StaticBox
    // 碰撞（SouthGate_PostL_Collider / SouthGate_NamePylon_Collider）与 BuiltCount += 2 口径。
    private void Pillar(Node3D parent, string name, Vector3 size, Vector3 pos)
    {
        parent.AddChild(GeometryKit.StaticBox(name + "_Collider", size, pos));
        BuiltCount += 2;
    }

    /// <summary>
    /// P2-1：site_south_gate_stone.glb 的四件柱帽/柱基把旧南门世界坐标烘进顶点
    /// （PostL 柱件 −8,1.5 / 名碑件 6.2,0，相对旧门原点）。新东门 PostL 与名碑间距不同，
    /// 单次平移对不齐两处 → 按件把节点 Position 设为「新锚点 − 旧烘焙坐标」（只平移 X/Z，
    /// 顶点高度/网格/材质/节点名不动）。
    /// </summary>
    private static void RelocateGateStonePiece(Node3D root, string meshName,
        float newX, float newZ, float bakedX, float bakedZ)
    {
        if (FindSiteMesh(root, meshName) is not MeshInstance3D piece)
        {
            GD.PushWarning($"P2-1 site_south_gate_stone 缺件 {meshName}");
            return;
        }
        piece.Position = new Vector3(newX - bakedX, 0f, newZ - bakedZ);
    }

    /// <summary>
    /// P3-1：东门门线内侧路面标线（方法名沿用 BuildRoadMarkings；旧南门 x≈0/z≈0 标线作废）：
    /// 斑马线 6 道（site_road_mark，x 向缩 0.667→实宽 0.300m，节距 0.500m，以龙门路中心线
    /// 46.98 对称，中心 z=34.90）+ 停止线 1 条（site_road_line，跨 2.80m，斑马线南侧 1.45m，
    /// 中心 z=36.35）。只贴路面顶（y=0.066，路面顶 0.06+6mm），共享白漆 Vis_RoadPaint、
    /// 零碰撞；命名 Vis_ 前缀，BuiltCount 不计装饰件。
    /// </summary>
    private void BuildRoadMarkings(Node3D parent)
    {
        var group = new Node3D { Name = "Vis_RoadMarkings" };
        parent.AddChild(group);

        // S17：标线几何走 Blender glb（6mm 厚板，抬离路面防 z-fighting），共享白漆
        // Vis_RoadPaint（GeometryKit.Glossy）——AUD-717 的共享材质判据不变。
        StandardMaterial3D paint = GeometryKit.Glossy("Vis_RoadPaint",
            new Color(0.86f, 0.85f, 0.80f), 0.84f, 0.18f);

        float[] xs = CampusLayout.EastGateCrosswalkCenterXs();
        for (int i = 0; i < xs.Length; i++)
        {
            if (InstantiateSiteMesh("site_road_mark", group,
                    $"Vis_Crosswalk_{i:00}",
                    new Vector3(xs[i], CampusLayout.RoadMarkTopY, CampusLayout.EastGateCrosswalkCenterZ))
                is MeshInstance3D bar)
            {
                bar.Scale = new Vector3(CampusLayout.EastGateCrosswalkBarScaleX, 1f, 1f);
                bar.MaterialOverride = paint;
            }
        }

        if (InstantiateSiteMesh("site_road_line", group, "Vis_StopLine",
                new Vector3(CampusLayout.LongMenRoad.CenterLine, CampusLayout.RoadMarkTopY,
                    CampusLayout.EastGateStopLineCenterZ)) is MeshInstance3D stop)
        {
            stop.Scale = new Vector3(CampusLayout.EastGateStopLineSpanX, 1f,
                CampusLayout.EastGateStopLineScaleZ);
            stop.MaterialOverride = paint;
        }
    }

    /// <summary>
    /// P3-1：路面天气化（方法名沿用 BuildRoadWeathering）：新路网沥青修补块 4 处 + 井盖 4 只。
    /// 只压在新路网路面顶（修补块 y=0.064 / 井盖 y=0.060），不加碰撞、不改路宽/走向/贴图；
    /// 命名走 Vis_ 前缀，BuiltCount 不计装饰件。
    /// </summary>
    private void BuildRoadWeathering(Node3D parent)
    {
        var group = new Node3D { Name = "Vis_RoadWeathering" };
        parent.AddChild(group);

        // 积水：实拍发现无 SSR 时低粗糙圆盘会反射成一块亮蓝/黑洞（P9-B2 记录），
        // 本批仍不做水面，只保留修补块/井盖这类硬边可信件。
        float lmX = CampusLayout.LongMenRoad.CenterLine;     // 46.98
        float ltZ = CampusLayout.LanTianRoad.CenterLine;     // −4.46
        (float X, float Z, float W, float D, float Rot)[] patches =
        {
            (lmX - 0.35f, 14.60f, 2.0f, 1.3f, 6f),
            (lmX + 0.30f, 27.40f, 1.8f, 1.2f, -9f),
            (-8.00f, ltZ - 0.05f, 2.2f, 1.25f, 4f),
            (22.00f, ltZ + 0.15f, 1.9f, 1.2f, -7f),
        };
        // 2026-12-19 修补块材质口径沿用：与主路同源 CC0 Asphalt009 贴图、亮度 0.84、
        // UV 反算回 site kit civic 图集 asphalt 区（0.83 心）；共享 SharedClone。
        const float patchUvPerTile = 0.216f;
        var patchSrc = new StandardMaterial3D
        {
            AlbedoTexture = Cc0SurfaceTextures.Get(Cc0SurfaceTextures.Asphalt009),
            AlbedoColor = new Color(0.84f, 0.84f, 0.86f),
            Roughness = 0.94f,
            Uv1Scale = new Vector3(1f / patchUvPerTile, 1f / patchUvPerTile, 1f),
            Uv1Offset = new Vector3(-0.83f / patchUvPerTile, -0.83f / patchUvPerTile, 0f),
        };
        Material patchMat = GeometryKit.SharedClone("Vis_RoadPatchAsphalt", patchSrc);
        for (int i = 0; i < patches.Length; i++)
        {
            var (x, z, w, d, rot) = patches[i];
            MeshInstance3D? patch = InstantiateSiteMesh("site_road_patch", group,
                $"Vis_RoadPatch_{i:00}", new Vector3(x, CampusLayout.RoadVisualTopY + 0.004f, z), rot);
            if (patch != null)
            {
                patch.Scale = new Vector3(w / 2.0f, 1f, d / 1.2f);
                patch.MaterialOverride = patchMat;
            }
        }

        (float X, float Z)[] manholes =
        {
            (lmX - 0.35f, 21.80f), (lmX + 0.30f, 32.20f),
            (4.00f, ltZ + 0.20f), (-18.50f, ltZ - 0.15f),
        };
        for (int i = 0; i < manholes.Length; i++)
        {
            var (x, z) = manholes[i];
            MeshInstance3D? cover = InstantiateSiteMesh("site_manhole", group,
                $"Vis_Manhole_{i:00}", new Vector3(x, CampusLayout.RoadVisualTopY, z));
            if (cover != null)
                ApplySharedKitMaterial(cover, "manhole");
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

        // P2-2：主楼按汇文楼冻结薄壳派生（视觉主体 23.74×3.53；南立面 44 樘 + 东西山墙各 20 樘 = 84 樘）。
        // 层高沿用 5 层 y={2.4,5.5,8.6,11.7,14.8}；1F 中柱让给 1.2×2.4 大门。
        // 山墙进深从 12m 压到 3.53m：窗沿墙宽由 1.9m 等比收窄到 0.72m（竖向 1.6m 不变），4 列×5 层不变。
        float[] teachFloors = CampusLayout.TeachMainWindowRowsY;
        float[] teachSouthOff = CampusLayout.TeachMainSouthWindowOffsets;
        CampusRect huiBody = CampusLayout.TeachingBodyBounds(CampusLayout.HuiWen);
        float huiCenterX = CampusLayout.HuiWen.CenterX;
        float teachFrontZ = huiBody.MaxZ - 0.15f;
        float teachPaneZ = huiBody.MaxZ - 0.20f;
        var teachLit = new List<(float X, float Y)>();
        var teachFrameXs = new List<Transform3D>();
        var teachClosedGlassXs = new List<Transform3D>();
        var teachOpenGlassXs = new List<Transform3D>();
        var teachBackdropXs = new List<Transform3D>();
        int teachWinSeq = 0;

        // target = 洞口下沿中心（墙厚中面）；模块局部原点在洞口下沿中心，锚点 G0 由建模端给出。
        // scaleX 只缩窗模块局部 X（窄窗），竖向与深度不变。
        void TeachWindowModule(Vector3 target, float yawDeg, float scaleX = 1f, bool includeBackdrop = true)
        {
            Basis rot = Basis.FromEuler(new Vector3(0f, Mathf.DegToRad(yawDeg), 0f));
            Basis basis = Mathf.Abs(scaleX - 1f) < 1e-4f
                ? rot
                : new Basis(rot.X * scaleX, rot.Y, rot.Z);
            bool open = teachWinSeq % 11 == 0;      // 8 樘抽样内倒（seq 0/11/…/77）
            Vector3 anchor = open ? TeachWindowOpenAnchor : TeachWindowAnchor;
            var xf = new Transform3D(basis, target - basis * anchor);
            teachFrameXs.Add(xf);
            (open ? teachOpenGlassXs : teachClosedGlassXs).Add(xf);
            if (includeBackdrop)
                teachBackdropXs.Add(xf);
            teachWinSeq++;
        }

        for (int col = 0; col < teachSouthOff.Length; col++)
        {
            float off = teachSouthOff[col];
            for (int row = 0; row < teachFloors.Length; row++)
            {
                float x = huiCenterX + off, y = teachFloors[row];
                if (Mathf.Abs(off) < 0.01f && row == 0)
                    continue;                        // 门洞格不装窗
                // P2-3：教室两跨真窗洞（CampusLayout.TeachClassroomWindowOffsets = −10.6/−8.0 → x 11.08/13.68）
                // 不加暗背板——背板给其余假窗模拟「深色玻璃」，装在真洞上从室内看就是一整块黑；旧 −8.0/−5.4 两格作废。
                bool classroom = row == 0
                    && (Mathf.Abs(off - CampusLayout.TeachClassroomWindowOffsets[0]) < 0.01f
                        || Mathf.Abs(off - CampusLayout.TeachClassroomWindowOffsets[1]) < 0.01f);
                TeachWindowModule(new Vector3(x, y - 0.8f, teachFrontZ), 0f,
                    includeBackdrop: !classroom);
                if (Core.WindowLightRules.IsCellLit(TeachGlowSalt, row, col))
                    teachLit.Add((x, y));
            }
        }
        // 东西山墙：东墙厚中面 x=body.MaxX-0.15 朝外 +X（yaw 90），西山墙 x=body.MinX+0.15 朝外 -X（yaw -90）。
        float[] teachSideZ = CampusLayout.TeachingSideWindowZCenters(CampusLayout.HuiWen);
        foreach (float z in teachSideZ)
        {
            foreach (float y in teachFloors)
            {
                TeachWindowModule(new Vector3(huiBody.MaxX - 0.15f, y - 0.8f, z), 90f,
                    scaleX: CampusLayout.TeachMainSideWindowScaleX);
                TeachWindowModule(new Vector3(huiBody.MinX + 0.15f, y - 0.8f, z), -90f,
                    scaleX: CampusLayout.TeachMainSideWindowScaleX);
            }
        }

        // 框 84 樘合批（内倒变体只动玻璃，框与关闭档同几何，故共用一档）；
        // 玻璃分关闭 76 / 内倒 8 两档（半透材质单独覆盖）。
        Mesh? teachFrameMesh = LoadTeachSubMesh("teach_window_module", "_frame");
        Mesh? teachClosedGlassMesh = LoadTeachSubMesh("teach_window_module", "glass");
        Mesh? teachOpenGlassMesh = LoadTeachSubMesh("teach_window_module_open", "glass_open");
        Mesh? teachBackdropMesh = LoadTeachSubMesh("teach_window_backdrop", "teach_window_backdrop");
        Mesh? teachSurroundMesh = LoadTeachSubMesh("teach_window_surround", "teach_window_surround");
        StandardMaterial3D teachFrameMat = TeachAtlas();
        StandardMaterial3D teachSurroundMat = TeachAtlas();
        StandardMaterial3D teachBackdropMat = TeachWindowBackdropMaterial();
        StandardMaterial3D teachGlassMat = TeachWindowGlassMaterial();
        if (teachFrameMesh != null)
            group.AddChild(BuildTeachWindowBatch("Vis_TeachWinFrameBatch", teachFrameMesh,
                teachFrameMat, teachFrameXs));
        if (teachClosedGlassMesh != null)
            group.AddChild(BuildTeachWindowBatch("Vis_TeachWinGlassBatch", teachClosedGlassMesh,
                teachGlassMat, teachClosedGlassXs, castShadow: false));
        if (teachOpenGlassMesh != null)
            group.AddChild(BuildTeachWindowBatch("Vis_TeachWinOpenGlassBatch", teachOpenGlassMesh,
                teachGlassMat, teachOpenGlassXs, castShadow: false));
        if (teachBackdropMesh != null)
            group.AddChild(BuildTeachWindowBatch("Vis_TeachWinBackdropBatch", teachBackdropMesh,
                teachBackdropMat, teachBackdropXs, castShadow: false));
        if (teachSurroundMesh != null)
            group.AddChild(BuildTeachWindowBatch("Vis_TeachWinSurroundBatch", teachSurroundMesh,
                teachSurroundMat, teachFrameXs));

        // ── E1 夜景亮玻璃：主楼南立面（M7BH）──────────────────────────────────
        // 把 20% 抽亮真正接进窗阵：点到的格子嵌一块与玻璃同尺寸的发光面。
        // S11：窗模块凹进墙厚正中（玻璃面 z=-54.144），亮片落在玻璃后 5 cm 处，
        // 读作「屋里开灯」而不是贴在墙面的色块；仍在框条（z=-54.10）之后。
        // 挂 TeachingScaleRoot（当前为单位阵，局部坐标即世界坐标），
        // 且 WGlowT_0 必须是该根的直接子节点（P1f 的路径断言）。
        Material litGlass = WindowGlowLitMaterial();
        int litSeq = 0;
        foreach (var (lx, ly) in teachLit)
        {
            var pane = new MeshInstance3D
            {
                Name = $"WGlowT_{litSeq}",
                Mesh = GlowPaneTeachMesh(),
                MaterialOverride = litGlass,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Position = new Vector3(lx, ly, teachPaneZ),
            };
            _teachingScaleRoot.AddChild(pane);
            AttachWindowSpill(pane);
            litSeq++;
        }

        // ── B2b（2026-12-23）：食堂真模窗模块 cant_window_real_s59 ──
        // P2-6（2027-01-01）：服务大楼新壳 22 樘真窗洞（CampusLayout.ServiceWindowsW16/W18 唯一真源）：
        //   W16×2 → 南墙西竖腿 2F（局部 x=-5.5/-2.4），入主批 Vis_WinFrameBatch / Vis_WinGlassBatch；
        //   W18×20 → 西墙 4 + 北墙 6 + 东横条 2 + 南横条 4 + 凹口东壁 4，入 _Gable 批；
        //   sill 22 樘全入 Vis_WinSillBatch。模块原点=窗心、+Z 朝外，落位在墙外皮（与旧口径一致）。
        // 保留批次节点名（P22GateShot 按 Contains(token) 隐藏；DayNightLighting 按精确名找 Vis_WinGlassBatch）。
        var cantMainXs = new List<Transform3D>();
        foreach (var w in CampusLayout.ServiceWindowsW16())
            cantMainXs.Add(new Transform3D(
                Basis.FromEuler(new Vector3(0f, Mathf.DegToRad(w.Yaw), 0f)),
                new Vector3(w.X, w.Y, w.Z)));
        var cantGableXs = new List<Transform3D>();
        foreach (var w in CampusLayout.ServiceWindowsW18())
            cantGableXs.Add(new Transform3D(
                Basis.FromEuler(new Vector3(0f, Mathf.DegToRad(w.Yaw), 0f)),
                new Vector3(w.X, w.Y, w.Z)));
        Mesh? cantFrame16 = LoadCantSubMesh("cant_window_real_s59", "CantWin_Frame_W16");
        Mesh? cantFrame18 = LoadCantSubMesh("cant_window_real_s59", "CantWin_Frame_W18");
        Mesh? cantGlass16 = LoadCantSubMesh("cant_window_real_s59", "CantWin_Glass_W16");
        Mesh? cantGlass18 = LoadCantSubMesh("cant_window_real_s59", "CantWin_Glass_W18");
        Mesh? cantSillMesh = LoadCantSubMesh("cant_window_real_s59", "CantWin_Sill");
        if (cantFrame16 != null)
            group.AddChild(BuildTeachWindowBatch("Vis_WinFrameBatch", cantFrame16, frame, cantMainXs));
        if (cantFrame18 != null)
            group.AddChild(BuildTeachWindowBatch("Vis_WinFrameBatch_Gable", cantFrame18, frame, cantGableXs));
        if (cantGlass16 != null)
            group.AddChild(BuildTeachWindowBatch("Vis_WinGlassBatch", cantGlass16, glass, cantMainXs));
        if (cantGlass18 != null)
            group.AddChild(BuildTeachWindowBatch("Vis_WinGlassBatch_Gable", cantGlass18, glass, cantGableXs));
        var cantAllXs = new List<Transform3D>(cantMainXs);
        cantAllXs.AddRange(cantGableXs);
        if (cantSillMesh != null)
            group.AddChild(BuildTeachWindowBatch("Vis_WinSillBatch", cantSillMesh, sill, cantAllXs,
                castShadow: false));

        // 宿舍楼（P2-4：新薄壳 24.65×2.52 @(39.11,-34.45)）：20 樘真模窗模块重排到 20 个真窗洞——
        // 两排 y=2.3（1F）/ 6.4（3F 层），南立面 4 跨（偏移 ±2.45/±7.20，1F 让正中 1.2×2.4 门洞）、
        // 北立面 4 跨（同偏移）、东西山墙各 1 跨（z 居中 -34.45）→ 每排 10 跨 ×2 排 = 20 樘（原 20 樘口径不变）。
        // 落位：target = 主墙面(z=±(0.20)) → 窗框深 0.265，前沿出墙面 0.045、后沿 = 内墙面；
        // 外挑全部收在冻结 AABB 内（距包络 ≥0.035m）。框/玻璃仍两档 MultiMesh（AUD-707 计 20/20）。
        var dormWinXs = new List<Transform3D>();
        void DormWindow(Vector3 center, float yaw)
        {
            Basis rot = Basis.FromEuler(new Vector3(0f, Mathf.DegToRad(yaw), 0f));
            dormWinXs.Add(new Transform3D(rot, center));
        }
        float dormCxW = CampusLayout.GuangMing.CenterX;
        float dormZFaceS = CampusLayout.DormSouthFaceZ, dormZFaceN = CampusLayout.DormNorthFaceZ;
        float dormXFaceW = CampusLayout.DormWestFaceX, dormXFaceE = CampusLayout.DormEastFaceX;
        foreach (float wy in CampusLayout.DormWindowRowY)
        {
            foreach (float off in CampusLayout.DormWindowOffsetsX)
            {
                float wx = dormCxW + off;
                DormWindow(new Vector3(wx, wy, dormZFaceS - CampusLayout.DormWindowModuleInset), 0f);
                DormWindow(new Vector3(wx, wy, dormZFaceN + CampusLayout.DormWindowModuleInset), 180f);
            }
            DormWindow(new Vector3(dormXFaceW + CampusLayout.DormWindowModuleInset, wy,
                CampusLayout.GuangMing.CenterZ), -90f);
            DormWindow(new Vector3(dormXFaceE - CampusLayout.DormWindowModuleInset, wy,
                CampusLayout.GuangMing.CenterZ), 90f);
        }

        // 宿舍 20 樘真模窗模块（框+玻璃两档 MultiMesh；玻璃不投影）。
        Mesh? dormFrameMesh = LoadSiteSubMesh("dorm_window_real", "DormWin_Frame");
        Mesh? dormGlassMesh = LoadSiteSubMesh("dorm_window_real", "DormWin_Glass");
        if (dormFrameMesh != null)
        {
            StandardMaterial3D dormFrameMat = DormAtlas();
            group.AddChild(BuildTeachWindowBatch("Vis_DormWinFrameBatch", dormFrameMesh,
                dormFrameMat, dormWinXs));
        }
        if (dormGlassMesh != null)
            group.AddChild(BuildTeachWindowBatch("Vis_DormWinGlassBatch", dormGlassMesh,
                glass, dormWinXs, castShadow: false));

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
            var pane = new MeshInstance3D
            {
                Name = $"DuskPane_{i}",
                Mesh = GlowPaneTeachMesh(),
                MaterialOverride = duskGlass,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Position = new Vector3(lx, ly, teachPaneZ),
            };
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
    ///
    /// V4b B3a：25 个既有 Spill 不改数量/名/父级/材质，只按节点序号确定性分 3 档——
    /// energy 0.35 / 0.55 / 0.80、range 1.8 / 2.4 / 3.0、色温 暖 → 中性偏冷，
    /// 让墙面光晕有明暗/冷暖/大小层次（原口径全部同款 0.55/range2.4/同色）。
    /// 序号取节点名尾部（与 DayNightLighting.WindowPieceIndex 同口径：主楼 WGlowT_n → n，
    /// 两翼 WGlowT_Wn → 14+n，宿舍 WGlowD_n → n），取不到落 0 档。
    /// </summary>
    private static void AttachWindowSpill(MeshInstance3D pane)
    {
        int tier = SpillTierFor(pane);
        float energy = tier switch { 0 => 0.35f, 1 => 0.55f, _ => 0.80f };
        float range = tier switch { 0 => 1.8f, 1 => 2.4f, _ => 3.0f };
        Color tint = tier switch
        {
            0 => new Color(1.00f, 0.70f, 0.42f),   // 暖
            1 => new Color(1.00f, 0.78f, 0.52f),   // 中性
            _ => new Color(1.00f, 0.88f, 0.68f),   // 偏冷
        };
        pane.AddChild(new OmniLight3D
        {
            Name = "Spill",
            // 灯压在玻璃面前 0.26m（局部 z 不被 TeachingScaleRoot 的 Z=1 缩放），
            // 离墙太近会把窗框/玻璃打出一颗高光核，太远则墙面只剩一团散光。
            Position = new Vector3(0f, -0.18f, 0.26f),
            LightColor = tint,
            LightEnergy = energy,
            OmniRange = range,
            OmniAttenuation = 1.4f,
            ShadowEnabled = false,
            // 高光清零：窗玻璃是发光面不是受光面，留 specular 会在十字中梃上打出一颗白点。
            LightSpecular = 0f,
        });
    }

    /// <summary>V4b B3a：Spill 档位（0/1/2）按节点名尾部序号确定性取模。</summary>
    private static int SpillTierFor(MeshInstance3D pane)
    {
        string name = pane.Name.ToString();
        int underscore = name.LastIndexOf('_');
        if (underscore < 0)
            return 0;

        string tail = name[(underscore + 1)..];
        if (tail.StartsWith('W') && int.TryParse(tail[1..], out int wing))
            return (14 + wing) % 3;
        return int.TryParse(tail, out int index) ? index % 3 : 0;
    }

    private static Material BuildWindowGlass() => GeometryKit.WindowGlass();

    /// <summary>主楼 / B2a 教学楼二/三共用：窗内腔暗背板共享材质（同名缓存，参数逐值同 S11）。</summary>
    private static StandardMaterial3D TeachWindowBackdropMaterial()
    {
        var mat = GeometryKit.Solid("TeachWindowBackdrop", new Color(0.045f, 0.052f, 0.070f));
        mat.Roughness = 0.95f;
        mat.EmissionEnabled = true;
        mat.Emission = new Color(0.020f, 0.024f, 0.034f);
        mat.EmissionEnergyMultiplier = 0.6f;
        return mat;
    }

    /// <summary>主楼 / B2a 教学楼二/三共用：窗玻璃共享材质（S18b 0.45 粗糙度摊平高光）。</summary>
    private static StandardMaterial3D TeachWindowGlassMaterial()
    {
        var mat = GeometryKit.Solid("TeachWindowGlass", new Color(0.86f, 0.93f, 0.95f, 0.12f));
        mat.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        // S18b：0.03 是近镜面，09:00 直射太阳在每樘窗上聚成 2–3px 的纯白高光点（立面「点状光斑」）。
        // 抬到 0.45 只把高光摊成一层柔光，底色/透光率不变（实测同一机位纯白像素 80 → 0）。
        mat.Roughness = 0.45f;
        mat.Metallic = 0f;
        mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        return mat;
    }

    /// <summary>S11：从 teach glb 里取出名字含 token 的子 mesh（复制一份，实例随后即弃）。</summary>
    private static Mesh? LoadTeachSubMesh(string asset, string nameToken)
    {
        var packed = GD.Load<PackedScene>(TeachAssetDir + asset + ".glb");
        if (packed == null)
        {
            GD.PushError($"S11 teach glb 未导入：{asset}");
            return null;
        }
        var inst = packed.Instantiate();
        Mesh? found = null;
        if (inst is MeshInstance3D rootMi && inst.Name.ToString().Contains(nameToken))
            found = (rootMi.Mesh as Mesh)?.Duplicate() as Mesh;
        else
        {
            foreach (Node node in inst.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (node is MeshInstance3D mi && node.Name.ToString().Contains(nameToken))
                {
                    found = (mi.Mesh as Mesh)?.Duplicate() as Mesh;
                    break;
                }
            }
        }
        inst.Free();
        if (found == null)
            GD.PushError($"S11 在 {asset}.glb 里找不到 mesh「{nameToken}」");
        return found;
    }

    /// <summary>D（2026-12-20）：从 site glb 里取出名字含 token 的子 mesh（复制一份，实例随后即弃）。</summary>
    private static Mesh? LoadSiteSubMesh(string asset, string nameToken)
        => LoadKitSubMesh(SiteAssetDir, asset, nameToken);

    /// <summary>B2b（2026-12-23）：从 cant glb 里取出名字含 token 的子 mesh（食堂真模窗模块）。</summary>
    private static Mesh? LoadCantSubMesh(string asset, string nameToken)
        => LoadKitSubMesh(CantAssetDir, asset, nameToken);

    private static Mesh? LoadKitSubMesh(string dir, string asset, string nameToken)
    {
        var packed = GD.Load<PackedScene>(dir + asset + ".glb");
        if (packed == null)
        {
            GD.PushError($"D site glb 未导入：{asset}");
            return null;
        }
        var inst = packed.Instantiate();
        Mesh? found = null;
        if (inst is MeshInstance3D rootMi && inst.Name.ToString().Contains(nameToken))
            found = (rootMi.Mesh as Mesh)?.Duplicate() as Mesh;
        else
        {
            foreach (Node node in inst.FindChildren("*", "MeshInstance3D", true, false))
            {
                if (node is MeshInstance3D mi && node.Name.ToString().Contains(nameToken))
                {
                    found = (mi.Mesh as Mesh)?.Duplicate() as Mesh;
                    break;
                }
            }
        }
        inst.Free();
        if (found == null)
            GD.PushError($"D 在 {asset}.glb 里找不到 mesh「{nameToken}」");
        return found;
    }

    /// <summary>S11：把一组 Transform3D 合成一个 MultiMesh 批（单 mesh 单材质才能合批）。</summary>
    private static MultiMeshInstance3D BuildTeachWindowBatch(string name, Mesh mesh,
        Material mat, IReadOnlyList<Transform3D> xs, bool castShadow = true)
    {
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = mesh,
            InstanceCount = xs.Count,
            CustomAabb = new Aabb(new Vector3(-60f, 0f, -135f), new Vector3(120f, 24f, 170f)),
        };
        for (int i = 0; i < xs.Count; i++)
            mm.SetInstanceTransform(i, xs[i]);
        return new MultiMeshInstance3D
        {
            Name = name,
            Multimesh = mm,
            MaterialOverride = mat,
            CastShadow = castShadow
                ? GeometryInstance3D.ShadowCastingSetting.On
                : GeometryInstance3D.ShadowCastingSetting.Off,
        };
    }

    /// <summary>
    /// P9-C3 立面设备：三栋楼东西山墙/南墙空调外机（ac_unit.glb）+ 两处真模消防栓
    /// （B2b hydrant_real_s59）。全部纯视觉、无碰撞；命名 Vis_AC_/Vis_Hydrant_，
    /// 不进入既有立面细件计数。
    /// </summary>
    private void BuildFacadeEquipment(Node3D parent)
    {
        var group = new Node3D { Name = "Vis_FacadeEquipment" };
        parent.AddChild(group);

        // S51：机身/风扇栅格/支架接 house 共享图集（机身 plaster、栅格与支架 steel；同一 HouseAtlas 实例）。
        StandardMaterial3D acAtlas = HouseAtlas();

        void Ac(string tag, Vector3 wallPoint, float yaw)
        {
            var root = new Node3D
            {
                Name = $"Vis_AC_{tag}",
                Position = wallPoint,
                RotationDegrees = new Vector3(0f, yaw, 0f),
            };
            group.AddChild(root);
            // S41：Body/Fan/Bracket 三件收进 ac_unit.glb（局部坐标与旧代码逐值一致），
            // 实例根继续承担墙面位置与 yaw；三份材质按 mesh 名换回共享实例。
            var kit = InstantiateSiteAsset(SiteAssetDir, "ac_unit", root, "AcUnitKit",
                Vector3.Zero);
            if (kit == null)
                return;
            OverrideSiteAssetMaterial(kit, "AcBody", acAtlas);
            OverrideSiteAssetMaterial(kit, "AcFan", acAtlas);
            OverrideSiteAssetMaterial(kit, "AcBracket", acAtlas);
        }

        // P2-2：主楼冻进深 4.23m 后，两山墙外侧余量不足以容纳 ac_unit 真模（支架外挑 0.31m），
        // 改挂汇文楼南立面一二层窗间空档（y≈4.0，最大外挑仍收在冻结 AABB maxZ 内），命名/总数不变。
        CampusRect huiAcBody = CampusLayout.TeachingBodyBounds(CampusLayout.HuiWen);
        float huiAcCx = CampusLayout.HuiWen.CenterX, huiAcZ = huiAcBody.MaxZ + 0.08f;
        Ac("T_E", new Vector3(huiAcCx + 9.2f, 4.0f, huiAcZ), 0f);
        Ac("T_W", new Vector3(huiAcCx - 9.2f, 4.0f, huiAcZ), 0f);
        Ac("C_E", new Vector3(25.20f, 4.00f, -44.0f), 90f);
        Ac("C_W", new Vector3(10.80f, 4.00f, -44.0f), -90f);
        // P2-4（2026-12-31）：宿舍 6 台外机（D_E/D_W + D_S1..S4）随新薄壳重排——新外壳 2.52m 进深墙皮即冻结
        // AABB 边界（无外挑余量，ac_unit 机身+支架外挑 0.312m 放不下）→ 6 台改作屋顶机组坐落在屋面板顶
        // y=12.6（定位 y = 12.6 + 支架半高 0.395 = 12.995），沿长轴排在屋面内、避开屋顶水箱（x[32.73,35.63]）
        // 与女儿墙（z 内净 -35.47..-33.43）；节点名/数量/零碰撞口径不变（AUD-711 计 10 台）。
        float dormAcRoofY = CampusLayout.DormShellHeight + 0.6f + 0.395f;   // 12.995
        float dormAcZ = CampusLayout.GuangMing.CenterZ;                      // -34.45
        Ac("D_E", new Vector3(50.60f, dormAcRoofY, dormAcZ), 0f);
        Ac("D_W", new Vector3(29.20f, dormAcRoofY, dormAcZ), 0f);
        Ac("D_S1", new Vector3(36.40f, dormAcRoofY, dormAcZ), 0f);
        Ac("D_S2", new Vector3(38.80f, dormAcRoofY, dormAcZ), 0f);
        Ac("D_S3", new Vector3(45.90f, dormAcRoofY, dormAcZ), 0f);
        Ac("D_S4", new Vector3(48.30f, dormAcRoofY, dormAcZ), 0f);

        StandardMaterial3D hydrant = GeometryKit.Solid("Vis_HydrantBody",
            new Color(0.58f, 0.11f, 0.08f));
        StandardMaterial3D hydrantCap = GeometryKit.Solid("Vis_HydrantCap",
            new Color(0.72f, 0.70f, 0.64f));
        void FireHydrant(string tag, Vector3 pos)
        {
            var root = new Node3D { Name = $"Vis_Hydrant_{tag}", Position = pos };
            group.AddChild(root);
            // B2b（2026-12-23）：真模消火栓 hydrant_real_s59（Body 红：法兰底座/6 螺栓/栓体/
            // 双侧出水口+前出水口；Cap 灰：阀帽/五角螺母/三闷盖/4 环链条）。根名 Vis_Hydrant_00/01、
            // 位置与零碰撞（AUD-712）不变。
            var kit = InstantiateSiteAsset(SiteAssetDir, "hydrant_real_s59", root, "HydrantKit", Vector3.Zero);
            if (kit == null)
                return;
            OverrideSiteAssetMaterial(kit, "Hydrant_Body", hydrant);
            OverrideSiteAssetMaterial(kit, "Hydrant_Cap", hydrantCap);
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

    // B5e（2026-12-24）：两翼夜景亮窗 WGlowT_W* 的真模原型（wing_glow_pane_s71.glb）。
    // 保名/保父级/保 WindowGlow 共享材质与 DayNightLighting、VisualMeshBatcher 前缀规则。
    private Mesh? _wingGlowPane;

    private Mesh? WingGlowPaneMesh()
    {
        if (_wingGlowPane == null)
        {
            var kit = InstantiateKitAsset(TeachAssetDir, this, "wing_glow_pane_s71",
                "WingGlowPaneKit");
            _wingGlowPane = FindKitMesh(kit, "WGlowTPane");
            ReleaseKitRoot(kit);
            if (_wingGlowPane == null)
                GD.PushError("B5e wing_glow_pane_s71.glb 缺 WGlowTPane（不回退代码几何）");
        }
        return _wingGlowPane;
    }

    // B6（2026-12-24）：立面遗留亮窗真模原型（facade_residual_s72.glb）。
    // 主楼/黄昏亮窗共用 GlowPaneTeach（1.74×1.44×0.012），宿舍亮窗用 GlowPaneDorm
    // （1.42×1.26×0.012）；保名/保父级/保共享发光材质与 DayNightLighting、
    // VisualMeshBatcher 前缀规则。缺失时只告警，不回退代码几何。
    private Mesh? _glowPaneTeach;
    private Mesh? _glowPaneDorm;

    private Mesh? GlowPaneTeachMesh() => _glowPaneTeach ??= LoadResidualPane("GlowPaneTeach");

    private Mesh? GlowPaneDormMesh() => _glowPaneDorm ??= LoadResidualPane("GlowPaneDorm");

    private Mesh? LoadResidualPane(string meshName)
    {
        var kit = InstantiateKitAsset(TeachAssetDir, this, "facade_residual_s72",
            "FacadeResidualKit");
        Mesh? mesh = FindKitMesh(kit, meshName);
        ReleaseKitRoot(kit);
        if (mesh == null)
            GD.PushError($"B6 facade_residual_s72.glb 缺 {meshName}（不回退代码几何）");
        return mesh;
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

        // S11：四道楼层线脚（腰线）已资产化 → teach_trim_belt.glb（见 MountTeachFacadeTrimAssets）。
        //
        // M7BC/M7AY/M7BT/M7BU 的立面层次（檐口压顶 + 3cm 暗线、砖砌基座两段、雨棚前檐、
        // 中央钟塔窗间墙/顶带、屋顶细天线）在 S24 整批资产化：
        // 16 处盒体 → teach_facade_extra.glb（6 个按材质合并的 mesh，pivot=世界原点）。
        // 尺寸/中心/颜色逐值照抄原代码；材质按节点名换回既有 GeometryKit.Solid 共享实例，
        // 观感与合批口径都不变（AUD-541）。
        // 砖基座留门洞缺口：两段 x=-20.5/-7.5 各 11m，与旧代码同值。
        Node3D? facadeExtra = InstantiateTeachAsset("teach_facade_extra", group,
            "Vis_TeachFacadeExtra", Vector3.Zero);
        if (facadeExtra != null)
            ApplyTeachFacadeExtraMaterials(facadeExtra);

        // S11：六道竖向壁柱已资产化 → teach_pilaster.glb ×6（见 MountTeachFacadeTrimAssets）。

        // S11：南立面空调外机 16 台、入口雨棚/门廊/台阶、立面大钟均已资产化
        // （teach_ac_unit / teach_canopy（S09 外壳）/ teach_clock），见 MountTeachFacadeTrimAssets。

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
            new Color(0.560f, 0.590f, 0.600f), 1.4f, 3.0f, 0.30f);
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
        StandardMaterial3D linkDeck = GeometryKit.Solid("Vis_TeachLinkDeck",
            new Color(0.640f, 0.620f, 0.585f));

        // S26：两翼静态立面（墙体/线脚/窗框/窗台/空调/连桥）整件资产化。
        // P2-2：旧左右大翼（世界 x[-42,16]、z[-72,-53.87]）压回汇文楼北墙两片薄挂板，
        // 窗心/行高改由 CampusLayout.TeachWingWindowX/TeachWingWindowRowCenters 派生；
        // 资产仍零位实例化、8 mesh/5892 tris/材质名逐项不变。
        var wingCx = CampusLayout.HuiWen;
        float[] leftX = new float[CampusLayout.TeachWingWindowColOffsets.Length];
        float[] rightX = new float[CampusLayout.TeachWingWindowColOffsets.Length];
        for (int i = 0; i < leftX.Length; i++)
        {
            leftX[i] = CampusLayout.TeachWingWindowX(wingCx, 0, i);
            rightX[i] = CampusLayout.TeachWingWindowX(wingCx, 1, i);
        }
        float[] wingY = CampusLayout.TeachWingWindowRowCenters;
        Node3D? wingKit = InstantiateTeachAsset("teach_wing_facade", group,
            "Vis_TeachWingFacade", Vector3.Zero);
        if (wingKit != null)
            ApplyTeachWingMaterials(wingKit, wingWall, wingBand, wingFrame,
                wingAc, wingSeam, wingSill, wingPier, linkDeck);

        // B2b（2026-12-23）：69 片玻璃（两翼 56 + 山墙侧 12 + 连桥 1）从 GeometryKit.Box 换真模合并 mesh
        // teach_wing_glass_s59（单 mesh 1 dc + 共享 WindowGlass 材质）。GLB 内逐片逐面 0..1 UV 且
        // 顶=0/底=1，与 Godot BoxMesh 面 UV 同向 → 竖向天光渐变/纹理与旧玻璃一致，无 z-fighting。
        Mesh? wingGlassMesh = LoadTeachSubMesh("teach_wing_glass_s59", "teach_wing_glass_s59");
        if (wingGlassMesh != null)
        {
            group.AddChild(new MeshInstance3D
            {
                Name = "Vis_WingGlassPanes",
                Mesh = wingGlassMesh,
                MaterialOverride = wingGlass,
            });
        }
        else
        {
            GD.PushError("B2 teach_wing_glass_s59.glb 缺合并玻璃 mesh（两翼玻璃将缺失）");
        }

        // ── E1 夜景亮玻璃：两翼（M7BH）──────────────────────────────────────────
        // 旧做法是 4 张固定覆盖片：夜间整栋教学楼只有 2 块偏移的发光矩形，20% 抽亮规则
        // 只落在覆盖片上、没落到窗阵（M7BD 记录的欠账）。这里把规则接进真实窗格：
        // 逐格问 WindowLightRules.IsCellLit(salt, row, col)，点到哪格就在那格窗里嵌一块
        // 与玻璃同尺寸的发光面（前于玻璃、框条仍在外侧压边），夜里读作「这间教室开着灯」。
        // 主楼那 14 格在 BuildFacadeWindows 里落（那边的窗是用 MultiMesh 批的）。
        Material litGlass = WindowGlowLitMaterial();
        int litSeq = 0;
        // P2-2：两翼贴附在汇文楼北墙（朝北 = -Z），亮窗片绕 X 转 -90° 让薄面竖直，
        // 落在北立面玻璃外侧（-0.085m）；7 列×4 层×2 板 的抽亮规则/总数 9 不变。
        void WingLitPane(float x, float y, float frontZ, int salt, int row, int col)
        {
            if (!Core.WindowLightRules.IsCellLit(salt, row, col))
                return;
            var pane = new MeshInstance3D
            {
                Name = $"WGlowT_W{litSeq}",
                Mesh = WingGlowPaneMesh(),
                MaterialOverride = litGlass,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Position = new Vector3(x, y, frontZ - 0.085f),
                RotationDegrees = new Vector3(-90f, 0f, 0f),
            };
            group.AddChild(pane);
            AttachWindowSpill(pane);
            litSeq++;
        }

        float wingNorthZ = CampusLayout.TeachingBodyBounds(CampusLayout.HuiWen).MinZ;
        for (int row = 0; row < wingY.Length; row++)
        {
            for (int col = 0; col < leftX.Length; col++)
            {
                WingLitPane(leftX[col], wingY[row], wingNorthZ, WingLeftGlowSalt, row, col);
                WingLitPane(rightX[col], wingY[row], wingNorthZ, WingRightGlowSalt, row, col);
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

    /// <summary>S26：两翼静态立面按 mesh 名换回共享材质（墙/框/铁件/连桥均 AUD-541 口径）。</summary>
    private static void ApplyTeachWingMaterials(Node3D root, Material wingWall, Material wingBand,
        Material wingFrame, Material wingAc, Material wingSeam,
        Material wingSill, Material wingPier, Material linkDeck)
    {
        foreach (Node child in root.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (child is not MeshInstance3D mesh)
                continue;
            Material? mat = mesh.Name.ToString() switch
            {
                "Vis_WingWall" => wingWall,
                "Vis_WingBand" => wingBand,
                "Vis_WingFrame" => wingFrame,
                "Vis_WingAc" => wingAc,
                "Vis_WingSeam" => wingSeam,
                "Vis_WingSill" => wingSill,
                "Vis_WingPier" => wingPier,
                "Vis_TeachLinkDeck" => linkDeck,
                _ => null,
            };
            if (mat != null)
                mesh.MaterialOverride = mat;
        }
    }

    /// <summary>S24：teach_facade_extra.glb 的 6 个合并 mesh 按节点名换回既有共享 Solid
    /// （颜色与拆分前逐值一致；AUD-541 认 SolidCache 身份，VisualMeshBatcher 按材质合批）。</summary>
    private static void ApplyTeachFacadeExtraMaterials(Node3D root)
    {
        foreach (Node child in root.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (child is not MeshInstance3D mesh)
                continue;
            Material? mat = mesh.Name.ToString() switch
            {
                "Vis_TeachParapet" => GeometryKit.Solid("Vis_TeachParapet",
                    new Color(0.80f, 0.78f, 0.72f)),
                "Vis_TeachParapetShadow" => GeometryKit.Solid("Vis_TeachParapetShadow",
                    new Color(0.30f, 0.29f, 0.275f)),
                "Vis_TeachBrickBase" => GeometryKit.Solid("Vis_TeachBrickBase",
                    new Color(0.405f, 0.235f, 0.185f)),
                "Vis_TeachTowerStone" => GeometryKit.Solid("Vis_TeachTowerStone",
                    new Color(0.800f, 0.785f, 0.745f)),
                "Vis_TeachConcrete" => GeometryKit.Solid("Vis_TeachConcrete",
                    new Color(0.62f, 0.60f, 0.565f)),
                "Vis_TeachAntennaIron" => GeometryKit.Solid("Vis_TeachAntennaIron",
                    new Color(0.12f, 0.115f, 0.105f)),
                _ => null,
            };
            if (mat != null)
                mesh.MaterialOverride = mat;
        }
    }

    /// <summary>
    /// S11 教学楼立面装饰资产落位：腰线 / 壁柱×6 / 立面大钟 / 空调外机×16 / 屋顶天线。
    /// 位置全部取自 build_teach.py 打印的 pivot（S11_PIVOT 行，= 资产 glb 原点的落位点）；
    /// 纯视觉、零碰撞（资产 colliders.json 均为空），不改任何既有碰撞/语义区。
    /// </summary>
    private void MountTeachFacadeTrimAssets(Node3D campus)
    {
        // P2-2：全部立面饰件以汇文楼冻结壳派生的南立面 zF 为基准（相对墙面的外挑沿用旧值，
        // 均在冻结 AABB maxZ=4.63 内：腰线 +0.15 / 壁柱 +0.27 / 大钟 +0.336 / 空调 +0.408）。
        CampusRect body = CampusLayout.TeachingBodyBounds(CampusLayout.HuiWen);
        float cx = CampusLayout.HuiWen.CenterX;
        float zF = body.MaxZ;

        // 腰线/檐口线脚（四道通长 band，断面含滴水槽）
        InstantiateTeachAsset("teach_trim_belt", campus, "Teach1F_TrimBelt",
            new Vector3(cx, 3.64f, zF + 0.08f));

        // 壁柱 ×6（三段式：柱础/柱身/柱头）。S11b：六道全部落在窗间缝正中（原 -23.6/-9.8/-4.4
        // 偏位会切到窗框），资产总宽收到 0.30 内；外侧两道改墙面同色（原深灰褐在近景读成
        // 通高深色大柱），中央四道保持浅石，钟塔明度对比不变。
        StandardMaterial3D pilasterWall = GeometryKit.Solid("Vis_TeachPilaster",
            new Color(0.56f, 0.59f, 0.60f));
        StandardMaterial3D towerStone = GeometryKit.Solid("Vis_TeachTowerStone",
            new Color(0.800f, 0.785f, 0.745f));
        float[] pilasterOffsets = CampusLayout.TeachMainPilasterOffsets;
        for (int i = 0; i < pilasterOffsets.Length; i++)
        {
            bool outer = i == 0 || i == pilasterOffsets.Length - 1;
            string name = outer ? $"Vis_TeachPilaster_{i:00}" : $"Vis_TeachTowerPilaster_{i:00}";
            Node3D? inst = InstantiateTeachAsset("teach_pilaster", campus, name,
                new Vector3(cx + pilasterOffsets[i], 0.15f, zF + 0.12f));
            if (inst != null)
                OverrideTeachAssetMaterial(inst, outer ? pilasterWall : towerStone);
        }

        // 立面大钟（背坂/底板/边框/钟面 + 指针子 collection，指针节点名保持可动）
        Node3D? clock = InstantiateTeachAsset("teach_clock", campus, "Teach1F_Clock",
            new Vector3(cx, 11.80f, zF + 0.1475f));
        if (clock != null)
        {
            foreach (Node child in clock.FindChildren("*", "MeshInstance3D", true, false))
                if (child is MeshInstance3D cm)
                    cm.Layers = 32;
            // 钟面换浅色（旧口径 Unshaded 白表盘），边框/背板保持混凝土色
            StandardMaterial3D dialMat = GeometryKit.Solid("Vis_ClockDial",
                new Color(0.90f, 0.89f, 0.84f));
            dialMat.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
            foreach (Node child in clock.FindChildren("*", "MeshInstance3D", true, false))
                if (child is MeshInstance3D dm && child.Name.ToString().Contains("dial"))
                    dm.MaterialOverride = dialMat;
        }

        // 空调外机 16 台（南立面二至五层窗下）：单 mesh 合批成 1 个 MultiMesh
        var acXs = new List<Transform3D>();
        foreach (float relX in CampusLayout.TeachMainAcColumnOffsets)
        {
            foreach (float y in CampusLayout.TeachMainAcRowCentersY)
                acXs.Add(new Transform3D(Basis.Identity, new Vector3(cx + relX, y - 0.66f, zF + 0.26f)));
        }
        Mesh? acMesh = LoadTeachSubMesh("teach_ac_unit", "teach_ac_unit");
        if (acMesh != null)
        {
            StandardMaterial3D acMat = GeometryKit.Solid("TeachAcUnit",
                new Color(0.62f, 0.60f, 0.565f));
            acMat.Roughness = 0.9f;
            campus.AddChild(BuildTeachWindowBatch("Vis_TeachAC", acMesh, acMat, acXs, castShadow: false));
        }

        // 屋顶天线（立杆 + 三横杆）：P2-2 重导为 1.2m 高紧凑件，挂汇文楼正面上部（顶 16.1 < 16.2）。
        InstantiateTeachAsset("teach_roof_equip", campus, "Teach1F_RoofEquip",
            new Vector3(cx + 5.28f, 14.95f, zF + 0.04f));

        BuiltCount += 10;
    }

    /// <summary>把资产子树内所有面的材质统一换成指定的 GeometryKit 共享材质。</summary>
    private static void OverrideTeachAssetMaterial(Node3D root, Material mat)
    {
        if (root is MeshInstance3D mi)
            mi.MaterialOverride = mat;
        foreach (Node child in root.GetChildren())
            if (child is Node3D child3D)
                OverrideTeachAssetMaterial(child3D, mat);
    }

    private void Building(Node3D parent, string name, Vector3 size, Vector3 basePos, Material mat,
        bool visualFromAsset = false)
    {
        Vector3 center = basePos + new Vector3(0, size.Y / 2f, 0);
        // B5d（2026-12-24）：删除 !visualFromAsset 本体盒死分支（唯一调用 Canteen 传 true），
        // 保留 visualFromAsset 形参以免动调用方签名。

        // 屋顶薄板（源仓 CampusBuilder.cs:480-482：宽+1.6、厚 0.6、板顶=楼体顶+0.6，
        // 女儿墙立在板顶边缘内侧 0.12）。此前 here 误写成 size+(0.4,0.5,0.4) 的罩顶大盒，
        // 把立面/女儿墙整段包住；按源仓尺寸改回薄板，不动楼体与立面既有尺寸。
        // B6（2026-12-24）：换 facade_residual_s72.glb 的 Canteen_RoofTrim 真模
        // （ArrayMesh，包络 size.X+1.6 × 0.6 × size.Z+1.6）。AUD-430 自 B1（宿舍屋面迁 GLB）
        // 起已改读 `Mesh.GetAabb().Size.Y ≤ 0.7`，判据无需再改；共享 RoofTrim 材质身份/
        // 位置/尺寸不变。
        Vector3 trimPos = center + new Vector3(0, size.Y / 2f + 0.3f, 0);
        StandardMaterial3D trimMat = GeometryKit.Solid("RoofTrim",
            new Color(0.54f, 0.50f, 0.45f));
        Node3D? trimKit = InstantiateKitAsset(TeachAssetDir, parent, "facade_residual_s72",
            "FacadeResidualTrimKit");
        MeshInstance3D? trim = AdoptKitMesh(trimKit, "Canteen_RoofTrim", parent, trimMat,
            trimPos);
        ReleaseKitRoot(trimKit);
        if (trim == null)
            GD.PushError("B6 facade_residual_s72.glb 缺 Canteen_RoofTrim（食堂屋面缺失）");
        // S13：visualFromAsset=true 时墙体视觉由 glb 承担，这里只留碰撞箱——
        // 与 S10 教学楼 BuildingWithDoor(visualFromAsset) 同口径。
        parent.AddChild(GeometryKit.StaticBox(name + "_Collider", size, center));
        BuiltCount += 3;
    }

    /// <summary>
    /// 带正面门洞的楼体（源仓 InteriorKit）：1.2×2.4 门洞 + 贴墙内侧 3.2m 门厅过渡，
    /// 门厅尽头是一道内隔墙（spike 无室内，隔墙让门厅成为一个真实的 3.2m 过渡空间）。
    /// 视觉与碰撞用同一组三角面：单个 MeshInstance3D + 单个 ConcavePolygonShape3D，
    /// 节点数与 BuiltCount 口径均与 Building() 相同（+3），不改变 SPIKE_PASS built=53。
    /// 双面渲染（CullMode=Disabled）让门厅内壁可见——这也是源仓内壁可见的同一观感来源。
    ///
    /// M7CG（2026-11-28，教室样板间结构前置）加两个可选参数，默认值保持三栋楼原行为：
    /// - <paramref name="hallPartitionFromX"/>：门厅隔墙只从该局部 x 建到东墙。教学楼 1F 西端
    ///   要切出真教室，3.2m 处的通长隔墙会横穿教室；给 -16.8 后隔墙只留在东侧门厅段，
    ///   教室（西端）与南侧走廊连成一体。
    /// - <paramref name="frontOpenings"/>：正面墙 1F 开真窗洞（局部 x 中心/宽/窗台高/洞高）。
    ///   只在给定区间内挖洞，其余墙段照旧整块建；洞内另由 <c>BuildClassroomPilot</c>
    ///   补窗套/内衬，玻璃与窗框仍走既有 <c>BuildFacadeWindows</c> 的立面单元（同一坐标）。
    /// </summary>
    private void BuildingWithDoor(Node3D parent, string name, Vector3 size, Vector3 basePos,
        Material mat, float hallDepth = 3.2f, float hallDoorCenterX = float.NaN,
        Vector2? hallUpperOpenX = null, float hallPartitionFromX = float.NaN,
        (float X, float Width, float Sill, float Height)[]? frontOpenings = null,
        bool visualFromAsset = false, Mesh? visualShellMesh = null)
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
        AddFrontWallSpan(tris, normals, x0, center.X - doorHalf, y0, y1, zFront - wall, zFront,
            frontOpenings);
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
        // M7CG：hallPartitionFromX 给值时隔墙只从该 x 建到东墙（教学楼 1F 西端让给教室）。
        // P2-3（2026-12-31）：hallDepth <= 0 时整段停建——汇文楼薄壳 1F 改成「0.9m 小门厅
        // （teach_partition.glb + ClassroomPilot 碰撞）→ 内门 → 整层教室」，鸿文/腾文同样按 0 传
        // 让薄壳内 1F 净空不被 3.2m 隔墙堵死；宿舍默认 3.2 的原有路径一字不动。
        float partX0 = float.IsNaN(hallPartitionFromX) ? x0 : hallPartitionFromX;
        if (hallDepth > 0f)
        {
            if (float.IsNaN(hallDoorCenterX))
            {
                AddBoxTris(tris, normals,
                    new Vector3(partX0, y0, zFront - hallDepth - wall),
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
                        new Vector3(partX0, y0, zFront - hallDepth - wall),
                        new Vector3(d0, hallDoorHeight, zFront - hallDepth));
                    AddBoxTris(tris, normals,
                        new Vector3(d1, y0, zFront - hallDepth - wall),
                        new Vector3(x1, hallDoorHeight, zFront - hallDepth));
                    AddBoxTris(tris, normals,
                        new Vector3(partX0, hallDoorHeight, zFront - hallDepth - wall),
                        new Vector3(x1, upperY, zFront - hallDepth));
                    // 2F 以上仅在 hallUpperOpenX 区间开洞，其余保留作走廊南侧边界
                    AddBoxTris(tris, normals,
                        new Vector3(partX0, upperY, zFront - hallDepth - wall),
                        new Vector3(upper.X, y1, zFront - hallDepth));
                    AddBoxTris(tris, normals,
                        new Vector3(upper.Y, upperY, zFront - hallDepth - wall),
                        new Vector3(x1, y1, zFront - hallDepth));
                }
                else
                {
                    AddBoxTris(tris, normals,
                        new Vector3(partX0, y0, zFront - hallDepth - wall),
                        new Vector3(d0, y1, zFront - hallDepth));
                    AddBoxTris(tris, normals,
                        new Vector3(d1, y0, zFront - hallDepth - wall),
                        new Vector3(x1, y1, zFront - hallDepth));
                    AddBoxTris(tris, normals,
                        new Vector3(d0, hallDoorHeight, zFront - hallDepth - wall),
                        new Vector3(d1, y1, zFront - hallDepth));
                }
            }
        }

        // 双面材质按楼体名缓存一次（不逐实例克隆；AUD-541 静态几何共享材质判据）。
        // P9-B1：ShaderMaterial 自带 cull_disabled，直接共享，不再 Duplicate。
        Material shellMat = mat is StandardMaterial3D standard
            ? GeometryKit.DoubleSided(name + "Shell", standard)
            : mat;
        // S10：visualFromAsset=true 时外壳视觉由 teach_shell_*.glb 承担，这里不再落视觉三角面
        // （红线：碰撞三角面一律不动）。仍建一个**零三角面**的 MeshInstance3D、名字不变，
        // 供按名查询（P22 追校目标、AUD-706）继续命中；屋面薄板 RoofTrim 仍由代码建，
        // 与 slab_edges 资产的屋面重合属已知重复（留待 S11 立面批一并去重）。
        // B1（2026-12-22）：GLB 真模外壳由调用方加载后经 visualShellMesh 传入（宿舍 DormitoryBuilding）。
        // 直接挂真模 Mesh（有效 AABB，AUD-731 用 GetAabb() 算湖岸净空），不再生成零三角占位网格，
        // 也不走 SurfaceTool 代码三角面；碰撞三角面仍由上面 tris 生成（红线不动）。
        // B2a（2026-12-23）：教学楼二/三改走 visualShellMesh 后，非资产 SurfaceTool 可见壳分支
        // 已无调用（最后用户迁走），删除；仅保留 visualFromAsset 的零三角占位（TeachingBuilding
        // 按名查询/AUD-706）与资产缺失告警兜底（仍产出同名空 MeshInstance，不生成代码几何）。
        if (visualShellMesh != null)
        {
            parent.AddChild(new MeshInstance3D
            {
                Name = name,
                Mesh = visualShellMesh,
                MaterialOverride = shellMat,
            });
        }
        else
        {
            if (!visualFromAsset)
                GD.PushError($"BuildingWithDoor {name}：缺少真模外壳（visualShellMesh/visualFromAsset 均未提供）");
            var empty = new SurfaceTool();
            empty.Begin(Mesh.PrimitiveType.Triangles);
            parent.AddChild(new MeshInstance3D
            {
                Name = name,
                Mesh = empty.Commit(),
                MaterialOverride = shellMat,
            });
        }

        var body = new StaticBody3D { Name = name + "_Collider" };
        body.AddChild(new CollisionShape3D
        {
            // Godot 4 C# 把 PackedVector3Array 暴露为 Vector3[]；三角面顺序即碰撞面
            Shape = new ConcavePolygonShape3D { Data = tris.ToArray() },
        });
        parent.AddChild(body);

        // 屋顶薄板（源仓 CampusBuilder.cs:480-482 同口径：宽+1.6、厚 0.6、板顶=楼体顶+0.6）
        // S11：教学楼的屋面已由 teach_slab_edges.glb 承担，代码不再重复建（去重，防 z-fighting）。
        // B1：宿舍屋面由 dorm_shell_real_s57 的 DormitoryBuilding_RoofTrim 承担（visualShellMesh 非空）。
        // B2a：教学楼二/三屋面/女儿墙并入 teach_tb23_real_s58 外壳 mesh，代码 RoofTrim 分支已无调用，
        // 删除（旧 GeometryKit.Box 站点消除）；显式调用方（Dorm/TB2/TB3）各按旧口径补计 RoofTrim 1 件。
        BuiltCount += 2;   // 外壳 MeshInstance + 碰撞，屋面交给资产（调用方另计 1 件）
}

    // ──────────────────────────────────────────────
    // S10 教学楼资产落位：S09 外壳 kit（6 件）+ S10 室内三件（隔墙/主楼梯/门厅吊顶）。
    // 口径：资产按教学楼局部坐标（真实尺寸、无 1.25×）建模，pivot 即 build_teach.py 的
    // set_pivot 值；缩放根撤销后局部坐标 = 世界坐标，直接写 Position 即「原位置」。
    // 红线：碰撞一律不动——外壳碰撞仍是代码三角面，内隔墙碰撞仍是 ClassroomPilot 的
    // _Body 静态盒；资产本身零碰撞。视觉与碰撞不齐时改资产，不改碰撞。
    // ──────────────────────────────────────────────
    private const string TeachAssetDir = "res://assets/art/models/teach/";

    /// <summary>S24：teach kit 共用图集目录（19 件 glb 已 --no-tex，贴图只在运行期挂这一套）。</summary>
    private const string TeachTexDir = "res://assets/art/textures/teach/";

    /// <summary>P0-18：三间小平房共用图集目录（clinic/broadcast/office glb 已 --no-tex，贴图只在运行期挂这一套）。</summary>
    private const string HouseTexDir = "res://assets/art/textures/house/";

    /// <summary>S51：宿舍真模共用图集目录（dorm_trim/orm/normal 一套 2048²，--no-tex，运行期挂）。</summary>
    private const string DormTexDir = "res://assets/art/textures/dorm/";

    /// <summary>S55：室外道具共用图集目录（site_props_trim/orm/normal 一套 2048²，--no-tex，运行期挂）。</summary>
    private const string SitePropsTexDir = "res://assets/art/textures/site/";

    /// <summary>采样 teach 图集的四种材质名；玻璃/背板/窗套是纯色材质，不参与覆盖。</summary>
    private static readonly string[] TeachAtlasMaterialNames =
    {
        "teach_wall", "teach_concrete", "teach_plinth", "teach_metal",
    };

    private void MountTeachShellKit(Node3D campus)
    {
        // P2-2：主楼 6 件外壳重导为薄壳（视觉主体 23.74×3.53×16.2，屋面/雨棚含突出物仍收在
        // 冻结 AABB x[9.68,33.68] z[0.39,4.63] 内），各件 pivot 由汇文楼冻结锚点派生。
        var hui = CampusLayout.HuiWen;
        CampusPoint pSouth = CampusLayout.TeachShellSouthPivot(hui);
        CampusPoint pEast = CampusLayout.TeachShellEastPivot(hui);
        CampusPoint pWest = CampusLayout.TeachShellWestPivot(hui);
        CampusPoint pNorth = CampusLayout.TeachShellNorthPivot(hui);
        CampusPoint pSlab = CampusLayout.TeachSlabEdgesPivot(hui);
        CampusPoint pCanopy = CampusLayout.TeachCanopyPivot(hui);
        InstantiateTeachAsset("teach_shell_south", campus, "Teach1F_ShellSouth",
            new Vector3(pSouth.X, 0f, pSouth.Z));
        InstantiateTeachAsset("teach_shell_east", campus, "Teach1F_ShellEast",
            new Vector3(pEast.X, 0f, pEast.Z));
        InstantiateTeachAsset("teach_shell_west", campus, "Teach1F_ShellWest",
            new Vector3(pWest.X, 0f, pWest.Z));
        InstantiateTeachAsset("teach_shell_north", campus, "Teach1F_ShellNorth",
            new Vector3(pNorth.X, 0f, pNorth.Z));
        InstantiateTeachAsset("teach_slab_edges", campus, "Teach1F_ShellSlabEdges",
            new Vector3(pSlab.X, CampusLayout.TeachSlabEdgesPivotY, pSlab.Z));
        InstantiateTeachAsset("teach_canopy", campus, "Teach1F_ShellCanopy",
            new Vector3(pCanopy.X, 0f, pCanopy.Z));
        // 汇文楼楼名牌（与 2/3 号楼 TeachingSign_2/3 同款；AUD-428 的 PlaqueText_Teach「教学楼」保留）。
        var huiSign = new Label3D
        {
            Name = "TeachingSign_1",
            Text = "汇文楼",
            Position = new Vector3(hui.CenterX, 5.35f,
                CampusLayout.TeachingBodyBounds(hui).MaxZ + 0.40f),
            FontSize = 96,
            PixelSize = 0.008f,
            Modulate = new Color(0.9f, 0.92f, 0.96f),
            Billboard = BaseMaterial3D.BillboardModeEnum.Disabled,
        };
        campus.AddChild(huiSign);
        BuiltCount += 6;
    }

    private void MountTeachInteriorAssets(Node3D campus)
    {
        // P2-3（2026-12-31）：三件旧尺寸（22.8×16.2×11.4 隔墙 / 6.18×4.47×1.5 楼梯 / 14.8×0.24×11.7 吊顶）
        // 放不进 4.23m 薄壳 —— 按薄壳重导为室内小件（art/src/teach/build_teach_interior_p23.py，--no-tex）：
        //   teach_partition    2.40×2.85×1.10 门厅隔墙（room-local，原点 = 教室锚点 (21.68,0,2.315)：
        //                      净 2.0×0.9 门厅 + 北隔墙 1.0×2.1 门洞），落教室锚点 = 薄壳南缘居中；
        //   teach_hall_ceiling 2.00×0.13×0.90 门厅吊顶（底面 y=0 → 落 2.62 贴门厅净空顶）；
        //   teach_stairs       旧 6.18m 长楼梯在 2.85m 净高/4.23m 进深的薄壳内无台阶可落（2F 无楼梯碰撞、
        //                      楼壳碰撞为空腔盒 2F 不可达）→ 不再实例化（GLB 文件留盘，P2-3 报告登记）。
        CampusPoint anchor = CampusLayout.TeachClassroomAnchor;
        InstantiateTeachAsset("teach_partition", campus, "Teach1F_Partition",
            new Vector3(anchor.X, 0f, anchor.Z));
        CampusPoint hall = CampusLayout.TeachHallCenter;
        InstantiateTeachAsset("teach_hall_ceiling", campus, "Teach1F_HallCeiling",
            new Vector3(hall.X, CampusLayout.TeachHallSoffitBottomY, hall.Z));
        BuiltCount += 2;
    }

    /// <summary>实例化一件 teach glb：剥导入壳、命名、落位、逐面换 GeometryKit 共享材质
    /// （AUD-541 静态几何共享材质判据；贴图/ORM/Normal 随 SharedClone 保留）。</summary>
    private Node3D? InstantiateTeachAsset(string asset, Node3D parent, string name, Vector3 position)
    {
        var packed = GD.Load<PackedScene>(TeachAssetDir + asset + ".glb");
        if (packed == null)
        {
            GD.PushError($"S10 teach glb 未导入：{asset}");
            return null;
        }
        var inst = packed.Instantiate<Node3D>();
        while (inst is not MeshInstance3D && inst.GetChildCount() == 1
               && inst.GetChild(0) is Node3D onlyChild)
        {
            inst.RemoveChild(onlyChild);
            inst.Free();
            ClearOwnership(onlyChild);
            inst = onlyChild;
        }
        inst.Name = name;
        inst.Position = position;
        parent.AddChild(inst);
        ApplySharedTeachMaterial(inst, asset);
        return inst;
    }

    private static void ApplySharedTeachMaterial(Node root, string asset)
    {
        if (root is MeshInstance3D mesh)
        {
            mesh.MaterialOverride = null;
            if (mesh.Mesh != null)
            {
                for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
                {
                    if (mesh.Mesh.SurfaceGetMaterial(i) is not StandardMaterial3D std)
                        continue;
                    string srcName = std.ResourceName;
                    StandardMaterial3D shared =
                        GeometryKit.SharedClone($"TeachAsset_{asset}_{i}", std);
                    // S24：glb 已 --no-tex。采样图集的四种材质在运行期挂同一套 teach 图集；
                    // 玻璃/背板/窗套（纯色）不动，SharedClone 已保留其 alpha/自发光。
                    if (System.Array.IndexOf(TeachAtlasMaterialNames, srcName) >= 0
                        && shared.AlbedoTexture == null)
                    {
                        StandardMaterial3D atlas = TeachAtlas();
                        shared.AlbedoColor = Colors.White;
                        shared.AlbedoTexture = atlas.AlbedoTexture;
                        shared.OrmTexture = atlas.OrmTexture;
                        shared.NormalTexture = atlas.NormalTexture;
                    }
                    mesh.Mesh.SurfaceSetMaterial(i, shared);
                }
            }
        }
        foreach (Node child in root.GetChildren())
            ApplySharedTeachMaterial(child, asset);
    }

    /// <summary>S24：teach kit 共享图集材质（teach_trim/orm/normal 一套 2048²，SolidCache 身份）。</summary>
    private static StandardMaterial3D TeachAtlas()
    {
        return GeometryKit.AtlasAsset("TeachAtlas",
            TeachTexDir + "teach_trim.png",
            TeachTexDir + "teach_orm.png",
            TeachTexDir + "teach_normal.png");
    }

    /// <summary>P0-18：三间小平房共享图集材质（house_trim/orm/normal 一套 2048²，SolidCache 身份）。
    /// 图集面（外墙抹灰/勒脚石面/屋面/木门窗家具/金属件）按名覆写为该共享材质；
    /// 玻璃/被褥白/纸/乙烯/热水瓶/发光/地砖仍用纯色或 Terrazzo 材质。</summary>
    private static StandardMaterial3D HouseAtlas()
    {
        return GeometryKit.AtlasAsset("HouseAtlas",
            HouseTexDir + "house_trim.png",
            HouseTexDir + "house_orm.png",
            HouseTexDir + "house_normal.png");
    }

    /// <summary>S51：宿舍真模共享图集材质（dorm_trim/orm/normal 一套 2048²，SolidCache 身份）。</summary>
    private static StandardMaterial3D DormAtlas()
    {
        return GeometryKit.AtlasAsset("DormAtlas",
            DormTexDir + "dorm_trim.png",
            DormTexDir + "dorm_orm.png",
            DormTexDir + "dorm_normal.png");
    }

    /// <summary>
    /// P2-6（2027-01-01）：食堂 kit 共享图集材质（cant_trim/orm/normal 一套，SolidCache 身份）。
    /// cant_shell/cant_counter/cant_table/cant_bench 经 build_cant_p26.py --no-tex 重导后
    /// GLB 内不再嵌贴图；运行期只有 cant_kit 面挂回本图集（cant_glass 保留 SharedClone 的透明属性）。
    /// </summary>
    private static StandardMaterial3D CantAtlas()
    {
        return GeometryKit.AtlasAsset("CantAtlas",
            CantTexDir + "cant_trim.png",
            CantTexDir + "cant_orm.png",
            CantTexDir + "cant_normal.png");
    }

    private static void ApplySharedCantMaterial(Node root, string tag)
    {
        if (root is MeshInstance3D mesh)
        {
            mesh.MaterialOverride = null;
            if (mesh.Mesh != null)
            {
                for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
                {
                    if (mesh.Mesh.SurfaceGetMaterial(i) is not StandardMaterial3D std)
                        continue;
                    string srcName = std.ResourceName;
                    StandardMaterial3D shared =
                        GeometryKit.SharedClone($"SiteAsset_{tag}_{i}", std);
                    if (srcName.StartsWith("cant_kit")
                        && shared.AlbedoTexture == null)
                    {
                        StandardMaterial3D atlas = CantAtlas();
                        shared.AlbedoColor = Colors.White;
                        shared.AlbedoTexture = atlas.AlbedoTexture;
                        shared.OrmTexture = atlas.OrmTexture;
                        shared.NormalTexture = atlas.NormalTexture;
                    }
                    mesh.Mesh.SurfaceSetMaterial(i, shared);
                }
            }
        }
        foreach (Node child in root.GetChildren())
            ApplySharedCantMaterial(child, tag);
    }

    /// <summary>S55：室外道具共享图集材质（site_props_trim/orm/normal 一套 2048²，SolidCache 身份）。</summary>
    private static StandardMaterial3D SitePropsAtlas()
    {
        return GeometryKit.AtlasAsset("SitePropsAtlas",
            SitePropsTexDir + "site_props_trim.png",
            SitePropsTexDir + "site_props_orm.png",
            SitePropsTexDir + "site_props_normal.png");
    }

    /// <summary>T1：宿舍 2F 梯踏步碰撞盒顶面比可见踏面低多少（米）。见 BuildDormInterior。</summary>
    private const float DormStepBodyDrop = 0.12f;

    /// <summary>遗留后修：3F/4F 梯薄踏板厚度（米，顶面 = 踏面，底面离下层斜面净空 ≥1.0m）。</summary>
    private const float DormTreadThickness = 0.28f;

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
        // P12-2 走廊内景：踢脚线与西端公告板，纯视觉件（无碰撞、不计入 BuiltCount）。
        // P0-2：走廊踢脚（dorm_hall_trim.glb 的 CorridorSkirt_N/S）已改走 DormAtlas，
        // 原 DormSkirting 纯色 Solid 退场。

        var interior = new Node3D { Name = "Dorm2F_Interior" };
        parent.AddChild(interior);

        // ── P2-4（2026-12-31）：光明院迁冻结新址（CampusLayout.GuangMing 24.65×2.52 @(39.11,-34.45)）──
        // P2-4R（2026-12-31，方案 A）：楼梯井/楼梯贴北内墙，井 x[30.385,33.465] z[-35.41,-34.21]；
        // 2F 四块楼板重切，除井口外拼满净空 24.05×1.92（x[27.085,51.135] z[-35.41,-33.49]）：
        //   S = 南带通长 24.05×0.72（z[-34.21,-33.49]，通长走道）；W = 西段北带 3.30×1.20（W+S=西段全进深 3.30×1.92）；
        //   N = 东翼北带 16.95×1.20（N+S=东翼全进深 16.95×1.92）；E = 梯顶平台北带 0.72×1.20（E+S=平台全进深 0.72×1.92）。
        CampusRect dormInner = CampusLayout.DormInteriorRect;
        float slabTop = CampusLayout.DormFloor2TopY, slabThick = CampusLayout.DormUpperSlabThickness;
        float slabY = slabTop - slabThick / 2f;
        float wellX0 = CampusLayout.DormStairWellMinX, wellX1 = CampusLayout.DormStairWellMaxX;
        float wellZ0 = CampusLayout.DormStairWellMinZ, wellZ1 = CampusLayout.DormStairWellMaxZ;
        float dormCz = CampusLayout.DormStairCenterZ;
        float platX1 = CampusLayout.DormStairPlatformMaxX;
        (string name, Vector3 size, Vector3 pos)[] slabs =
        {
            ("Dorm2F_Slab_S", new Vector3(dormInner.Width, slabThick, dormInner.MaxZ - wellZ1),
                new Vector3(dormInner.CenterX, slabY, (wellZ1 + dormInner.MaxZ) / 2f)),
            ("Dorm2F_Slab_W", new Vector3(wellX0 - dormInner.MinX, slabThick, wellZ1 - wellZ0),
                new Vector3((dormInner.MinX + wellX0) / 2f, slabY, dormCz)),
            ("Dorm2F_Slab_N", new Vector3(dormInner.MaxX - platX1, slabThick, wellZ1 - wellZ0),
                new Vector3((platX1 + dormInner.MaxX) / 2f, slabY, dormCz)),
            ("Dorm2F_Slab_E", new Vector3(CampusLayout.DormStairPlatformWidth, slabThick, wellZ1 - wellZ0),
                new Vector3((wellX1 + platX1) / 2f, slabY, dormCz)),
        };
        // B1（2026-12-22）：2F 四块楼板 + 11 级踏步换 Blender 真模 GLB（dorm_floor_stairs_real_s57）：
        // P2-4 已按新址重导（art/src/dorm/build_dorm_compact_p24.py --part floor）；节点名/translation 与新盒一致；
        // 真模件从 kit 根按名摘为 Dorm2F_Interior / Dorm2F_Stair 的直接子级（P1a 直接路径/前缀不变）。
        var floorKit = InstantiateDormKit(interior, "dorm_floor_stairs_real_s57", "DormFloorStairsKit");
        var slabTint = new Color(0.92f, 0.90f, 0.86f);
        foreach (var (name, size, pos) in slabs)
        {
            // 2F 楼板面：与 1F 统一到同一水磨石口径（T_Terrazzo + tint 0.92/0.90/0.86）。
            // 终版复验 #8 → B1：真模 GLB 已按世界尺度 2m 烘 UV，材质 Uv1Scale 收 1
            // （仍走 GeometryKit.Textured 共享缓存，AUD-541 应合批集合与 P1a IsTerrazzoFloor 不破）。
            var slabMat = GeometryKit.Textured(name + "_Mat", SurfaceTextures.Terrazzo,
                Vector3.One, slabTint);
            AdoptDormKitMesh(floorKit, name, interior, slabMat, pos);
            interior.AddChild(GeometryKit.StaticBox(name + "_Body", size, pos));
        }
        BuiltCount++;

        // ── P12-2 走廊内景细节（视觉件，无碰撞）
        // P2-4：2F 走廊踢脚（dorm_hall_trim.glb 的 CorridorSkirt_N/S）已随资产重导迁到新 2F 东段走廊
        // （x[34.36,50.96] 长 16.6，贴北/南内墙面 z=-35.41/-33.49）。dorm_hall_trim 内另两片
        // Dorm1F_Vestibule_N/E 属 P2-5 门厅范围：本阶段未搬（旧位 9.75/13.3, -84.1/-83.25 原样保留，交接 P2-5）。
        var corridorTrim = new Node3D { Name = "Dorm2F_CorridorTrim" };
        interior.AddChild(corridorTrim);
        // ── 1F 楼梯前室碰撞盒（P2-5 留管：与 Dorm1F_Vestibule_N/E 视觉一起原样保留旧位，P2-5 按新净深重做）
        // S30：两片视觉墙 + 2F 两条走廊踢脚合成 dorm_hall_trim.glb（4 mesh），
        // 节点名保持；两片墙的 *_Body 碰撞盒仍在下面单独建。
        var hallTrim = InstantiateDormAsset("dorm_hall_trim", interior, "DormHallTrim",
            Vector3.Zero);
        if (hallTrim != null)
        {
            // P0-2：门厅隔墙接 HouseAtlas plaster 分区，走廊踢脚接 DormAtlas darkwood 分区；
            // 各自共享实例，分区 UV 已烘进 dorm_hall_trim.glb。
            // P2-5：旧 1F 门厅隔墙视觉（旧址 9.75/13.3, -84.1/-83.25）停用隐藏；仅保留已迁新 2F 走廊的 CorridorSkirt_N/S。
            foreach (string oldVestibule in new[] { "Dorm1F_Vestibule_N", "Dorm1F_Vestibule_E" })
                if (hallTrim.GetNodeOrNull(oldVestibule) is Node3D oldNode)
                    oldNode.Visible = false;
            OverrideSiteAssetMaterial(hallTrim, "CorridorSkirt_N", DormAtlas());
            OverrideSiteAssetMaterial(hallTrim, "CorridorSkirt_S", DormAtlas());
        }
        // P2-5：旧 1F 门厅碰撞盒（Dorm1F_Vestibule_N_Body/E_Body）随旧隔墙一并退场；新 1F 南带直通楼梯，无隔墙。
        // 2F 走廊公告板（S07：hall_notice_board glb，木框+玻璃门+锁，1.5×1.0）。
        // P2-4R：原西端墙 (27.105,3.95,-34.45) 改后落在 203 房内；迁到 2F 平台东侧南内墙
        // (x=33.825,y=3.95,z=-33.51，yaw 180 面向走廊 -Z，不压门/窗/走道)。
        InstantiateHallAsset("hall_notice_board", corridorTrim, "CorridorBoard_Frame",
            new Vector3((wellX1 + platX1) / 2f, 3.95f, dormInner.MaxZ - 0.02f), 180f);

        // ── 直跑楼梯：11 级可见踏步（第 12 级由 2F 楼板边缘充当）
        // P2-4：沿长轴东西向布置在新址西段——梯脚 x=30.385（井口西缘）、每级 run0.28 → 第 11 级东缘 33.465，
        // 宽 1.2（z -34.45±0.6）、升 0.25（第 11 级顶 2.75 → 2F 板面 3.0 差 0.25 一级）。
        var stair = new Node3D { Name = "Dorm2F_Stair" };
        interior.AddChild(stair);
        float stepRun = CampusLayout.DormStairRun, stepRise = CampusLayout.DormStairRise;
        float stairX0 = wellX0, stairZ = dormCz, stairWidth = CampusLayout.DormStairWidth;
        for (int i = 1; i <= CampusLayout.DormStairStepCount; i++)
        {
            float h = stepRise * i;
            Vector3 stepPos = new Vector3(stairX0 + (i - 0.5f) * stepRun, h / 2f, stairZ);
            // B1：可见踏步换真模 GLB（Step_i 摘到 Dorm2F_Stair 直接子级；AABB=0.28×h×1.2，顶=h，
            // 共享 DormStair 纯色材质；碰撞仍是下面的 StairStepBody_i 静态盒，零改动）。
            AdoptDormKitMesh(floorKit, $"Step_{i}", stair, stairMat, stepPos);
            // T1（2026-12-16）：可见踏步是实心盒（从楼面砌到踏面）但没有碰撞，相机贴梯段后退会钻进盒里。
            // 碰撞盒顶比可见踏面低 DormStepBodyDrop：踏步顶面在踏步西缘几乎贴到斜面（差 ~0.01m），
            // 齐平会卡住走斜面的胶囊（半径 0.35 + 物理余量）；低 0.12 后胶囊净空约 10cm，相机球仍进不了踏步盒。
            // 命名不带 Step_ 前缀（SceneWiringAudit / P1a 按前缀数 11 级可见踏步）；BuiltCount 口径不变。
            float bodyH = h - DormStepBodyDrop;
            stair.AddChild(GeometryKit.StaticBox($"StairStepBody_{i}", new Vector3(stepRun, bodyH, stairWidth),
                new Vector3(stairX0 + (i - 0.5f) * stepRun, bodyH / 2f, stairZ)));
        }
        ReleaseDormKit(floorKit);

        // 斜面碰撞：踏步鼻线 (30.385,0.25)→(33.465,3.0)，向前接 0.3m 落地引坡（x 30.085）
        float rampX0 = stairX0 - CampusLayout.DormStairRampLead, rampX1 = wellX1, rampY0 = 0f, rampY1 = 3.0f;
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
        // B1（2026-12-22）：原 StairRampVis（Visible=false 的代码 Box 视觉占位）随楼梯资产化删除；
        // 斜面通行碰撞唯一真源是上面的 Dorm2F_StairRamp，踏步视觉由真模 Step_1..11 承担。

        // 双侧栏板（沿斜面，0.06 厚 × 1.0 高，立于踏步边缘）
        // 只覆盖踏步段（30.385,0.25 → 33.465,3.0）：若从斜面引坡底 (30.085,0) 起，
        // 旋转后的栏板左上角会越过梯脚伸到 x≈29.1 的 1F 通行区（旧布局正是为让开隔墙门洞才只取踏步段）。
        float railX0 = stairX0, railX1 = rampX1;
        float railY0 = stepRise, railY1 = rampY1;
        float railDx = railX1 - railX0, railDy = railY1 - railY0;
        float railLen = Mathf.Sqrt(railDx * railDx + railDy * railDy);
        float railAngle = Mathf.RadToDeg(Mathf.Atan2(railDy, railDx));
        float railSin = railDy / railLen, railCos = railDx / railLen;
        var railRot = new Vector3(0, 0, railAngle);
        for (int side = 0; side < 2; side++)
        {
            // P2-4R：栏板碰撞盒收在梯带 z[-35.41,-34.21] 内（0.06 厚，中心 = stairZ ± (梯宽/2-0.03)），
            // 南侧面正好 -34.21，不侵入南带 0.72m。
            float z = stairZ + (side == 0 ? -(stairWidth * 0.5f - 0.03f) : (stairWidth * 0.5f - 0.03f));
            var railCenter = new Vector3((railX0 + railX1) / 2f - 0.5f * railSin,
                (railY0 + railY1) / 2f + 0.5f * railCos, z);
            // S07：栏板视觉换 hall_stair_rail（一段 run 1.0267 / rise 0.9167，
            // 41.76° 坡度 bake 在资产里），每侧 3 段拼接覆盖整跑；
            // 碰撞盒 Dorm2F_Rail_{side}_Body 与斜面参数原样保留（AUD-285）。
            var railBody = GeometryKit.StaticBox($"Dorm2F_Rail_{side}_Body",
                new Vector3(railLen, 1.0f, 0.06f), railCenter);
            railBody.RotationDegrees = railRot;
            stair.AddChild(railBody);
            for (int s = 0; s < 3; s++)
            {
                Vector3 seg = new Vector3(railX0, railY0, 0f)
                    + new Vector3(railDx, railDy, 0f) * ((s + 0.5f) / 3f);
                InstantiateHallAsset("hall_stair_rail", stair,
                    $"Dorm2F_RailSeg_{side * 3 + s:00}",
                    new Vector3(seg.X, seg.Y, z), 0f);
            }
        }
        BuiltCount += 7; // 楼梯本体 1 + 扶手段 6（S07：双栏板盒 → hall_stair_rail ×6）

        // ── 203 寝室（阶段 2）：房壳 5.3×3.4、1.0×2.1 门洞、床与外部床覆层
        BuildDormRoom203(interior);
        // ── 水房与盥洗台（阶段 3）
        BuildDormWaterRoom(interior);
        // ── P0-18：3F / 4F 楼板与两跑楼梯（404 搬到 4F 的前提）
        BuildDormUpperFloors(interior);

        // ── 走廊语义区与走廊灯在 BuildSceneRegistration / BuildLightingProps（阶段 4）

        GD.Print($"DORM2F_BUILT slabs=4 steps=11 ramp=1 rails=2 " +
                 $"opening=({wellX0:0.000}..{wellX1:0.000}, {wellZ0:0.00}..{wellZ1:0.00}) " +
                 $"stairZ={dormCz:0.00} southStrip=[{CampusLayout.DormSouthStripMinZ:0.00}..{CampusLayout.DormSouthStripMaxZ:0.00}] " +
                 $"w={CampusLayout.DormSouthStripWidth:0.00} corridor=[{platX1:0.000}..{dormInner.MaxX:0.000}, {dormInner.MinZ:0.00}..{dormInner.MaxZ:0.00}] " +
                 $"room203=OLD(20.55..25.85, -88.1..-84.7)[P2-5] door=1.0x2.1 bed=(21.30,-87.02)[P2-5] " +
                 $"water=OLD[P2-5] door=1.8x2.4 basins=3 tub=(25.05,-79.6)[P2-5] " +
                 $"area=DormitoryCorridor/1[P2-5] bulbs=2[z=-34.45]");
    }

    /// <summary>
    /// 3F / 4F 楼板 + 两跑楼梯（P0-18，2026-12-15）：宿舍楼高 12m，四层；原来只建到 2F。
    /// 做法与 2F 同源：四块楼板围出同一个楼梯井（x 9.6~12.68、z -84~-82.6），
    /// 每层一跑直楼梯（11 级踏步 + 斜面碰撞 + 双侧栏板），井口两侧加护栏防止踩空。
    /// 上层暂时是空楼：只有楼板、楼梯、走廊灯与 4F 尽头那扇 404 的门。
    /// </summary>
    private void BuildDormUpperFloors(Node3D interior)
    {
        var group = new Node3D { Name = "DormUpperFloors" };
        interior.AddChild(group);

        // 3F/4F 楼板（各 4 块）与梯顶平台在 dorm_upper_floors.glb（10 mesh，world 坐标，
        // 节点名/坐标同旧代码盒：Dorm3F/4F_Slab_N 的 Position.Y=5.9/8.9 供 P1a 查落位）；
        // 碰撞 *_Body 仍由下面循环里的 StaticBox 提供。
        // P0-2：楼板/平台接 HouseAtlas stone 分区（水磨石质感，世界尺度 UV 已烘进 glb）。
        InstantiateNamedAsset(DormAssetDir, "dorm_upper_floors", group,
            "DormUpperFloorsKit", Vector3.Zero, ("*", HouseAtlas()));

        // P2-4（2026-12-31）：3F/4F 楼板按新净空 24.05×1.92 重切（dorm_upper_floors.glb 已按新址重导）：
        // P2-4R（方案 A）：楼梯井/楼梯贴北内墙（x[30.385,33.465] z[-35.41,-34.21]），3F/4F 五块板重切：
        //   W = 西段全进深 3.30×1.92；S = 井南带 3.08×0.72；StairPlatform = 平台全进深 0.72×1.92（x[33.465,34.185]）；
        //   E = 东翼北带 16.95×1.20；N = 东翼南带 16.95×0.72（E+N=东翼全进深 16.95×1.92）；南带 z[-34.21,-33.49] 通长。
        // 节点 Position.Y 仍 5.9/8.9（P1a 判据）。
        CampusRect innerU = CampusLayout.DormInteriorRect;
        float slabThick = CampusLayout.DormUpperSlabThickness;
        float ux0 = CampusLayout.DormStairWellMinX, ux1 = CampusLayout.DormStairWellMaxX;
        float uz0 = CampusLayout.DormStairWellMinZ, uz1 = CampusLayout.DormStairWellMaxZ;
        float platX1 = CampusLayout.DormStairPlatformMaxX;
        float ucz = CampusLayout.DormStairCenterZ;               // 梯/井 z 心 -34.81（北带）
        float ufullCz = innerU.CenterZ;                           // 净空 z 心 -34.45（走廊中轴/平台）
        float usouthCz = CampusLayout.DormSouthStripCenterZ;      // 南带 z 心 -33.85
        foreach (float top in new[] { CampusLayout.DormFloor3TopY, CampusLayout.DormFloor4TopY })
        {
            // 楼板顶面 y=6/9，对应 3F/4F（2F 的顶面是 3.0，别再重名）
            int floor = Mathf.RoundToInt(top / CampusLayout.DormFloorHeight) + 1;
            float slabY = top - slabThick / 2f;
            (string name, Vector3 size, Vector3 pos)[] slabs =
            {
                ($"Dorm{floor}F_Slab_W", new Vector3(ux0 - innerU.MinX, slabThick, innerU.Depth),
                    new Vector3((innerU.MinX + ux0) / 2f, slabY, ufullCz)),
                ($"Dorm{floor}F_Slab_S", new Vector3(ux1 - ux0, slabThick, innerU.MaxZ - uz1),
                    new Vector3((ux0 + ux1) / 2f, slabY, usouthCz)),
                ($"Dorm{floor}F_Slab_E", new Vector3(innerU.MaxX - platX1, slabThick, uz1 - uz0),
                    new Vector3((platX1 + innerU.MaxX) / 2f, slabY, ucz)),
                ($"Dorm{floor}F_Slab_N", new Vector3(innerU.MaxX - platX1, slabThick, innerU.MaxZ - uz1),
                    new Vector3((platX1 + innerU.MaxX) / 2f, slabY, usouthCz)),
            };
            foreach (var (name, size, pos) in slabs)
            {
                group.AddChild(GeometryKit.StaticBox(name + "_Body", size, pos));
            }

            // 梯顶平台（P0-18 真机复验；P2-4R）：全进深 0.72×1.92（x[33.465,34.185] z[-35.41,-33.49]），
            // 与南带/东翼/梯顶连续，面与楼板齐平。
            group.AddChild(GeometryKit.StaticBox($"Dorm{floor}F_StairPlatform_Body",
                new Vector3(CampusLayout.DormStairPlatformWidth, slabThick, innerU.Depth),
                new Vector3((ux1 + platX1) / 2f, slabY, ufullCz)));

            // 井口南北护栏（东西向 3.08m，高 0.9）：P2-4R 护栏收在井口内缘，南条南面正好 z=-34.21，不侵入南带。
            float wellRailN = uz0 + 0.04f;    // -35.37
            float wellRailS = uz1 - 0.04f;    // -34.25
            foreach (float z in new[] { wellRailN, wellRailS })
            {
                group.AddChild(GeometryKit.StaticBox($"Dorm{floor}F_WellRail_{z:0.00}",
                    new Vector3(CampusLayout.DormStairWellWidth, 0.9f, 0.08f),
                    new Vector3((ux0 + ux1) / 2f, top + 0.45f, z)));
            }

            // 走廊灯：上层没人住，昏光。吸顶灯泡 ×2（口径镜像 2F 的 宿舍楼_F2_Bulb_*：y = top+2.66，
            // 颜色 (1, 0.9, 0.7)、不投影阴影；节点名不含 Lamp/教学楼 → 不进昼夜收集组，常亮）。
            // P2-4R：沿新 2F/3F/4F 东翼走廊长轴布点（中心 42.66 ± 0.31×16.95 = 37.405 / 47.915，z=-34.45 东翼中轴；
            // 4F y=11.66 贴屋面板底 11.7）。
            float bulbOff = CampusLayout.DormCorridorBulbOffset;
            for (int b = 0; b < 2; b++)
            {
                var bulb = new Node3D { Name = $"Dorm{floor}F_CorridorBulb_{b:00}" };
                bulb.Position = new Vector3(
                    CampusLayout.DormCorridorCenterX + (b == 0 ? -bulbOff : bulbOff),
                    CampusLayout.DormCorridorBulbY((int)Mathf.Round(top)), ufullCz);
                bulb.AddChild(new OmniLight3D
                {
                    Name = "Light",
                    LightColor = new Color(1f, 0.9f, 0.7f),
                    LightEnergy = 0.6f,
                    OmniRange = 6.2f,
                    ShadowEnabled = false,
                });
                AddBulbGlobe(bulb);
                group.AddChild(bulb);
                BuiltCount++;
            }

            BuildDormFlight(group, top - 3f, $"Dorm{floor}F_Stair");

            if (floor == 4)
                BuildDorm4FCorridorDetails(group, top);
        }

        BuiltCount += 20;
    }

    /// <summary>
    /// 4F 走廊细节（T7 #1 遗留补齐，2026-12-16；P2-4 迁新址 2026-12-31）：纯视觉 Label3D + GLB，无碰撞。
    /// 楼梯口「4F」楼层牌、南墙木框「宿舍楼作息时间」告示牌、消火栓箱、走廊杂物（纸箱堆/脸盆/水桶+拖把）。
    /// 新坐标：4F 东段走廊 x∈[34.185,51.135]、z∈[-35.41,-33.49]（净 24.05×1.92），南内墙面 z=-33.49；
    /// 三块 Label3D 按旧走廊比例的同一算法结果 x=35.08（牌）/41.35（告示）/37.08（消火栓），面向走廊（yaw 180）。
    /// </summary>
    private void BuildDorm4FCorridorDetails(Node3D parent, float top)
    {
        var details = new Node3D { Name = "Dorm4F_CorridorDetails" };
        parent.AddChild(details);

        var ink = new Color(0.16f, 0.15f, 0.14f);
        float southWallZ = CampusLayout.DormInteriorRect.MaxZ;   // -33.49

        // ① 楼梯口楼层牌「4F」：贴南内墙，面向走廊（-Z）
        details.AddChild(new Label3D
        {
            Name = "Dorm4F_FloorSign",
            Text = "4F",
            Position = new Vector3(35.08f, top + 1.9f, southWallZ - 0.02f),
            RotationDegrees = new Vector3(0, 180, 0),
            FontSize = 56,
            PixelSize = 0.004f,
            Modulate = new Color(0.72f, 0.68f, 0.58f),
        });

        // ② 南墙木框告示牌：「宿舍楼作息时间」（2006 县中宿舍楼楼道里必有的一块板）
        const float nbX = 41.35f;
        float nbY = top + 1.55f;
        details.AddChild(new Label3D
        {
            Name = "Dorm4F_Notice_Text",
            Text = "宿舍楼作息时间\n6:00 开楼门\n22:00 熄灯",
            Position = new Vector3(nbX, nbY, southWallZ - 0.064f),
            RotationDegrees = new Vector3(0, 180, 0),
            FontSize = 26,
            PixelSize = 0.0022f,
            Modulate = ink,
        });

        // ③ 消火栓箱：楼梯口南墙（红箱 + 白字）
        const float fbX = 37.08f;
        details.AddChild(new Label3D
        {
            Name = "Dorm4F_FireBox_Label",
            Text = "消火栓",
            Position = new Vector3(fbX, top + 1.12f, southWallZ - 0.175f),
            RotationDegrees = new Vector3(0, 180, 0),
            FontSize = 28,
            PixelSize = 0.0022f,
            Modulate = new Color(0.86f, 0.84f, 0.78f),
        });

        // 告示牌框/纸、消火栓箱、纸箱堆×3（含胶带）、脸盆、水桶、拖把杆/头视觉在
        // dorm_4f_corridor_details.glb（11 mesh，P2-4 按新走廊重导、world 坐标已烘在新址；纯视觉无碰撞）。
        // P0-2：按件接图集共享实例（分区 UV 已烘进 glb，不再用纯色 Solid）——
        // 木框/纸/胶带/水桶/拖把/拖把头 → DormAtlas；纸箱/脸盆 → HouseAtlas；
        // 消火栓箱红 → SitePropsAtlas red 分区（先列 Tape 再列 Carton_* 通配，先匹配者生效）。
        InstantiateNamedAsset(DormAssetDir, "dorm_4f_corridor_details", details,
            "Dorm4FCorridorDetailsKit", Vector3.Zero,
            ("Dorm4F_Carton_1_Tape", DormAtlas()),
            ("Dorm4F_Carton_*", HouseAtlas()),
            ("Dorm4F_Basin", HouseAtlas()),
            ("Dorm4F_FireBox", SitePropsAtlas()),
            ("*", DormAtlas()));

        BuiltCount += 14;
    }

    /// <summary>一跑直楼梯：11 级踏步 + 斜面碰撞 + 双侧栏板（与 2F 同一坡度 X 轴向东；P2-4 迁新址）。</summary>
    private void BuildDormFlight(Node3D parent, float baseY, string prefix)
    {
        float stepRun = CampusLayout.DormStairRun, stepRise = CampusLayout.DormStairRise;
        float stairX0 = CampusLayout.DormStairWellMinX, stairZ = CampusLayout.DormStairCenterZ,
            stairWidth = CampusLayout.DormStairWidth;

        var flight = new Node3D { Name = prefix };
        parent.AddChild(flight);
        // 11 级薄踏板（DormTreadThickness 厚，顶面=踏面）+ 双侧栏板视觉在
        // dorm_stair_flight.glb（P2-4 重导：局部 y 相对层底，x/z 已烘新楼梯位）：实例根放到 baseY，
        // 子节点改名回 {prefix}_Step_i / {prefix}_Rail_s（碰撞/相机扫掠体仍由下面代码建）。
        // P0-2：踏步走 HouseAtlas stone 分区、栏板/扶手走 HouseAtlas steel 分区（同一共享实例，
        // 分区 UV 已烘进 glb：Step_* / Rail_*）。
        Node3D? flightKit = InstantiateNamedAsset(DormAssetDir, "dorm_stair_flight",
            flight, prefix + "Visual", new Vector3(0f, baseY, 0f), ("*", HouseAtlas()));
        if (flightKit != null)
            PrefixMeshChildren(flightKit, prefix);
        for (int i = 1; i <= CampusLayout.DormStairStepCount; i++)
        {
            float h = stepRise * i;
            float treadTop = baseY + h;
            // 遗留（2026-12-16 后修）：3F/4F 梯与下层梯同向叠放（同一 x 区间、同一坡度），
            // 踏板做薄板（顶面 = 踏面），下层净空 ≥1.0m（层高 3.0 − 人高 1.7 − 板厚 0.28）。
            // 相机扫掠体（物理第 2 层，仅相机 mask=MaxValue 命中，玩家 mask=1 照旧不受影响）：
            // 同为薄踏板。以前相机后退出梯口/在 2F 走廊后退会直接钻进上层踏步盒（整屏灰褐的根因）。
            var stepBody = GeometryKit.StaticBox($"{prefix}_StepBody_{i}",
                new Vector3(stepRun, DormTreadThickness, stairWidth),
                new Vector3(stairX0 + (i - 0.5f) * stepRun, treadTop - DormTreadThickness / 2f, stairZ));
            stepBody.CollisionLayer = 2u;
            stepBody.CollisionMask = 0u;
            flight.AddChild(stepBody);
        }

        // 斜面碰撞：踏步鼻线 (30.385, baseY+0.25) → (33.465, baseY+3.0)，前接 0.3m 引坡（x 30.085）；
        // 梯顶由 33.465~34.185 的实体平台接住，斜面不再直接顶到楼板边。
        float rampX0 = stairX0 - CampusLayout.DormStairRampLead, rampX1 = CampusLayout.DormStairWellMaxX,
            rampY0 = baseY, rampY1 = baseY + CampusLayout.DormFloorHeight;
        float dx = rampX1 - rampX0, dy = rampY1 - rampY0;
        float len = Mathf.Sqrt(dx * dx + dy * dy);
        float angle = Mathf.RadToDeg(Mathf.Atan2(dy, dx));
        float sin = dy / len, cos = dx / len * -1f * -1f; // cos 保持正值
        var rot = new Vector3(0, 0, angle);
        var center = new Vector3((rampX0 + rampX1) / 2f + sin * 0.1f,
            (rampY0 + rampY1) / 2f - cos * 0.1f, stairZ);
        var ramp = GeometryKit.StaticBox(prefix + "_Ramp", new Vector3(len, 0.2f, stairWidth), center);
        ramp.RotationDegrees = rot;
        flight.AddChild(ramp);

        // 双侧栏板碰撞盒（视觉栏板在 dorm_stair_flight.glb）
        float railX0 = stairX0, railX1 = rampX1;
        float railY0 = baseY + stepRise, railY1 = rampY1;
        float rdx = railX1 - railX0, rdy = railY1 - railY0;
        float rlen = Mathf.Sqrt(rdx * rdx + rdy * rdy);
        float rangle = Mathf.RadToDeg(Mathf.Atan2(rdy, rdx));
        for (int side = 0; side < 2; side++)
        {
            // P2-4R：栏板碰撞盒收在梯带 z[-35.41,-34.21] 内（0.06 厚，中心 = stairZ ± (梯宽/2-0.03)），
            // 南侧面正好 -34.21，不侵入南带 0.72m。
            float z = stairZ + (side == 0 ? -(stairWidth * 0.5f - 0.03f) : (stairWidth * 0.5f - 0.03f));
            var body = GeometryKit.StaticBox($"{prefix}_Rail_{side}_Body",
                new Vector3(rlen, 0.9f, 0.06f),
                new Vector3((railX0 + railX1) / 2f, (railY0 + railY1) / 2f + 0.45f, z));
            body.RotationDegrees = new Vector3(0, 0, rangle);
            flight.AddChild(body);
        }
    }

    // ── P0-18 小平房共用：背光面补光
    /// <summary>
    /// P0-18 小平房外墙的背光补光（2026-12-19 审查：「广播室朝街墙整面发黑」）。
    /// 实查结论：不是广播室独有——同一时刻教学楼背光立面、中景小楼背光侧一样黑，
    /// 根因是昼间调色（AgX + 对比 1.18–1.26）把「纯环境光面」（day ambient 0.42/0.50/0.62）
    /// 压到近黑。三栋主楼靠 BuildingWall 的 grime/图案撑着，P0-18 这三间小平房是 Solid
    /// 纯色材质，没有窗框那种低自发光兜底，所以先给它们补一档极低自发光（与
    /// Vis_WindowFrame 的 0.22 同量级；实测背光墙 16→91，受光面 136→139 几乎不动）。
    /// 全局昼间环境光/对比曲线不在本批改（牵动 P1a 的白昼环境光 0.42 重钉与全景观感）。
    /// </summary>
    private static StandardMaterial3D WallFill(StandardMaterial3D mat, float k = 0.18f)
    {
        mat.EmissionEnabled = true;
        mat.Emission = mat.AlbedoColor;
        mat.EmissionEnergyMultiplier = k;
        return mat;
    }

    // ── P0-18：医务室
    /// <summary>
    /// 医务室（P0-18，2026-12-15）：教学楼西侧一间 6×4.2 的独立小平房。
    /// 2006 县中校医室的样子：一张诊床、一个药柜、一张桌子、一把椅子、一台体重秤，
    /// 墙上挂白大褂。门朝东（对着教学楼），南墙开一扇窗。
    /// </summary>
    private void BuildClinic(Node3D campus)
    {
        var group = new Node3D { Name = "Clinic" };
        campus.AddChild(group);

        const float cx = -33f, cz = -62f;
        const float w = 6f, d = 4.2f, h = 3.0f, t = 0.18f;
        const float x0 = cx - w / 2f, x1 = cx + w / 2f;
        const float z0 = cz - d / 2f, z1 = cz + d / 2f;

        var floorMat = GeometryKit.Textured("ClinicFloor", SurfaceTextures.Terrazzo,
            new Vector3(w / 2f, d / 2f, 1), new Color(0.90f, 0.90f, 0.87f));
        var whiteMat = GeometryKit.Solid("ClinicWhite", new Color(0.90f, 0.90f, 0.88f));
        // 外墙抹灰/勒脚石面/屋面/木门窗家具统一覆写为 house 共享图集（UV 分区定纹理）。
        var houseMat = HouseAtlas();

        var glassMat = GeometryKit.WindowGlass();
        var bulbMat = GeometryKit.Glow("ClinicBulbGlow", new Color("f5f2e6"), 1.2f);
        // 壳体/屋面/门窗/家具/白大褂/灯泡视觉在 site_clinic.glb（21 mesh，节点名与 world
        // 坐标同旧代码盒）；碰撞 *_Body 仍由下面 StaticBox 提供。
        InstantiateNamedAsset(SiteAssetDir, "site_clinic", group, "ClinicKit", Vector3.Zero,
            ("Clinic_Floor", floorMat),
            ("Clinic_Roof", houseMat),
            ("Clinic_Wall_*", houseMat),
            ("Clinic_Lintel", houseMat),
            ("Clinic_Skirt_*", houseMat),
            ("Clinic_Dado_*", houseMat),
            ("Clinic_DoorFrame_*", houseMat),
            ("Clinic_WindowFrame_*", houseMat),
            ("Clinic_WindowMullion_*", houseMat),
            ("Clinic_WindowSill", houseMat),
            ("Clinic_WindowGlass", glassMat),
            ("Clinic_BedFrame", houseMat),
            ("Clinic_BedSheet", whiteMat),
            ("Clinic_Cabinet", houseMat),
            ("Clinic_CabinetGlass", glassMat),
            ("Clinic_Desk", houseMat),
            ("Clinic_Chair", houseMat),
            ("Clinic_ChairBack", houseMat),
            ("Clinic_ScaleBase", whiteMat),
            ("Clinic_ScalePost", whiteMat),
            ("Clinic_Coat", whiteMat),
            ("Clinic_Bulb", bulbMat));

        group.AddChild(GeometryKit.StaticBox("Clinic_Floor_Body", new Vector3(w, 0.12f, d),
            new Vector3(cx, -0.05f, cz)));
        group.AddChild(GeometryKit.StaticBox("Clinic_Roof_Body", new Vector3(w + 0.4f, 0.16f, d + 0.4f),
            new Vector3(cx, h + 0.08f, cz)));

        // 北墙 / 南墙碰撞盒（整面；南墙窗是纯视觉不开洞）
        foreach (float z in new[] { z0 + t / 2f, z1 - t / 2f })
        {
            string tag = z < cz ? "N" : "S";
            group.AddChild(GeometryKit.StaticBox($"Clinic_Wall_{tag}_Body", new Vector3(w, h, t),
                new Vector3(cx, h / 2f, z)));
        }

        // 西墙碰撞盒（整面）
        group.AddChild(GeometryKit.StaticBox("Clinic_Wall_W_Body", new Vector3(t, h, d),
            new Vector3(x0 + t / 2f, h / 2f, cz)));

        // 东墙留门洞（z 62.5~61.5 → 局部 -0.5~0.5，门高 2.1），两段 + 上槛碰撞盒
        const float doorL = cz - 0.5f, doorR = cz + 0.5f, doorH = 2.1f;
        float segN = doorL - z0, segS = z1 - doorR;
        group.AddChild(GeometryKit.StaticBox("Clinic_Wall_E_N_Body", new Vector3(t, h, segN),
            new Vector3(x1 - t / 2f, h / 2f, z0 + segN / 2f)));
        group.AddChild(GeometryKit.StaticBox("Clinic_Wall_E_S_Body", new Vector3(t, h, segS),
            new Vector3(x1 - t / 2f, h / 2f, doorR + segS / 2f)));
        group.AddChild(GeometryKit.StaticBox("Clinic_Lintel_Body", new Vector3(t, h - doorH, 1.0f),
            new Vector3(x1 - t / 2f, doorH + (h - doorH) / 2f, cz)));

        // 诊床 / 药柜 / 桌子碰撞盒（T1 药柜补碰撞保留）
        group.AddChild(GeometryKit.StaticBox("Clinic_Bed_Body", new Vector3(1.9f, 0.6f, 0.62f),
            new Vector3(cx - 1.7f, 0.3f, cz + 1.0f)));
        group.AddChild(GeometryKit.StaticBox("Clinic_Cabinet_Body", new Vector3(0.42f, 1.85f, 1.3f),
            new Vector3(x0 + 0.3f, 0.93f, cz - 0.6f)));
        group.AddChild(GeometryKit.StaticBox("Clinic_Desk_Body", new Vector3(1.2f, 0.75f, 0.6f),
            new Vector3(cx + 1.3f, 0.38f, cz - 1.2f)));

        // 灯（灯泡视觉在 GLB，照明仍由引擎 OmniLight 提供）
        group.AddChild(new OmniLight3D
        {
            Name = "Clinic_Light",
            Position = new Vector3(cx, h - 0.5f, cz),
            LightColor = new Color("f2efe2"),
            LightEnergy = 1.0f,
            OmniRange = 5.0f,
            ShadowEnabled = false,
        });

        // 门牌
        group.AddChild(new Label3D
        {
            Name = "Clinic_Sign",
            Text = "医务室",
            Position = new Vector3(x1 + 0.02f, 2.45f, cz),
            RotationDegrees = new Vector3(0, 90, 0),
            FontSize = 40,
            PixelSize = 0.004f,
            Modulate = new Color(0.26f, 0.30f, 0.28f),
        });

        BuiltCount += 12;
    }

    // ── P0-18：广播室
    /// <summary>
    /// 广播室（P0-18，2026-12-15）：主干道东侧一间 3.6×3.2 的小屋，门朝西，东墙一扇窗。
    /// 2006 县中广播室：一张桌、一支话筒、一台功放、一台唱片机、屋顶两只喇叭。
    /// 傍晚"喇叭里那段像呼吸的电流声"（真线索）就是从这里出去的。
    /// </summary>
    private void BuildBroadcastRoom(Node3D campus)
    {
        var group = new Node3D { Name = "BroadcastRoom" };
        campus.AddChild(group);

        const float cx = 7f, cz = -24f;
        const float w = 3.6f, d = 3.2f, h = 2.8f, t = 0.16f;
        const float x0 = cx - w / 2f, x1 = cx + w / 2f;
        const float z0 = cz - d / 2f, z1 = cz + d / 2f;

        var floorMat = GeometryKit.Textured("BroadcastFloor", SurfaceTextures.Terrazzo,
            new Vector3(w / 2f, d / 2f, 1), new Color(0.86f, 0.85f, 0.82f));
        // 外墙抹灰/勒脚石面/屋面/木门窗家具/金属件统一覆写为 house 共享图集（UV 分区定纹理）。
        var houseMat = HouseAtlas();

        var glassMat = GeometryKit.WindowGlass();
        var vinylMat = GeometryKit.Solid("BroadcastVinyl", new Color(0.10f, 0.10f, 0.11f));
        var bulbMat = GeometryKit.Glow("BroadcastBulbGlow", new Color("f2f0e4"), 1.1f);
        // 壳体/屋面/门窗/家具/话筒/功放/唱片机/屋顶喇叭/灯泡视觉在 site_broadcast_room.glb
        // （22 mesh，节点名与 world 坐标同旧代码盒；喇叭节点名把旧 "±0.7" 改为 m07/p07）。
        InstantiateNamedAsset(SiteAssetDir, "site_broadcast_room", group, "BroadcastKit",
            Vector3.Zero,
            ("Broadcast_Floor", floorMat),
            ("Broadcast_Roof", houseMat),
            ("Broadcast_Wall_*", houseMat),
            ("Broadcast_Lintel", houseMat),
            ("Broadcast_Skirt_*", houseMat),
            ("Broadcast_Dado_*", houseMat),
            ("Broadcast_DoorFrame_*", houseMat),
            ("Broadcast_WindowFrame_*", houseMat),
            ("Broadcast_WindowMullion_*", houseMat),
            ("Broadcast_WindowGlass", glassMat),
            ("Broadcast_WindowSill", houseMat),
            ("Broadcast_Desk", houseMat),
            ("Broadcast_Mic*", houseMat),
            ("Broadcast_AmpRack", houseMat),
            ("Broadcast_Turntable", houseMat),
            ("Broadcast_Record", vinylMat),
            ("Broadcast_Horn*", houseMat),
            ("Broadcast_Bulb", bulbMat));

        group.AddChild(GeometryKit.StaticBox("Broadcast_Floor_Body", new Vector3(w, 0.12f, d),
            new Vector3(cx, -0.05f, cz)));
        group.AddChild(GeometryKit.StaticBox("Broadcast_Roof_Body", new Vector3(w + 0.3f, 0.14f, d + 0.3f),
            new Vector3(cx, h + 0.07f, cz)));

        // 北 / 南 / 东三面整墙碰撞盒
        foreach (var (tag, size, pos) in new (string, Vector3, Vector3)[]
                 {
                     ("N", new Vector3(w, h, t), new Vector3(cx, h / 2f, z0 + t / 2f)),
                     ("S", new Vector3(w, h, t), new Vector3(cx, h / 2f, z1 - t / 2f)),
                     ("E", new Vector3(t, h, d), new Vector3(x1 - t / 2f, h / 2f, cz)),
                 })
        {
            group.AddChild(GeometryKit.StaticBox($"Broadcast_Wall_{tag}_Body", size, pos));
        }

        // 西墙留门洞（z -24.5~-23.5，门高 2.0）碰撞盒
        const float doorL = cz - 0.5f, doorR = cz + 0.5f, doorH = 2.0f;
        float segN = doorL - z0, segS = z1 - doorR;
        group.AddChild(GeometryKit.StaticBox("Broadcast_Wall_W_N_Body", new Vector3(t, h, segN),
            new Vector3(x0 + t / 2f, h / 2f, z0 + segN / 2f)));
        group.AddChild(GeometryKit.StaticBox("Broadcast_Wall_W_S_Body", new Vector3(t, h, segS),
            new Vector3(x0 + t / 2f, h / 2f, doorR + segS / 2f)));
        group.AddChild(GeometryKit.StaticBox("Broadcast_Lintel_Body", new Vector3(t, h - doorH, 1.0f),
            new Vector3(x0 + t / 2f, doorH + (h - doorH) / 2f, cz)));

        group.AddChild(GeometryKit.StaticBox("Broadcast_Desk_Body", new Vector3(1.6f, 0.75f, 0.7f),
            new Vector3(cx, 0.38f, cz + 0.5f)));

        // 灯（灯泡视觉在 GLB，照明仍由引擎 OmniLight 提供）
        group.AddChild(new OmniLight3D
        {
            Name = "Broadcast_Light",
            Position = new Vector3(cx, h - 0.5f, cz),
            LightColor = new Color("efeada"),
            LightEnergy = 0.9f,
            OmniRange = 4.0f,
            ShadowEnabled = false,
        });

        // 门牌
        group.AddChild(new Label3D
        {
            Name = "Broadcast_Sign",
            Text = "广播室",
            Position = new Vector3(x0 - 0.02f, 2.35f, cz),
            RotationDegrees = new Vector3(0, -90, 0),
            FontSize = 40,
            PixelSize = 0.004f,
            Modulate = new Color(0.26f, 0.30f, 0.28f),
        });

        BuiltCount += 11;
    }

    // ── P0-18：高三办公室
    /// <summary>
    /// 高三办公室（P0-18，2026-12-15）：食堂北侧 5×3.6 的一间平房，门朝西。
    /// 孙玉梅说"我办公室在二号楼一层最东头，门开着随时可以进"——这里就是那间屋子：
    /// 大办公桌、作业本堆、热水瓶、文件柜、挂钟、日历，窗台下摆一盆吊兰。
    /// 班主任 NPC 的站位 (20, −31.5) 就在南墙外，等于站在办公室门口。
    /// </summary>
    private void BuildTeachersOffice(Node3D campus)
    {
        var group = new Node3D { Name = "TeachersOffice" };
        campus.AddChild(group);
        // P2-6（2027-01-01）：高三办公室随服务大楼迁到其北侧（中心 (64.64,-25.725)，南墙距服务大楼
        // 北墙 2.0m）；GLB/碰撞盒全烘死旧世界坐标（旧中心 (20,-27.5)）→ 用 group 平移 delta
        // (+44.64,0,+1.775) 整体搬迁，节点名 TeachersOffice/Office_Sign 与子件局部坐标全部不变。
        group.Position = new Vector3(CampusLayout.TeachersOfficeOffsetX, 0f,
            CampusLayout.TeachersOfficeOffsetZ);

        const float cx = 20f, cz = -27.5f;
        const float w = 5f, d = 3.6f, h = 2.9f, t = 0.16f;
        const float x0 = cx - w / 2f, x1 = cx + w / 2f;
        const float z0 = cz - d / 2f, z1 = cz + d / 2f;

        var floorMat = GeometryKit.Textured("OfficeFloor", SurfaceTextures.Terrazzo,
            new Vector3(w / 2f, d / 2f, 1), new Color(0.89f, 0.88f, 0.85f));
        var paperMat = GeometryKit.Solid("OfficePaper", new Color(0.92f, 0.90f, 0.82f));
        // 外墙抹灰/勒脚石面/屋面/木门窗家具统一覆写为 house 共享图集（UV 分区定纹理）。
        var houseMat = HouseAtlas();

        var glassMat = GeometryKit.WindowGlass();
        var thermosMat = GeometryKit.Solid("OfficeThermos", new Color(0.62f, 0.20f, 0.18f));
        var bulbMat = GeometryKit.Glow("OfficeBulbGlow", new Color("f4eeda"), 1.15f);
        // 壳体/屋面/门窗/办公桌/椅子/作业本/热水瓶/搪瓷缸/文件柜/挂钟/日历/灯泡视觉在
        // site_teachers_office.glb（21 mesh，节点名与 world 坐标同旧代码盒）。
        InstantiateNamedAsset(SiteAssetDir, "site_teachers_office", group, "TeachersOfficeKit",
            Vector3.Zero,
            ("Office_Floor", floorMat),
            ("Office_Roof", houseMat),
            ("Office_Wall_*", houseMat),
            ("Office_Lintel", houseMat),
            ("Office_Skirt_*", houseMat),
            ("Office_Dado_*", houseMat),
            ("Office_DoorFrame_*", houseMat),
            ("Office_WindowFrame_*", houseMat),
            ("Office_WindowMullion_*", houseMat),
            ("Office_WindowGlass", glassMat),
            ("Office_WindowSill", houseMat),
            ("Office_Desk", houseMat),
            ("Office_Chair", houseMat),
            ("Office_ChairBack", houseMat),
            ("Office_HomeworkA", paperMat),
            ("Office_HomeworkB", paperMat),
            ("Office_Thermos", thermosMat),
            ("Office_Mug", paperMat),
            ("Office_Cabinet", houseMat),
            ("Office_Clock", paperMat),
            ("Office_Calendar", paperMat),
            ("Office_Bulb", bulbMat));

        group.AddChild(GeometryKit.StaticBox("Office_Floor_Body", new Vector3(w, 0.12f, d),
            new Vector3(cx, -0.05f, cz)));
        group.AddChild(GeometryKit.StaticBox("Office_Roof_Body", new Vector3(w + 0.3f, 0.14f, d + 0.3f),
            new Vector3(cx, h + 0.07f, cz)));

        // 北 / 南 / 东三面整墙碰撞盒
        foreach (var (tag, size, pos) in new (string, Vector3, Vector3)[]
                 {
                     ("N", new Vector3(w, h, t), new Vector3(cx, h / 2f, z0 + t / 2f)),
                     ("S", new Vector3(w, h, t), new Vector3(cx, h / 2f, z1 - t / 2f)),
                     ("E", new Vector3(t, h, d), new Vector3(x1 - t / 2f, h / 2f, cz)),
                 })
        {
            group.AddChild(GeometryKit.StaticBox($"Office_Wall_{tag}_Body", size, pos));
        }

        // 西墙留门洞（z −28.0~−27.0，门高 2.05）碰撞盒
        const float doorL = cz - 0.5f, doorR = cz + 0.5f, doorH = 2.05f;
        float segN = doorL - z0, segS = z1 - doorR;
        group.AddChild(GeometryKit.StaticBox("Office_Wall_W_N_Body", new Vector3(t, h, segN),
            new Vector3(x0 + t / 2f, h / 2f, z0 + segN / 2f)));
        group.AddChild(GeometryKit.StaticBox("Office_Wall_W_S_Body", new Vector3(t, h, segS),
            new Vector3(x0 + t / 2f, h / 2f, doorR + segS / 2f)));
        group.AddChild(GeometryKit.StaticBox("Office_Lintel_Body", new Vector3(t, h - doorH, 1.0f),
            new Vector3(x0 + t / 2f, doorH + (h - doorH) / 2f, cz)));

        // 办公桌（桌朝门）与文件柜碰撞盒
        group.AddChild(GeometryKit.StaticBox("Office_Desk_Body", new Vector3(1.8f, 0.76f, 0.9f),
            new Vector3(cx + 1.0f, 0.38f, cz)));
        group.AddChild(GeometryKit.StaticBox("Office_Cabinet_Body", new Vector3(0.45f, 1.75f, 1.1f),
            new Vector3(x1 - 0.35f, 0.88f, cz + 0.7f)));

        // 灯（灯泡视觉在 GLB，照明仍由引擎 OmniLight 提供）
        group.AddChild(new OmniLight3D
        {
            Name = "Office_Light",
            Position = new Vector3(cx, h - 0.5f, cz),
            LightColor = new Color("f2ead4"),
            LightEnergy = 1.0f,
            OmniRange = 4.8f,
            ShadowEnabled = false,
        });

        // 门牌
        group.AddChild(new Label3D
        {
            Name = "Office_Sign",
            Text = "高三办公室",
            Position = new Vector3(x0 - 0.02f, 2.40f, cz),
            RotationDegrees = new Vector3(0, -90, 0),
            FontSize = 40,
            PixelSize = 0.004f,
            Modulate = new Color(0.26f, 0.30f, 0.28f),
        });

        BuiltCount += 12;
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

        // 宿舍楼 1F：P2-4（2026-12-31）迁冻结新址并随薄壳压成 24.05×0.10×1.92（= 净空 x[27.085,51.135]
        // z[-35.41,-33.49]；dorm_floor_stairs_real_s57.glb 已按新址重导，板顶 y=0.01 不变）；
        // 节点名 Dorm1F_Floor / 父级 Campus / 共享水磨石 Dorm1FFloor / 零碰撞口径均不变。
        var groundFloorKit = InstantiateDormKit(campus, "dorm_floor_stairs_real_s57", "DormGroundFloorKit");
        var dormFloorMat = GeometryKit.Textured("Dorm1FFloor", SurfaceTextures.Terrazzo,
            Vector3.One, floorTint);
        AdoptDormKitMesh(groundFloorKit, "Dorm1F_Floor", campus, dormFloorMat,
            new Vector3(CampusLayout.GuangMing.CenterX, slabY, CampusLayout.GuangMing.CenterZ));

        // 教学楼 1F：同类漏底（同样只建壳）→ P2-3 改教楼室内专用薄板 teach_floor_1f.glb：
        // 23.14×0.10×2.93（中心原点，AABB 精确 = 汇文楼 1F 净空 x[10.11,33.25] z[0.85,3.78]）；
        // 挂 _teachingScaleRoot（单位阵；P1a 按 ../Campus/TeachingScaleRoot/Teach1F_Floor 取），
        // 中心放 (21.68, slabTop−thick/2 = −0.04, 2.315) → 板顶 y=0.01；材质沿用共享
        // Teach1FFloor（T_Terrazzo + tint 0.92/0.90/0.86），零碰撞（站立面仍由 Ground 承担）。
        // 旧 dorm_floor_stairs_real_s57 的 23.4×0.1×11.4 @(-14,slabY,-60) 楼板作废（Dorm1F_Floor 不动）。
        var teachFloorMat = GeometryKit.Textured("Teach1FFloor", SurfaceTextures.Terrazzo,
            Vector3.One, floorTint);
        var teachFloorKit = InstantiateKitAsset(TeachAssetDir, _teachingScaleRoot, "teach_floor_1f", "TeachFloor1FKit");
        MeshInstance3D? teachFloor = AdoptKitMesh(teachFloorKit, "teach_floor_1f", _teachingScaleRoot,
            teachFloorMat,
            new Vector3(CampusLayout.HuiWen.CenterX,
                CampusLayout.TeachFloorSlabTopY - CampusLayout.TeachFloorSlabThickness * 0.5f,
                CampusLayout.TeachClassroomAnchor.Z));
        if (teachFloor != null)
            teachFloor.Name = "Teach1F_Floor";
        ReleaseKitRoot(teachFloorKit);
        ReleaseDormKit(groundFloorKit);

        // ── S07 门厅走廊小件：1F 门厅隔墙（面 z=-82.2，朝 +Z 入行廊）挂信报箱与消防栓箱。
        // 旧代码无对应盒体（见 S07-report.md 偏差节），按「信箱必须可挡人」挂 PropColliders；
        // 信箱落地（高 1.5），栓箱壁挂（底 0.6，箱内栓口 ≈1.2m 与源仓 1.1m 口径接近），
        // 两者均贴墙不占人行通道。
        var mailboxes = InstantiateHallAsset("hall_mailboxes", campus, "Hall_Mailboxes",
            new Vector3(12.0f, 0f, -82.2f + 0.10f), 180f);
        if (mailboxes != null)
            AttachHallColliders(mailboxes, "hall_mailboxes", "Hall_Mailboxes", useBoxNames: true);
        var hydrant = InstantiateHallAsset("hall_fire_hydrant", campus, "Hall_FireHydrant",
            new Vector3(16.0f, 0.6f, -82.2f + 0.12f), 180f);
        if (hydrant != null)
            AttachHallColliders(hydrant, "hall_fire_hydrant", "Hall_FireHydrant",
                useBoxNames: true);

        BuiltCount += 6; // 地板 2 + 信箱（1 glb + 1 碰撞）+ 消防栓箱（1 glb + 1 碰撞）
    }

    /// <summary>
    /// 宿舍 2F·阶段 2（203 房与床位）。
    /// 房壳数值按提案（`reports/archive/legacy/scene-props-placement-proposal-2026-11-05.md`）：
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
        // P2-5：203 新址＝西段全进深 x[27.085,30.385] z[-35.41,-33.49]（3.30×1.92）。
        // 东墙 x=30.385..30.485 仅南带门洞 z[-34.31,-33.49]（0.82×2.10）通 2F 南带走廊；
        // 床沿 X 靠北墙，房内唯一可站立带为南侧走廊（z≈-34.00）。
        StandardMaterial3D wallMat = HouseAtlas();
        var linenMat = GeometryKit.Solid("BedLinen", new Color("eae4d6"));
        var woodMat = GeometryKit.Solid("ExtBedWood", new Color("7a5a3c"));

        var room = new Node3D { Name = "宿舍楼_F2_RoomL0" };
        interior.AddChild(room);

        const float x0 = 27.085f, x1 = 30.385f, zN = -35.41f, zS = -33.49f;
        const float cx = (x0 + x1) / 2f, cz = (zN + zS) / 2f;
        const float floorY = 3.0f, roomH = 3.0f, wallT = 0.10f;
        const float doorH = 2.10f;
        const float doorZ0 = -34.31f, doorZ1 = -33.49f, doorCz = -33.90f;
        float wallY = floorY + roomH / 2f;
        float lintelH = roomH - doorH;

        var shell = InstantiateDormAsset("dorm_room203_shell", room, "Room203Shell",
            Vector3.Zero);
        AdoptDormShell(shell, room, new[]
        {
            "Dorm2F_RoomL0_WA", "Dorm2F_RoomL0_WB", "Dorm2F_RoomL0_WN",
            "Dorm2F_RoomL0_WS_P0", "Dorm2F_RoomL0_WS_P1", "Dorm2F_RoomL0_WS_Lintel",
        }, wallMat);

        // P2-5 203 门套 4 件（dorm_room203_trim.glb：楣/北柱/南柱/把手；贴东墙走廊侧，不缩 0.82m 门洞）
        var roomTrim = InstantiateDormAsset("dorm_room203_trim", room, "Room203Trim", Vector3.Zero);
        if (roomTrim != null)
        {
            foreach (Node child in roomTrim.GetChildren())
            {
                if (child is Node3D child3D)
                {
                    if (child is MeshInstance3D mc) mc.MaterialOverride = HouseAtlas();
                    Transform3D global = child3D.GlobalTransform;
                    roomTrim.RemoveChild(child3D);
                    ClearOwnership(child3D);
                    room.AddChild(child3D);
                    child3D.GlobalTransform = global;
                }
            }
            if (roomTrim.GetChildCount() == 0) roomTrim.QueueFree();
        }
        BuiltCount += 4;

        // 西/北装饰墙板 2cm 碰撞 + 东墙实体/门楣/门框（门洞 z[-34.31,-33.49] 净宽 0.82）
        room.AddChild(GeometryKit.StaticBox("Dorm2F_RoomL0_WA_Body",
            new Vector3(0.02f, roomH, 1.92f), new Vector3(x0 + 0.01f, wallY, cz)));
        room.AddChild(GeometryKit.StaticBox("Dorm2F_RoomL0_WN_Body",
            new Vector3(3.30f, roomH, 0.02f), new Vector3(cx, wallY, zN + 0.01f)));
        room.AddChild(GeometryKit.StaticBox("Dorm2F_RoomL0_WB_Body",
            new Vector3(wallT, roomH, doorZ0 - zN),
            new Vector3(x1 + wallT / 2f, wallY, (zN + doorZ0) / 2f)));
        room.AddChild(GeometryKit.StaticBox("Dorm2F_RoomL0_WS_P0_Body",
            new Vector3(wallT, doorH, 0.04f),
            new Vector3(x1 + wallT / 2f, floorY + doorH / 2f, doorZ0 - 0.02f)));
        room.AddChild(GeometryKit.StaticBox("Dorm2F_RoomL0_WS_P1_Body",
            new Vector3(wallT, doorH, 0.04f),
            new Vector3(x1 + wallT / 2f, floorY + doorH / 2f, doorZ1 + 0.02f)));
        room.AddChild(GeometryKit.StaticBox("Dorm2F_RoomL0_WS_Lintel_Body",
            new Vector3(wallT, lintelH, doorZ1 - doorZ0),
            new Vector3(x1 + wallT / 2f, floorY + doorH + lintelH / 2f, doorCz)));

        // 踢脚线（dorm_room203_skirt.glb 重导为 3.30×1.92：北 3.26 / 西 1.88 / 东实墙段 1.04）
        var skirt = new Node3D { Name = "Dorm2F_RoomL0_SkirtA" };
        room.AddChild(skirt);
        Node3D? skirtKit = InstantiateDormAsset("dorm_room203_skirt", skirt, "SkirtTrim", Vector3.Zero);
        if (skirtKit != null)
            OverrideAllSiteAssetMaterials(skirtKit, DormAtlas());

        // 玩家床：root (28.15,3.41,-34.935) yaw-90，床长沿 X 靠北墙；床边站位 (28.15,3.05,-34.055) 世界 yaw0
        var bed = new DormBed { Name = "DormBed", Position = new Vector3(28.15f, 3.41f, -34.935f), RotationDegrees = new Vector3(0f, -90f, 0f) };
        var bedFrame = InstantiateDormAsset("dorm_bed_single", bed, "BedFrame",
            new Vector3(0f, -0.41f, 0f), 180f);
        InstantiateDormAsset("dorm_bed_mattress", bed, "BedMattress",
            new Vector3(0f, 0.04f, 0f), 180f);
        InstantiateDormAsset("dorm_bed_quilt", bed, "BedQuilt",
            new Vector3(0f, 0.01f, 0f), 180f);
        if (bedFrame != null)
            AttachDormColliders(bedFrame, "dorm_bed_single", "BedFrame", useBoxNames: true);
        var wake = new Node3D
        {
            Name = "BedWakeSpot",
            Position = new Vector3(0.88f, -0.36f, 0f),
            RotationDegrees = new Vector3(0, 90f, 0),
        };
        bed.AddChild(wake);
        bed.SetPromptText("上床睡觉");
        room.AddChild(bed);
        bed.Configure(wake);
        BuiltCount += 5;

        // 外部床覆层（Kenney 视觉件，零碰撞）：与新床同向同长，root yaw90（相对床 ±180）
        var ext = new Node3D
        {
            Name = "ExtBed_Kenney",
            Position = new Vector3(28.15f, 3.00f, -34.935f),
            RotationDegrees = new Vector3(0, 90f, 0),
            Scale = new Vector3(0.95f, 1f, 1.95f),
        };
        var extBed = InstantiateDormAsset("dorm_ext_bed_kenney", ext, "KenneyBedTrim",
            Vector3.Zero);
        if (extBed != null)
        {
            OverrideSiteAssetMaterial(extBed, "KenneyBase", woodMat);
            OverrideSiteAssetMaterial(extBed, "KenneyMattress", linenMat);
            OverrideSiteAssetMaterial(extBed, "KenneyPillow",
                GeometryKit.Solid("ExtBedPillow", new Color("d8d3c6")));
        }
        room.AddChild(ext);

        // 床头柜（北墙东角，3.30×1.92 体量内仅保留此件小家具）
        var stand = new Node3D
        {
            Name = "ExtFurniture_Nightstand_1",
            Position = new Vector3(29.62f, 3.00f, -35.10f),
        };
        var nightstand = InstantiateDormAsset("dorm_nightstand", stand, "NightstandBody",
            Vector3.Zero, -90f);
        if (nightstand != null)
            AttachDormColliders(nightstand, "dorm_nightstand", "NightstandBody",
                useBoxNames: false);
        room.AddChild(stand);
        BuiltCount += 2;

        // 203 北墙校园海报（贴床头上方北墙）
        var poster = new MeshInstance3D
        {
            Name = "WallPoster203",
            Mesh = new QuadMesh { Size = new Vector2(0.62f, 0.82f) },
            Position = new Vector3(28.60f, 4.45f, zN + 0.006f),
            RotationDegrees = Vector3.Zero,
            MaterialOverride = GeometryKit.PngAsset("DormWallPoster",
                "res://assets/art/textures/dorm/dorm_wall_poster.png",
                Vector3.One, Colors.White),
        };
        room.AddChild(poster);
        BuiltCount += 1;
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
    /// S07（2026-11-29）：三台盥洗柜的代码盒视觉已换 hall kit 资产——长条水槽
    /// （hall_sink_trough，3 位合一）+ 鹅颈龙头 ×3 + 立管/横管/卡箍（hall_pipe_set）；
    /// 交互节点 Dorm2F_Water_Cabinet_i 与洗衣盆/墙裙/门套保持原样。
    /// 无贴图资源：瓷砖墙裙用纯色材质（源仓纹理在 spike 无对应资产，按「不引资源」纪律）。
    /// </summary>
    private void BuildDormWaterRoom(Node3D interior)
    {
        // P2-5 水房新址：东翼东段 x[45.900,51.135] z[-35.41,-33.49]（5.235×1.92）；
        // 西墙 x=45.800..45.900 开 1.60×2.40 门洞 z[-35.25,-33.65]（南北墙垛各 0.16），通往 2F 南带走廊。
        StandardMaterial3D wallMat = HouseAtlas();
        StandardMaterial3D tileMat = GeometryKit.TexturedAsset("WashTile", Cc0SurfaceTextures.Tiles038,
            Vector3.One, Colors.White);

        var room = new Node3D { Name = "宿舍楼_F2_WaterRoom" };
        interior.AddChild(room);

        const float floorY = 3.0f, roomH = 3.0f, wallT = 0.10f;
        const float x0 = 45.900f, x1 = 51.135f;
        const float zN = -35.41f, zS = -33.49f;
        const float cx = (x0 + x1) / 2f;
        const float cz = (zN + zS) / 2f;
        const float farZ = -35.135f;             // 北墙内退 0.275m：水槽背贴北墙
        const float doorW = 1.60f, doorH = 2.40f;
        const float wallX = 45.85f;              // 西墙中心 x=45.80+0.05
        float wallY = floorY + roomH / 2f;
        float lintelH = roomH - doorH;           // 0.60

        var shell = InstantiateDormAsset("dorm_water_shell", room, "WaterShell", Vector3.Zero);
        AdoptDormShell(shell, room, new[]
        {
            "Dorm2F_Water_WA", "Dorm2F_Water_WS_P0", "Dorm2F_Water_WS_P1",
            "Dorm2F_Water_WS_Lintel",
        }, wallMat);

        room.AddChild(GeometryKit.StaticBox("Dorm2F_Water_WA_Body",
            new Vector3(wallT, roomH, 0.16f), new Vector3(wallX, wallY, zN + 0.08f)));
        room.AddChild(GeometryKit.StaticBox("Dorm2F_Water_WS_P0_Body",
            new Vector3(wallT, roomH, 0.16f), new Vector3(wallX, wallY, zS - 0.08f)));
        room.AddChild(GeometryKit.StaticBox("Dorm2F_Water_WS_Lintel_Body",
            new Vector3(wallT, lintelH, doorW),
            new Vector3(wallX, floorY + doorH + lintelH / 2f, cz)));

        var waterFinish = InstantiateDormAsset("dorm_water_finish", room, "WaterFinish",
            Vector3.Zero);
        if (waterFinish != null)
        {
            foreach (Node child in waterFinish.GetChildren())
            {
                if (child is Node3D child3D)
                {
                    Transform3D global = child3D.GlobalTransform;
                    waterFinish.RemoveChild(child3D);
                    ClearOwnership(child3D);
                    room.AddChild(child3D);
                    child3D.GlobalTransform = global;
                }
            }
            if (waterFinish.GetChildCount() == 0)
                waterFinish.QueueFree();
            foreach (string band in new[]
                     {
                         "Dorm2F_Water_TileBand_Back", "Dorm2F_Water_TileBand_L",
                         "Dorm2F_Water_TileBand_R", "Dorm2F_Water_TileBand_Front_L",
                         "Dorm2F_Water_TileBand_Front_R",
                     })
                OverrideSiteAssetMaterial(room, band, tileMat);
            for (int i = 0; i < 4; i++)
                OverrideSiteAssetMaterial(room, $"Dorm2F_Water_DoorTrim_{i}",
                    i == 3 ? GeometryKit.Solid("DoorHandle", new Color("b8a06a")) : HouseAtlas());
        }

        // 三台盥洗位：沿 X 排在北墙水槽上（x=cx-1.3/cx/cx+1.3；槽心 z=farZ）
        for (int i = 0; i < 3; i++)
        {
            float bx = cx + (i - 1) * 1.3f;
            var basin = new World.Washbasin { Name = $"Dorm2F_Water_Cabinet_{i}" };
            basin.Position = new Vector3(bx, floorY + 0.375f, farZ);
            basin.SetPromptText("洗漱");
            room.AddChild(basin);
        }
        var trough = InstantiateHallAsset("hall_sink_trough", room, "Dorm2F_Water_SinkTrough",
            new Vector3(cx, floorY, farZ), 0f);
        if (trough != null)
            AttachHallColliders(trough, "hall_sink_trough", "Dorm2F_Water_SinkTrough",
                useBoxNames: true);
        for (int i = 0; i < 3; i++)
        {
            float bx = cx + (i - 1) * 1.3f;
            InstantiateHallAsset("hall_faucet", room, $"Dorm2F_Water_Faucet_{i}",
                new Vector3(bx, floorY + 0.85f, farZ + 0.24f), 0f);
        }
        InstantiateHallAsset("hall_pipe_set", room, "Dorm2F_Water_PipeSet",
            new Vector3(cx, floorY, farZ + 0.23f), 0f);

        // 洗衣盆：挪到东南角 (50.45,3.0,-34.05)，离东墙 22cm、离南墙 9cm，避开槽体与门洞
        var tub = new World.LaundryTub { Name = "Dorm2F_Water_LaundryTub" };
        tub.Position = new Vector3(50.45f, floorY, -34.05f);
        tub.SetPromptText("手洗衣服、晾晒");
        InstantiatePropAsset("prop_laundry_tub", tub, "TubBody", Vector3.Zero, 0f);
        var tubBody = new StaticBody3D { Name = "TubBody_Body", Position = new Vector3(0, 0.21f, 0) };
        var tubShape = new CollisionShape3D
        {
            Name = "TubBody_Shape",
            Shape = new CylinderShape3D { Radius = 0.46f, Height = 0.42f },
        };
        tubBody.AddChild(tubShape);
        tub.AddChild(tubBody);
        room.AddChild(tub);

        // 水房门牌（贴西墙走廊侧朝 -X）
        var waterSign = new Label3D
        {
            Name = "Dorm2F_Water_Sign",
            Text = "水房",
            Position = new Vector3(45.70f, floorY + doorH / 2f + 0.24f, cz),
            RotationDegrees = new Vector3(0, -90, 0),
            FontSize = 48,
            PixelSize = 0.004f,
            Modulate = new Color(0.9f, 0.88f, 0.8f),
        };
        room.AddChild(waterSign);

        BuiltCount += 14; // 房壳 1 + 瓷砖 5 + 门套 4 + 槽 1 + 龙头 3 + 管路 1（盆/门牌零计）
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
    /// M7CG：正面墙一段按 1F 窗洞列表切分——窗间垛整高、窗下墙（y0..窗台）、
    /// 窗上墙（洞顶..y1）。洞只在给定 x/y 区间内开，其余墙段仍是整块盒，
    /// 碰撞与视觉仍走同一组三角面（楼壳 ConcavePolygonShape3D 自动带洞）。
    /// </summary>
    private static void AddFrontWallSpan(List<Vector3> tris, List<Vector3> normals,
        float x0, float x1, float y0, float y1, float zMin, float zMax,
        (float X, float Width, float Sill, float Height)[]? openings)
    {
        if (openings == null || openings.Length == 0)
        {
            AddBoxTris(tris, normals, new Vector3(x0, y0, zMin), new Vector3(x1, y1, zMax));
            return;
        }

        var sorted = new List<(float X, float Width, float Sill, float Height)>(openings);
        sorted.Sort((a, b) => a.X.CompareTo(b.X));

        float cursor = x0;
        foreach ((float X, float Width, float Sill, float Height) o in sorted)
        {
            float ox0 = Mathf.Max(x0, o.X - o.Width / 2f);
            float ox1 = Mathf.Min(x1, o.X + o.Width / 2f);
            if (ox0 > cursor)
                AddBoxTris(tris, normals, new Vector3(cursor, y0, zMin), new Vector3(ox0, y1, zMax));

            float head = o.Sill + o.Height;
            if (o.Sill > y0)
                AddBoxTris(tris, normals, new Vector3(ox0, y0, zMin), new Vector3(ox1, o.Sill, zMax));
            if (head < y1)
                AddBoxTris(tris, normals, new Vector3(ox0, head, zMin), new Vector3(ox1, y1, zMax));

            cursor = ox1;
        }

        if (cursor < x1)
            AddBoxTris(tris, normals, new Vector3(cursor, y0, zMin), new Vector3(x1, y1, zMax));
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
        // S17：杆/臂/灯头/灯帽/灯罩整体换 Blender glb（同一 glb 里 5 个 mesh，逐件换材质），
        // pivot = 地面中心、灯臂沿本地 +x（faceSign<0 时整体 yaw 180）。
        // 旧 Box/Cylinder 代码件全部删除；碰撞、点光、地面光斑三件语义原样保留。
        Node3D? lamp = InstantiateSiteAsset(SiteAssetDir, "site_street_lamp", parent, name, basePos,
            faceSign < 0f ? 180f : 0f);
        // glb 的场景根（site_street_lamp）只是一层壳：把 5 个 mesh 提到路灯根下，
        // 节点路径才是 Lamp_00_Post / Lamp_00_Head / Lamp_00_Glass（审计与 P1a 都按这名字找）。
        if (lamp?.GetNodeOrNull("site_street_lamp") is Node shell)
        {
            foreach (Node child in shell.GetChildren())
            {
                shell.RemoveChild(child);
                ClearOwnership(child);
                lamp.AddChild(child);
            }
            shell.QueueFree();
        }

        Material lampMetal = GeometryKit.MetalWear("LampMetal", Colors.White,
            sampleIronPaint: true, wearStrength: 0.42f, roughness: 0.62f, metallic: 0.15f);
        MeshInstance3D? post = lamp == null ? null : FindSiteMesh(lamp, "Post");
        MeshInstance3D? arm = lamp == null ? null : FindSiteMesh(lamp, "Arm");
        MeshInstance3D? head = lamp == null ? null : FindSiteMesh(lamp, "Head");
        MeshInstance3D? cap = lamp == null ? null : FindSiteMesh(lamp, "Cap");
        MeshInstance3D? glass = lamp == null ? null : FindSiteMesh(lamp, "Glass");
        if (post != null)
        {
            post.Name = name + "_Post";
            post.MaterialOverride = lampMetal;
        }
        if (arm != null)
        {
            arm.Name = name + "_Arm";
            arm.MaterialOverride = lampMetal;
        }
        if (cap != null)
        {
            // 灯帽：旧漆金属（PaintedMetal003）的真实落点，材质缓存名沿用 LampGlow
            cap.Name = name + "_Cap";
            cap.MaterialOverride = GeometryKit.TexturedAsset("LampGlow",
                Cc0SurfaceTextures.PaintedMetal003, new Vector3(2f, 1f, 2f),
                new Color(0.35f, 0.36f, 0.38f));
        }
        if (head != null)
        {
            // P1-3：灯头壳原为纯色 Solid(LampShell) —— 改走 site_props 共享图集 board 分区
            // （亮白漆面 + ORM/normal；glb 内 Head 的 UV 已落在 SP board 区 2% 边距内）。
            // 几何/节点名不变；AUD-716/402/552 钉住的 Post/Arm/Cap/Glass 四件不动。
            head.Name = name + "_Head";
            head.MaterialOverride = SitePropsAtlas();
        }
        if (glass != null)
        {
            // 灯罩是**唯一发光面**（S17 单列 surface 的落点）：坏灯换死灰无 Emission，
            // 亮灯沿用 LampEnamel 暖自发光 1.2；AUD-616 的坏灯判据钉在这一件上。
            glass.Name = name + "_Glass";
            glass.MaterialOverride = broken
                ? GeometryKit.TexturedAsset("LampHeadDead", Cc0SurfaceTextures.PaintedMetal003,
                    new Vector3(4f, 4f, 4f), new Color(0.92f, 0.93f, 0.95f))
                : GeometryKit.GlowWithBase("LampEnamel",
                    new Color(0.93f, 0.92f, 0.88f), new Color("ffedbf"), 1.2f);
        }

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

        // P1f A 块：路灯点光（灯下挂 Light3D 名 "Light"——DayNightLighting 收集口径）。
        // S17 起挂在路灯根上（旧版挂灯头盒内），世界位置与旧值逐值等价：
        // 灯头中心 (faceSign*0.40, 4.35) + 旧灯头内偏移 (faceSign*0.3667, -0.15)。
        // 坏灯按源仓改名 "LightOff"：Unity 侧 transform.Find("Light") 精确名找不到它，
        // 夜里真不亮；Godot 收集同步改为精确名匹配（见 DayNightLighting.CollectChildLights）。
        var light = new OmniLight3D
        {
            Name = broken ? "LightOff" : "Light",
            Position = new Vector3(faceSign * 0.7667f, 4.20f, 0),
            LightColor = new Color("ffe0ad"), // 源仓 light.color (1,0.88,0.68)
            OmniRange = 10f,                   // 源仓 light.range=9；P14 灯池强化 9→10（11 掉帧）
            LightEnergy = 0f,                  // 昼夜开关与距离分层由 DayNightLighting 写回
            ShadowEnabled = false,             // 源仓点光默认无阴影
        };
        (lamp ?? parent).AddChild(light);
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
        // 装配唯一真源在 PlayerFactory（相机高/胶囊/手电/体力与自检共用一份数值）
        var player = PlayerFactory.Build(PlayerFactory.DefaultPlayerName, selfTestDrive: false);

        player.Position = new Vector3(
            Core.GameConstants.PlayerSpawnX, Core.GameConstants.PlayerSpawnY, Core.GameConstants.PlayerSpawnZ);
        // 南门外起步，面向 -Z；出生点唯一真源在 GameConstants，「新开局」周目重置读同一组常量。
        player.RotationDegrees = new Vector3(0f, Core.GameConstants.PlayerSpawnYawDegrees, 0f);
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

