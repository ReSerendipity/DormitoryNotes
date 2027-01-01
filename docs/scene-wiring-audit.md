# 场景接线审计（Godot headless 等价物）

> **布局口径（2026-12-30 起）**：校园按上犹中学北校区平面示意图重排，见 [reports/old-campus-relayout-plan-2026-12-30.md](../reports/old-campus-relayout-plan-2026-12-30.md)（v1.3）；数值真源＝[reports/relayout-coordinates-freeze-2026-12-30.md](../reports/relayout-coordinates-freeze-2026-12-30.md) v1.1（§9 用户裁决：扩界 188m、全建筑含进深按图）。本文此前关于旧布局（南门 / 未名湖 / 停车场及旧坐标）的描述已作废、仅作现状存档；P5 按计划逐条重接审计判据。
> **当前审计基线（2027-01-01，P3-1 独立验收后）**：`SCENE_AUDIT_PASS checks=241 na=1 failures=9 groups=48/48 unimplemented=0`（总项 251＝241 pass＋1 na＋9 fail）。8 条旧主轴/S15 旧账（`AUD-402/715/724/725/717/451/552/732`）已由 P3-1 全部转绿；`AUD-452` 判据已迁冻结教学南步道 rect 保持 PASS；剩余 9 条全部为旧宿舍旧账（`AUD-281×2/283/284/286/291/301×2/809`，挂 P5-1）；`AUD-582` 永久 NA。详见 [reports/relayout-stages/P3-1.md](../reports/relayout-stages/P3-1.md) §4。
> ⛔ **北校区专属硬规则（2026-12-31 补充）**：只做北校区（老校区）；**南校区（迎宾大道 199 号/2022 新校区）不参与**——禁止以南校区任何图片、航拍、平面图、楼名、数据作参考/对照/调研依据或生图提示词；详见 [north-campus-only.md](north-campus-only.md)。
> 🎨 **画风基准（2027-01-01）**：启动画面的电影感写实 3D 夜景校园为画风目标（[art-style.md](art-style.md)）；画风调整不得为过审删改断言或放宽判据，仍按本文铁律执行。

Unity 源仓 `Assets/Scripts/Editor/SceneWiringAudit.cs` 的 Godot 等价物。
分组与 Unity `AuditXxx()` **1:1 同名（42 组）**；判定只落在 Godot 可判真伪的事实上，
不可等价项显式记 `NA`，不伪造 PASS。

## 运行

```
godot --headless --path <repo> --quit-after 30000 -- --audit
```

- `-- --audit` 为**用户参数**门控（与 `--p2w-shot` 同款），不影响默认 headless 自检。
- 审计模式不跑 `P1A`/`SPIKE` 自检（避免单例互扰）；默认 headless 仍跑原有两条基线。
- 退出码：`0` 全过（允许 NA）；`1` 存在 FAIL。CI 可直接按码判定。

## 输出

```
SCENE_AUDIT_NA   AUD-203 电话亭实例（…）        # 显式不适用，计入 na，不算失败
SCENE_AUDIT_FAIL AUD-432 路灯可见件 21 盏        # 失败，计 failures
SCENE_AUDIT_PASS checks=<pass> na=<na> failures=<fail> groups=<已落地>/42 unimplemented=<差>
```

`checks` 只统计 PASS 项；`na` 单列，用于区分「迁移进度/引擎差异」与「接线错误」。

## 失败码

| 段 | 范围 | 内容 |
|---|---|---|
| 1xx | 100–174 | 内容/数据资产与系统单例（跑腿、社交事件、Duty/Curfew/Money/Academic/Diary/Info） |
| 2xx | 201–312 | 电话/活动/食堂窗/NPC/任务/背包/对话/床位/盥洗/结局 |
| 3xx | 401–611 | 窗光/道具/区域体积/道路/门净空/主菜单/光照/音频/雾粒子等几何与观感 |

## 判定口径

| 类别 | Godot 判据 |
|---|---|
| 存在性 | `FindNodeByName` / 类型递归查找 |
| 唯一性 | `CountByType<T>() == 1` |
| 数值钉 | `GameConstants` / 规则静态类现值（改数值即红） |
| 数据真源 | `ContentLibrary` 条数、id 唯一、文案非空、交叉引用可解析 |
| 几何 | 节点名/尺寸/位置（BoxMesh.Size、节点在树） |
| 资源在盘 | 未引美术/音频资源时记 NA（见下） |

## NA 政策（用户拍板口径）

- **未迁移系统**：记 `NA(skipped)`，不算失败（例：spike 未摆电话亭/活动点/床位）。
- **Unity 专属资产**（TMP 字体、GPUFog、PostFx Volume Profile、StaticBatching、
  `.meta` 导入规格）：采用「Godot 等价判据 + 显式 NA」，不引资源、不做 1:1 复刻。
- **P0 自定布局简化**：已由「场景几何复刻批（2026-11-04）」按 Unity 源仓数值补齐并转为
  真判据：立面细件（AUD-421~429）、墙外环带（AUD-601~607）、墙外电线杆（AUD-561~564）、
  广场水磨石分层（AUD-611~614）；另按源仓补了门卫室（AUD-433/434）与教学楼前步道
  （AUD-452/453），落在既有 OutdoorProps / RoadClearance 组内。

## 铁律

- 审计**独立计数**：不改 `SPIKE_PASS` / `P1A_PASS` 的语义、门控与断言；
- 绝不为让审计通过而放宽判据或改写既有断言；任何放宽须先改 Unity 真源基线并单独报备。

## 分组落地情况（42/42）

- 批 1（8 组）：ErrandManager / SocialEvents / Duty / Curfew / Money / Academic / Diary / Info
- 批 2（12 组）：Phone / Recreation / CanteenWindow / NamedNpc / QuestManager / Inventory /
  DialoguePanel / DialogueAsset / PlayerBed / ExternalBed / Washroom / Ending
