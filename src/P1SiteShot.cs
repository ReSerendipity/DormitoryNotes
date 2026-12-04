using System.Threading.Tasks;
using DormitoryNotes.Core;
using Godot;

namespace DormitoryNotes.Spike;

/// <summary>
/// S13 食堂 / 门卫无 / 校门集成取证固定机位（六张）：
/// G1 校门正面 09:00（校内操场侧看双柱 + 横梁 + 校名 + 折叠门）/
/// G2 门卫室外 09:00（西侧 3/4：洞口、窗、挑檐、台阶）/
/// G3 门卫室内 09:00（室内看北墙门洞与岗台）/
/// C1 食堂窗口 09:00（打饭窗口正面：台面、饭盆、汤桶、玻璃挡板）/
/// C2 食堂外景 09:00（西南 3/4：外壳、售卖窗口、女儿墙、排烟口）/
/// C3 食堂就餐区 09:00（室内餐桌与连体凳）。
/// 触发：`godot --path . -- --p1site-shot`（dev-only；默认路径零变化）。
/// 机位口径同 S11/S12：ProbeTeleport 落位后压回第一人称、隐藏玩家可视子树、等两帧再出图。
/// </summary>
public partial class P1SiteShot : Node
{
    public static bool IsRequested()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--p1site-shot" || arg == "--p1veg-shot" || arg == "--p1ground-shot"
                || arg == "--p1props-shot" || arg == "--p1civic-shot" || arg == "--p1diag-shot"
                || arg == "--p1s25-shot"
                || arg == "--p1s26-shot"
                || arg == "--p1s27-shot"
                || arg == "--p1s28-shot"
                || arg == "--p1s29-shot"
                || arg == "--p1perf" || arg == "--p1final-shot")
                return true;
        }
        return false;
    }

    private static bool VegMode()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--p1veg-shot")
                return true;
        }
        return false;
    }

    private static bool GroundMode()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--p1ground-shot")
                return true;
        }
        return false;
    }

    private static bool DiagMode()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--p1diag-shot")
                return true;
        }
        return false;
    }

    private static bool FinalMode()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--p1final-shot")
                return true;
        }
        return false;
    }

    private static bool PerfMode()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--p1perf")
                return true;
        }
        return false;
    }

    private static bool HasArg(string name)
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == name)
                return true;
        }
        return false;
    }

    private static string ArgValue(string prefix)
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg.StartsWith(prefix, System.StringComparison.Ordinal))
                return arg.Substring(prefix.Length);
        }
        return null;
    }

    /// <summary>
    /// 性能归因 A/B：按开关剥掉法线 / ORM 贴图（只改材质实例，不动资产）。
    /// 用来把「整帧 +10ms 是 fragment 贴图成本还是几何成本」量出来，而不是推断。
    /// </summary>
    private void StripMaps(bool normals, bool orm, bool albedo = false)
    {
        var meshes = new System.Collections.Generic.List<MeshInstance3D>();
        CollectMeshes(GetTree().Root, meshes);
        var done = new System.Collections.Generic.HashSet<ulong>();
        int hit = 0;
        int shadeCount = 0;
        void Apply(Material? mat)
        {
            if (mat is not StandardMaterial3D std || !done.Add(std.GetInstanceId()))
                return;
            bool changed = false;
            if (normals && std.NormalEnabled)
            {
                std.NormalEnabled = false;
                changed = true;
            }
            if (orm && std.OrmTexture != null)
            {
                std.OrmTexture = null;
                changed = true;
            }
            if (albedo && std.AlbedoTexture != null)
            {
                std.AlbedoTexture = null;
                changed = true;
            }
            if (changed)
                shadeCount++;
        }
        foreach (MeshInstance3D mi in meshes)
        {
            hit++;
            Apply(mi.MaterialOverride);
            if (mi.Mesh != null)
            {
                for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
                    Apply(mi.Mesh.SurfaceGetMaterial(i));
            }
        }
        GD.Print($"P1PERF_AB strip(normal={normals} orm={orm} albedo={albedo}) meshes={hit} materials={shadeCount}");
    }

    private static bool CivicMode()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--p1civic-shot")
                return true;
        }
        return false;
    }

    private static bool S25Mode()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--p1s25-shot")
                return true;
        }
        return false;
    }

    /// <summary>截图时隐藏玩家所有可见 mesh（含 PlayerAvatar 之外的挂件），相机不受影响。</summary>
    private static void HidePlayerVisuals(Node3D player)
    {
        if (player.GetNodeOrNull<Node3D>("PlayerAvatar") is { } avatar)
            avatar.Visible = false;
        foreach (Node node in player.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (node is MeshInstance3D mesh)
                mesh.Visible = false;
        }
    }

    private static bool S29Mode()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--p1s29-shot")
                return true;
        }
        return false;
    }

    private static bool S28Mode()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--p1s28-shot")
                return true;
        }
        return false;
    }

    private static bool S27Mode()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--p1s27-shot")
                return true;
        }
        return false;
    }

    private static bool S26Mode()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--p1s26-shot")
                return true;
        }
        return false;
    }

    private static bool PropsMode()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--p1props-shot")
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
        var game = new GameManager { Name = "P1SiteShotGameManager" };
        var clock = new TimeManager { Name = "P1SiteShotClock" };
        AddChild(game);
        AddChild(clock);
        game.StartNewGame();

        var lighting = new World.DayNightLighting { Name = "P1SiteShotLighting" };
        var environment = new World.EnvironmentManager { Name = "P1SiteShotEnvironment" };
        AddChild(lighting);
        AddChild(environment);

        FirstPersonController player = GetNode<FirstPersonController>("../Player");
        Camera3D playerCam = player.GetNode<Camera3D>("Camera3D");

        if (DiagMode())
        {
            // S17 复检：黑块是不是阴影/雾/水造成的——分三步关阴影、关雾、关水各出一张。
            await Shoot(clock, player, playerCam, 540, new Vector3(-14.0f, 0.2f, -84.0f), -24f, 0.08f,
                "s17_diag_base.png");

            var suns = new System.Collections.Generic.List<DirectionalLight3D>();
            CollectSuns(GetTree().Root, suns);
            GD.Print($"DIAG suns={suns.Count}");
            foreach (DirectionalLight3D sun in suns)
                sun.ShadowEnabled = false;
            await Shoot(clock, player, playerCam, 540, new Vector3(-14.0f, 0.2f, -84.0f), -24f, 0.08f,
                "s17_diag_noshadow.png");
            foreach (DirectionalLight3D sun in suns)
                sun.ShadowEnabled = true;

            var fogs = new System.Collections.Generic.List<GeometryInstance3D>();
            CollectFog(GetTree().Root, fogs);
            GD.Print($"DIAG fog={fogs.Count}");
            foreach (GeometryInstance3D fog in fogs)
                fog.Visible = false;
            await Shoot(clock, player, playerCam, 540, new Vector3(-14.0f, 0.2f, -84.0f), -24f, 0.08f,
                "s17_diag_nofog.png");
            foreach (GeometryInstance3D fog in fogs)
                fog.Visible = true;

            GetTree().Quit(0);
            return;
        }

        if (PerfMode())
        {
            // S18 统一性能口径（本机实拍）：同一机位（21:30 夜景主楼前，与旧 --p22-perf 同点）、
            // 预热 60 帧、采样 240 帧取整帧均值，再读一次 draw call / 三角面 / 显存。
            // 旧 --p22-perf 在本机当前场景里卡在场景构建后不再前进（见 FINAL.md），
            // 所以 S18 起改用这条自研口径，迁移前后都用它跑，保证可比。
            await Shoot(clock, player, playerCam, 1290, new Vector3(-14.0f, 0.2f, -30.0f), 0f, 0.09f,
                "_perf_probe.png");
            // 归因 A/B（可选）：--perf-nonormal / --perf-noorm 剥掉对应贴图后再预热采样。
            bool stripNormal = HasArg("--perf-nonormal");
            bool stripOrm = HasArg("--perf-noorm");
            bool stripAlbedo = HasArg("--perf-noalbedo");
            if (stripNormal || stripOrm || stripAlbedo)
                StripMaps(stripNormal, stripOrm, stripAlbedo);
            // 竖直同步会把帧时量化成 16.7 的整数倍，掩盖真实渲染成本；--perf-vsync-off 关掉再量。
            int vsyncMode = (int)DisplayServer.WindowGetVsyncMode();
            if (HasArg("--perf-vsync-off"))
                DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            int shadowSuns = 0;
            if (HasArg("--perf-noshadow"))
            {
                var suns = new System.Collections.Generic.List<DirectionalLight3D>();
                CollectSuns(GetTree().Root, suns);
                foreach (DirectionalLight3D sun in suns)
                {
                    if (!sun.ShadowEnabled)
                        continue;
                    sun.ShadowEnabled = false;
                    shadowSuns++;
                }
            }
            int shadow2Suns = 0;
            if (HasArg("--perf-shadow2"))
            {
                var suns = new System.Collections.Generic.List<DirectionalLight3D>();
                CollectSuns(GetTree().Root, suns);
                foreach (DirectionalLight3D sun in suns)
                {
                    if (!sun.ShadowEnabled)
                        continue;
                    sun.DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel2Splits;
                    sun.DirectionalShadowMaxDistance = 55f;
                    shadow2Suns++;
                }
                GD.Print($"P1PERF_AB shadow2={shadow2Suns}");
            }

            int fogOff = 0;
            if (HasArg("--perf-nofog"))
            {
                var worlds = new System.Collections.Generic.List<WorldEnvironment>();
                CollectWorldEnvironments(GetTree().Root, worlds);
                foreach (WorldEnvironment w in worlds)
                {
                    if (w.Environment == null)
                        continue;
                    w.Environment.FogEnabled = false;
                    w.Environment.VolumetricFogEnabled = false;
                    fogOff++;
                }
            }

            // P1-3 归因：WO-03 的远景景深只在 PC 高档挂 Attributes（CampusSpike.SpawnPlayer）。
            // 关掉它，GPU 剖面的 "Depth of Field" pass 应整段消失，用来量这刀的真实成本。
            int dofOff = 0;
            if (HasArg("--perf-nodof"))
            {
                if (playerCam.Attributes is CameraAttributesPractical dofAttr && dofAttr.DofBlurFarEnabled)
                {
                    dofAttr.DofBlurFarEnabled = false;
                    dofOff++;
                }
                GD.Print($"P1PERF_AB nodof={dofOff}");
            }

            int foliageHidden = 0;
            if (HasArg("--perf-nofoliage"))
            {
                // 只藏纯视觉植被（树/灌木/绿篱/草花卡），用来量 alpha 卡的 overdraw 成本。
                var nodes = new System.Collections.Generic.List<Node3D>();
                CollectFoliage(GetTree().Root, nodes);
                foreach (Node3D n in nodes)
                {
                    if (!n.Visible)
                        continue;
                    n.Visible = false;
                    foliageHidden++;
                }
            }

            int pointLightsOff = 0;
            if (HasArg("--perf-nopointlight"))
            {
                var lights = new System.Collections.Generic.List<Light3D>();
                CollectLocalLights(GetTree().Root, lights);
                foreach (Light3D l in lights)
                {
                    if (!l.Visible)
                        continue;
                    l.Visible = false;
                    pointLightsOff++;
                }
            }
            // 灯光分项归因：Spill＝亮窗光溢出（25 盏，range 2.4）；
            // Lamp＝路灯树干上的 Light（21 盏，range ~9）。
            int spillOff = 0;
            int lampOff = 0;
            if (HasArg("--perf-nospill") || HasArg("--perf-nolamp"))
            {
                var lights = new System.Collections.Generic.List<Light3D>();
                CollectLocalLights(GetTree().Root, lights);
                bool killSpill = HasArg("--perf-nospill");
                bool killLamp = HasArg("--perf-nolamp");
                foreach (Light3D l in lights)
                {
                    if (!l.IsVisibleInTree())
                        continue;
                    string leaf = l.Name.ToString();
                    Node? parent = l.GetParent();
                    bool isSpill = leaf == "Spill";
                    bool isLamp = leaf == "Light" && parent != null
                        && parent.Name.ToString().StartsWith("Lamp_", System.StringComparison.Ordinal);
                    if (killSpill && isSpill)
                    {
                        l.Visible = false;
                        spillOff++;
                    }
                    else if (killLamp && isLamp)
                    {
                        l.Visible = false;
                        lampOff++;
                    }
                }
            }
            // 零能量灯归因：路灯按距离分层后只是 energy=0，节点仍参与聚簇。
            // 这里把 energy≈0 的灯整个摘掉，量「分层熄灭是否白占了光列表」。
            int zeroHidden = 0;
            if (HasArg("--perf-hidezero"))
            {
                var lights = new System.Collections.Generic.List<Light3D>();
                CollectLocalLights(GetTree().Root, lights);
                foreach (Light3D l in lights)
                {
                    if (!l.IsVisibleInTree() || l.LightEnergy > 0.001f)
                        continue;
                    l.Visible = false;
                    zeroHidden++;
                }
            }
            if (HasArg("--perf-lighthist"))
            {
                // 归因辅助：列出全部局部灯（name + 三层祖先 + 能量/半径/是否投影），
                // 用来决定「80 盏到底该合并哪几片」。
                var lights = new System.Collections.Generic.List<Light3D>();
                CollectLocalLights(GetTree().Root, lights);
                foreach (Light3D l in lights)
                {
                    string chain = string.Empty;
                    Node? p = l.GetParent();
                    for (int depth = 0; depth < 3 && p != null && p is not Window; depth++, p = p.GetParent())
                        chain += "/" + p.Name;
                    float range = l is OmniLight3D om ? om.OmniRange
                        : l is SpotLight3D sp ? sp.SpotRange : 0f;
                    GD.Print($"P1LIGHT name={l.Name}{chain} e={l.LightEnergy:F2} r={range:F1} " +
                        $"shadow={(l.ShadowEnabled ? 1 : 0)} vis={(l.IsVisibleInTree() ? 1 : 0)}");
                }
            }
            // P1-3 归因：透明 pass 从基线 0.07–0.11ms 涨到 ~2.0ms，先摘掉窗玻璃批次与亮窗片，
            // 看它是不是玻璃 overdraw（藏植被已证实无关）。
            int glassHidden = 0;
            if (HasArg("--perf-noglass"))
            {
                foreach (Node node in GetTree().Root.FindChildren("*", "Node3D", true, false))
                {
                    if (node is not Node3D n3 || !n3.IsVisibleInTree())
                        continue;
                    string leaf = n3.Name.ToString();
                    if (leaf.EndsWith("GlassBatch", System.StringComparison.Ordinal)
                        || leaf.StartsWith("WGlowT_", System.StringComparison.Ordinal)
                        || leaf.StartsWith("WGlowD_", System.StringComparison.Ordinal))
                    {
                        n3.Visible = false;
                        glassHidden++;
                    }
                }
                GD.Print($"P1PERF_AB noglass={glassHidden}");
            }

            for (int i = 0; i < 60; i++)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            double sum = 0.0;
            const int samples = 240;
            for (int i = 0; i < samples; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                sum += GetProcessDeltaTime();
            }
            double frameMs = sum / samples * 1000.0;
            long dc = (long)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
            long prim = (long)Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame);
            double vram = Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / (1024.0 * 1024.0);
            double texMem = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TextureMemUsed)
                / (1024.0 * 1024.0);
            double bufMem = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.BufferMemUsed)
                / (1024.0 * 1024.0);
            GD.Print($"P1PERF frame_ms={frameMs:F2} dc={dc} prim={prim} vram_mb={vram:F0} " +
                $"tex_mb={texMem:F0} buf_mb={bufMem:F0} samples={samples} vsync_was={vsyncMode} " +
                $"maxfps={Engine.MaxFps}" +
                $"{(stripNormal ? " nonormal=1" : string.Empty)}{(stripOrm ? " noorm=1" : string.Empty)}" +
                $"{(stripAlbedo ? " noalbedo=1" : string.Empty)}" +
                $"{(shadowSuns > 0 ? $" noshadow={shadowSuns}" : string.Empty)}" +
                $"{(fogOff > 0 ? $" nofog={fogOff}" : string.Empty)}" +
                $"{(foliageHidden > 0 ? $" nofoliage={foliageHidden}" : string.Empty)}" +
                $"{(pointLightsOff > 0 ? $" nopointlight={pointLightsOff}" : string.Empty)}" +
                $"{(spillOff > 0 ? $" nospill={spillOff}" : string.Empty)}" +
                $"{(lampOff > 0 ? $" nolamp={lampOff}" : string.Empty)}" +
                $"{(zeroHidden > 0 ? $" hidezero={zeroHidden}" : string.Empty)}");
            // 显存归因（S18-P0）：把场景里所有 surface 的 albedo 贴图按资源去重统计，
            // 用来判断"每件 glb 各带一张同图集"到底叠了多少副本。
            DumpAlbedoTextures();
            if (HasArg("--perf-dchist"))
                DumpDrawCallHistory();
            GetTree().Quit(0);
            return;
        }

        if (FinalMode())
        {
            _finalSink = true;
            // S18 收口：11 张。五机位教室 + 全校鸟瞰 + 校门/教学楼/宿舍/图书馆/食堂。
            // 时间必须单调递增（AdvanceTo 不回拨）：540 ×5 → 550/552/554 → 720 → 900 → 1260。
            await Shoot(clock, player, playerCam, 540, new Vector3(0.0f, 0.2f, 41f), 180f, 0.07f,
                "s18-gate-0900.png");
            await Shoot(clock, player, playerCam, 540, new Vector3(-14.0f, 0.85f, -34f), 0f, 0.12f,
                "s18-teach-0900.png");
            await Shoot(clock, player, playerCam, 540, new Vector3(22.0f, 0.2f, -70f), 0f, 0.10f,
                "s18-dorm-0900.png");
            await Shoot(clock, player, playerCam, 540, new Vector3(-30.0f, 0.2f, -44f), 56f, 0.12f,
                "s18-library-0900.png");
            await Shoot(clock, player, playerCam, 540, new Vector3(3.0f, 0.2f, -33f), -50f, 0.07f,
                "s18-canteen-0900.png");
            // 教室五机位（沿用 S12a 的取景口径）
            await Shoot(clock, player, playerCam, 550, new Vector3(-19.2f, 0.85f, -57.20f), 90f, -0.02f,
                "s18-class-1-west.png");
            await Shoot(clock, player, playerCam, 552, new Vector3(-22.4f, 0.85f, -64.30f), 180f, -0.04f,
                "s18-class-2-back.png");
            await Shoot(clock, player, playerCam, 554, new Vector3(-22.4f, 0.85f, -55.10f), 0f, 0.02f,
                "s18-class-3-front.png");
            await Shoot(clock, player, playerCam, 720, new Vector3(-19.3f, 3.45f, -49.1f), 20f, 0.17f,
                "s18-class-4-window.png");
            // 全校鸟瞰：东南上空 45° 俯视（15:00 直射光，影子能读出体块）。
            // 地面视角的距离雾在 60m 高度会把整个校园糊成灰片（首拍实拍），鸟瞰这一张
            // 临时关雾、拍完还原——只动 Environment，不动灯/材质。
            // EnvironmentManager 每帧按时刻重刷大气（雾会被立刻刷回来），所以先停它的处理，
            // 关雾拍完再恢复；DayNightLighting 同理一起暂停，保证这张图的光照停在 15:00。
            Node? envManager = GetNodeOrNull("../EnvironmentManager");
            Node? dayNight = GetNodeOrNull("../DayNightLighting");
            envManager?.SetProcess(false);
            dayNight?.SetProcess(false);

            var worlds = new System.Collections.Generic.List<WorldEnvironment>();
            CollectWorldEnvironments(GetTree().Root, worlds);
            var fogSaved = new System.Collections.Generic.List<(Godot.Environment Env, bool Fog, bool Vol)>();
            foreach (WorldEnvironment w in worlds)
            {
                if (w.Environment == null)
                    continue;
                fogSaved.Add((w.Environment, w.Environment.FogEnabled, w.Environment.VolumetricFogEnabled));
                w.Environment.FogEnabled = false;
                w.Environment.VolumetricFogEnabled = false;
            }
            await Shoot(clock, player, playerCam, 900, new Vector3(42f, 36f, 8f), 47f, -0.60f,
                "s18-aerial-1500.png");
            foreach (var (env, fog, vol) in fogSaved)
            {
                env.FogEnabled = fog;
                env.VolumetricFogEnabled = vol;
            }
            envManager?.SetProcess(true);
            dayNight?.SetProcess(true);
            await Shoot(clock, player, playerCam, 1260, new Vector3(-22.4f, 0.85f, -57.05f), 0f, 0.03f,
                "s18-class-5-night.png");
            GetTree().Quit(0);
            return;
        }

        if (CivicMode())
        {
            // 归因/验收用：--clue-shot 只拍两张环境线索牌近景（公告栏旁 + 教学楼门前），
            // 用来看「浮空黑牌」换成立地木牌后是否落地、朝向是否对。
            if (HasArg("--clue-shot"))
            {
                await Shoot(clock, player, playerCam, 600, new Vector3(9f, 0.2f, 3.5f), 0f, 0.02f,
                    "_clue_roster.png");
                await Shoot(clock, player, playerCam, 600, new Vector3(-14f, 0.2f, -50f), 0f, 0.02f,
                    "_clue_shadow.png");
                GetTree().Quit(0);
                return;
            }
            // 归因用：--lake-close 只拍四张湖岸近距特写（汀步石 3 块 + 岸线模块一块），
            // 用来确认「半沉混凝土管」和「黑竖块」到底长什么样；不覆盖已入库的 S17 取证图。
            if (HasArg("--lake-close"))
            {
                await Shoot(clock, player, playerCam, 780, new Vector3(6f, 0.2f, -101f), 0f, 0.30f,
                    "_lake_close_stone0.png");
                await Shoot(clock, player, playerCam, 780, new Vector3(-17f, 0.2f, -95f), 0f, 0.30f,
                    "_lake_close_stone1.png");
                await Shoot(clock, player, playerCam, 780, new Vector3(-3f, 0.2f, -87.5f), 0f, 0.30f,
                    "_lake_close_stone2.png");
                await Shoot(clock, player, playerCam, 780, new Vector3(-18.5f, 0.2f, -90.9f), 0f, 0.25f,
                    "_lake_close_bank.png");
                GetTree().Quit(0);
                return;
            }
            // 归因用：--only-lakebank 只拍 K1（其余四张会覆盖已入库的 S17 取证图，排查时不必重拍）。
            bool onlyLake = HasArg("--only-lakebank");
            // 机位顺序：时间只增不减（540 → 780 → 1260），AdvanceTo 只前进不回拨，
            // 先拍夜景会把后面几张一起拖进夜里（S17 首轮报废就是这个原因）。
            // K4 电线：6 根杆（横担/绝缘子/拉线）+ 5 跨悬链。杆列在墙外 x=-68、z=-45..+45，
            // 机位站到杆列东侧 12m、向北偏西看，六杆与五跨垂弧同框。
            if (!onlyLake)
                await Shoot(clock, player, playerCam, 540, new Vector3(-64.0f, 0.2f, -58f), 172f, 0.14f,
                    "s17-wires-0900.png");
            // K5 标线/井盖/修补块：斑马线 6 道 + 停止线 + 井盖座圈（6mm 板抬离路面）
            if (!onlyLake)
                await Shoot(clock, player, playerCam, 540, new Vector3(3.0f, 0.2f, -18.0f), 160f, 0.04f,
                    "s17-marks-0900.png");
            // K1 湖岸近景：13:00 才拍——09:00 太阳正东，整个湖盆落在东侧宿舍楼影子里，
            // 驳岸石与散石全读成黑块（首轮实拍），改到午后石面/水面才有直射光。
            await Shoot(clock, player, playerCam, 780, new Vector3(-18.7f, 0.2f, -89.3f), -50f, -0.12f,
                "s17-lakebank-1300.png");
            // K2 湖面全景：水面 + 对岸 22 件岸线模块 + 湖底浅碗（水面 shader 未动）
            if (!onlyLake)
                await Shoot(clock, player, playerCam, 780, new Vector3(-14.0f, 0.2f, -84.0f), -24f, 0.08f,
                    "s17-lakewide-1300.png");
            // K3 路灯夜景 21:00：灯罩自发光 + 点光 + 地面光斑（主干道两侧 21 盏同几何）
            if (!onlyLake)
                await Shoot(clock, player, playerCam, 1260, new Vector3(0.0f, 0.2f, -16f), 0f, 0.06f,
                    "s17-lampnight-2100.png");
            GetTree().Quit(0);
            return;
        }

        if (PropsMode())
        {
            // W1 围墙标准段：校内看南墙 z=51，3m 分缝 + 压顶出檐 + 花岗岩勒脚
            await Shoot(clock, player, playerCam, 540, new Vector3(9.0f, 0.2f, 45.2f), 216f, 0.02f,
                "s16-wall-0900.png");
            // W2 翻墙缺口：南墙西段缺口 x=-28 的残墙（阶梯断口/露砖/碎石）+ 内外落点
            await Shoot(clock, player, playerCam, 540, new Vector3(-28.0f, 0.2f, 45.5f), 180f, 0.14f,
                "s16-breach-0900.png");
            // W3 操场：足球门 + 三道白线 + 四角弧段（机位在跑道南侧中线）
            await Shoot(clock, player, playerCam, 540, new Vector3(-18.0f, 0.2f, -31.5f), 122f, 0.02f,
                "s16-field-0900.png");
            // W6 跑道标线：南直段三道白线（3m 模块 ×6/条）与胶面基条
            await Shoot(clock, player, playerCam, 540, new Vector3(-45.0f, 0.2f, -40.2f), 270f, 0.04f,
                "s16-trackline-0900.png");
            // W4 篮球架：立柱/斜撑/篮板/torus 筐圈（活动点旁）
            await Shoot(clock, player, playerCam, 540, new Vector3(23.5f, 0.2f, -30.0f), 0f, 0.10f,
                "s16-hoop-0900.png");
            // W5 停车场：两排 6 位（分割线/缘线/挡车器）+ 道闸
            await Shoot(clock, player, playerCam, 540, new Vector3(36.0f, 0.2f, -8.0f), 0f, 0.16f,
                "s16-parking-0900.png");
            GetTree().Quit(0);
            return;
        }

        if (S29Mode())
        {
            // S29 南门石作 + 二/三号门廊：白天三机位；A/B 用 --s29-tag=old/new 区分文件名。
            HidePlayerVisuals(player);
            string tag = ArgValue("--s29-tag=") ?? "new";
            await Shoot(clock, player, playerCam, 540, new Vector3(0f, 1.7f, 13f), 0f, 0.03f,
                $"s29-{tag}-gate-0900.png");
            await Shoot(clock, player, playerCam, 1260, new Vector3(0f, 1.7f, 13f), 0f, 0.03f,
                $"s29-{tag}-gate-night-2100.png");
            // 门廊正面被一号楼体量挡住：仅本探针临时隐藏一号楼，拉远拍二/三号楼正面。
            var teach1Nodes = new System.Collections.Generic.List<Node3D>();
            foreach (Node n in GetTree().Root.FindChildren("TeachingBuilding", "Node3D", true, false))
            {
                if (n is Node3D t1)
                    teach1Nodes.Add(t1);
            }
            var teach1Prev = new System.Collections.Generic.List<bool>();
            foreach (Node3D t in teach1Nodes)
            {
                teach1Prev.Add(t.Visible);
                t.Visible = false;
            }
            await Shoot(clock, player, playerCam, 540, new Vector3(-14f, 0.6f, -48f), 0f, 0.02f,
                $"s29-{tag}-porch2-0900.png");
            await Shoot(clock, player, playerCam, 540, new Vector3(-40f, 0.6f, -50f), 0f, 0.02f,
                $"s29-{tag}-porch3-0900.png");
            for (int i = 0; i < teach1Nodes.Count; i++)
                teach1Nodes[i].Visible = teach1Prev[i];
            GetTree().Quit(0);
            return;
        }

        if (S28Mode())
        {
            // S28 南门铁栅：白天近景 + 21:00 全景。
            HidePlayerVisuals(player);
            await Shoot(clock, player, playerCam, 540, new Vector3(-3.8f, 0.2f, 6f), 0f, 0.04f,
                "s28-south-gate-iron-0900.png");
            await Shoot(clock, player, playerCam, 1260, new Vector3(0f, 0.2f, 20f), 0f, 0.04f,
                "s28-south-gate-night-2100.png");
            GetTree().Quit(0);
            return;
        }

        if (S27Mode())
        {
            // S27 宿舍屋顶水箱 + 门头雨棚：白天两机位 + 21:00 雨棚近景。
            HidePlayerVisuals(player);
            await Shoot(clock, player, playerCam, 540, new Vector3(16f, 3.0f, -70f), 0f, -0.18f,
                "s27-dorm-canopy-0900.png");
            await Shoot(clock, player, playerCam, 540, new Vector3(12f, 14f, -95f), 180f, -0.28f,
                "s27-dorm-roof-0900.png");
            await Shoot(clock, player, playerCam, 1260, new Vector3(16f, 3.0f, -70f), 0f, -0.18f,
                "s27-dorm-canopy-night-2100.png");
            GetTree().Quit(0);
            return;
        }

        if (S26Mode())
        {
            // S26 教学楼两翼静态立面：白天全景 / 连桥近景 / 21:00 亮窗。
            // 全景机位在 46m 外，PC 高档远景景深会把整栋楼糊掉；验立面时关掉（仅 dev 机位）。
            if (playerCam.Attributes is CameraAttributesPractical dofAttr && dofAttr.DofBlurFarEnabled)
                dofAttr.DofBlurFarEnabled = false;
            await Shoot(clock, player, playerCam, 540, new Vector3(-13f, 9f, -8f), 0f, 0.03f,
                "s26-wings-front-0900.png");
            await Shoot(clock, player, playerCam, 540, new Vector3(-1.1f, 2.3f, -49f), 0f, 0.10f,
                "s26-wings-link-0900.png");
            await Shoot(clock, player, playerCam, 1260, new Vector3(-13f, 9f, -8f), 0f, 0.03f,
                "s26-wings-night-2100.png");
            GetTree().Quit(0);
            return;
        }

        if (S25Mode())
        {
            // S25 校园前区三件：公告栏正面 / 单杠侧视（停车场复用 --p1props-shot 的 W5）。
            await Shoot(clock, player, playerCam, 600, new Vector3(9f, 0.2f, -38f), 0f, 0.03f,
                "s25-board-0900.png");
            await Shoot(clock, player, playerCam, 600, new Vector3(-20f, 0.2f, -34f), 100f, 0.03f,
                "s25-bars-0900.png");
            GetTree().Quit(0);
            return;
        }

        if (GroundMode())
        {
            // S15 场地取证（四机位，09:00）
            // Q1 湿前庭：校门内侧看 34×70 石板铺装 + 主路起点（板缝/湿面/路缘石）
            await Shoot(clock, player, playerCam, 540, new Vector3(1.4f, 0.2f, -3.0f), 4f, 0.02f,
                "s15-forecourt-0900.png");
            // Q2 主路：路面中线看 6m 沥青模块 + 路缘石 + 雨水篦子
            await Shoot(clock, player, playerCam, 540, new Vector3(0.4f, 0.2f, -30f), 1f, 0.03f,
                "s15-road-0900.png");
            // Q3 教学楼前步道：2.5×2 透水砖模块 8×2 贴楼正面
            await Shoot(clock, player, playerCam, 540, new Vector3(-18.0f, 0.2f, -44.0f), 8f, 0.24f,
                "s15-walk-0900.png");
            // Q4 前庭边角：校门东侧看路缘/排水槽与石板收边
            await Shoot(clock, player, playerCam, 540, new Vector3(9.5f, 0.2f, -8.0f), 312f, 0.04f,
                "s15-corner-0900.png");
            GetTree().Quit(0);
            return;
        }

        if (VegMode())
        {
            // S14 植被取证（四机位，09:00）
            // V1 主路林荫道北望（树列两侧）
            await Shoot(clock, player, playerCam, 540, new Vector3(4.2f, 0.2f, -6f), -6f, 0.05f,
                "s14-avenue-north-0900.png");
            // V2 主路南望（尽头校门，右侧树列；机位压回路面中线，避开停车场车头）
            await Shoot(clock, player, playerCam, 540, new Vector3(1.0f, 0.2f, -28f), 184f, 0.04f,
                "s14-avenue-south-0900.png");
            // V3 教学楼前近景：机位 (-7,-6) 正对 Vis_Tree_00 (-14.5,-12) 冠心，9.6 m 外仰 0.18
            await Shoot(clock, player, playerCam, 540, new Vector3(-7.0f, 0.2f, -6.0f), 51.4f, 0.18f,
                "s14-tree-closeup-0900.png");
            // V4 食堂东侧：机位 (32,-52.5) 西北望 Vis_Tree_03 (29.5,-46) 冠心（S13 从食堂壳里挪出的那棵）
            await Shoot(clock, player, playerCam, 540, new Vector3(32.0f, 0.2f, -52.5f), 159.0f, 0.18f,
                "s14-canteen-tree-0900.png");
            GetTree().Quit(0);
            return;
        }

        // G1：校门（门在 z=51，柱距 ±4.4；机位在场内 13m，微仰收柱帽与校名）
        await Shoot(clock, player, playerCam, 540, new Vector3(0f, 0.2f, 41.0f), 180f, 0.07f,
            "s13-gate-front-0900.png");

        // G2：门卫室外观（室 4.0×3.0 @ (12,0,-3)，门朝北 z=-4.5；机位在西南草坪 3/4）
        await Shoot(clock, player, playerCam, 540, new Vector3(7.2f, 0.2f, 1.2f), -45f, 0.04f,
            "s13-gatehouse-out-0900.png");

        // G3：门卫室室内（眼高 1.45；看北墙门洞与门内岗台）
        await Shoot(clock, player, playerCam, 540, new Vector3(12f, 0.2f, -2.1f), 0f, 0.0f,
            "s13-gatehouse-in-0900.png");

        // C1：食堂打饭窗口（窗口组 @ (11.2,0,-49)，面朝 -x；机位在西侧 2.4m）
        await Shoot(clock, player, playerCam, 540, new Vector3(8.6f, 0.2f, -49f), -90f, 0.02f,
            "s13-canteen-window-0900.png");

        // C2：食堂外景（楼 14×4.2×10 @ (18,0,-45)，西墙 x=11；机位在西南 15m）
        await Shoot(clock, player, playerCam, 540, new Vector3(3.0f, 0.2f, -33.0f), -50f, 0.07f,
            "s13-canteen-front-0900.png");

        // C3：食堂就餐区（室内东北看向西南角的餐桌/连体凳）
        await Shoot(clock, player, playerCam, 540, new Vector3(18.0f, 0.2f, -49.2f), 180f, 0.0f,
            "s13-canteen-dining-0900.png");

        GetTree().Quit(0);
    }

    // ---- S17 诊断辅助：统计湖心黑块区域的近黑像素与采样亮度（仅 --p1diag-shot 使用）----
    private int CountDarkBox()
    {
        Image image = GetViewport().GetTexture().GetImage();
        int dark = 0;
        for (int y = 600; y < 740; y += 3)
        {
            for (int x = 920; x < 1010; x += 3)
            {
                Color c = image.GetPixel(x, y);
                if (c.R < 0.02f && c.B < 0.12f && c.B > c.R)
                    dark++;
            }
        }
        return dark;
    }

    /// <summary>收集局部光源（Omni / Spot），供「灯光成本」A/B 关闭。</summary>
    private static void CollectLocalLights(Node node, System.Collections.Generic.List<Light3D> outLights)
    {
        if (node is OmniLight3D || node is SpotLight3D)
            outLights.Add((Light3D)node);
        foreach (Node child in node.GetChildren())
            CollectLocalLights(child, outLights);
    }

    /// <summary>收集纯视觉植被节点（树/灌木/绿篱/草花卡），供 overdraw A/B 隐藏。</summary>
    private static void CollectFoliage(Node node, System.Collections.Generic.List<Node3D> outNodes)
    {
        if (node is Node3D n3)
        {
            string name = n3.Name;
            if (name.Contains("Tree") || name.StartsWith("veg_") || name.Contains("Hedge")
                || name.Contains("Bush") || name.Contains("Shrub"))
            {
                outNodes.Add(n3);
                return;
            }
        }
        foreach (Node child in node.GetChildren())
            CollectFoliage(child, outNodes);
    }

    private static void CollectWorldEnvironments(Node node, System.Collections.Generic.List<WorldEnvironment> outEnv)    {
        if (node is WorldEnvironment world)
            outEnv.Add(world);
        foreach (Node child in node.GetChildren())
            CollectWorldEnvironments(child, outEnv);
    }

    private static void CollectSuns(Node node, System.Collections.Generic.List<DirectionalLight3D> outSuns)
    {
        if (node is DirectionalLight3D sun)
            outSuns.Add(sun);
        foreach (Node child in node.GetChildren())
            CollectSuns(child, outSuns);
    }

    private static void CollectFog(Node node, System.Collections.Generic.List<GeometryInstance3D> outFog)
    {
        if (node is FogVolume)
            outFog.Add((GeometryInstance3D)node);
        foreach (Node child in node.GetChildren())
            CollectFog(child, outFog);
    }

    private double PatchLum()
    {
        Image image = GetViewport().GetTexture().GetImage();
        double sum = 0;
        int n = 0;
        for (int y = 640; y < 690; y += 2)
        {
            for (int x = 940; x < 1000; x += 2)
            {
                Color c = image.GetPixel(x, y);
                sum += (c.R + c.G + c.B) / 3.0;
                n++;
            }
        }
        return n == 0 ? -1 : sum / n;
    }

    private async Task Shoot(TimeManager clock, FirstPersonController player, Camera3D camera,
        int minute, Vector3 position, float yaw, float pitch, string fileName)
    {
        AdvanceTo(clock, minute);
        player.ProbeTeleport(position, yaw);
        // 第三人称相机臂会把固定机位挂到相机臂上：落位后压回第一人称并隐藏玩家可视子树。
        if (player.ThirdPerson)
            player.SetThirdPerson(false);
        foreach (Node c in player.GetChildren())
            if (c is Node3D n3 && c != camera && c is not Light3D)
                n3.Visible = false;
        camera.Rotation = new Vector3(pitch, 0f, 0f);
        await Settle();
        // 室内地面标高（食堂 0.12 / 门卫 0.05）会把胶囊压到很低，相机跟着掉到膝高；
        // 固定机位不信胶囊：停掉玩家处理，相机提到眼高 1.45 并对齐 yaw。
        player.SetPhysicsProcess(false);
        player.SetProcess(false);
        player.SetProcessInput(false);
        FreezeSubtree(player);
        camera.TopLevel = true;
        camera.GlobalPosition = new Vector3(position.X, position.Y + 1.45f, position.Z);
        camera.RotationDegrees = new Vector3(Mathf.RadToDeg(pitch), yaw, 0f);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        GD.Print($"P1SITE_CAM {fileName} player={player.GlobalPosition} cam={camera.GlobalPosition}");
        if (fileName.Contains("lampnight") && HasArg("--probe-line"))
        {
            // 归因用：K3 夜景天空里那根细斜线是谁——细线没有碰撞体，射线问不到，
            // 改成按屏幕投影筛：AABB 中心落在 (674,150) 附近 50px 且 y>15 的 MeshInstance。
            int near = 0;
            foreach (Node n in GetTree().Root.FindChildren("*", "MeshInstance3D", true, false))
            {
                var m = (MeshInstance3D)n;
                Vector3 c = m.GlobalTransform * m.GetAabb().GetCenter();
                if (c.Y < 15f)
                    continue;
                Vector2 sp = camera.UnprojectPosition(c);
                if (Mathf.Abs(sp.X - 674f) < 50f && Mathf.Abs(sp.Y - 150f) < 80f)
                {
                    GD.Print($"SCREENNEAR {m.Name} world={c} screen={sp} vis={m.IsVisibleInTree()}");
                    near++;
                }
            }
            GD.Print($"SCREENNEAR total={near}");
        }
        // 归因用：--probe-ray=1080,592;1600,700 从相机打物理射线到像素，直接报碰撞体节点路径。
        // 屏幕投影找大件不准（AABB 中心常常落在物体外），细长/贴水件只能靠射线认领。
        string rayPairs = ArgValue("--probe-ray=");
        if (!string.IsNullOrEmpty(rayPairs))
        {
            foreach (string pair in rayPairs.Split(';'))
            {
                string[] xy = pair.Split(',');
                var px = new Vector2(float.Parse(xy[0]), float.Parse(xy[1]));
                Vector3 from = camera.ProjectRayOrigin(px);
                Vector3 dir = camera.ProjectRayNormal(px);
                var space = camera.GetWorld3D().DirectSpaceState;
                var exclude = new Godot.Collections.Array<Rid>();
                Godot.Collections.Dictionary hit = new Godot.Collections.Dictionary();
                for (int k = 0; k < 6; k++)
                {
                    var query = PhysicsRayQueryParameters3D.Create(from, from + dir * 80f);
                    query.Exclude = exclude;
                    hit = space.IntersectRay(query);
                    if (hit.Count == 0)
                        break;
                    var c0 = hit["collider"].As<GodotObject>() as Node;
                    // 水体阻挡盒（LakeWaterZone）盖在水面上方，会挡住水里的东西；跳过继续打。
                    if (c0 != null && c0.Name.ToString().StartsWith("LakeWaterZone"))
                    {
                        exclude.Add(hit["rid"].AsRid());
                        continue;
                    }
                    break;
                }
                if (hit.Count > 0)
                {
                    var col = hit["collider"].As<GodotObject>() as Node;
                    GD.Print($"RAYHIT {pair} node={col?.Name} path={col?.GetPath()} pos={hit["position"].AsVector3()}");
                }
                else
                {
                    GD.Print($"RAYHIT {pair} none");
                }
            }
        }
        if (fileName.Contains("lakebank") && HasArg("--probe-bank"))        {
            // 归因用：湖岸近景里那两个黑方块和白圆柱是谁。用 AABB 八个角投到屏幕，
            // 看哪个包围盒盖住目标像素，再按相机距离由近到远报（近的那个才是挡在前面的件）。
            (float X, float Y, string Tag)[] pts =
            {
                (167f, 700f, "blockA"), (430f, 727f, "blockB"), (1065f, 600f, "drum"),
            };
            foreach ((float px, float py, string tag) in pts)
            {
                var found = new System.Collections.Generic.List<(float Dist, string Text)>();
                foreach (Node n in GetTree().Root.FindChildren("*", "MeshInstance3D", true, false))
                {
                    var m = (MeshInstance3D)n;
                    if (!m.IsVisibleInTree())
                        continue;
                    Aabb box = m.GlobalTransform * m.GetAabb();
                    float minX = float.MaxValue, maxX = float.MinValue;
                    float minY = float.MaxValue, maxY = float.MinValue;
                    for (int i = 0; i < 8; i++)
                    {
                        var corner = new Vector3(
                            (i & 1) == 0 ? box.Position.X : box.End.X,
                            (i & 2) == 0 ? box.Position.Y : box.End.Y,
                            (i & 4) == 0 ? box.Position.Z : box.End.Z);
                        Vector2 sp = camera.UnprojectPosition(corner);
                        minX = Mathf.Min(minX, sp.X); maxX = Mathf.Max(maxX, sp.X);
                        minY = Mathf.Min(minY, sp.Y); maxY = Mathf.Max(maxY, sp.Y);
                    }
                    if (px < minX || px > maxX || py < minY || py > maxY)
                        continue;
                    // MultiMesh/蒙皮件的 AABB 常被撑到整屏，投影矩形失去意义，直接排除。
                    if (m is MultiMeshInstance3D || m.Skin != null || (maxX - minX) * (maxY - minY) > 3_000_000f)
                        continue;
                    float d = camera.GlobalPosition.DistanceTo(box.GetCenter());
                    found.Add((d, $"{m.Name} world={box.GetCenter()} rect=({minX:F0},{minY:F0})-({maxX:F0},{maxY:F0}) d={d:F1}"));
                }
                found.Sort((a, b) => a.Dist.CompareTo(b.Dist));
                GD.Print($"BANKNEAR {tag} hits={found.Count}");
                for (int i = 0; i < System.Math.Min(4, found.Count); i++)
                    GD.Print($"BANKNEAR {tag} #{i} {found[i].Text}");
            }
        }
        if (fileName.Contains("lakebank") && HasArg("--hide-lakeprops"))
        {
            // 归因用：把湖岸一圈的候选件成组藏掉，看那两个黑方块/白圆柱是不是它们的。
            // --hide-lake=ShoreBank,SlopeRocks_ 可指定组；不带参时藏全部候选。
            string[] prefixes = { "ShoreBank", "Rock_", "SlopeRocks_", "LakeBank", "LakeBed" };
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg.StartsWith("--hide-lake=", System.StringComparison.Ordinal))
                    prefixes = arg["--hide-lake=".Length..].Split(',');
            }
            int hidden = 0;
            foreach (Node n in GetTree().Root.FindChildren("*", "MeshInstance3D", true, false))
            {
                string nm = n.Name.ToString();
                foreach (string p in prefixes)
                {
                    if (nm.StartsWith(p, System.StringComparison.Ordinal))
                    {
                        ((MeshInstance3D)n).Visible = false;
                        GD.Print($"HIDE_LAKE {nm}");
                        hidden++;
                        break;
                    }
                }
            }
            foreach (Node n in GetTree().Root.FindChildren("*", "MultiMeshInstance3D", true, false))
            {
                string nm = n.Name.ToString();
                foreach (string p in prefixes)
                    if (nm.StartsWith(p, System.StringComparison.Ordinal))
                    {
                        ((MultiMeshInstance3D)n).Visible = false;
                        GD.Print($"HIDE_LAKE multi {nm}");
                        hidden++;
                        break;
                    }
            }
            GD.Print($"HIDE_LAKE total={hidden}");
        }
        SaveShot(fileName);
    }

    private static void AdvanceTo(TimeManager clock, int targetMinute)
    {
        int step = targetMinute - clock.CurrentTime;
        if (step > 0)
            clock.AdvanceMinutes(step);
    }

    private static void FreezeSubtree(Node node)
    {
        node.SetProcess(false);
        node.SetProcessInput(false);
        node.SetPhysicsProcess(false);
        foreach (Node child in node.GetChildren())
            FreezeSubtree(child);
    }

    private async Task Settle()
    {
        await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    private bool _finalSink;

    /// <summary>S18 收口图统一落到 reports/blender-migration/final/（其余模式仍进 reports/）。</summary>
    private static string FinalShotPath(string fileName)
    {
        string dir = ProjectSettings.GlobalizePath("res://reports/blender-migration/final");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        return System.IO.Path.Combine(dir, fileName);
    }

    /// <summary>
    /// 显存归因：遍历场景所有 MeshInstance3D 的 surface 材质，按 albedo 贴图的资源路径分组，
    /// 打印"同一张图被多少个实例引用、每张图多大"。用来验证 glb 内嵌图集是否被复制多份。
    /// </summary>
    private void DumpAlbedoTextures()
    {
        var groups = new System.Collections.Generic.Dictionary<string, (int Uses, long Bytes, int W, int H)>();
        var meshes = new System.Collections.Generic.List<MeshInstance3D>();
        CollectMeshes(GetTree().Root, meshes);
        int surfaceCount = 0;
        foreach (MeshInstance3D mi in meshes)
        {
            if (mi.Mesh == null)
                continue;
            for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
            {
                surfaceCount++;
                Material? mat = mi.MaterialOverride ?? mi.Mesh.SurfaceGetMaterial(i);
                Texture2D? tex = (mat as StandardMaterial3D)?.AlbedoTexture;
                if (tex == null)
                    continue;
                string key = string.IsNullOrEmpty(tex.ResourcePath)
                    ? $"<embedded:{tex.GetInstanceId()}>"
                    : tex.ResourcePath;
                groups.TryGetValue(key, out var cur);
                groups[key] = (cur.Uses + 1, tex.GetImage()?.GetData().Length ?? 0,
                    tex.GetWidth(), tex.GetHeight());
            }
        }
        long total = 0;
        foreach (var kv in groups)
            total += kv.Value.Bytes;
        GD.Print($"P1PERF_TEX surfaces={surfaceCount} distinct_textures={groups.Count} cpu_bytes_mb={total / 1048576.0:F0}");
        foreach (var kv in System.Linq.Enumerable.Take(
            System.Linq.Enumerable.OrderByDescending(groups, g => g.Value.Bytes), 12))
        {
            GD.Print($"P1PERF_TEX   {kv.Key} uses={kv.Value.Uses} {kv.Value.W}x{kv.Value.H} " +
                $"{kv.Value.Bytes / 1048576.0:F1}MB(decoded)");
        }
    }

    /// <summary>
    /// draw call 归因：按父节点/祖父节点和节点名前缀统计可见 GeometryInstance3D 的 surface 数。
    /// 只读，用来定位 1227 dc 主要落在哪些构建组；不改变场景。
    /// </summary>
    private void DumpDrawCallHistory()
    {
        var byParent = new System.Collections.Generic.Dictionary<string, (int Meshes, int Surfaces, int Instances)>();
        var byPrefix = new System.Collections.Generic.Dictionary<string, (int Meshes, int Surfaces, int Instances)>();
        var shadowByParent = new System.Collections.Generic.Dictionary<string, (int Meshes, int Surfaces, int Instances)>();
        var nodes = new System.Collections.Generic.List<GeometryInstance3D>();
        CollectGeometryInstances(GetTree().Root, nodes);
        Camera3D? camera = GetViewport().GetCamera3D();
        int visibleNodes = 0;
        int frustumNodes = 0;
        foreach (GeometryInstance3D gi in nodes)
        {
            if (!gi.IsVisibleInTree())
                continue;
            visibleNodes++;
            int surfaces;
            int instances;
            if (gi is MeshInstance3D mi && mi.Mesh != null)
            {
                surfaces = mi.Mesh.GetSurfaceCount();
                instances = 1;
            }
            else if (gi is MultiMeshInstance3D mmi && mmi.Multimesh?.Mesh != null)
            {
                surfaces = mmi.Multimesh.Mesh.GetSurfaceCount();
                instances = mmi.Multimesh.InstanceCount;
            }
            else
            {
                continue;
            }
            if (surfaces <= 0)
                continue;

            Node? parent = gi.GetParent();
            string parentName = parent?.Name.ToString() ?? "?";
            string grandName = parent?.GetParent()?.Name.ToString() ?? "?";
            string parentKey = grandName + "/" + parentName;
            if (gi.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off)
                AddDrawGroup(shadowByParent, parentKey, surfaces, instances);

            if (camera != null && !IsAabbInFrustum(gi, camera))
                continue;
            frustumNodes++;
            AddDrawGroup(byParent, parentKey, surfaces, instances);

            string prefix = gi.Name.ToString();
            int underscore = prefix.IndexOf('_');
            if (underscore > 0)
                prefix = prefix.Substring(0, underscore);
            if (prefix.StartsWith("@", System.StringComparison.Ordinal))
                prefix = "<generated>";
            AddDrawGroup(byPrefix, prefix, surfaces, instances);
        }

        GD.Print($"P1DC_TOTAL groups={byParent.Count} prefixes={byPrefix.Count} " +
            $"visible={visibleNodes} frustum={frustumNodes} shadow_groups={shadowByParent.Count}");
        DumpDrawGroups("PARENT", byParent);
        DumpDrawGroups("PREFIX", byPrefix);
        DumpDrawGroups("SHADOW_PARENT", shadowByParent);
    }

    private static bool IsAabbInFrustum(GeometryInstance3D gi, Camera3D camera)
    {
        Aabb box = gi.GetAabb();
        Transform3D xform = gi.GlobalTransform;
        for (int i = 0; i < 8; i++)
        {
            var corner = new Vector3(
                (i & 1) == 0 ? box.Position.X : box.End.X,
                (i & 2) == 0 ? box.Position.Y : box.End.Y,
                (i & 4) == 0 ? box.Position.Z : box.End.Z);
            if (camera.IsPositionInFrustum(xform * corner))
                return true;
        }
        return false;
    }

    private static void AddDrawGroup(
        System.Collections.Generic.Dictionary<string, (int Meshes, int Surfaces, int Instances)> groups,
        string key, int surfaces, int instances)
    {
        groups.TryGetValue(key, out var cur);
        groups[key] = (cur.Meshes + 1, cur.Surfaces + surfaces, cur.Instances + instances);
    }

    private static void DumpDrawGroups(
        string tag,
        System.Collections.Generic.Dictionary<string, (int Meshes, int Surfaces, int Instances)> groups)
    {
        var rows = new System.Collections.Generic.List<
            System.Collections.Generic.KeyValuePair<string, (int Meshes, int Surfaces, int Instances)>>(groups);
        rows.Sort((a, b) => b.Value.Surfaces.CompareTo(a.Value.Surfaces));
        int printed = 0;
        foreach (var kv in rows)
        {
            if (printed++ >= 30)
                break;
            GD.Print($"P1DC_{tag} {kv.Key} meshes={kv.Value.Meshes} " +
                $"surfaces={kv.Value.Surfaces} instances={kv.Value.Instances}");
        }
    }

    private static void CollectGeometryInstances(Node node, System.Collections.Generic.List<GeometryInstance3D> sink)
    {
        if (node is GeometryInstance3D gi)
            sink.Add(gi);
        foreach (Node child in node.GetChildren())
            CollectGeometryInstances(child, sink);
    }

    private static void CollectMeshes(Node node, System.Collections.Generic.List<MeshInstance3D> sink)
    {
        if (node is MeshInstance3D mi)
            sink.Add(mi);
        foreach (Node child in node.GetChildren())
            CollectMeshes(child, sink);
    }

    private void SaveShot(string fileName)    {
        string path = _finalSink ? FinalShotPath(fileName) : ReportPaths.ShotFile(fileName);
        // Intel Arc + Vulkan 下 swapchain 回读会拿到滞后/局部未刷新的帧（表现为固定屏幕位的黑块），
        // 取图前强制一次全量重绘。
        RenderingServer.ForceDraw();
        Image image = GetViewport().GetTexture().GetImage();
        Error err = image.SavePng(path);
        int drawCalls = (int)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
        GD.Print(err == Error.Ok
            ? $"P1SITE_SHOT_SAVED {path} size={image.GetWidth()}x{image.GetHeight()} dc={drawCalls}"
            : $"P1SITE_SHOT_FAILED {err}");
    }
}
