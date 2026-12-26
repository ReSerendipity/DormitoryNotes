using System.Collections.Generic;
using Godot;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 昼夜光照循环。太阳角度/颜色/强度与雾气随游戏内时间变化，
    /// 夜间（LightsOut 前后）自动点亮路灯。压抑值通过 EnvironmentManager 另行叠加。
    ///
    /// Godot 迁移注记（P1c 第 9 批）：
    /// ① Unity Light（太阳）→ DirectionalLight3D：intensity→LightEnergy、
    ///    color→LightColor、transform.rotation→RotationDegrees（度制同源仓 Euler）；
    ///    查找 Unity GameObject.Find("DirectionalLight") → 场景树递归找第一个
    ///    DirectionalLight3D（spike 场景名为 SunLight，按类型找兼容两种名）。
    /// ② 雾与天空盒呈现：Unity RenderSettings/Material.SetFloat(_Exposure 等)
    ///    的渲染写回属 P1f 范围（迁移计划 P1f 明确含 DayNightLighting 重挂与
    ///    PPv2→WorldEnvironment 三档）——本批把昼夜基线雾密度/雾色/环境光色
    ///    写进 AtmosphereState 真源（美术 B 期口径本就是它合成），
    ///    环境呈现接线候 P1f，跨批不改数值曲线。
    /// ③ 路灯/走廊灯：Unity Light 收集（名含 Lamp/教学楼 + 子物体 Light）→
    ///    收集名含 Lamp/教学楼的节点子树中的 Light3D（OmniLight3D/SpotLight3D）；
    ///    距离分层（M5·B3 A案-1）保留：SmoothStep→Godot Mathf.SmoothStep 同名语义。
    /// ④ 夜景窗光：Unity Renderer.enabled → MeshInstance3D.Visible；
    ///    分组名 WGlowD/WGlowT/WGlowG 按名包含收集（同一套口径）。
    /// ⑤ FindObjectsOfType 收集 → 场景树递归遍历（自根向下，IncludeUnpublished 无对应，
    ///    inactive 节点 Godot 树中天然可见）；收集发生在 _Ready（对应 Unity Start）。
    /// ⑥ ResolveTierTarget 的 FindGameObjectWithTag("Player")/Camera.main 回退 →
    ///    SpawnAnchors.ResolvePlayerTransform（P1b 先例，组回退内置）；
    ///    相机回退不再需要（headless 无主相机玩家锚仍可用注册表）。
    /// ⑦ Time.deltaTime→_Process delta 参数；Mathf.InverseLerp/Lerp/SmoothStep 均同名等价。
    /// </summary>
    public partial class DayNightLighting : Node
    {
        [ExportGroup("太阳")]
        [Export] private float _maxSunIntensity = 1.15f;

        [ExportGroup("关键时间点（分钟）")]
        [Export] private int _dawnTime = 300;    // 05:00 破晓开始
        [Export] private int _dawnEnd = 420;     // 07:00 晨雾散尽（早自习前转晴）
        [Export] private int _noonTime = 720;   // 12:00 正午
        [Export] private int _duskTime = 1080;  // 18:00 黄昏
        [Export] private int _nightTime = 1260;  // 21:00 夜幕
        // M7BK：白天档→黄昏档的过渡长度（分钟）。原来 18:00 一到 ambient/fog/skyTint
        // 从白天档整帧跳到黄昏档，`--p22-duskpair` 里是肉眼可见的「拉幕」；
        // 现在在 [_duskTime - _duskBlendMinutes, _duskTime) 内平滑推到黄昏 t=0 的值，
        // 1080 进黄昏分支时数值连续（黄昏分支 t=0 就是这三个常量）。
        [Export] private int _duskBlendMinutes = 45;  // 17:15 起暖、18:00 接上黄昏档

        [ExportGroup("雾气")]
        [Export] private float _dayFogDensity = 0.004f;
        [Export] private float _nightFogDensity = 0.013f;

        [ExportGroup("路灯")]
        [Export] private float _streetlightIntensity = 1.6f;
        [Export] private string _streetlightNameContains = "Lamp";
        [Export] private string _lightChildName = "Light";

        [ExportGroup("教学楼走廊灯（C.5 分组开关）")]
        [Export] private float _corridorLightIntensity = 0.85f;
        [Export] private string _corridorLightNameContains = "教学楼";
        [Export] private string _corridorLightChildName = "Light";

        [ExportGroup("夜景窗光（E1/E3）：按组开关 MeshInstance3D.Visible，不改材质")]
        [Export] private string _windowGlowDormContains = "WGlowD";
        [Export] private string _windowGlowTeachContains = "WGlowT";
        [Export] private string _windowGlowGateContains = "WGlowG";
        // M7BL：亮窗起亮错开的总宽度（分钟）。0 = 退回「整组 18:00 同点亮」的老口径。
        [Export] private int _windowStaggerMinutes = 18;

        [ExportGroup("氛围基线（美术 B 期）：写入 AtmosphereState，由 EnvironmentManager 合成")]
        [Export] private Color _dayFogColor = new Color(0.56f, 0.66f, 0.80f, 1f);
        [Export] private Color _duskFogColor = new Color(0.55f, 0.37f, 0.27f, 1f);
        [Export] private Color _nightFogColor = new Color(0.07f, 0.09f, 0.13f, 1f);
        [Export] private Color _dayAmbientColor = new Color(0.42f, 0.50f, 0.62f, 1f);
        [Export] private Color _duskAmbientColor = new Color(0.40f, 0.37f, 0.34f, 1f);
        // V4b B1a（温和档，2026-12-25 确认）：原 (0.17,0.20,0.27) 在 AgX+对比+暗角下
        // 把夜间地面压成死黑（15/17 机位地面 dark<32 达 64%/75%）。抬到 (0.26,0.30,0.40)，
        // 只取这一档，不再叠加 EnvironmentManager 的 ambient ×1.2–1.4（B1b 不做）。
        [Export] private Color _nightAmbientColor = new Color(0.26f, 0.30f, 0.40f, 1f);
        // P11-10：黎明专用暖环境色。原口径是 night→day 线性插值，05:50 的楼体拿到的
        // 还是偏蓝的夜环境（0.27/0.33/0.42），墙面读成冷灰；这里在 05:00–07:00 段叠一层
        // 随日出衰减的暖色，明度基本不动，只挪色温（不碰正午/黄昏/夜）。
        [Export] private Color _dawnAmbientColor = new Color(0.44f, 0.33f, 0.26f, 1f);
        [Export] private Color _dawnSkyTint = new Color(0.62f, 0.44f, 0.46f, 1f);

        [ExportGroup("天空（美术 B 期）：三档分档色写回纯色背景（P1f A 块渲染写回）")]
        [Export] private float _daySkyExposure = 1.15f;
        // V4b B1a：夜空背景能量 0.15→0.28（原值让天球本身接近纯黑，星点以外全死）。
        [Export] private float _nightSkyExposure = 0.28f;
        [Export] private float _dayAtmosphereThickness = 0.95f;
        [Export] private float _nightAtmosphereThickness = 0.60f;
        [Export] private Color _daySkyTint = new Color(0.55f, 0.66f, 0.80f, 1f);
        [Export] private Color _duskSkyTint = new Color(0.76f, 0.55f, 0.40f, 1f);
        [Export] private Color _nightSkyTint = new Color(0.12f, 0.16f, 0.30f, 1f);

        // V4c C1（2026-12-25 确认：保留但大幅减弱）：18:00 太阳周围的暗斑/硬边色带
        // 主因是流星烟带的近黑烟芯（smokeCol≈0.010）叠在橙红破口与石板灰 storm 之间。
        // 这里只按「峰值」收口——白天/夜里 warm=0，三个上限都不生效，故昼夜读数不动。
        [ExportGroup("V4c 黄昏暗斑（C1）：流星烟带 / 压城 / 云量上限")]
        [Export] private float _v4cDuskMeteorPeak = 0.45f;   // 原 1.0
        [Export] private float _v4cDuskStormPeak = 0.45f;    // 原 0.72
        [Export] private float _v4cCloudCoverMax = 0.85f;    // 原 0.97

        /// <summary>
        /// P10 组 1 时段化：全局 AgX 曝光 1.0 会把 05:40 破晓压成近夜、正午又偏灰。
        /// 按分钟给曝光/对比曲线（关键帧线性插值），其余调色仍由 VisualEnvironment 统一给；
        /// 只在 DayNightLighting 里覆盖这两个值，不新增材质或资产。
        /// 关键帧：夜晚 1.20 / 05:45 破晓峰值 1.75 / 07:00 常态 1.00 / 12:00 压到 0.90 /
        /// 18:00 黄昏 1.05 / 21:00 入夜 1.20；对比在破晓与夜间降到 1.08–1.10，避免压黑。
        /// </summary>
        private static readonly int[] _gradingMinutes = { 0, 300, 345, 420, 720, 990, 1080, 1260, 1440 };
        // V4b B1a：夜段四个关键帧微升（0:00 / 05:00 / 21:00 / 24:00），白昼与破晓峰值不动；
        // 全部留在 AUD-702 的 (0.5, 2.0) 区间内。21:00 起入夜提亮、24:00 与 0:00 连续。
        private static readonly float[] _gradingExposure = { 1.38f, 1.26f, 1.75f, 1.00f, 0.95f, 0.94f, 1.15f, 1.32f, 1.38f };
        // 2026-12-19 外观审查「全局昼间背光面偏黑」：白昼段对比 1.18–1.26 在 AgX 下把只有环境光
        // 的背光面压成近黑（实测阴影白墙 13/255）。探针（13:00 V6 机位、冻结 EnvironmentManager）
        // 对比 1.198→1.06 后 5% 分位 67→74、亮部 95% 分位 185→178：阴影抬头、高光不炸。
        // 白昼段（420..1080）统一下调约 0.10，仍 >1.0（AUD-702）。
        private static readonly float[] _gradingContrast = { 1.08f, 1.08f, 1.08f, 1.10f, 1.06f, 1.12f, 1.10f, 1.08f, 1.08f };

        // M5·B3 A案-1 夜间点光距离分层（纯观感/性能，零玩法语义——光照强度从来不是判定输入）：
        // 户外可亮点光是最大点光池；近距离圈满强度、圈外平滑熄灭，中间 SmoothStep 防跳变。
        // 走廊灯本批刻意不分层：室内灯数量小、可见范围天然被墙挡，动它收益低还引入穿门观感问题。
        [ExportGroup("夜间点光距离分层（M5·B3 A案-1）")]
        [Export] private float _streetlightNearDistance = 15f;   // 圈内满强度
        [Export] private float _streetlightFarCutoff = 28f;      // 圈外熄灭（中间平滑衰减；P14 收 2m 换高档帧率）
        [Export] private float _tierInterval = 0.2f;             // 跟随玩家的节流向下界（秒）
        private bool _streetlightsOn;
        /// <summary>
        /// 路灯灯头发光材质（GeometryKit.Glow("LampGlow")，全部灯头共享同一实例）。
        /// 源仓 DayNightLighting 只写 Light.intensity；spike 灯头与光晕合并为一个
        /// 发光盒，故白昼需显式关 Emission（保留灯杆/灯头几何），夜间恢复。
        /// </summary>
        private StandardMaterial3D? _lampGlowMaterial;

        /// <summary>
        /// 贴地雾贴片（spike BuildFogParticles 的 ExtFog_Ground_Playground）。终版复验 #2：
        /// 白昼草地上的白色模糊圆斑不是灯头（Emission 已关），是这块雾粒子。
        /// 源仓 ground fog 常开、无昼夜控制；spike 把它摆在主干道路灯旁，按用户口径
        /// 与灯头共用昼夜开关（观感修正，非源仓直译）。
        /// </summary>
        private List<GpuParticles3D> _groundFog = new();
        private float _tierTimer;

        /// <summary>
        /// P15 灯下地面光斑（返工口径）：每盏非坏灯一个水平光斑面片
        /// （&lt;灯名&gt;_Pool，QuadMesh + LampPool.gdshader 加色，与灯头同级）。
        /// 白天随路灯一起隐藏（Visible）；夜里按对应灯的距离分层系数写
        /// instance uniform pool_strength = base × factor，灯全灭写 0。
        /// </summary>
        private List<MeshInstance3D> _lampPools = new();
        private List<float> _lampPoolBaseEnergy = new();
        // V4b B4：per-lamp 色温（暖→冷四档，按序号取模）——与 pool_strength 同源确定性，
        // 不用 Random；只影响贴地光斑，不改灯头材质/数量。
        private List<Vector3> _lampPoolTint = new();

        /// <summary>P15 光斑基准强度：贴地抬高到 y=0.09 后 0.4→地面 63 偏亮，下压到 0.28 目标 48–54。</summary>
        private const float LampPoolBaseStrength = 0.45f;

        /// <summary>
        /// V4b B4：距离分层系数地板。原系数 SmoothStep(1→0) 在 28m 处归零，固定机位下
        /// 稍远的灯池整片消失（17 机位最近 Lamp_00 26.7m 只剩 0.019）。加常数地板后远灯
        /// 保留基础光斑（峰值 = base×jitter×floor），不让画面远处整片死黑。
        /// </summary>
        private const float LampPoolFloor = 0.30f;

        private DirectionalLight3D? _sun;
        private WorldEnvironment? _skyEnvironment;
        private List<Light3D> _streetLights = new();
        private List<Light3D> _corridorLights = new();
        private Node3D? _duskLitWindows;
        private OmniLight3D? _duskFill;
        private OmniLight3D? _duskCoolFill;
        private OmniLight3D? _duskPlazaFill;
        /// <summary>M7BD：窗玻璃共享材质（Vis_WinGlassBatch 的 MaterialOverride），
        /// 黄昏反照由 ApplySkybox 的 warm 权重写 dusk_mix，避免再刷一层时间曲线。</summary>
        private ShaderMaterial? _windowGlassMaterial;
        private List<MeshInstance3D> _dormWindowGlow = new();
        private List<MeshInstance3D> _teachWindowGlow = new();
        private List<MeshInstance3D> _gateWindowGlow = new();
        private int _lastMinute = -1;

        public override void _Ready()
        {
            // S18-P1①：场景已建完（本节点在 BuildCampus 之后挂载），先把贴地装饰层
            // 从阴影 pass 里摘掉，再收灯。见 FlatShadowPolicy。
            FlatShadowPolicy.Apply(GetTree().Root);
            CollectSun();
            CollectStreetlights();
            CollectCorridorLights();
            CollectWindowGlow();
            CollectGroundFog();
            Refresh();
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<TimeChangedEvent>(OnTimeChanged);
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<TimeChangedEvent>(OnTimeChanged);
        }

        private void OnTimeChanged(TimeChangedEvent e)
        {
            if (e.CurrentTime == _lastMinute)
                return;

            _lastMinute = e.CurrentTime;
            Refresh();
        }

        // —— 收集（Unity FindObjectsOfType 按名收集 → 场景树递归，注记⑤）——

        private void CollectSun()
        {
            _sun = FindDescendantByType<DirectionalLight3D>(GetTree().Root);
            _skyEnvironment = FindDescendantByType<WorldEnvironment>(GetTree().Root);
        }

        private void CollectStreetlights()
        {
            _streetLights = CollectLightsByName(_streetlightNameContains, _lightChildName);
            // 灯头发光材质：取路灯规范名「…Lamp…_Head」的共享 Glow 实例。
            // M7Z（ff07183）给校门矮门柱加了自发光片「SouthGate_PostL_Lamp」——旧判据只查
            // 名字含 Lamp，会先命中它：结果路灯灯头白昼不熄、门柱灯反被当成路灯开关。
            // 路灯灯头几何统一以 _Head 结尾（Lamp_00_Head…），门柱灯不满足，故用后辍收口。
            _lampGlowMaterial = FindLampGlowRecursive(GetTree().Root);
            // P15：灯下光斑与路灯配对（坏灯本就没有 pool，配不上对的自然跳过）。
            CollectLampPools();
        }

        /// <summary>
        /// P15 光斑收集：按名字递归收所有以 _Pool 结尾的 Decal（更稳的做法），
        /// 再按灯的父灯头名（&lt;灯名&gt;_Head 去后缀）与 pool 名（&lt;灯名&gt;_Pool）配对；
        /// 配不上就跳过，不抛异常。顺序与 _streetLights 一致，供分层逐位缩放。
        /// </summary>
        private void CollectLampPools()
        {
            _lampPools.Clear();
            _lampPoolBaseEnergy.Clear();
            var pools = new Dictionary<string, MeshInstance3D>();
            CollectLampPoolsRecursive(GetTree().Root, pools);
            foreach (Light3D light in _streetLights)
            {
                string lampName = light.GetParent()?.Name.ToString() ?? string.Empty;
                if (lampName.EndsWith("_Head"))
                    lampName = lampName[..^"_Head".Length];
                if (lampName.Length == 0 || !pools.TryGetValue(lampName, out MeshInstance3D? pool))
                    continue;
                _lampPools.Add(pool);
                int lampIndex = _lampPools.Count - 1;
                _lampPoolBaseEnergy.Add(LampPoolBaseStrength * LampPoolJitter(lampIndex));
                Vector3 tint = LampPoolTintFor(lampIndex);
                _lampPoolTint.Add(tint);
                pool.SetInstanceShaderParameter("pool_tint", tint);
            }
        }

        /// <summary>V4b B4：per-lamp 确定性强度抖动（0.85–1.15，5 档），按灯序号取模。</summary>
        private static float LampPoolJitter(int index)
        {
            int step = (index * 7) % 5;        // 0..4，互质步长让相邻灯不同档
            return 0.85f + 0.075f * step;      // 0.85 / 0.925 / 1.00 / 1.075 / 1.15
        }

        /// <summary>V4b B4：per-lamp 色温（暖→冷四档），按灯序号取模；叠乘在 pool_color 上。</summary>
        private static Vector3 LampPoolTintFor(int index)
        {
            int step = (index * 5) % 4;
            return step switch
            {
                0 => new Vector3(1.06f, 0.97f, 0.86f),   // 暖
                1 => new Vector3(1.02f, 0.99f, 0.93f),
                2 => new Vector3(0.98f, 1.00f, 1.05f),
                _ => new Vector3(0.94f, 0.98f, 1.09f),    // 冷
            };
        }

        private static void CollectLampPoolsRecursive(Node node, Dictionary<string, MeshInstance3D> pools)
        {
            if (node is MeshInstance3D poolMesh && node.Name.ToString().EndsWith("_Pool"))
                pools[node.Name.ToString()[..^"_Pool".Length]] = poolMesh;
            foreach (Node child in node.GetChildren())
                CollectLampPoolsRecursive(child, pools);
        }

        private static StandardMaterial3D? FindLampGlowRecursive(Node node)
        {
            string name = node.Name.ToString();

            // S17：路灯换成 glb 后，灯头壳（_Head）是不发光白瓷，唯一发光面是灯罩 _Glass。
            if (node is MeshInstance3D mesh && name.Contains("Lamp") && name.EndsWith("_Glass")
                && mesh.MaterialOverride is StandardMaterial3D mat && mat.EmissionEnabled)
                return mat;
            foreach (var child in node.GetChildren())
            {
                if (child is Node n)
                {
                    StandardMaterial3D? found = FindLampGlowRecursive(n);
                    if (found != null)
                        return found;
                }
            }
            return null;
        }

        /// <summary>
        /// 贴地雾贴片收集（终版复验 #2）：节点名含 ExtFog 的 GpuParticles3D。
        /// 与灯头共用昼夜开关——白昼隐藏（不然草地上留一块白色模糊圆斑），夜间恢复。
        /// </summary>
        private void CollectGroundFog()
        {
            _groundFog = new List<GpuParticles3D>();
            CollectGroundFogRecursive(GetTree().Root);
        }

        private void CollectGroundFogRecursive(Node node)
        {
            if (node is GpuParticles3D fog && node.Name.ToString().Contains("ExtFog"))
            {
                _groundFog.Add(fog);
            }

            foreach (var child in node.GetChildren())
            {
                if (child is Node n)
                    CollectGroundFogRecursive(n);
            }
        }

        /// <summary>
        /// C.5 分组开关（2026-10-11）：收集教学楼走廊吊灯（名字含"教学楼"且子树含灯）。
        /// 与路灯（"Lamp"）分两组——室内灯不参与路灯逻辑，避免白天进楼全黑；
        /// 按 AreaKind 语义独立管理：白天关（自然采光）、夜间开（守卫夜巡需照明）。
        /// </summary>
        private void CollectCorridorLights()
        {
            _corridorLights = CollectLightsByName(_corridorLightNameContains, _corridorLightChildName);
        }

        private List<Light3D> CollectLightsByName(string nameContains, string childLightName)
        {
            var found = new List<Light3D>();
            CollectLightsRecursive(GetTree().Root, nameContains, childLightName, found);
            return found;
        }

        private static void CollectLightsRecursive(Node node, string nameContains,
            string childLightName, List<Light3D> found)
        {
            // Unity：外层物体名含 nameContains，且存在名含 childLightName 的子物体带 Light 组件
            if (node.Name.ToString().Contains(nameContains))
            {
                CollectChildLights(node, childLightName, found);
            }

            foreach (var child in node.GetChildren())
            {
                if (child is Node n)
                    CollectLightsRecursive(n, nameContains, childLightName, found);
            }
        }

        private static void CollectChildLights(Node parent, string childLightName, List<Light3D> found)
        {
            foreach (var child in parent.GetChildren())
            {
                if (child is Node n)
                {
                    // 源仓用 transform.Find("Light") 的**精确子物体名**匹配：
                    // 坏灯子物体名 "LightOff" 因此不会被收集、夜里真不亮。
                    // Godot 侧同步为精确名（此前 Contains 会把 LightOff 也当路灯收进来）。
                    if (n is Light3D light && n.Name.ToString() == childLightName)
                        found.Add(light);
                    else
                        CollectChildLights(n, childLightName, found);
                }
            }
        }

        /// <summary>
        /// E1 夜景窗光收集：搭建工具只给"被抽亮"的窗生成覆盖片，名字前缀 WGlowD_/WGlowT_
        /// 就是分组凭证（正/背面同组，故按"包含"而非"相等"匹配）。
        /// 与路灯/走廊灯同一套按名收集的路子——不做节点引用接线，
        /// 免得每次改动都要重跑 Setup 才生效。
        /// </summary>
        private void CollectWindowGlow()
        {
            _dormWindowGlow = new List<MeshInstance3D>();
            _teachWindowGlow = new List<MeshInstance3D>();
            _gateWindowGlow = new List<MeshInstance3D>();
            CollectWindowGlowRecursive(GetTree().Root,
                _dormWindowGlow, _teachWindowGlow, _gateWindowGlow);
        }

        private void CollectWindowGlowRecursive(Node node,
            List<MeshInstance3D> dorm, List<MeshInstance3D> teach, List<MeshInstance3D> gate)
        {
            string name = node.Name.ToString();
            if (node is MeshInstance3D mesh)
            {
                if (name.Contains(_windowGlowDormContains))
                    dorm.Add(mesh);
                else if (name.Contains(_windowGlowTeachContains))
                    teach.Add(mesh);
                else if (name.Contains(_windowGlowGateContains))
                    gate.Add(mesh);
            }

            foreach (var child in node.GetChildren())
            {
                if (child is Node n)
                    CollectWindowGlowRecursive(n, dorm, teach, gate);
            }
        }

        // —— 时段曲线（分档纯直迁：深夜/晨间过渡/白天/黄昏过渡/夜）——

        /// <summary>
        /// 根据当前时刻计算光照状态。dusk→night 之间为过渡带。
        /// </summary>
        private void Refresh()
        {
            GameManager? gm = GameManager.Instance;
            if (gm == null || gm.Time == null)
                return;

            int minute = gm.Time.CurrentTime;
            float sunStrength;
            float fogDensity;
            bool streetlightsOn;
            Color fogColor;
            Color ambientColor;
            Color skyTint;

            if (minute < _dawnTime || minute >= _nightTime)
            {
                // 深夜
                sunStrength = 0f;
                fogDensity = _nightFogDensity;
                streetlightsOn = true;
                fogColor = _nightFogColor;
                ambientColor = _nightAmbientColor;
                skyTint = _nightSkyTint;
            }
            else if (minute < _dawnEnd)
            {
                // 晨间过渡 05:00→07:00：太阳抬升、浓雾逐步消散至白天基线
                // 缺陷 6（2026-11-07）：线性满档会让低角度晨光把立面冲成米白，
                // 改为平方缓升（07:00 t=1 仍连续到白天 1.0）；正午/夜间曲线不动，
                // D6 Bloom 保持原参数（不清 Bloom、不改夜间档）。
                float t = Mathf.InverseLerp(_dawnTime, _dawnEnd, minute);
                sunStrength = Mathf.Lerp(0.05f, 1f, t * t);
                fogDensity = Mathf.Lerp(_nightFogDensity, _dayFogDensity, t);
                streetlightsOn = minute < _dawnEnd - 30;
                fogColor = _nightFogColor.Lerp(_dayFogColor, t);
                ambientColor = _nightAmbientColor.Lerp(_dayAmbientColor, t);
                skyTint = _nightSkyTint.Lerp(_daySkyTint, t);
                // P11-10：破晓暖色（权重随日出衰减，07:00 归零，保证与白天档连续）
                float dawnWarm = (1f - t) * 0.50f;
                ambientColor = ambientColor.Lerp(_dawnAmbientColor, dawnWarm);
                skyTint = skyTint.Lerp(_dawnSkyTint, dawnWarm);
            }
            else if (minute < _duskTime)
            {
                // 白天
                sunStrength = 1f;
                fogDensity = _dayFogDensity;
                streetlightsOn = false;
                fogColor = _dayFogColor;
                ambientColor = _dayAmbientColor;
                skyTint = _daySkyTint;
            }
            else if (minute < _nightTime)
            {
                // 黄昏→夜幕（橙红渐暗）：前半段白天→黄昏暖调，后半段黄昏→夜
                float t = Mathf.InverseLerp(_duskTime, _nightTime, minute);
                sunStrength = Mathf.Lerp(1f, 0f, t);
                fogDensity = Mathf.Lerp(_dayFogDensity, _nightFogDensity, t);
                streetlightsOn = t > 0.4f;
                // M7BK：原来 t=0（18:00 那一帧）直接跳到黄昏档三色，17:59→18:00 是
                // 一分钟内的「拉幕」。现在进黄昏的头 _duskBlendMinutes 分钟从白天档推到
                // 黄昏档——1080 的取值等于白天档（与 1079 连续），18:30 才到黄昏档，
                // 再按原节奏走向夜。为什么不在 1080 之前就转暖：17:50 的机位（校门/立面）
                // 全靠环境光撑着，提前转暖会把下部压成一片橙黑（本轮判废的 A 方案）。
                float span = _duskBlendMinutes / (float)(_nightTime - _duskTime);
                float s1 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp(span <= 0f ? 1f : t / span, 0f, 1f));
                float s2 = Mathf.Clamp(span >= 1f ? 0f : (t - span) / (1f - span), 0f, 1f);
                fogColor = s1 < 1f
                    ? _dayFogColor.Lerp(_duskFogColor, s1)
                    : _duskFogColor.Lerp(_nightFogColor, s2);
                ambientColor = s1 < 1f
                    ? _dayAmbientColor.Lerp(_duskAmbientColor, s1)
                    : _duskAmbientColor.Lerp(_nightAmbientColor, s2);
                skyTint = s1 < 1f
                    ? _daySkyTint.Lerp(_duskSkyTint, s1)
                    : _duskSkyTint.Lerp(_nightSkyTint, s2);
            }
            else
            {
                sunStrength = 0f;
                fogDensity = _nightFogDensity;
                streetlightsOn = true;
                fogColor = _nightFogColor;
                ambientColor = _nightAmbientColor;
                skyTint = _nightSkyTint;
            }

            ApplySun(minute, sunStrength);
            ApplyFog(fogDensity);

            // 氛围基线（美术 B 期）：颜色分量与雾密度同路进 AtmosphereState，
            // 总合成在 EnvironmentManager——压抑值插值目标是这些基线而非写死的常量
            AtmosphereState.BaselineFogColor = fogColor;
            AtmosphereState.BaselineAmbientColor = ambientColor;
            ApplySkybox(minute, sunStrength, skyTint);
            ApplyGrading(minute);

            ApplyStreetlights(streetlightsOn);
            ApplyCorridorLights(streetlightsOn);
            ApplyWindowGlow(minute);
        }

        /// <summary>
        /// 时段曝光/对比写回（P10 组 1 时段化）。关键帧线性插值，边界与
        /// _dawnTime/_dawnEnd/_duskTime/_nightTime 对齐；headless / 无环境时直接跳过。
        /// </summary>
        private void ApplyGrading(int minute)
        {
            if (_skyEnvironment?.Environment is not Godot.Environment env)
                return;

            int index = 0;
            while (index < _gradingMinutes.Length - 2 && minute > _gradingMinutes[index + 1])
                index++;

            int from = _gradingMinutes[index];
            int to = _gradingMinutes[index + 1];
            float t = to == from ? 0f : Mathf.Clamp((minute - from) / (float)(to - from), 0f, 1f);

            env.TonemapExposure = Mathf.Lerp(_gradingExposure[index], _gradingExposure[index + 1], t);
            env.AdjustmentContrast = Mathf.Lerp(_gradingContrast[index], _gradingContrast[index + 1], t);
        }

        /// <summary>
        /// 天空分档写回（P1f A 块渲染写回，源仓 ApplySkybox 直译）：
        /// Unity Procedural 天空盒插参的 Godot 对应——
        /// - _SkyTint → 纯色背景 BackgroundColor（三档分档色照搬；spike 场景
        ///   BGMode.Color 的天空色承载，不做新天空方案）
        /// - _Exposure → BackgroundEnergyMultiplier（背景能量倍率≈曝光，1.15/0.18 直译）
        /// - _AtmosphereThickness：纯色背景无大气厚度对应项——**注记留空**候
        ///   P2 天空方案拍板（用户口径：Unity 材质插参无对应项不臆造数值）
        /// </summary>
        private void ApplySkybox(int minute, float sunStrength, Color tint)
        {
            if (_skyEnvironment?.Environment is not Godot.Environment env)
                return;

            // 保留原有纯色写回：加载失败时 BGMode 回退到 Color，P1a 既有色彩断言读的
            // 也是这两个属性，因此天空升级不对旧判据做破坏性改动。
            env.BackgroundColor = tint;
            env.BackgroundEnergyMultiplier =
                Mathf.Lerp(_nightSkyExposure, _daySkyExposure, sunStrength);

            if (env.Sky?.SkyMaterial is not ShaderMaterial skyMat)
                return;

            // P9-A1：晨/昏暖色权重。清晨 05:00–07:00；黄昏提前到 16:00 起暖、
            // 18:30 见顶后回落——17:40 的固定机位要能看见暖橙，而不是正午蓝。
            // 只影响天空，不改太阳/雾/环境光既有数值。
            float dawnWarm = minute >= _dawnTime && minute <= _dawnEnd
                ? Mathf.Sin(Mathf.Pi * Mathf.InverseLerp(_dawnTime, _dawnEnd, minute))
                : 0f;
            float duskWarm = 0f;
            if (minute >= _duskTime - 120 && minute <= _nightTime)
            {
                duskWarm = minute <= _duskTime
                    ? Mathf.SmoothStep(0f, 1f,
                        Mathf.InverseLerp(_duskTime - 180, _duskTime - 30, minute))
                    : 1f - Mathf.SmoothStep(0f, 1f,
                        Mathf.InverseLerp(_duskTime, _nightTime, minute));
            }
            float warm = Mathf.Max(dawnWarm, duskWarm);
            if (_duskFill == null || !IsInstanceValid(_duskFill))
                _duskFill = GetTree().Root.FindChild("DuskFacadeFill", true, false) as OmniLight3D;
            if (_duskFill != null)
                _duskFill.LightEnergy = warm * 0.78f;
            if (_duskCoolFill == null || !IsInstanceValid(_duskCoolFill))
                _duskCoolFill = GetTree().Root.FindChild("DuskFacadeCool", true, false) as OmniLight3D;
            if (_duskCoolFill != null)
                _duskCoolFill.LightEnergy = warm * 0.70f;
            if (_duskPlazaFill == null || !IsInstanceValid(_duskPlazaFill))
                _duskPlazaFill = GetTree().Root.FindChild("DuskPlazaFill", true, false) as OmniLight3D;
            if (_duskPlazaFill != null)
                _duskPlazaFill.LightEnergy = warm * 0.26f;
            // 黄昏天光不再按正午的 1.15 倍背景能量打亮：参考图的暗云层要压住上半屏。
            env.BackgroundEnergyMultiplier *= 1f - 0.20f * warm;
            // V4b B1c：夜段把月亮从「纯视觉贴片」变成「天光贡献」——抬高夜空 zenith/horizon
            // 与天空背景能量（等效无方向光的月光提亮，不新增 DirectionalLight，AUD-492 不动）。
            // nightFade 已在本函数下方计算，这里先算出来给背景能量用。
            float nightFadeForEnergy = Mathf.Clamp((0.08f - sunStrength) / 0.08f, 0f, 1f);
            env.BackgroundEnergyMultiplier *= 1f + 0.30f * nightFadeForEnergy;

            // 黄昏亮窗：白天关，warm 起来后开；独立于 WGlow 旧计数。
            // M7BJ：黄昏这一批现在是「WGlow 同一批窗格里的子集」，两组会在 18:00 之后
            // 共面重合（warm 到 19:30 左右才降到 0.18 以下），所以黄昏组只开到入夜窗光
            // 接管那一刻为止：1080 起交给 WGlow 全套，避免同位置两片 z-fighting 闪。
            if (_duskLitWindows == null || !IsInstanceValid(_duskLitWindows))
                _duskLitWindows = GetTree().Root.FindChild("DuskLitWindows", true, false)
                    as Node3D;
            if (_duskLitWindows != null)
                _duskLitWindows.Visible =
                    warm > 0.18f && minute < GameConstants.WindowGlowOnMinute;
            // 天空用自己的调色板，不再直接复用 BackgroundColor 的分档色：
            // 夜间深蓝、白天饱和蓝、晨/昏暖橙地平线；tint 只保留给 BackgroundColor
            // 回退与 P1a 兼容断言。
            float day = Mathf.Clamp((sunStrength - 0.15f) / 0.65f, 0f, 1f);
            day *= 1f - 0.88f * warm;
            Color zenith = new Color(0.015f, 0.030f, 0.090f)
                .Lerp(new Color(0.13f, 0.34f, 0.68f), day);
            Color horizon = new Color(0.050f, 0.080f, 0.160f)
                .Lerp(new Color(0.62f, 0.78f, 0.94f), day);
            Color horizonAway = new Color(0.030f, 0.050f, 0.110f)
                .Lerp(new Color(0.36f, 0.50f, 0.70f), day);
            horizon = horizon.Lerp(new Color(1.00f, 0.34f, 0.16f), warm * 0.85f);
            horizonAway = horizonAway.Lerp(new Color(0.060f, 0.058f, 0.055f), warm);
            // M4：黄昏天顶压成暗蓝灰（参考图上半部几乎是石板色），避免整片粉蓝天。
            zenith = zenith.Lerp(new Color(0.045f, 0.043f, 0.040f), warm * 0.95f);

            // DirectionalLight3D 的 -Z 是照射方向，太阳在天球上的方向是 +Z。
            Vector3 sunDir = _sun != null
                ? _sun.GlobalTransform.Basis.Z.Normalized()
                : new Vector3(0f, 0.35f, 0.94f);
            Color sunColor = _sun?.LightColor ?? new Color(1f, 0.85f, 0.65f);

            skyMat.SetShaderParameter("zenith_color", ToVec3(zenith));
            skyMat.SetShaderParameter("horizon_color", ToVec3(horizon));
            skyMat.SetShaderParameter("horizon_away_color", ToVec3(horizonAway));
            skyMat.SetShaderParameter("sun_dir", sunDir);
            skyMat.SetShaderParameter("sun_color", ToVec3(sunColor));
            skyMat.SetShaderParameter("sun_energy", sunStrength);
            // 构图光位：从黄昏机位看，教学楼在 (-14,0,-60)，破口压在楼后偏右；
            // 与真实太阳方位解耦，只负责云洞和地平线暖光。
            skyMat.SetShaderParameter("glow_dir",
                new Vector3(-0.19f, 0.12f, -0.975f).Normalized());
            skyMat.SetShaderParameter("glow_strength", warm);
            skyMat.SetShaderParameter("glow_color", ToVec3(new Color(1.00f, 0.42f, 0.12f)));
            float nightFade = Mathf.Clamp((0.08f - sunStrength) / 0.08f, 0f, 1f);
            // V4b B1c：月光色按 nightFade 叠进天顶/地平线（权重 0.6，避免洗掉星点与夜色基调）；
            // horizonAway 同步抬一点，否则背光面与地平线会出现台阶。
            Color moonZenith = new Color(0.045f, 0.070f, 0.150f);
            Color moonHorizon = new Color(0.110f, 0.140f, 0.240f);
            Color moonHorizonAway = new Color(0.070f, 0.095f, 0.170f);
            zenith = zenith.Lerp(moonZenith, nightFade * 0.60f);
            horizon = horizon.Lerp(moonHorizon, nightFade * 0.60f);
            horizonAway = horizonAway.Lerp(moonHorizonAway, nightFade * 0.60f);
            skyMat.SetShaderParameter("night_factor", nightFade);
            skyMat.SetShaderParameter("moon_dir",
                new Vector3(-0.45f, 0.60f, 0.70f).Normalized());
            skyMat.SetShaderParameter("moon_energy", nightFade);
            // M7BD：黄昏窗面反照。M7BC 的玻璃只有天光渐变 + 常量自发光，17:50 读成
            // 一排冷蓝屏；参考图的窗是暖天台翻进玻璃（上沿橙、下沿暗）。
            // 与天空同一份 warm 权重驱动，白昼/夜里 warm=0 自动回落，不改昼夜曲线。
            if (_windowGlassMaterial == null || !IsInstanceValid(_windowGlassMaterial))
            {
                _windowGlassMaterial = GetTree().Root.FindChild("Vis_WinGlassBatch", true, false)
                    is MeshInstance3D glassBatch
                    && glassBatch.MaterialOverride is ShaderMaterial glassMat
                        ? glassMat
                        : null;
            }
            if (_windowGlassMaterial != null)
                _windowGlassMaterial.SetShaderParameter("dusk_mix", warm * 0.85f);
            // M4：黄昏云量压城（参考图是厚云层）；白天维持薄云，夜间回落到中低。
            // V4c C1：上限 0.97→_v4cCloudCoverMax（0.85），只在黄昏越顶时收紧。
            float cloudCover = 0.34f + 0.10f * sunStrength + 0.86f * warm;
            skyMat.SetShaderParameter("cloud_cover",
                Mathf.Clamp(cloudCover, 0.18f, _v4cCloudCoverMax));
            // V4c C1：storm 峰值 0.72→_v4cDuskStormPeak（0.45），减轻石板灰脏底与硬边。
            skyMat.SetShaderParameter("storm_mix",
                Mathf.Clamp(warm * _v4cDuskStormPeak, 0f, _v4cDuskStormPeak));
            // 流星烟带只在黄昏出现；移动端的 meteor_amount 已在
            // VisualEnvironment 里写 0，不会被这里重新打开。
            // V4c C1：峰值 1.0→_v4cDuskMeteorPeak（0.45）——保留锚点但压住近黑烟芯。
            skyMat.SetShaderParameter("meteor_strength",
                Mathf.Clamp(duskWarm * _v4cDuskMeteorPeak, 0f, _v4cDuskMeteorPeak));
        }

        private static Vector3 ToVec3(Color color) => new(color.R, color.G, color.B);

        private void ApplySun(int minute, float strength)
        {
            if (_sun == null)
                return;

            // 太阳角度：06:00 东升（仰角 10°）→ 12:00 顶点（仰角 40°）→ 18:00 西落（仰角 10°）
            float dayProgress = Mathf.InverseLerp(_dawnTime, _duskTime, minute);
            float elevation = Mathf.Sin(dayProgress * Mathf.Pi) * 40f + 5f;
            float azimuth = Mathf.Lerp(-70f, 70f, dayProgress);

            // Godot 光源前向为 -Z（Unity 为 +Z），绕 X 负角把照射方向压低等价
            // Unity Quaternion.Euler(elevation, azimuth, 0) 的「仰角朝下打」
            _sun.RotationDegrees = new Vector3(-elevation, azimuth, 0f);
            _sun.LightEnergy = _maxSunIntensity * strength;

            // 破晓冷蓝 → 白天暖白 → 黄昏橙红（提前 90 分钟转暖，与天空同步）
            Color color;
            if (minute < _dawnTime + 60)
                color = new Color(0.55f, 0.62f, 0.75f); // 清晨冷蓝
            else if (minute > _duskTime - 90)
                color = new Color(0.96f, 0.68f, 0.46f); // 黄昏
            else
                color = new Color(0.95f, 0.93f, 0.88f); // 白天

            // Unity Quaternion.Euler 俯仰向下为正（光源朝下打）→ Godot 绕 X 负角抬高光源
            // 黄昏段落直接写暖橙，不再用半程 Lerp：P22 的 17:35 是一次性推进到 1055，
            // 0.5 权重的历史余温会把夕阳洗成灰白，楼体失去参考图的暖轮廓。
            if (minute > _duskTime - 90)
                _sun.LightColor = color;
            else
                _sun.LightColor = _sun.LightColor.Lerp(color, 0.5f);
        }

        private void ApplyFog(float density)
        {
            // 只更新大气状态中的昼夜基线分量，
            // 总雾密度由 EnvironmentManager 合成写入，避免多系统互相覆盖
            AtmosphereState.BaselineFog = density;
        }

        /// <summary>
        /// 路灯开合的"状态入口"：记住 on（_Process 节流刷新要延续同一语义），
        /// 再立即刷一遍分层——分钟节拍与移动分层共用同一条出口，不分叉。
        /// </summary>
        private void ApplyStreetlights(bool on)
        {
            _streetlightsOn = on;
            // 灯头发光随昼夜开关（灯杆/灯头几何保留；材质全灯共享，一处即全灯）。
            if (_lampGlowMaterial != null)
                _lampGlowMaterial.EmissionEnabled = on;
            // 贴地雾贴片同开关（终版复验 #2：白昼草地白色圆斑随灯一起隐藏）。
            foreach (GpuParticles3D fog in _groundFog)
                fog.Visible = on;
            // P15：灯下光斑随路灯同开关（白昼地面必须与无光斑基线一致）。
            foreach (MeshInstance3D pool in _lampPools)
                pool.Visible = on;
            ApplyStreetlightTiers();
        }

        public override void _Process(double delta)
        {
            if (!_streetlightsOn)
                return;

            _tierTimer += (float)delta;
            if (_tierTimer >= _tierInterval)
            {
                _tierTimer = 0f;
                ApplyStreetlightTiers();
            }
        }

        /// <summary>
        /// 距离分层出口：白天/熄灯外全 0；夜里按玩家水平无关的三维距离
        /// （灯头 3.8m 高，圈算含垂直分量＝玩家贴灯时光锥最亮的正确读感）
        /// SmoothStep 满→灭。解析不到玩家锚＝全亮回退（测试夹具/空场景旧行为）。
        /// </summary>
        private void ApplyStreetlightTiers()
        {
            if (!_streetlightsOn)
            {
                foreach (Light3D light in _streetLights)
                    light.LightEnergy = 0f;
                SetLampPoolEnergies(0f);
                return;
            }

            Node3D? target = SpawnAnchors.ResolvePlayerTransform();
            for (int i = 0; i < _streetLights.Count; i++)
            {
                Light3D light = _streetLights[i];
                float factor;
                if (target == null)
                {
                    light.LightEnergy = _streetlightIntensity;
                    factor = 1f;
                }
                else
                {
                    float d = target.GlobalPosition.DistanceTo(light.GlobalPosition);
                    float t = Mathf.InverseLerp(_streetlightNearDistance, _streetlightFarCutoff, d);
                    float tier = Mathf.SmoothStep(1f, 0f, t);
                    light.LightEnergy = _streetlightIntensity * tier;
                    // P15：光斑与灯同源系数（灯当前能量 / 峰值），只抬地面不抬墙。
                    // V4b B4：系数加常数地板——远灯保留基础光斑（灯头仍由共享自发光材质亮着，
                    // 不会出现「有光斑无灯源」的脱节），近灯强度不变。
                    factor = LampPoolFloor + (1f - LampPoolFloor) * tier;
                }
                if (i < _lampPools.Count)
                    _lampPools[i].SetInstanceShaderParameter("pool_strength", _lampPoolBaseEnergy[i] * factor);
            }
        }

        /// <summary>
        /// P15：灯全灭（或分层出口整体置 0/满）时对光斑的统一写法——
        /// factor=0 全灭、factor=1 全满（解析不到玩家锚的回退口径）。
        /// </summary>
        private void SetLampPoolEnergies(float factor)
        {
            for (int i = 0; i < _lampPools.Count; i++)
                _lampPools[i].SetInstanceShaderParameter("pool_strength", _lampPoolBaseEnergy[i] * factor);
        }

        /// <summary>
        /// C.5 分组开关（2026-10-11）：教学楼走廊灯随昼夜切换——
        /// 夜间（streetlightsOn）点亮、白天熄灭（自然采光），与路灯同源节奏但独立成组。
        /// </summary>
        private void ApplyCorridorLights(bool on)
        {
            foreach (Light3D light in _corridorLights)
            {
                light.LightEnergy = on ? _corridorLightIntensity : 0f;
            }
        }

        /// <summary>
        /// E1 夜景窗光节拍（本单的灵魂）：黄昏起亮，之后两组各自灭灯——
        /// 教学楼 22:30（晚自习结束）、宿舍 23:30（熄灯，与 TimePeriod.LightsOut 同点）。
        /// 宿舍那一刻是"整栋楼一瞬间黑掉"的可见信号，所以两组必须分档而不是统一灭。
        /// 开关走 MeshInstance3D.Visible：不碰材质（运行期改共享材质会把插值写回资产，
        /// 天空盒先例），也不开关节点（那会连带影响碰撞/物理查询——覆盖片无碰撞，
        /// Visible 属性开关代价最小）。判据全在 WindowLightRules（纯逻辑，xUnit 直测）。
        /// </summary>
        private void ApplyWindowGlow(int minute)
        {
            SetWindowGlow(_dormWindowGlow, WindowLightGroup.Dormitory, minute, _windowStaggerMinutes);
            SetWindowGlow(_teachWindowGlow, WindowLightGroup.Teaching, minute, _windowStaggerMinutes);
            SetWindowGlow(_gateWindowGlow, WindowLightGroup.Gatehouse, minute, 0);
        }

        /// <summary>
        /// M7BL：亮窗按格错开起亮（`WindowLightRules.OnMinuteForPiece`）。序号从节点名尾部取
        /// （`WGlowT_7` → 7、`WGlowD_0` → 0），取不到就按 0 偏移——即退回「整组同点亮」，
        /// 不会因为改名让夜里的灯集体失踪。
        /// </summary>
        private static void SetWindowGlow(List<MeshInstance3D> group, WindowLightGroup kind, int minute,
            int staggerMinutes)
        {
            if (!WindowLightRules.IsGroupLit(kind, minute))
            {
                foreach (MeshInstance3D r in group)
                    r.Visible = false;
                return;
            }

            foreach (MeshInstance3D r in group)
            {
                int pieceIndex = WindowPieceIndex(r);
                // V4b B3b：亮灭走「组窗口 ∩ [错峰起亮, 分波熄灭)」，熄灯不再整组同刻。
                r.Visible = WindowLightRules.IsPieceLit(kind, pieceIndex, minute, staggerMinutes);
            }
        }

        /// <summary>
        /// M7BL：从节点名尾部取序号。主楼 `WGlowT_7` → 7；两翼 `WGlowT_W3` → 14+3 = 17
        /// （两翼在 `WindowLightRules` 里排在主楼 14 格之后，这样「黄昏那 5 格零偏移」
        /// 的例外只作用在主楼，不会把两翼的 W0/W3/W6 也钉在 18:00）。
        /// 取不到数就按 0 偏移——退回「整组同点亮」，不会因为改名让夜里的灯集体失踪。
        /// </summary>
        private static int WindowPieceIndex(MeshInstance3D piece)
        {
            string name = piece.Name.ToString();
            int underscore = name.LastIndexOf('_');
            if (underscore < 0)
                return 0;

            string tail = name[(underscore + 1)..];
            if (tail.StartsWith('W') && int.TryParse(tail[1..], out int wing))
                return 14 + wing;
            return int.TryParse(tail, out int index) ? index : 0;
        }

        /// <summary>
        /// 白天为 0，深夜为 1。供理智系统的黑暗消耗判定使用。
        /// </summary>
        public float GetDarknessFactor()
        {
            GameManager? gm = GameManager.Instance;
            if (gm == null || gm.Time == null)
                return 0f;

            int minute = gm.Time.CurrentTime;
            if (minute < _dawnTime || minute >= _nightTime)
                return 1f;
            if (minute < _dawnEnd)
                return 1f - Mathf.InverseLerp(_dawnTime, _dawnEnd, minute);
            if (minute < _duskTime)
                return 0f;

            return Mathf.InverseLerp(_duskTime, _nightTime, minute);
        }

        private static T? FindDescendantByType<T>(Node root) where T : Node
        {
            if (root is T match)
                return match;
            foreach (var child in root.GetChildren())
            {
                if (child is Node n && FindDescendantByType<T>(n) is T found)
                    return found;
            }
            return null;
        }
    }
}