- 批 3（23 组）：SurfaceTextures / WindowGlow / FacadeDetails / OutdoorProps / ContentVolume /
  RoadClearance / DoorClearance / ItemIcons / MainMenuLayout / Lighting / IndoorGuardClearance /
  Audio / Props / Streetlights / StaticBatching / AssetImport / UtilityPoles /
  BakedChineseFont / PostFx / FogParticles / OutsideRing / PlazaTerrazzo / Lake

当前基线：`checks=157 na=2 failures=0 groups=43/43`（2026-11-08 AUD-616 路灯坏灯态 +1；
此前 156/2（AUD-551/AUD-552 转真，见验收报告 §十六）、150/6（2026-11-06 阶段 8 AUD-401 拆分转真）、
149/6（阶段 7 AUD-541 判据改写）、148/7（阶段 6 AUD-582 文案修正）、
148/7（宿舍 2F 室内批·阶段 3 修正（八条定案落地））、
142/7（阶段 5 AUD-501 文案修正）、142/7（阶段 4 走廊语义区与走廊灯）、135/8（阶段 3 水房与盥洗台）、
130/9（阶段 2 203 房与床位）、120/11（阶段 1 楼体与通行）、115/11（室外道具组）、109/11（食堂窗口）、
104/12（活动点×4）、99/13（电话亭）、94/14（物品图标批后）、91/15（对话面板批后）、89/16（水面批后）、
83/16（屋顶薄板批后）、82/16、54/20）。

阶段 8（AUD-401 拆分：程序化 11 张转真 / CC0 6 张保持 NA）：源仓 `Editor/SurfaceTextures.cs`
把表面贴图分两账——11 张程序化 Def（固定种子、512×512、`MetresPerTile`）与 6 张 CC0 外链
（Tiles038/Asphalt009/Concrete030/Bark004/brown_mud_03/PaintedMetal003）。原 spike NA
「纯色材质、无纹理资产」只对后者成立，故拆分：

- **AUD-401（转真，程序化 11 张）**：新增 `src/SurfaceTextures.cs`，11 个 Def 与源仓同序同名
  （Terrazzo/Plaster/GreenPaint/Cement/Wood/IronPaint/Water/Grass/Asphalt/WindowGlass/Dirt），
  画法（Fbm/回绕 splat/固定种子）直迁；**运行期生成 `ImageTexture`（512²）并缓存，不落盘、
  不进 res://、零外部资源**——仓库零 png 的惯例不破，也无需拍板落盘问题。`GeometryKit.Textured`
  把贴图挂进共享材质（`AlbedoColor` 取白、tint≈1；`Uv1Scale` 按材质换算平铺次数）。
  11 个挂点：Ground←Grass、MainRoad←Asphalt、PlazaTerrazzo←Terrazzo、DormWall2F←Plaster、
  PathCement←Cement、CabWood←Wood、LampPost←IronPaint、LakeWater←Water、OutsideDirt←Dirt、
  DoorDark←WindowGlass（1×1，整扇铺一层竖向渐变）、DormRail←GreenPaint。
  判据逐项判真：11 张已生成且 512²、非纯色（抽样逐点比对）、11/11 材质的 `AlbedoTexture`
  与缓存纹理引用相等且 `Uv1Scale` 有效、且每个材质至少被 Campus 内一个 `MeshInstance3D` 使用。
  **负向探针实测**：把 `LampPost` 退回 `GeometryKit.Solid(...)` 后，审计立即
  `SCENE_AUDIT_FAIL AUD-401 …（生成 10/11，覆盖 10/11，未生成 1 张：T_IronPaint）`、`failures=1`；
  纯色占位贴图同样会因 `IsNonFlat` 为假判红。
- **AUD-402（保持 NA，CC0 6 张）**：文案写明「需下载 6 张 CC0 贴图（ambientCG
  Tiles038/Asphalt009/Concrete030/Bark004/PaintedMetal003、Poly Haven brown_mud_03），
  待网络条件允许；本轮不引资源」，不假装通过。

**UV 口径**：Godot 基元 UV 是每面 0..1，本轮用材质级 `Uv1Scale`（逐材质，不是源仓的米制烘焙
逐网格 UV）；米制 BoxUV 族仍列为 P1 非目标，未借道逐实例材质克隆（AUD-541 保持通过）。

**零退化**：贴图只改材质参数、不新增节点，`WGlow` 计数仍 4（AUD-411/412 原判据有效，无失效）；
AUD-541 应合批集合仍 830 件、违规 0；走点 5/5、101.3m、on_floor=True；`P1A_PASS checks=891`；
`dotnet test` 524 全绿。NA：401 转 PASS、新增 402 NA，总数 7→6 未增。

阶段 7（AUD-541 判据改写为 Godot 等价口径；NA 7→6）：Unity 原判据是
`SceneSetupTool.ShouldBeStaticBatched` 双向零违规（`missed==0 && mislabeled==0`），
它依赖编辑器专属的 `StaticEditorFlags.BatchingStatic`（`GameObjectUtility.GetStaticEditorFlags`）
与逐节点批处理状态。**Godot 没有 `BatchingStatic` 标记，也不暴露逐节点批处理状态**，照搬该判据
只能退化成计数代理（例如「静态件数 == N」），无法真判错，故**不适用**；这里不是默默替换，
而是改用 Godot 能判真伪、且与合批直接相关的单一不变量。

### 「应合批集合」边界（本判据的定义与理由）

- **范围**：`Campus` 子树（静态场景本体）内的全部 `MeshInstance3D`；运行时系统节点
  （`DelusionSystem` 的臆想黑影/假门等）不在 `Campus` 下，天然不属于静态场景。
- **排除**：Unity `ShouldBeStaticBatched` 同名跳过名单
  （`NPC` / `BlackFigure` / `Serenity` / `ErrandSource` / `Battery` / `Pickup` / `Notebook` /
  `WGlow` / `Player`）——运行时挪动、拾取消隐、按昼夜开关的渲染件本就不该参与静态合批；
  命中名单的节点连同整棵子树排除。粒子渲染件（`GpuParticles3D` 的 DrawPass）不是
  `MeshInstance3D`，也不在集合内。
- **为什么这样定**：Godot 侧唯一能稳定判真伪的合批前提是「同网格 + 同材质实例」；
  只要静态几何全部挂 `GeometryKit` 缓存中的**共享材质实例**，同网格同材质的件就具备
  被引擎合批的条件。任何逐实例材质克隆都会破坏这个前提，而且能用引用身份当场判红。

### 判据内容

对集合内每个 `MeshInstance3D` 取**有效材质**：`MaterialOverride` 优先；未设置时逐面取
`Mesh.SurfaceGetMaterial(i)`。每个有效材质都必须与 `GeometryKit.SolidCache` 中的实例
**引用相等**（`GeometryKit.IsSharedMaterial`）。空材质、`new StandardMaterial3D`、
`Duplicate()` 出来的副本一律计违规。

**可被违反的具体路径**（实测负向探针已验证判红）：把任一静态件（例：`MainRoad`）的材质从
`GeometryKit.Solid(...)` 改成 `new StandardMaterial3D { AlbedoColor = ... }`，审计立即输出
`SCENE_AUDIT_FAIL AUD-541 …（非共享/逐实例克隆 1 件，例：MainRoad）`、`failures=1`；
用 `shared.Duplicate()` 或 `Mesh.SurfaceSetMaterial(0, 克隆)` 同样判红。

### 为满足判据做的最小实现调整（零观感变化）

原来两处凹壳双面材质用 `(StandardMaterial3D)mat.Duplicate()` **逐件克隆**
（`BuildingWithDoor` 三个楼体壳、门卫室 `GuardRoom_Shell`）：改为
`GeometryKit.DoubleSided(name, source)`——复制**一次**后按名入 `SolidCache`，后续复用同一实例。
胶囊/门洞内壁的双面观感不变（`CullMode=Disabled` 保留），但材质身份变成共享缓存件。
水面未改：`WaterSurface` 的有效材质是 `GeometryKit.Solid("LakeWater")`（`MaterialOverride`），
`EnvironmentManager` 的独占材质分支只在 `Mesh.SurfaceGetMaterial(0)` 有贴图时触发，spike 不触发。

集合实测 830 件静态 `MeshInstance3D`，违规 0；`checks=148→149`、`na=7→6`、`failures=0`。
四条基线照跑；`SPIKE_PASS` 5/5、101.3m、on_floor=True 与 `P1A_PASS checks=891` 零退化。

阶段 6（AUD-582 文案修正，**非转真**）：原 NA 文案「Godot 无 Unity PostFx Volume Profile；
Earth/Glow 参数由 Environment 直设」与实现不符——Godot 侧**没有** Earth/Glow 这组参数，也**没有**
三档权重；实际是 `World/EnvironmentManager.cs` L145-158 对**单一** `Environment` 按压抑值
连续插值非体积指数雾密度（`FogDensity`，源仓 RenderSettings.fog 直译）、雾色（`FogLightColor`，正常端取昼夜基线）与
环境光（`AmbientLightColor`/`AmbientLightEnergy`）。新文案改写成实现真相 + 源仓语义：
源仓（Unity `SceneWiringAudit.cs` L1861-1913）判的是 3 个 PostFx Profile 资产
（PP_Daily/PP_Suppressed/PP_Horror）、PlayerCamera 挂 PostProcessLayer 且 volumeLayer 覆盖
Default、3 个 isGlobal Volume 一一对应且起点权重全零（weight 唯一写入者＝PostFxMoodDriver）、
Driver 三 Volume 引用已接线。本件只改文案，不移植后处理、不动实现；三档后处理**是否移植归入
D6 渲染档，未决**。NA 条数与 PASS 计数均不变（`checks=148 na=7 failures=0`）。

宿舍 2F 室内批·阶段 3 修正（八条定案落地，源仓优先、只补纯视觉件；不影响看板 NA）：
1. **空带**：203 房南面（内空 z=−84.7）与水房北面（内空 z=−82.7）之间两条 0.7m 带
   z∈[−84.7,−84]、[−82,−82.7] 属墙厚与门垛占据的空间，玩家不可达，**不并入走廊语义区**
   （走廊仍为 z∈[−84,−82]），几何不动。
2. **水房门套**：1.8×2.4 门洞补门套 4 件 `Campus/.../宿舍楼_F2_WaterRoom/Dorm2F_Water_DoorTrim_0..3`，
   照 203 口径（横件宽 doorW+0.16、侧件 0.08×doorH、小件 0.05、深 0.12，trimZ = zN−wallT/2 即走廊侧墙面）；
   **纯视觉件、子树零碰撞、不缩净宽净高**——审计按件位几何反算净宽 1.8m、净高 2.4m。
3. **AUD-521**：保持一组、全楼计数，不拆 521a/b/c；文案内注明每处件数（楼梯扶手 2、203 踢脚线 3 件/
   被褥 1/床头柜 1/门套 4、水房墙裙 5 段）。
4. **台面 z**：维持源仓 `farZ` = −79.6，不动。
5. **盥洗柜 x**：维持源仓 21.75 / 23.05 / 24.35（±1.3 间距、整组居中房心），不动。
6. **洗衣盆与第三台 0.36m 重叠**：保持源仓原样（盆心 x=25.05、直径 0.92；第三台台面 [23.75,24.95]），
   **源仓同口径叠压，已知偏离但一致**，不改。
7. **门洞侧墙裙**：新增 `Dorm2F_Water_TileBand_Front_L/R`（门洞左右墙垛内表面，跳过 1.8m 开口，
   高 1.5m 定稿；其余三段不动）→ 水房墙裙共 5 段；审计核 AABB 高度均 1.5m、两段均不侵入开口。
8. **盥洗记账**：维持三台共享 `WashState`、提示统一「洗漱」，不动。

基线：`checks=148 na=7 failures=0 groups=43/43`（AUD-301 +6 条：门套 4 件/子树碰撞 0/反算净宽/反算净高/
墙裙 5 段与 1.5m/门洞侧跳开口）；headless `SPIKE_PASS built=864→870`、`P1A_PASS checks=886→891`、
`DORM2F_WATER_WALK 2/2 end=(23.05,3.85,-81.23)` 不退化。

宿舍 2F 室内批·阶段 5（AUD-501 文案修正，**非转真**）：原 NA 文案「室内查寝追逐净空（spike 无查寝追逐区）」
是描述偏差——源仓 `SceneWiringAudit.cs` L1515-1549 的 `AuditIndoorGuardClearance` 判的是
**室内门卫巡逻路径净空**：每名 `SecurityGuardNPC.IsIndoorGuard` 的每个 waypoint 必须落在某条
`TeachingBuildingCorridor` 语义体积的 XZ 足迹内（走廊宽 2.4m、容胶囊直径 1.0m；只判 XZ，
waypoint 贴楼板面竖向必在体积内），并要求室内门卫恰好 6 名（三栋教学楼 ×2 层）。
新文案：「6 名室内门卫 waypoint 须落在教学楼走廊体积 XZ 内（源仓 L1515-1549）」。
为何仍是 NA：spike 尚无 6 名室内门卫实例（场景只有门卫室 `GuardRoom` 几何），也没有
`TeachingBuildingCorridor` 体积可判；本批只修文案，不搬门卫、不新增几何、不为降 NA 假装通过。
计数不变（`checks=142 na=7`），四条基线照跑、无几何改动。

宿舍 2F 室内批·阶段 4（走廊语义区 + 走廊灯 ×2；AUD-441 扩口径、AUD-495 新增、AUD-521 转真）：
`Campus/Area_Dorm2F_Corridor` 语义区 Position (16,4.5,-83)、盒 18×3×2 → x∈[7,25]、z∈[-84,-82]、y∈[3,6]，
`AreaVolume.Configure(DormitoryCorridor, 1, "宿舍楼")`，与阶段 1 走廊几何重合。`AreaRegistry.IsInDormitorySaveZone`
按 AreaKind 判定、与楼层无关，故 2F 走廊进入宿舍手动存档区，1F 门厅语义不变——实测
`S4_SAVEZONE 1F hall kind=DormitoryHall floor=0 zone=True canSave=True` /
`S4_SAVEZONE 2F corridor kind=DormitoryCorridor floor=1 zone=True canSave=True`。
2F 走廊灯 ×2 `Campus/宿舍楼_F2_Bulb_00/01`：源仓 `InteriorKit.BuildCorridorLighting`（宿舍 2F 由
`CampusBuilder.cs:943` 调用）数值直译——`OmniLight3D` energy 0.85、range 7、颜色 (1,0.9,0.7)、不投射阴影，
y = 2×3.0 + 3.0 − 0.34 = 5.66；灯泡发光体 0.16×0.22×0.16、自发光 (1,0.93,0.72)、相对灯体下挂 0.1。
位置适配：spike 2F 走廊沿 x 长 18m（源仓门厅纵深按 ±0.31 比例布点），取 ±0.31×18 = ±5.58
→ x=10.42/21.58、z=-83（y 与 1F 门厅灯同口径不随走廊高变）。灯名不含 Lamp/教学楼，
`DayNightLighting` 只按这两个关键字收集，故与 1F 门厅灯同口径常亮（源仓宿舍室内灯白昼不熄）；
实测 12:00 与 22:30 两次真实 `Refresh`（探针收集整树 + 真时钟 RestoreTime）后两盏灯仍
energy 0.85/0.85、range 7/7。AUD-441 白名单纳入 DormitoryCorridor/floor=1 且该计数进 Check
（1F 宿舍门厅 1 + 1F 教学楼门厅 1 + 2F 走廊 1）；新增 AUD-495 核两盏灯数值/命名/高度；
**AUD-521 由 NA 转 6 条真判据**（203 房与水房落地后按实际件数核对）：楼梯扶手 2 段（源仓≥1）、
203 踢脚线 1 组三面、被褥 1 件、床头柜 1 件、203 门套 4 件/间、水房瓷砖墙裙 3 段；既有判据一条未放宽。
NA 8→7、PASS 135→142；headless `P1A_PASS checks=879→886`，`SPIKE_PASS` 5/5、101.3m、on_floor=True
零退化；`DORM2F_WALK 4/4`、`DORM2F_ROOM_WALK 2/2`、`DORM2F_WATER_WALK 2/2` 全部保持。
实拍 `reports/scene-props-batch/dorm2f-corridor-lights-day.png` / `dorm2f-corridor-lights-night.png`
（1920×1080 窗口渲染；两盏灯白天/夜间均亮，日/夜背景与环境光差异明显）。

宿舍 2F 室内批·阶段 3（水房与盥洗台，AUD-301 转真判据）：`Campus/Dorm2F_Interior/宿舍楼_F2_WaterRoom`
房壳 5.3×3.0×3.4（x∈[20.4,25.7]、z∈[-82.7,-79.3]）、走廊侧 1.8×2.4 常开门洞（中心 x=23.05，
源仓 `InteriorKit.cs` L691-711 的 openWidth 1.8 / DoorHeight 2.4）；三台 `World.Washbasin`
（x=21.75/23.05/24.35、y=3.375、z=-79.6，源仓 farZ 距前墙内表面 0.05m），柜体 1.1×0.75×0.5（唯一碰撞）、
台面 1.2×0.06×0.6、盆 Box 0.6×0.06×0.3、水嘴 ⌀0.05×0.16；洗衣盆 ⌀0.92×0.42 于 (25.05,3.21,-79.6)；
三段瓷砖墙裙 1.5×0.04（背墙 + 左/右）；语义区 `Area_Dorm2F_WaterRoom`（DormitoryShared / floor=1）。
真实物理入场：2F 走廊 (23.05,-83.0) → 穿 1.8×2.4 门洞 → 房心 (23.05,-81.0)，`waypoints=2/2`、`on floor y=3.85`、`fell=False`。
**必要修正（均已写进代码注释）**：① 提案台面 z=-79.2 会嵌入楼体前墙（内表面 -79.3），按源仓 farZ 改为 -79.6；
三台 x 由提案 22.2/23.5/24.8 整组西移 0.45m 至 21.75/23.05/24.35，使房壳 5.3 宽刚好落在东墙内表面 25.7 内；
② 水房建在 1F 门厅正上方，`BuildingWithDoor` 的 1F 门厅尽头隔墙原为全高实体，横穿水房内部并在门洞后挡住走点；
给 `BuildingWithDoor` 增加可选 2F 开口（仅宿舍楼传 x∈[20.3,25.8]，教学楼调用不带此参数、行为逐面不变），
1F 段（0..3.0m）按原门洞构造逐面复刻，1F 门厅判定不变。
NA 9→8、PASS 130→135；headless `P1A_PASS checks=868→879`，`SPIKE_PASS` 5/5、101.3m、on_floor=True 零退化。
实拍 `reports/scene-props-batch/dorm2f-washroom.png` 与 `dorm2f-washroom-door.png`（1920×1080 窗口渲染）。

宿舍 2F 室内批·阶段 2（203 房与床位，AUD-281/291 转真判据）：`Campus/Dorm2F_Interior/宿舍楼_F2_RoomL0`
按提案房壳 5.3×3.4（x∈[20.55,25.85]、z∈[-88.1,-84.7]）、门洞 1.0×2.1（中心 x=23.2）+ 门套 4 件 + 东/西/北三面踢脚线
（`_SkirtA` 一件/间口径）；床位 (21.30,3.41,-87.02)、床边站位 (22.58,3.05,-87.02) yaw90 登记 `SpawnAnchors.BedKey`，
外部床覆层 (21.23,3.00,-87.02) yaw180 scale(0.95,1,1.95) **零碰撞**、床头柜 (21.30,3.225,-85.75) yaw90；
新语义区 `Area_Dorm2F_Room203`（DormitoryRoom / floor=1）。房壳净空实测（真实物理帧）：2F 走廊 (23.20,-83.0)
→ 穿 1.0×2.1 门洞 → 房心 (23.20,-86.4)，`waypoints=2/2`、`on floor y=3.85`、`fell=False`。
**AUD-441 口径变更**：原「区域体积 == 2」是只搬 1F 门厅时的计数代理值，阶段 2 新增寝室语义区后总数真实变为 3，
该计数判据失效；改为按语义逐项核对（1F 宿舍门厅 / 1F 教学楼门厅各 1 + 2F 寝室 1），不是放宽。
NA 11→9、PASS 120→130；headless `P1A_PASS checks=855→868`，`SPIKE_PASS` 5/5、101.3m、on_floor=True 零退化。
实拍 `reports/scene-props-batch/dorm2f-room203-bed.png`（1920×1080 窗口渲染）。

宿舍 2F 室内批·阶段 1（楼体与通行，AUD-282~286）：`Campus/Dorm2F_Interior` 新建 1F 隔墙门洞
（1.2×2.4、洞 x∈[7.4,8.6]、中心 8.0）+ 楼梯前室两墙 + 2F 楼板 4 块（板面 y=3.0、厚 0.2，
**视觉与碰撞同尺寸**）+ 楼梯井 3.08×1.4（x∈[9.6,12.68]、z∈[-84,-82.6]）+ 11 级直跑踏步
（rise 0.25 / run 0.28 / 宽 1.2，第 12 级＝楼板边缘）+ 41.59° 斜面碰撞（可见踏步零碰撞，
斜面与踏步鼻线重合，41.59°＜默认 FloorMaxAngle 45°）+ 双栏板 2 段（1.0 高，起于第一级踏步鼻线）+ 2F 走廊沿南墙 z∈[-84,-82]。
通行实测（真实 `CharacterBody3D` + `MoveAndSlide` 物理帧，非节点断言）：
`start=(8.00,0.90,-80.80)` → `end=(20.24,3.85,-83.00)`、`max_y=3.85`、`waypoints=4/4`、`fell=False`。
同时 `SPIKE_PASS waypoints=5 walked=101.3m on_floor=True`（走点零退化）。
**两处必要偏离**（均写进代码注释）：① 楼板按内墙面满铺 x∈[6.3,25.7]、z∈[-90.7,-79.3]，提案的
7..25 / -90..-80 会在西/东墙内侧各留 0.7m、南侧留 0.7m 无碰撞缝隙，玩家能从 2F 掉进 1F，属功能必需扩边；
② 隔墙门洞中心取 8.0 而非 8.6：门洞原开在 8.0~9.2 时，楼梯东侧栏板旋转后端部伸到 x≈8.93，正好横在门道，
实测走点卡在 z=-82.32；西移门洞（7.4~8.6）后通。
原判据一条未放宽；NA 11→11（AUD-281 床在阶段 2 才落位）、PASS 115→120、built 844→850。
headless 首轮曾出现 3 条 P1d 夜巡断言偶发失败（同二进制重跑 `P1A_PASS checks=855` 全绿，与本批改动无关，按既有 flake 记录）。

场景件摆位批·室外道具组（AUD-522~527）：`Campus/SceneProps` 下新增长椅 6（`Bench_0..5`）、
垃圾桶 5（`TrashCan_0..4`）、旗杆 1（`Flagpole`），全部按 PropBuilder L414-533 的件数/尺寸直译；
每张椅/每只桶/旗杆各只有 1 个碰撞体（`SeatBody`/`TrashBody`/`FlagPoleBody`），其余件零碰撞。
**唯一落位偏离**：长椅 #3 按提案 `(-10,0,-46)` 实测压住 `(0,-30)→(-14,-52)` 走点连线，
`walked` 从 101.2m 涨到 339.6m（5→3 个走点）；西移 2m 到 `(-12,0,-46)` 后恢复 5/5、101.3m。
AUD-521 的源仓语义是**室内细节件**（楼梯扶手/踢脚线/被褥/床头柜/门套/水房墙裙），本件保持 NA 并在
文案里写明依赖 2F 批次，不拿室外道具冒充；新增 AUD-522~527 六条真判据（件数/首件落位/旗杆尺寸/碰撞体数），
既有判据一条未放宽。NA 11→11、PASS 109→115、built 832→844。实拍 `reports/scene-props-batch/props-bench-lakeside.png`、
`props-bench-path.png`、`props-flagpole.png`（仓外证据目录）。

场景件摆位批·食堂打饭窗口（AUD-221~225）：原 NA「spike 用 ErrandItemSource 等价取物点，无 CanteenWindow 实例」
已不成立——`Campus/SceneProps/CanteenWindow` 按提案落在 (11.2,0,-49)（食堂中心锚 Δx=−6.7/Δz=+4），
与既有早餐取物点 `ErrandSources/ErrandSource_CanteenWindow` (11.2,-41) 净空 8.00m，保持源仓「早餐=取物、
三餐=吃饭」两窗分工。组朝向取 yaw0（贴食堂西墙；提案写的 yaw−90 实为招牌朝向，若按字面落到组上，
窗框会垂直于墙、插入楼体 0.8m 且招牌朝南）。源仓 Frame 无碰撞，Godot 相机射线交互必需命中体，
故另挂独立 StaticBody3D「WindowBody」1.0×1.8×0.3（全局 x 10.6~10.9，贴窗面外、不与楼体碰撞体 x≥11 重叠），
Frame/台面/衬板/两饭盆一汤桶/招牌全部按源仓尺寸直译且无碰撞。原判据未被放宽：NA 12→11、PASS 104→109。
实拍 `reports/scene-props-batch/canteen-window.png` 与 `canteen-two-windows.png`（仓外证据目录）。

场景件摆位批·活动点×4（AUD-212~216）：`Campus/SceneProps/Rec_Basketball|Running|Reading|Store` 按提案落位
(23,-34)/(6,-18)/(-22,-51.5)/(9,-73.1)；kind 集合完整不重复、spotId 与源仓逐字一致（串 id 会串「每处每日一次」记账）、
提示与招牌源仓逐字。源仓活动点只有招牌、无碰撞，而 Godot 交互是相机水平射线，故每处立 0.3×2.0×0.3 命中柱——
提案建议的 1.2m 顶低于相机眼高 1.7m，射线会越过，交互永远打不中，这里按功能必需抬到 2.0m（判据随之钉 2.0m）。
NA 13→12、PASS 99→104。实拍 `reports/scene-props-batch/rec-*.png`。

场景件摆位批·电话亭（AUD-203~207）：原 NA「spike 未摆电话亭」已不成立——`Campus/SceneProps/PhoneBooth`
按提案锚点映射落在 (17,0,-73.1) yaw0（宿舍门锚 Δx=+1 / Δz=−5.4）；壳体碰撞 0.9×2.2×0.9
（源仓唯一碰撞体）、招牌「公共电话」、提示「给家里打个电话」均为源仓逐字。另把提案唯一冲突点
（与 `HelpSource_MailParcel` (20,-73.5) 净空 3.00m > 交互半径 2.5m）转成实测判据。
原判据未被放宽：NA 14→13、PASS 94→99。实拍见 `reports/scene-props-batch/`（仓外证据目录）。

物品图标批（D8-a，AUD-471/472/473）：原 NA「未引图标资源」改为 Unity `ItemIcons.cs` 同款
程序化路线——12 件目录物品在库内挂 64×64 `ImageTexture`（纯代码、零资源、不落盘）；
另判「未知 id 无画笔返回 null」锁定面板首字回退路径。原判据未被放宽：NA 15→14、PASS 91→94。

对话面板批（AUD-261/262）：原 NA 理由「spike 无对话 UI 面板」已不成立——审计模式与 GUI
共用 `MountRuntimeSystems → HudCanvasBuilder.Build`，`DialoguePanel` 在 `PanelsCanvas` 下真实存在。
改为真判据：实例在树 + 建造器接线齐备（说话人/正文/提示/4 行选项）、Box 几何钉
（1120×270、底上 86）且默认隐藏。原判据未被放宽；NA 16→15、PASS 89→91。

水面批（AUD-701~706，源仓 `CampusBuilder.cs:307-417`）：湖心 (-6,-102)、`LakeRadius=13`；水面 r=14/顶 0.35、
驳岸 r=15.6、16 段石圈、3 汀步/10 散石/6×3 芦苇/3 级台阶全部无碰撞；阻挡盒 22×3×22 与湖心同心；
LakeZone 以 Area3D **r=11** 挂载（=阻挡盒半宽，**区域边=实体盒面**，玩家到盒面才入区，不再提前 2m 被冲回）。
主路北端由 -102 收到 -87（岸前 1m）。

AUD-451 口径（用户 2026-11-04 拍板确认）：原判据为「主路长度 ≥100m」，该值是**未搬湖时的代理值**
（湖未落到 -102 前主路可一路贯通到旧终点）。搬湖后改为按源仓 `:98-100` 的真实收岸关系核对——
南端接南门 z=+2、北端收在湖岸前（长度 ≥85m），并由 AUD-704 校验北端与水面南缘的真实间距（≤2m）。
这不是放宽阈值，而是判据从「代理长度」换成「真实几何关系」；长度数字随之由 104→89。


## 郊外带帧时基线（2026-11-04，GUI 窗口模式，vsync 关闭）

同机位 A/B（西侧郊外带视野，仅切 `OutsideRing` 可见性；60 帧均值）：

| 分辨率 | 带可见 | 带隐藏 | 带增量 | 绘制调用（带可见/隐藏） |
| --- | --- | --- | --- | --- |
| 1280×720 | 4.61–4.63 ms | 4.40–4.42 ms | +0.20 ms（约 4%） | 121 / 43 |
| 1920×1080 | 8.06 ms | 7.30 ms | +0.76 ms（约 10%） | 121 / 43 |

参考机位（沿主干道向北，带在视野外）：720p 5.38 ms（453 draws）、1080p 8.47 ms（453 draws）。

结论：郊外带未造成掉帧（720p 217 fps / 1080p 124 fps），不做合批。曾试把 360 瓣草与
60 碎石改为 4 个 `MultiMeshInstance3D`（几何/位置/外观不变，无碰撞），实测同机位带增量反而
升至 720p +2.4 ms、1080p +2.8 ms（全环实例 AABB 失去逐实例视锥/阴影裁剪，实例化收益被抵消），
已回退，节点数与 `built=754` 保持原状。

## 主路视野 draw 构成诊断（2026-11-05，GUI 窗口模式，vsync 关，临时探针验后删除）

同机位：主干道中段 `(0, 1.7, -30)` 朝北看湖岸。窗口 1280×720 时 3D 渲染目标实测 854×480
（`project.godot` 用 `canvas_items` 拉伸自 1920×1080 基准，窗口尺寸不等于实际渲染尺寸）。
本次读数：**569 draws / 807 objects / 1.25M prims，约 9.4–10.8 ms**（1080 窗口档 17.8 ms）。
上一轮 453 draws / 5.38 ms 的旧基线**无法用现探针复现**：旧 perf 探针未入库，机位、FOV 与
渲染目标尺寸均不可考；下表只用于本轮同机位 A/B，不与旧绝对值混用。

### draw 构成（相机视锥内可见件 347）

| 分组 | 可见 MeshInstance | 说明 |
| --- | --- | --- |
| Campus/FacadeDetails | 58 | 女儿墙/压顶/勒脚/落水管/雨棚/匾额等独立薄盒 |
| Campus/NamedStudents | 12 | 6 名 NPC × 身体/头/背包 |
| Campus/ErrandSources + Help + T5b | 17 | 服务窗/告示/立柱等小件 |
| Campus/PlazaTerrazzo | 3 | 三层环盘 |
| Campus 单体 | 17 | 地面/主路/食堂/3×屋顶压边/2×路灯（柱+灯头）/2×灯泡/4×窗光片/教学楼前步道（窗光片数在 M7BH 后为 25：宿舍 2 + 主楼 14 + 两翼 9，本表保留当时快照） |
| Lake | 68 | 水面/驳岸/16 段石圈/16 段湿痕/3 汀步/10 散石/18 芦苇/3 台阶 |
| OutsideRing | 175 | 50 簇×3 草叶（150 件）+ 22 碎石 + 3 带面 |

569 draws = 347 主渲染 + 222 阴影贴图 pass（当前所有 MeshInstance 均 CastShadow=On）。
**草叶已由引擎自动实例化**：隐藏全部 150 片草叶时 objects 减 231、但 draws 只减 16，
说明同网格同材质的多节点已被合批，无手工 MultiMesh 收益。

### 归因 A/B（同机位、同窗口 1280×720，30 帧均值；首测含着色器预热已剔除）

| 实验 | draws | prims | frame ms | 相对基线 |
| --- | --- | --- | --- | --- |
| 基线（restored） | 569 | 1.25M | 9.4–10.0 | — |
| 隐藏全部草叶 | 553 | 279k | 9.12 | −0.9 |
| 隐藏碎石 | 528 | 1.25M | 9.96 | ≈0 |
| 隐藏立面细件 | 378 | 1.23M | 10.40 | 0（反而更慢，噪声内） |
| 隐藏命名 NPC | 531 | 1.15M | 9.67 | −0.3 |
| 隐藏湖体 | 456 | 1.11M | 9.97 | ≈0 |
| 小装饰（草/碎石/芦苇/湖石）关阴影 | 517 | 844k | 9.94 | ≈0 |
| 全部静态件关阴影 | 209 | 747k | 9.46 | −0.5（噪声内） |
| 仅天空（相机抬头） | 1 | 280 | 6.31 | 固定成本 |
| 窗口 640×360（渲染 214×120） | 569 | 1.25M | 6.41 | — |
| 窗口 320×180（渲染 54×30） | 569 | 1.25M | 6.10 | — |

### 结论

1. **draw 数不是瓶颈**：减 191 draws（立面）或 360 draws（全关阴影）都没有可复现的帧时收益；
   关阴影把 draws 压到 209 仍落在噪声带内。手工合批（草/碎石，前轮已试）同样变慢。
2. 固定成本约 **6.3 ms**（纯天空视野），场景增量约 **3.1 ms**；把渲染目标压到 54×30 只再省
   0.2–0.3 ms，说明成本主要由固定管线 + 顶点/光栅提交承担，而非 draw call 调度。
3. 唯一一致的减项是草叶顶点量（150×12672 面 ≈ 976k prims，隐藏省约 0.9 ms），但草已自动
   实例化（150 件仅 16 draws），降面数属美术参数，按当前纪律不动。
4. **无可优化空间，不改代码**；本节仅记录基线。

## 决策收口（2026-11-06）：D4 / D5 / D8 / D10

用户拍板：四项「保持源仓」，不改玩法、不放宽判据。完整记录见
[open-decisions-2026-11-04.md](../reports/archive/legacy/open-decisions-2026-11-04.md)。

- **D4 早餐 30 秒（维持 1:1）**：headless walker 实测（默认步行 4.0m/s，临时测量件验后删除、未入库）——
  宿舍门厅 `(16,0,-80.5)` → 食堂打饭窗口 `(11.2,-49)` 西侧站位 **31.4m / 7.9s**
  （终点距窗口 1.96m，在 2.5m 交互半径内）；继续到早餐取物窗口 `(11.2,-41)` **39.4m / 9.9s**。
  30 真实秒足够走到窗口；打饭按 8+15 游戏分钟推进，到窗后开始交互即可跨过 07:30 正常结算，
  故不做早餐特例。未改 `TimeManager._realSecondsPerGameMinute`，未改 `TimeRules` 早餐边界。
- **D5 理智归零（维持源仓）**：`SanityManager.Drain` 归零只做 `Mathf.Max(0f, ...)` 并发
  `SanityChangedEvent` / `SanityTierChangedEvent`；中途没有强制回房、扣行动或直接结局分支。
  `EndingRules.Resolve` 只在结局结算按 `pressureMax >= 90 || sanityMin <= 10` 判 `E1_Collapse`，
  与 `EndingContent.BasisText` 文案一致。未改 `SanityManager` / `EndingRules` / `GameManager`。
- **D8 资产口径（维持现状）**：内容资产运行期物化（`ContentAssets.EnsureAll`，27 件）；
  物品图标纯代码生成 64×64 `ImageTexture`（12 件，不落盘）；情报固定 20 条（AUD-171）；
  `.tres` 落盘明确挂到 D11（SDK 8 构建口径）之后；不引外部美术资源。未改 `ContentPipeline`。
- **D10 课代表残差（保持现状）**：`NPC_ClassRep` 保持 `(-14, 0.85, -44.5)` / yaw270。
  13.8m 右向残差对应 Unity「一号楼与二号楼门之间」的水平分量；spike 无二号楼、无该段步道，
  该分量按 0 落位，属压缩布局的已知残差。不硬补几何、不挪位。

## 对话「告辞」按钮（D3，2026-11-06）

- **出口**：`HudCanvasBuilder.BuildDialoguePanel` 在面板右上角建 `FarewellButton`（96×30，文案「告辞」）；
  `DialoguePanel` 绑定后点击调 `DialogueSystem.RequestFarewell()`，内部仅走 `EndDialogue()`，
  与脚本走完/选项结束同一收尾（记录已见、清脚本/选项、发 `DialogueEndedEvent`、回 `Playing`）。
- **不改 Esc**：不加 Esc 退出，不动 `PausePanel` 的 `ui_cancel` 优先级。
- **命中层级**：全屏宿主 `DialoguePanel` 保持 `MouseFilter=Ignore`；面板 `Box` 由 `Ignore` 改 `Stop`
  （按钮默认 `Stop`），保证 z 序可点击、不穿透。
- **headless 断言**：`P1aSelfTest` P2i 真实鼠标链路新增 7 条（开始态、可命中、文案、退出+面板隐藏+
  回 Playing+输入恢复、`CurrentNpcId` 复位、可再次开启、二次告辞）；`P1A_PASS checks` 891 → 898。
- **GUI 证据**：`reports/scene-props-batch/d3-dialogue-farewell-2026-11-06.png`（本地留档，不入库）。

## 按钮 selected 第五态（D2，2026-11-06）

- **范围**：只有开关型按钮（设置面板静音、全屏）在「开」时呈现 selected；普通一次性按钮不启用。
- **样式口径**：仍走 `PanelFactory`。`TintState` 增 `Selected` 与 `BaseAlpha`；selected 底色 =
  源仓 selectedColor 乘法值（与 highlighted 同为 `0.9607843`）× `baseAlpha`，与 normal 的 `1×baseAlpha`
  差异约 4%，不另造配色。selected+hover 时底色保持 selected，仅 `font_hover_color` 抬到纯白，
  避免 hover 把整钮带亮（B5 旧坑）。
- **状态来源**：`SettingsPanel.Refresh()` 每次按 `_muted` 与 `DisplayServer.WindowGetMode()` 重算，
  `PanelFactory.SetSelected` 只承载渲染；选择不记在按钮实例上，也不进存档。
- **不持久化**：未改 `SaveData`、未升 `CurrentSaveVersion`、无 v10→v11 迁移。
- **headless 断言**：`P1aSelfTest` P1e 段新增 8 条——初始未选中、全屏按窗口模式重算、切开关后
  `IsSelected` 与 normal 底色为乘法值、再切关恢复 `1×baseAlpha`、重开面板按当前设置重算、
  人为写入按钮旧态后重开仍以设置值为准、测试收尾复原关；`P1A_PASS checks` 898 → 906。
- **基线**：Rebuild 0 警 0 错；`dotnet test` 524 全绿；headless `SPIKE_PASS waypoints=5/5
  walked=101.3m on_floor=True`；`--audit checks=150 na=6 failures=0 groups=43/43`。

## Bloom（D6，2026-11-06，仅补 Bloom）

- **实现位置**：`src/CampusSpike.cs` `BuildEnvironment` 的运行期 `Environment`（未改 `project.godot`）。
- **参数**：`GlowEnabled=true`、`GlowNormalized=true`、`GlowIntensity=0.5`、`GlowStrength=1.0`、
  `GlowBloom=0.03`、`GlowHdrThreshold=1.2`、`GlowHdrScale=2.0`、`GlowHdrLuminanceCap=8.0`；
  `SetGlowLevel` 只开 2..5（`MAX_GLOW_LEVELS=7`，合法索引 0..6），其余置 0。
  HDR 阈值 1.2 高于普通受光表面，只让自发光进光晕（窗光 `WindowGlow` energy 3、灯头 `LampGlow` energy 2）。
- **未动**：路灯灯位数量/位置、雾密度/雾色、`EnvironmentManager` 插值、`DayNightLighting` 曲线；
  AUD-411 `WGlow` 计数仍 4、AUD-541 应合批集合仍 830 件零违规、材质共享实例不变。
- **证据**（本地留档，不入库）：`reports/scene-props-batch/d6-bloom-on-day-2026-11-06.png`、
  `d6-bloom-on-night-2026-11-06.png`，同日同机 Bloom 关闭对照 `d6-bloom-off-day-2026-11-06.png`、
  `d6-bloom-off-night-2026-11-06.png`（夜间灯头/窗光出现柔和光晕；白天窗面与夜间灯头均未过曝，
  路面/门洞可读性与关闭时一致）。
- **基线**：Rebuild 0 警 0 错；`dotnet test` 524 全绿；headless `SPIKE_PASS waypoints=5/5
  walked=101.3m on_floor=True`、`P1A_PASS checks=906`；`--audit checks=150 na=6 failures=0 groups=43/43`。
