# B0 · 视觉几何审计基线冻结与护栏升级

> 生成日期：2026-12-22（第 0 批执行 Agent）· 仓库 `DormitoryNotes`（路径见仓库根）
> 配套文件：`B0-visual-geometry-baseline.json`（逐条明细）· `B0-audit-locks.md`（审计锁清单）·
> `B0-acceptance-plan.md`（后续批次验收建议）· `art/tools/audit_code_geometry.py`（新审计脚本）·
> `art/tools/code_geometry_baseline_v2.json`（新基线）
>
> **本批红线**：不改任何游戏视觉/玩法/碰撞；未改 `src/` 任何文件、未改 `.blend/.glb`、未改旧
> `check_no_code_geom.py` 与旧基线 `code_geom_baseline.json`；未 commit / 未 push。

## 一、结论摘要

1. **旧护栏口径确实严重漏计**：`check_no_code_geom.py` 只数 `GeometryKit.Box(`，基线 **44 处 / 2 文件**
   （`src/CampusSpike.cs` 43 + `src/PlayerAvatar.cs` 1）。
2. **新全量审计真实数字（源码构造点）**：
   - 全量正则命中 **173 处** = 碰撞辅助 `GeometryKit.StaticBox(` **66 处**（不算缺陷、不计入代码几何）
     + 非碰撞构造点 **107 处**。
   - 非碰撞 107 处 = **内容/锁定/兜底/特效 101 处** + **排除基建 6 处**
     （工厂定义 3、UnitSphere 字段声明 1、VisualMeshBatcher 1、零三角占位 SurfaceTool 1）。
   - **101 处内容构造点按分类**：
     - 可见低质模型 `visible_model`：**63 处**（可静态推算的运行时实例约 709 个，不含循环未知/条件件）
     - 被审计锁定为代码几何 `audit_locked`：**16 处**（运行时实例 46 个）
     - 有意特效/贴花面片 `intentional_effect`：**8 处**（保留）
     - 降级/兜底/遗留 `fallback`：**14 处**（主路径均不可达或条件命中，逐项标注）
3. 旧口径 44 处 `GeometryKit.Box(` 中：`visible_model` 31、`audit_locked` 11、`fallback` 2。其余
   **57 处内容构造点**（`GeometryKit.Cylinder(` 18、`GeometryKit.Sphere(` 1、new *Mesh 35（已扣工厂 3 + 合批器 1）、
   SurfaceTool 1（已扣零三角占位 1）、UnitSphere 实例 2）旧护栏全部未计。
4. 新增报告模式护栏 `art/tools/audit_code_geometry.py`（默认恒 exit 0，`--check` 才门禁），
   旧护栏/CI 保持原样；新基线 `art/tools/code_geometry_baseline_v2.json` 冻结「按文件×分类」构造点数。
5. 开工前原有全部门禁已实测一遍，与 `README.md` 当前读数一致、全绿（见 §二），改后复跑仍一致（见 §七）。

## 二、改动文件

| 文件 | 类型 | 说明 |
|---|---|---|
| `art/tools/audit_code_geometry.py` | 新增 | 全量视觉代码几何审计（报告模式/新基线/`--check`/`--list`/`--json`/`--update-baseline`） |
| `art/tools/code_geometry_baseline_v2.json` | 新增 | 新护栏基线（按文件×分类计数，只降不升；旧基线文件未动） |
| `reports/archive/blender-migration/B0-visual-geometry-baseline.json` | 新增 | 全量逐条明细（173 条命中，含 107 条非碰撞分类 + 66 条碰撞辅助） |
| `reports/archive/blender-migration/B0-visual-geometry-baseline.md` | 新增 | 本报告（统计口径、分类表、全量构造点清单、遗留问题） |
| `reports/archive/blender-migration/B0-audit-locks.md` | 新增 | 审计锁清单（文件:行、锁定对象、影响批次、风险与建议） |
| `reports/archive/blender-migration/B0-acceptance-plan.md` | 新增 | 后续 B1–B5 验收建议（最小 grep/运行时断言、截图机位、性能观察项与准确命令） |
| `README.md` | 修改 | 「建模政策」节补一行：B0 新全量口径（101 内容构造点）与审计命令链接（见 §六） |

未改动：`src/**`（零改动）、`art/src/**` 与 `assets/**`（零改动）、`art/tools/check_no_code_geom.py`、
`art/tools/code_geom_baseline.json`、`devtools/**`、`tests/**`、`tools/verify.ps1`、`.github/workflows/ci.yml`。

## 三、开工前基线（2026-12-22 实测，全绿）

| 门禁 | 命令 | 实测输出摘要 |
|---|---|---|
| Rebuild | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` | 0 个错误 / 30 个警告（全部为 `addons/dialogue_manager` 第三方可空性） |
| xUnit | `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | 失败 0，通过 **772**，跳过 0，总计 **772** |
| gdUnit4Net | 设 `$env:GODOT_BIN=...console.exe` 后 `dotnet test tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj --nologo` | 失败 0，通过 **4**，总计 **4** |
| 旧代码几何门控 | `python art\tools\check_no_code_geom.py` | `CHECK_NO_CODE_GEOM_PASS files=2 hits=44 baseline=44` |
| 本地路径门控 | `python tools\check_local_paths.py` | `CHECK_LOCAL_PATHS_PASS files=2665` |
| headless 自检 | `& $godot --headless --path . --quit-after 30000` | `SPIKE_PASS built=1818 waypoints=5 walked=101.4m ... on_floor=True`；`DORM2F_WALK ... waypoints=4/4 fell=False`；`P1A_PASS checks=1331` |
| 场景审计 | `& $godot --headless --path . -- --audit` | `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0` |
| B0 新审计（新增） | `python art\tools\audit_code_geometry.py` | 173 扫描 / 66 碰撞 / 107 非碰撞 / 101 内容；16 锁定 + 63 可见 + 8 特效 + 14 兜底 + 6 排除；0 stale / 0 unclassified |

> 备注：`reports/archive/blender-migration/PIPELINE.md §9` 里仍写着旧基线 `built=1979 / P1A_PASS checks=1091 /
> audit 210 / xUnit 596`，与仓库当前实际（1818 / 1331 / 221 / 772，`README.md:11-16` 已更新）不一致；
> 本批未改 `PIPELINE.md`（不在范围内），列为遗留项 §八。

## 四、新审计脚本与统计口径

### 4.1 用法（旧 CLI 完全保留）

```powershell
python art\tools\audit_code_geometry.py                   # 报告模式：恒 exit 0，打印分类摘要（不接 CI）
python art\tools\audit_code_geometry.py --list            # 逐条明细：文件:行 分类 类型 目标 方法
python art\tools\audit_code_geometry.py --json            # 写 reports/archive/blender-migration/B0-visual-geometry-baseline.json
python art\tools\audit_code_geometry.py --update-baseline # 重写 art/tools/code_geometry_baseline_v2.json
python art\tools\audit_code_geometry.py --check           # 护栏模式：超新基线/未分类/锚点失配 → 非 0 退出

# 旧护栏原样（CI / tools/verify.ps1 继续只跑它）
python art\tools\check_no_code_geom.py
```

### 4.2 扫描口径

- 范围：`src/**/*.cs`（跳过 `bin` / `obj`）；扫描前剥离 `//`、`/* */` 注释与字符串/字符字面量内容
  （保留换行与行号，插值字符串 `{...}` 整段剥离；方法名用去噪后的花括号深度解析）。
- 计入构造点的模式（共 15 类）：

| kind | 模式 | 命中数 |
|---|---|---|
| `gk.staticbox` | GeometryKit.StaticBox( | 66 |
| `gk.box` | GeometryKit.Box( | 44 |
| `gk.cylinder` | GeometryKit.Cylinder( | 18 |
| `new.boxmesh` | new BoxMesh | 16 |
| `new.spheremesh` | new SphereMesh | 5 |
| `new.capsulemesh` | new CapsuleMesh | 4 |
| `new.quadmesh` | new QuadMesh | 4 |
| `new.cylindermesh` | new CylinderMesh | 3 |
| `new.planemesh` | new PlaneMesh | 3 |
| `new.arraymesh` | new ArrayMesh | 3 |
| `unitsphere.instance` | Mesh = UnitSphere | 2 |
| `new.surfacetool` | new SurfaceTool() | 2 |
| `new.torusmesh` | new TorusMesh | 1 |
| `unitsphere.decl` | UnitSphere = new(...) | 1 |
| `gk.sphere` | GeometryKit.Sphere( | 1 |

- **排除非模型**：`GeometryKit.StaticBox(` 只建 `StaticBody3D + BoxShape3D`，单列 `collision_aux`（66 处，
  其中 `CampusSpike.cs` 65、`ClassroomPilot.cs` 1），**不计入代码几何总数**；`new BoxShape3D / CapsuleShape3D /
  CylinderShape3D / ConcavePolygonShape3D` 等 Shape3D 碰撞、`Label3D`、`GPUParticles3D` 不在扫描模式内
  （雾粒子 `DrawPass1` 的 `PlaneMesh` 会计 1 处并归 `intentional_effect`）。
- **排除基建（`excluded_infra` 6 处）**：`GeometryKit.cs` 的 Box/Cylinder/Sphere 工厂定义 3 处、
  `CampusSpike.cs:5829` `UnitSphere` 共享基元声明 1 处、`VisualMeshBatcher.cs:190` 合批器 ArrayMesh 1 处、
  `CampusSpike.cs:6865` `visualFromAsset` 分支的零三角 `SurfaceTool` 占位 1 处。
- **构造点（site） vs 实例数**：统计主数字是「源码构造调用点」（与旧护栏 `GeometryKit.Box(` 按命中数计数同口径，
  可用 `git grep -nE` 逐条手工复核，已核对正则原始命中数与审计结果逐类相等：`gk.box` 44、`gk.cylinder` 18、
  `gk.sphere` 1、`gk.staticbox` 66、`new.boxmesh` 16、`new.cylindermesh` 3、`new.spheremesh` 5、`new.capsulemesh` 4、
  `new.torusmesh` 1、`new.quadmesh` 4、`new.planemesh` 3、`new.arraymesh` 3、`new.surfacetool` 2、
  `unitsphere.instance` 2、`unitsphere.decl` 1）。`runtime_instances` 是主路径上可静态推算的实例数
  （循环/条件会注明；无法静态判定的为 null）。
- 分类表锚定在脚本内 `SITES` 列表（`file + line + must 锚文本`）；代码行变动会打印 `STALE`，新构造点会打印
  `UNCLASSIFIED`——后续批次迁移后需同步更新分类表或 `--update-baseline`（`--check` 下两者均判失败）。
- **旧口径复核**：脚本内 `legacy_box_count` 统计非白名单 `GeometryKit.Box(` = **44**（`CampusSpike.cs` 43、
  `PlayerAvatar.cs` 1），与旧脚本 `CHECK_NO_CODE_GEOM_PASS hits=44` 逐字一致。

### 4.3 报告模式输出摘要（原样）

```text
=== B0 全量视觉代码几何审计（报告模式）===
扫描命中总数：173 处（含 StaticBox 碰撞 66）
非碰撞构造点：107 处 = 内容/锁定/兜底 101 + 排除基建 6

按分类：
  audit_locked        16  被审计锁定为代码几何（先改断言再迁）
  visible_model       63  可见低质模型（B1–B5 迁移对象）
  intentional_effect   8  有意特效/贴花面片（保留）
  fallback            14  降级/兜底/遗留路径
  collision_aux       66  碰撞/语义辅助（不算缺陷）
  excluded_infra       6  排除：工厂定义/合批器/占位

按文件 × 分类：
  src/CampusSpike.cs: audit_locked=16, visible_model=61, intentional_effect=4, fallback=7, collision_aux=65, excluded_infra=2
  src/GeometryKit.cs: excluded_infra=3
  src/NPC/UniformVariants.cs: fallback=1
  src/PlayerAvatar.cs: intentional_effect=1, fallback=6
  src/Pressure/DelusionSystem.cs: intentional_effect=2
  src/VisualMeshBatcher.cs: excluded_infra=1
  src/World/ClassroomPilot.cs: visible_model=2, intentional_effect=1, collision_aux=1

旧护栏口径（GeometryKit.Box(）复核：44 处 {'src/CampusSpike.cs': 43, 'src/PlayerAvatar.cs': 1}

分类表与扫描结果完全对齐（0 stale / 0 unclassified）。
```

`--check` 输出：`CHECK_CODE_GEOM_V2_PASS content_sites=101 baseline=101`。

## 五、真实代码几何总数与分类

### 5.1 分类总账

| 分类 | 含义 | 构造点数 |
|---|---|---|
| `visible_model` | 可见低质模型（B1–B5 迁移对象） | 63 |
| `audit_locked` | 被审计锁定为代码几何（先改断言再迁） | 16 |
| `intentional_effect` | 有意特效/贴花面片（保留） | 8 |
| `fallback` | 降级/兜底/遗留路径 | 14 |
| `excluded_infra` | 排除：工厂定义/合批器/占位 | 6 |
| `collision_aux` | 碰撞/语义辅助（不算缺陷） | 66 |

> 说明：`content_sites = 101`（不含 `collision_aux` 66 与 `excluded_infra` 6）。运行时实例合计仅供参考：
> `visible_model` 可判定项合计 709 个，`audit_locked` 合计 46 个；未计条件/随机/临时特效实例。

### 5.2 按文件 × 分类

| 文件 | visible_model | audit_locked | intentional_effect | fallback | excluded_infra | collision_aux | 合计 |
|---|---|---|---|---|---|---|---|
| `src/CampusSpike.cs` | 61 | 16 | 4 | 7 | 2 | 65 | 155 |
| `src/GeometryKit.cs` | — | — | — | — | 3 | — | 3 |
| `src/NPC/UniformVariants.cs` | — | — | — | 1 | — | — | 1 |
| `src/PlayerAvatar.cs` | — | — | 1 | 6 | — | — | 7 |
| `src/Pressure/DelusionSystem.cs` | — | — | 2 | — | — | — | 2 |
| `src/VisualMeshBatcher.cs` | — | — | — | — | 1 | — | 1 |
| `src/World/ClassroomPilot.cs` | 2 | — | 1 | — | — | 1 | 4 |

### 5.3 可见低质模型（visible_model，63 处）

> 后续 B1–B5 迁移对象。按建议批次分：B1 室外场地/校门/围墙外环/操场/停车场/湖；B2 建筑外立面/楼壳；
> B3 宿舍室内；B4 场景道具/交互点/小件；B5 兜底/清理。`实例数` 为可静态推算的主路径实例数。

| 文件:行 | 方法 | 构造类型 | 节点/目标 | 实例数 | 锁定断言 | 分类说明 |
|---|---|---|---|---|---|---|
| `src/CampusSpike.cs:826` | `BuildCampus` | `gk.box` | SouthGate_PostL_Lamp | 1 | P1a 4227 取该节点 MaterialOverride（WGlow 误收集回归） | 左门柱顶暖灯盒（发光材质，layer 32）；可见低质模型，资产化时保留节点名/发光材质语义。 |
| `src/CampusSpike.cs:1034` | `BuildCampus` | `gk.box` | Path_TB2 | 1 | — | TB2 楼前 10×0.08×3 地面条代码盒；无碰撞（AUD-453 判 Path_ 零碰撞）。 |
| `src/CampusSpike.cs:1038` | `BuildCampus` | `gk.box` | Path_TB3 | 1 | — | TB3 楼前 31×0.08×3 地面条代码盒；无碰撞。 |
| `src/CampusSpike.cs:1152` | `BuildErrandSources` | `new.boxmesh` | ErrandSource_CanteenWindow/FrameMesh | 1 | — | 早餐窗口窗框视觉盒（碰撞由同父 StaticBody3D Frame 的 BoxShape 承担）。 |
| `src/CampusSpike.cs:1160` | `BuildErrandSources` | `new.boxmesh` | SvcWin counter | 1 | — | 早餐窗口台面盒（无碰撞）。 |
| `src/CampusSpike.cs:1167` | `BuildErrandSources` | `new.boxmesh` | SvcWin_Open_A | 1 | — | 早餐窗口深色洞口背板盒（0.02 厚）。 |
| `src/CampusSpike.cs:1174` | `BuildErrandSources` | `new.boxmesh` | SvcWin_Jamb_A_L/R | 2 | — | 早餐窗口两侧衬板盒（loop side=-1/+1）。 |
| `src/CampusSpike.cs:1180` | `BuildErrandSources` | `new.boxmesh` | SvcWin_Menu_Board | 1 | — | 早餐窗口墙侧菜单牌盒。 |
| `src/CampusSpike.cs:1187` | `BuildErrandSources` | `new.boxmesh` | SvcWin_Menu_Paper1/2 | 2 | — | 菜单牌两张纸片薄盒（loop i=1..2）。 |
| `src/CampusSpike.cs:1251` | `BuildOneHelpSource` | `new.boxmesh` | HelpSource_*/Post/PostMesh | 5 | — | 取物立柱视觉盒（5 个 HelpSource）；碰撞是父 StaticBody3D Post 的 0.3×1.8×0.3 BoxShape。 |
| `src/CampusSpike.cs:1260` | `BuildOneHelpSource` | `new.boxmesh` | HelpSource_*/Cab_Skirt | 5 | — | 取物柜下裙板盒 0.55×1.0×0.55（无碰撞，5 处）。 |
| `src/CampusSpike.cs:1265` | `BuildOneHelpSource` | `new.boxmesh` | HelpSource_*/Cab_Cap | 5 | — | 取物柜台面板盒 0.6×0.08×0.6（无碰撞，5 处）。 |
| `src/CampusSpike.cs:1339` | `BuildRecreationSpots` | `new.boxmesh` | Rec_*/SpotPost/PostMesh | 4 | AUD-216 四件射线命中柱 0.3×2.0×0.3<br>P1a 5944 HitsBody(..., "SpotPost") | 4 处活动点立柱视觉盒；碰撞由同级 SpotPost StaticBody3D + BoxShape 承担（实测可射线命中）。 |
| `src/CampusSpike.cs:1633` | `BuildFlagpole` | `new.spheremesh` | Flagpole/FlagBall | 1 | — | 旗杆顶球 SphereMesh（无碰撞）；与 Pole 同子树，建议随旗杆整体资产化。 |
| `src/CampusSpike.cs:1638` | `BuildFlagpole` | `gk.cylinder` | Flagpole/FlagRope | 1 | — | 旗绳细圆柱 CylinderMesh（无碰撞）。 |
| `src/CampusSpike.cs:1752` | `BuildDormSuppliesStation` | `new.cylindermesh` | DormSupplies_Bundle_0..4 | 5 | — | 领被褥摊位被褥卷 CylinderMesh ×5；主桌/桌腿/签字本已资产化（dorm_supplies_station.glb）。 |
| `src/CampusSpike.cs:1770` | `BuildDormSuppliesStation` | `new.torusmesh` | DormSupplies_Bundle_*_Rope_* | 10 | — | 被褥卷麻绳箍 TorusMesh ×2/卷（5 卷 → 10 件）。 |
| `src/CampusSpike.cs:1910` | `BuildSceneContent` | `gk.cylinder` | Battery_*/Body_Mesh | 4 | — | 4 处电池拾取件圆柱体 CylinderMesh（横放）；碰撞是 0.6³ BoxShape3D。 |
| `src/CampusSpike.cs:3208` | `BuildFacadeTrim` | `gk.cylinder` | DrainPipe_<tag>_L | 3 | AUD-424 DrainPipe_=6 | 三栋楼背侧雨水管 CylinderMesh（L/R 各 3 根，共 6）；AUD-424 按前缀计 6，资产化须保名保数。 |
| `src/CampusSpike.cs:3210` | `BuildFacadeTrim` | `gk.cylinder` | DrainPipe_<tag>_R | 3 | AUD-424 DrainPipe_=6 | 三栋楼背侧雨水管 CylinderMesh（右）。 |
| `src/CampusSpike.cs:3348` | `BuildOutsideRing` | `gk.box` | Tread_S | 1 | AUD-601 Tread_=4<br>AUD-606 零碰撞 | 墙外踩踏土路 4 条之一（0.015 薄盒）；旧护栏 Box 存量。 |
| `src/CampusSpike.cs:3350` | `BuildOutsideRing` | `gk.box` | Tread_N | 1 | AUD-601<br>AUD-606 | 踩踏土路 N。 |
| `src/CampusSpike.cs:3352` | `BuildOutsideRing` | `gk.box` | Tread_W | 1 | AUD-601<br>AUD-606 | 踩踏土路 W。 |
| `src/CampusSpike.cs:3354` | `BuildOutsideRing` | `gk.box` | Tread_E | 1 | AUD-601<br>AUD-606 | 踩踏土路 E。 |
| `src/CampusSpike.cs:3358` | `BuildOutsideRing` | `gk.box` | Apron_S | 1 | AUD-602 Apron_=4<br>AUD-606 | 墙根散水 4 条之一（0.025 薄盒）。 |
| `src/CampusSpike.cs:3360` | `BuildOutsideRing` | `gk.box` | Apron_N | 1 | AUD-602<br>AUD-606 | 墙根散水 N。 |
| `src/CampusSpike.cs:3362` | `BuildOutsideRing` | `gk.box` | Apron_W | 1 | AUD-602<br>AUD-606 | 墙根散水 W。 |
| `src/CampusSpike.cs:3364` | `BuildOutsideRing` | `gk.box` | Apron_E | 1 | AUD-602<br>AUD-606 | 墙根散水 E。 |
| `src/CampusSpike.cs:3398` | `BuildOutsideRing` | `unitsphere.instance` | Weed_*/Blade_* | 360 | AUD-603 Weed_=120<br>AUD-604 Blade_=360<br>AUD-606 零碰撞 | 120 簇杂草×3 瓣 = 360 个 UnitSphere 缩放实例（Mesh=UnitSphere）；旧护栏完全漏计。 |
| `src/CampusSpike.cs:3426` | `BuildOutsideRing` | `gk.box` | Pebble_0..59 | 60 | AUD-605 Pebble_=60<br>AUD-606 零碰撞 | 墙外碎石 60 粒代码盒（随机缩放）；旧护栏 Box 存量。 |
| `src/CampusSpike.cs:3466` | `BuildSouthBoundary` | `gk.box` | SouthEdgeShelf | 2 | — | 南缘土台 2 段（x 对称两侧，让出校门 8.8m 门洞）；无碰撞。 |
| `src/CampusSpike.cs:3468` | `BuildSouthBoundary` | `gk.box` | SouthEdgeBerm | 2 | — | 南缘土坎 2 段（隐形墙前的可见理由）；无碰撞。 |
| `src/CampusSpike.cs:3481` | `AddBand` | `gk.box` | Outside_<S\|N\|W\|E>_Mesh | 4 | AUD-607 只查 Outside_X 是 StaticBody3D+BoxShape3D（碰撞体） | AddBand() 土带视觉盒（兄弟节点 Outside_X_Mesh，4 条）；碰撞是 StaticBody3D Outside_X 本体。 |
| `src/CampusSpike.cs:3701` | `BuildLake` | `gk.cylinder` | Reed_<i>_<j> | 18 | — | 湖岸芦苇 6×3=18 根细 CylinderMesh（湖面之上）；无碰撞、无审计按名断言。 |
| `src/CampusSpike.cs:3741` | `SpherePart` | `unitsphere.instance` | Lake/Rock_0..2（SpherePart） | 3 | — | 湖中 3 块汀步石由 SpherePart() 以 UnitSphere+Scale 生成；另 10 块散石已换 site_boulder_* MultiMesh。 |
| `src/CampusSpike.cs:4526` | `BuildPlayground` | `gk.box` | Playground/Track_North | 1 | AUD-617 Track_=4 | 操场跑道直段 4 条之一（18×0.08×3.6 代码盒）；AUD-617 按前缀计 4。 |
| `src/CampusSpike.cs:4528` | `BuildPlayground` | `gk.box` | Playground/Track_South | 1 | AUD-617 | 跑道直段 S。 |
| `src/CampusSpike.cs:4530` | `BuildPlayground` | `gk.box` | Playground/Track_West | 1 | AUD-617 | 跑道直段 W。 |
| `src/CampusSpike.cs:4532` | `BuildPlayground` | `gk.box` | Playground/Track_East | 1 | AUD-617 | 跑道直段 E。 |
| `src/CampusSpike.cs:4535` | `BuildPlayground` | `gk.box` | Playground/Field | 1 | AUD-617d Field=1 | 足球场草皮 26.4×22.4 代码盒（T_Grass tint）。 |
| `src/CampusSpike.cs:4588` | `BuildPlayground` | `gk.box` | Playground/TrackArc_<c>_<s> | 12 | AUD-617c TrackArc_=12 + TrackArcP_=12 | 四角 1/4 圆弧 12 段代码盒（每角 3 段 30°）；AUD-617c 同时数 12 个旋转组 TrackArcP_。 |
| `src/CampusSpike.cs:4611` | `BuildParkingLot` | `gk.box` | ParkingLot/Surface | 1 | — | 停车场沥青面 32×0.1×26 代码盒；车位/挡车器已资产化 MultiMesh。 |
| `src/CampusSpike.cs:5536` | `BuildGateApron` | `gk.box` | Vis_GateApronRoad | 1 | — | 校门前 7×0.04×18 路面薄盒；纯视觉无碰撞。 |
| `src/CampusSpike.cs:5544` | `BuildGateApron` | `gk.box` | Vis_GateOuterGround | 1 | — | 校门外 220×0.10×160 地面薄盒；纯视觉无碰撞。 |
| `src/CampusSpike.cs:5683` | `BuildTeachingShell` | `gk.cylinder` | TeachingBuilding2/3 Pillar_<index>_<p> | 6 | — | 教学楼二/三门廊柱身 CylinderMesh（2 栋×3 根=6）；柱础/柱帽/屋顶已资产化 teach_porch_trim.glb，柱身仍是代码圆柱（注释自述护栏只数 Box）。 |
| `src/CampusSpike.cs:5760` | `BuildIndoorGuard` | `new.capsulemesh` | Guard_TB*/Body | 6 | — | 室内门卫胶囊四件套之一（6 名 × 4 件=24 实例）；无资产替换。 |
| `src/CampusSpike.cs:5765` | `BuildIndoorGuard` | `new.spheremesh` | Guard_TB*/Head | 6 | — | 室内门卫头球。 |
| `src/CampusSpike.cs:5771` | `BuildIndoorGuard` | `new.cylindermesh` | Guard_TB*/Cap | 6 | — | 室内门卫大檐帽圆柱。 |
| `src/CampusSpike.cs:5777` | `BuildIndoorGuard` | `new.boxmesh` | Guard_TB*/Nightstick | 6 | — | 室内门卫夜光棒盒。 |
| `src/CampusSpike.cs:5833` | `Slab` | `gk.box` | ParkingPad（Slab 视觉盒） | 1 | — | Slab() 辅助：同时建 BoxMesh 视觉 + StaticBox 碰撞；当前唯一调用 ParkingPad（10×0.06×7）。 |
| `src/CampusSpike.cs:5840` | `Pillar` | `gk.box` | SouthGate_PostL / SouthGate_NamePylon（Pillar 视觉盒） | 2 | AUD-431 南门三件齐（按名找 SouthGate_PostL / NamePylon / Beam） | Pillar() 辅助：BoxMesh 视觉 + StaticBox 碰撞；调用 SouthGate_PostL 与 SouthGate_NamePylon 2 处。 |
| `src/CampusSpike.cs:6322` | `AddWindowBatch` | `new.boxmesh` | Vis_WinGlassBatch/WinFrameBatch/WinSillBatch 模板 | 56 | AUD-707 食堂 7 樘旧三批实例数 玻璃7/框42/台7<br>AUD-708 Vis_Win* 零碰撞 | AddWindowBatch() 的 MultiMesh 模板 BoxMesh(1³)，用于食堂 7 樘窗：玻璃 7 + 框 42 + 台 7 = 56 实例（3 个 MultiMesh）。 |
| `src/CampusSpike.cs:6403` | `BuildFacadeEquipment > FireHydrant` | `gk.cylinder` | Vis_Hydrant_*/Body | 2 | AUD-712 Vis_Hydrant_=2 零碰撞 | 2 个消防栓的栓体 CylinderMesh（0.62×0.24）；AUD-712 按前缀计 2。 |
| `src/CampusSpike.cs:6405` | `BuildFacadeEquipment > FireHydrant` | `gk.cylinder` | Vis_Hydrant_*/Cap | 2 | AUD-712 | 2 个消防栓的顶盖 CylinderMesh（0.10×0.30）。 |
| `src/CampusSpike.cs:6543` | `BuildTeachingFacadeProps` | `gk.box` | Vis_WingGlassPane（左翼） | 28 | AUD-708 Vis_Win* 零碰撞<br>VisualMeshBatcher 合批（依赖 BoxMesh 面 UV 予 WindowGlass shader） | 左翼 4 层×7 列=28 片玻璃 BoxMesh；WindowGlass shader 依赖 BoxMesh 面 UV 竖向渐变，资产化需自带等效 UV。 |
| `src/CampusSpike.cs:6546` | `BuildTeachingFacadeProps` | `gk.box` | Vis_WingGlassPane（右翼） | 28 | AUD-708<br>VisualMeshBatcher 合批 / shader UV | 右翼 4 层×7 列=28 片玻璃 BoxMesh。 |
| `src/CampusSpike.cs:6549` | `BuildTeachingFacadeProps` | `gk.box` | Vis_WingSideGlass | 12 | AUD-708 | 左翼山墙 4 层×3 =12 片侧玻璃 BoxMesh。 |
| `src/CampusSpike.cs:6552` | `BuildTeachingFacadeProps` | `gk.box` | Vis_TeachLinkGlass | 1 | AUD-708 | 教学楼两翼连桥玻璃 1 片 BoxMesh。 |
| `src/CampusSpike.cs:6570` | `BuildTeachingFacadeProps > WingLitPane` | `new.boxmesh` | WGlowT_W0..W8（两翼亮窗） | 9 | AUD-411 WGlow=25（两翼 9 片）<br>DayNightLighting 按名 contains WGlowT 收集<br>VisualMeshBatcher 跳过 WGlow* 前缀 | WingLitPane 局部函数：两翼夜景亮窗 9 片 BoxMesh（WGlowT_W*）。AUD-412 只钉 WGlowT_0/1/WGlowD_0/1，两翼仅受计数/命名/收集约束。 |
| `src/CampusSpike.cs:6876` | `BuildingWithDoor` | `new.surfacetool` | DormitoryBuilding（外壳三角面 ArrayMesh） | 1 | AUD-706 三栋楼壳 MeshInstance+共享 ShaderMaterial<br>AUD-541 应合批集合<br>AUD-731 DormitoryBuilding.GetAabb() 算驳岸净空 | DormitoryBuilding 外壳三角面（SurfaceTool→ArrayMesh）+ ConcavePolygonShape3D 碰撞；碰撞三角面红线不动，视觉可资产化（保节点名、共享材质、AABB 语义）。 |
| `src/CampusSpike.cs:7181` | `BuildDormInterior` | `gk.box` | Dorm2F_Stair/StairRampVis | 1 | — | Visible=false 的斜面视觉占位盒（真实碰撞是 Dorm2F_StairRamp StaticBox）；计入旧 Box 基线，建议随楼梯资产化删除或改纯碰撞。 |
| `src/World/ClassroomPilot.cs:216` | `BuildClassroomPilot` | `gk.cylinder` | Teach1F_ClassroomPilot/ClassroomTeacherCup | 1 | — | 讲台水杯 CylinderMesh（0.12×0.08）；可见低质模型。 |
| `src/World/ClassroomPilot.cs:327` | `BuildClassroomPilot` | `gk.cylinder` | Teach1F_ClassroomPilot/ClassroomUmbrellaShaft | 1 | — | 清扫角雨伞杆 CylinderMesh（0.92×0.035，带倾斜 Rotation）；伞面/伞柄未建，可见低质模型。 |

### 5.4 被审计锁定为代码几何（audit_locked，16 处）

> 这些项被审计按 **Mesh 类型 / 尺寸 / 名称或运行时按名查找** 钉死；迁移前必须先改断言
> （详见 `B0-audit-locks.md`），属「刻意保留的代码几何」。

| 文件:行 | 方法 | 构造类型 | 节点/目标 | 实例数 | 锁定断言 | 分类说明 |
|---|---|---|---|---|---|---|
| `src/CampusSpike.cs:855` | `BuildCampus` | `gk.box` | SouthGate_BeamMesh | 1 | AUD-402/552 GateConcrete 贴图使用账<br>AUD-431 只查 SouthGate_Beam 节点（Node3D，另建） | Visible=false 不可见梁体：仅承载 GateConcrete CC0 贴图使用账（AUD-402/552），无可见网格。 |
| `src/CampusSpike.cs:1614` | `BuildFlagpole` | `gk.cylinder` | Flagpole/Pole | 1 | AUD-526 CylinderMesh Height=11 TopRadius=0.16<br>AUD-527 碰撞计数<br>P1a 6192 | 旗杆杆身 CylinderMesh；AUD-526 与 P1a 6192 按 Mesh 类型与尺寸硬钉。 |
| `src/CampusSpike.cs:2967` | `BuildLightingProps` | `gk.box` | WGlowD_0 | 1 | AUD-411 WGlow=25<br>AUD-412 必须 BoxMesh<br>P1a 4142/4232/4262 | 宿舍南立面夜景亮窗 2 片之一；AUD-412 明确要求 BoxMesh（发光材质语义）。 |
| `src/CampusSpike.cs:2971` | `BuildLightingProps` | `gk.box` | WGlowD_1 | 1 | AUD-411 WGlow=25<br>AUD-412 必须 BoxMesh | 宿舍南立面夜景亮窗 2 片之二；同 WGlowD_0。 |
| `src/CampusSpike.cs:3557` | `BuildPlazaTerrazzo` | `gk.cylinder` | PlazaApron | 1 | AUD-611 必须 CylinderMesh<br>AUD-612 分层直径<br>AUD-613 顶面抬升<br>AUD-614 零碰撞 | 宿舍前广场三层环盘外圈 CylinderMesh；AUD-611 按 Mesh 类型硬钉。 |
| `src/CampusSpike.cs:3559` | `BuildPlazaTerrazzo` | `gk.cylinder` | PlazaRing | 1 | AUD-611<br>AUD-612<br>AUD-613 | 广场压边环 CylinderMesh。 |
| `src/CampusSpike.cs:3561` | `BuildPlazaTerrazzo` | `gk.cylinder` | PlazaTerrazzoInner | 1 | AUD-611<br>AUD-612<br>AUD-613 | 广场水磨石内盘 CylinderMesh。 |
| `src/CampusSpike.cs:3590` | `BuildLake` | `gk.cylinder` | Lake/WaterSurface | 1 | AUD-730 CylinderMesh r=14 h=0.1 顶 0.35<br>P1a 4362-4375 读 MaterialOverride 做 UV 漂移/tint | 湖面 CylinderMesh；AUD-730 与 P1a 水面材质断言双重锁定。 |
| `src/CampusSpike.cs:6105` | `BuildFacadeWindows` | `gk.box` | WGlowT_0..13 | 14 | AUD-411 WGlow=25（主楼 14）<br>AUD-412 WGlowT_0/1 必须 BoxMesh<br>P1a 4140-4141 TeachingScaleRoot/WGlowT_0 路径 | 主楼南立面夜景亮窗 14 片（按 WindowLightRules 20% 抽亮）；AUD-412 钉 BoxMesh、P1a 钉直接路径。 |
| `src/CampusSpike.cs:6178` | `BuildFacadeWindows` | `gk.box` | DuskLitWindows/DuskPane_<i> | 5 | DuskLitWindows 组名被 DayNightLighting.cs:560-565 按名查找<br>P22GateShot.cs:1370/1774 按组名取证<br>与 WGlowT 同坐标/同尺寸，18:00 严格重合 | 黄昏亮窗（teachLit 每 3 格取 1 → 5 片）；无直接 AUD 类型断言，但组名/时段切换/换批重合锁定，迁移须与 WGlow 同批。 |
| `src/CampusSpike.cs:6746` | `Building` | `gk.box` | Canteen_RoofTrim | 1 | AUD-430 Canteen_RoofTrim 必须 BoxMesh 且 Size.Y≤0.7<br>AUD-429 立面细件零碰撞 | 食堂屋顶薄板 BoxMesh（宽+1.6、厚 0.6）；AUD-430 硬钉 BoxMesh 与厚度。 |
| `src/CampusSpike.cs:6905` | `BuildingWithDoor` | `gk.box` | DormitoryBuilding_RoofTrim | 1 | AUD-430 DormitoryBuilding_RoofTrim 必须 BoxMesh 且 Size.Y≤0.7 | 宿舍楼屋顶薄板 BoxMesh（BuildingWithDoor 的 !visualFromAsset 分支；教学楼 visualFromAsset=true 不建此件）。 |
| `src/CampusSpike.cs:7114` | `BuildDormInterior` | `gk.box` | Dorm2F_Slab_N/S/W/E | 4 | AUD-282 4 块楼板必须 BoxMesh 且与碰撞同尺寸/板面 y=3.0<br>P1a 复验#7 材质/覆盖<br>AUD-541 共享 Textured | 宿舍 2F 楼板 4 块 BoxMesh（水磨石 T_Terrazzo 共享材质）；AUD-282 直接读 BoxMesh.Size。 |
| `src/CampusSpike.cs:7157` | `BuildDormInterior` | `gk.box` | Dorm2F_Stair/Step_1..11 | 11 | AUD-283 11 级 Step_ 读 BoxMesh.Size（run 0.28/宽 1.2/第11级顶 2.75）<br>P1a 6596 CountByPrefix(Step_)==11 | 宿舍 2F 直跑楼梯 11 级可见踏步 BoxMesh；AUD-283 与 P1a 双锁。 |
| `src/CampusSpike.cs:7808` | `BuildGroundFloorInterior` | `gk.box` | Dorm1F_Floor | 1 | P1a 复验#6 Mesh is BoxMesh + 板面/覆盖/零碰撞/共享材质<br>AUD-541 共享 Textured | 宿舍 1F 水磨石地板 BoxMesh（19.4×0.08×11.4）；P1a 复验#6 直接断言 BoxMesh。 |
| `src/CampusSpike.cs:7815` | `BuildGroundFloorInterior` | `gk.box` | Teach1F_Floor | 1 | P1a 复验#6 Mesh is BoxMesh<br>AUD-541 共享 Textured | 教学楼 1F 水磨石地板 BoxMesh（挂 TeachingScaleRoot）；P1a 复验#6 直接断言 BoxMesh。 |

### 5.5 有意特效/贴花面片（intentional_effect，8 处）

> 逐项确认**允许保留**（不是低质模型缺陷）：均为运行时特效/贴花/阴影/海报面片，面片类型与材质是表现语义的一部分。

| 文件:行 | 方法 | 构造类型 | 节点/目标 | 实例数 | 锁定断言 | 分类说明 |
|---|---|---|---|---|---|---|
| `src/CampusSpike.cs:2634` | `BuildFogParticles` | `new.planemesh` | ExtFog_Ground_Playground/DrawPass1 | 1 | P1a 4162-4177 钉 PlaneMesh FaceY/材质参数 | GPUParticles3D DrawPass1 贴地雾粒子面片（非 MeshInstance3D）；有意特效，保留。 |
| `src/CampusSpike.cs:4472` | `BuildWetForecourt` | `new.planemesh` | Vis_ForecourtSeamUnderlay | 1 | — | 前庭 2×2m 石板缝下的深灰兜底面（PlaneMesh 34×68，y=0.009，不投影、无碰撞）；有意遮缝面片，保留。 |
| `src/CampusSpike.cs:8026` | `BuildDormRoom203` | `new.quadmesh` | WallPoster203 | 1 | — | 203 北墙旧校园海报贴片（QuadMesh 0.62×0.82 + PngAsset 双面共享材质）；有意贴花面片，保留。 |
| `src/CampusSpike.cs:8435` | `Lamp` | `new.quadmesh` | Lamp_<NN>_Pool | 19 | DayNightLighting.cs:218-241 按 *_Pool 结尾收集并写 pool_strength | 路灯地面光斑水平面片（5×5 QuadMesh + 加色 shader，白天 Visible=false）；21 盏灯中 2 盏坏灯不建 → 19 片；有意特效，保留。 |
| `src/PlayerAvatar.cs:1003` | `AddBlobShadow` | `new.planemesh` | PlayerAvatar/BlobShadow | 1 | — | 角色脚下椭圆软阴影贴片（PlaneMesh 1.14×0.68 + 64² 程序化 alpha 贴图）；主路径 TryLoadCharacterModel 保留调用，有意贴花，保留。 |
| `src/Pressure/DelusionSystem.cs:305` | `SpawnGhostFigure` | `new.capsulemesh` | DelusionFigure | — | — | 臆想黑影：运行时临时 CapsuleMesh（纯黑、挂 Area3D 凝视判定、DelusionFade 生命周期自动销毁）；有意特效，保留。 |
| `src/Pressure/DelusionSystem.cs:358` | `SpawnFakeDoor` | `new.quadmesh` | DelusionDoor | — | — | 臆想假门：贴墙射线命中点的 QuadMesh 深色门洞片 + Area3D 触摸判定；临时淡出；有意特效，保留。 |
| `src/World/ClassroomPilot.cs:290` | `BuildClassroomPilot` | `new.quadmesh` | ClassroomBoardArt | 1 | — | 教室后墙板报贴图面片（QuadMesh 1.10×0.72 + ClassroomBoardPoster 共享 PngAsset）；有意贴花，保留。 |

### 5.6 降级/兜底/遗留路径（fallback，14 处）

> 主路径可达性逐项标注：本批 14 处主路径全部为 0（`ai_hero_v4_hq.glb`、`crowd_far.glb`、`crowd_near.glb`、
> Kenney 模型等资产均在盘）；仅在资产缺失、v2 遗留资产或取证探针路径下才可达。

| 文件:行 | 方法 | 构造类型 | 节点/目标 | 实例数 | 锁定断言 | 分类说明 |
|---|---|---|---|---|---|---|
| `src/CampusSpike.cs:2020` | `BuildCrowdStudent` | `new.capsulemesh` | CrowdStudent/Simple/Body | 0 | — | 人群远档三件套兜底：仅 TryAddCrowdFarVisual 返回 false（crowd_far.glb 缺失）才建；资产在盘 → 主路径不可达。 |
| `src/CampusSpike.cs:2024` | `BuildCrowdStudent` | `new.spheremesh` | CrowdStudent/Simple/Head | 0 | — | 人群远档兜底头球；crowd_far.glb 在盘 → 主路径不可达。 |
| `src/CampusSpike.cs:2029` | `BuildCrowdStudent` | `new.boxmesh` | CrowdStudent/Simple/Backpack | 0 | — | 人群远档兜底背包盒；crowd_far.glb 在盘 → 主路径不可达。 |
| `src/CampusSpike.cs:2421` | `BuildNamedStudent` | `new.capsulemesh` | NamedStudent/Student/Body | 0 | — | 命名 NPC 缺盘兜底胶囊：仅 modelScene==null 才走；Kenney/crowd_v5 资产在盘 → 主路径不可达。 |
| `src/CampusSpike.cs:2426` | `BuildNamedStudent` | `new.spheremesh` | NamedStudent/Student/Head | 0 | — | 命名 NPC 缺盘兜底头球（同上）。 |
| `src/CampusSpike.cs:2432` | `BuildNamedStudent` | `new.boxmesh` | NamedStudent/Student/Backpack | 0 | — | 命名 NPC 缺盘兜底背包盒（同上）。 |
| `src/CampusSpike.cs:6738` | `Building` | `gk.box` | Building(<name>) 本体盒 | 0 | — | Building() 的 !visualFromAsset 分支；唯一调用 Canteen 传 visualFromAsset=true → 主路径不可达（死分支）。 |
| `src/NPC/UniformVariants.cs:201` | `Rebuild` | `new.arraymesh` | UniformVariants.Rebuild | 0 | — | v2 校服顶点色重写：复制整套 surfaces 重建 ArrayMesh（数据变换，非新增内容几何）；主路径人群使用 crowd_near.glb 不经过，v2 兜底路径与 P22 取证探针仍可达。 |
| `src/PlayerAvatar.cs:134` | `Build` | `gk.cylinder` | Build()/ArmL/CuffL | 0 | — | PlayerAvatar.Build() 程序化基元替身袖口；TryLoadAiModel/TryLoadMvpModel 任一成功即提前 return（ai_hero_v4_hq.glb 在盘）→ 主路径不可达。 |
| `src/PlayerAvatar.cs:135` | `Build` | `gk.cylinder` | Build()/ArmR/CuffR | 0 | — | 程序化替身右袖口；主路径不可达。 |
| `src/PlayerAvatar.cs:774` | `Limb` | `gk.cylinder` | Build()/Limb | 0 | — | 程序化替身四肢 / 袖口圆柱工厂；仅 Build() 回退路径调用。 |
| `src/PlayerAvatar.cs:779` | `(顶层)` | `gk.box` | Build()/Box | 0 | — | 程序化替身 Box 包装（旧护栏计入 PlayerAvatar 的唯一 1 处 GeometryKit.Box(）；主路径不可达。 |
| `src/PlayerAvatar.cs:782` | `(顶层)` | `gk.sphere` | Build()/Sphere | 0 | — | 程序化替身 Sphere 包装；主路径不可达。 |
| `src/PlayerAvatar.cs:2577` | `AddPantsStripe` | `new.arraymesh` | AddPantsStripe 重建网格 | 0 | — | M7BM 裤侧白条运行时重建 ArrayMesh（复制源 surfaces + 追加 stripe surface）；仅源材质名 tripo_tex_material 命中才生效；主路径 ai_hero_v4_hq 材质为 hero_body/hero_head → 早退；v2 兜底资产仍可达。 |

### 5.7 排除基建（excluded_infra，6 处）

> 按规则排除：工厂定义本身、合批器、共享基元字段、零三角占位——不是内容几何。

| 文件:行 | 方法 | 构造类型 | 节点/目标 | 实例数 | 锁定断言 | 分类说明 |
|---|---|---|---|---|---|---|
| `src/CampusSpike.cs:5829` | `(顶层)` | `unitsphere.decl` | UnitSphere 字段 | — | — | 共享基元字段声明（SphereMesh Radius=0.5 Height=1）；工厂/共享定义，不算内容构造点。 |
| `src/CampusSpike.cs:6865` | `BuildingWithDoor` | `new.surfacetool` | TeachingBuilding（零三角占位 MeshInstance） | 1 | — | BuildingWithDoor(visualFromAsset=true) 分支：SurfaceTool 空提交出零三角网格，仅供按名/AUD-706/AUD-541 命中；不是可见几何。 |
| `src/GeometryKit.cs:757` | `Box` | `new.boxmesh` | GeometryKit.Box 工厂定义 | — | — | GeometryKit 工厂定义本身（被调用方按调用点计数），排除。 |
| `src/GeometryKit.cs:764` | `Cylinder` | `new.cylindermesh` | GeometryKit.Cylinder 工厂定义 | — | — | GeometryKit 工厂定义本身，排除。 |
| `src/GeometryKit.cs:771` | `Sphere` | `new.spheremesh` | GeometryKit.Sphere 工厂定义 | — | — | GeometryKit 工厂定义本身，排除。 |
| `src/VisualMeshBatcher.cs:190` | `MergeIntoGroupSpace` | `new.arraymesh` | VisualMeshBatcher.MergeIntoGroupSpace | — | — | 合批器：把现有 PrimitiveMesh 顶点烘成一张 ArrayMesh 以减 draw call；不是内容几何，按规则排除。 |

### 5.8 碰撞/语义辅助（collision_aux，66 处，不计入）

全部是 `GeometryKit.StaticBox(`：`src/CampusSpike.cs` 65 处（`BuildCampus`、`BuildGatehouseFurniture`、
`BuildBenches`、`BuildTrashCans`、`BuildDormSuppliesStation`、`BuildSceneContent`、`BuildTree`、`BuildGatehouse`、
`BuildPerimeterWalls`、`BuildBreachPair`、`Slab`/`Pillar` 辅助、`Building`、`BuildingWithDoor`、`BuildDormInterior`、
`BuildDormUpperFloors`、`BuildDormFlight`、`BuildClinic`、`BuildBroadcastRoom`、`BuildTeachersOffice`、
`BuildDormRoom203`、`BuildDormWaterRoom` 等）与 `src/World/ClassroomPilot.cs:394`（`AddRoomWall`）。
逐条清单见 `B0-visual-geometry-baseline.json`（`kind = gk.staticbox`）。它们是碰撞/语义辅助，按
`PIPELINE.md §7/§8` 保留由代码/`.colliders.json` 驱动，不算缺陷。

### 5.9 旧口径 44 处 `GeometryKit.Box(` 对照

| 文件 | 旧护栏 Box 命中 | visible_model | audit_locked | fallback | intentional/excluded |
|---|---|---|---|---|---|
| `src/CampusSpike.cs` | 43 | 31 | 11 | 2 | — |
| `src/PlayerAvatar.cs` | 1 | — | — | 1 | — |
| 合计 | 44 | 31 | 11 | 2 | 0 |

- 旧护栏只覆盖了 44 处 Box，其中 31 处需迁移、11 处被审计锁定、2 处兜底死分支。
- 旧口径漏计的典型大头：`Weed_/Blade_` 360 个 UnitSphere 实例（`CampusSpike.cs:3398`）、`Pebble_` 60 个 Box
  （`:3426`）、两翼玻璃 68 片 Box（`:6543/6546/6549/6552`）、`WGlowT_W*` 9 片（`:6570`）、食堂窗 56 实例模板
  （`:6322`）、`DormitoryBuilding` 外壳 SurfaceTool 三角面（`:6876`）、Plaza/Water/Reed 等 18 处 `GeometryKit.Cylinder(`、
  `Guard`/门卫/被褥/电池等 `new *Mesh` 39 处构造点（含工厂/合批器 4 处排除）。

## 六、审计锁清单摘要（完整见 `B0-audit-locks.md`）

改造前必须先改的硬锁（P0，按 Mesh 类型/尺寸断言）：

| 断言 | 锁定对象 | 影响批次 |
|---|---|---|
| `SceneWiringAudit.cs:1569-1575` AUD-412 | `WGlowT_0/1`、`WGlowD_0/1` 必须 `BoxMesh` | B2 |
| `SceneWiringAudit.cs:1689-1703` AUD-430 | `Canteen_RoofTrim`、`DormitoryBuilding_RoofTrim` 必须 `BoxMesh` 且 `Size.Y≤0.7` | B2 |
| `SceneWiringAudit.cs:880-904` AUD-282/283 | `Dorm2F_Slab_*`、`Step_1..11` 读 `BoxMesh.Size` | B3 |
| `SceneWiringAudit.cs:3312-3324` AUD-611/612/613 | `PlazaApron/PlazaRing/PlazaTerrazzoInner` 必须 `CylinderMesh` 且读 `TopRadius` | B1 |
| `SceneWiringAudit.cs:2094-2099` AUD-526 + `P1aSelfTest.cs:6191-6196` | `Flagpole/Pole` 必须 `CylinderMesh`，r0.16 h11 | B4 |
| `SceneWiringAudit.cs:3340-3347` AUD-730 | `Lake/WaterSurface` 必须 `CylinderMesh` r14 h0.1 顶 0.35 | B1 |
| `P1aSelfTest.cs:6295-6304` 复验#6 | `Dorm1F_Floor`、`Teach1F_Floor` 必须 `BoxMesh` | B3 |

其余名称/前缀计数锁（AUD-411/424/431/601–607/617/707/708/710/712/729/731 等）、行为锁
（`DayNightLighting` 按名收 `WGlowD/T`、`DuskLitWindows`、`*_Pool`；`VisualMeshBatcher` 跳过 `WGlow*`）、
材质/贴图账锁（AUD-541/706/402/552）与 `BuiltCount`/checks 基线见 `B0-audit-locks.md` §2–§4。

## 七、改后回归（2026-12-22 复跑，确认与开工前一致）

| 门禁 | 实测输出摘要 | 与开工前 |
|---|---|---|
| Rebuild | 0 个错误 / 30 个警告 | 一致 |
| xUnit | 772/772 通过 | 一致 |
| gdUnit4Net | 4/4 通过 | 一致 |
| 旧代码几何门控 | `CHECK_NO_CODE_GEOM_PASS files=2 hits=44 baseline=44` | 一致 |
| 本地路径门控 | `CHECK_LOCAL_PATHS_PASS files=2665` | 一致 |
| headless 自检 | `SPIKE_PASS built=1818 ... on_floor=True`、`DORM2F_WALK 4/4`、`P1A_PASS checks=1331` | 一致 |
| 场景审计 | `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0` | 一致 |
| B0 新审计 | 173 扫描 / 101 内容 / 16·63·8·14；`--check` PASS | 新增（报告模式） |

## 八、遗留问题与风险

1. **旧文档基线过时**：`PIPELINE.md §9` 仍写 `built=1979 / P1A checks=1091 / audit checks=210 na=1 / xUnit 596`，
   当前实测为 `1818 / 1331 / 221 / 772`。本批未改 `PIPELINE.md`（只读参考），建议后续批次顺手同步。
2. **旧护栏口径仍只覆盖 Box**：为不破坏 CI，本批新脚本默认报告模式、未接入 `verify.ps1`/`ci.yml`；
   后续批次全部完成后建议把 `--check` 接入并在 PR 说明新基线（101 起只降不升）。
3. **分类表行号锚定**：`SITES` 用 `file + line + must` 锚定；任何批次改动这些行后需更新分类表
   （脚本会报 `STALE`/`UNCLASSIFIED`）。`--update-baseline` 只更新计数基线，不自动改分类表。
4. **`runtime_instances` 为静态推算**：循环/条件件（如 `WGlowT_14 / WGlowT_W9 / DuskPane5 / Lamp_Pool19`）按
   现有审计/规则求得；实际以 `--audit`（AUD-411/432/617 等）与 `BuiltCount` 为准。`DelusionSystem` 两处特效为
   运行时随机生成，未填固定实例数。
5. **新发现的高优先级可迁移存量**：`DormitoryBuilding` 整栋外壳仍是 SurfaceTool 代码三角面（`CampusSpike.cs:6876`，
   碰撞红线不动、视觉可资产化）；`Weed_/Blade_` 360 个 UnitSphere 实例（`CampusSpike.cs:3398`）；两翼玻璃 68 片
   Box（依赖 `BoxMesh` 面 UV 的 `WindowGlass` shader 与 `VisualMeshBatcher`）；食堂 7 樘旧窗 MultiMesh 模板
   `BoxMesh(1³)`。这些在旧护栏里几乎完全不可见。
6. **降级路径仍留有代码**：`PlayerAvatar` 程序化替身 5 处、`AddPantsStripe` 1 处、人群/NPC 缺盘兜底 6 处、
   `UniformVariants.Rebuild` 1 处、`Building()` 死分支 1 处；主路径均不可达（资产在盘验证），B5 可评估清理，
   清理时同步更新 `check_no_code_geom.py` 基线（`PlayerAvatar.cs` 1 → 0）与 P22 取证探针调用。
7. **`SouthGate_BeamMesh` 是隐形贴图载体**（`Visible=false`，承载 `GateConcrete` 的 AUD-402/552 使用账），
   不是可见模型；清理前必须先核对 CC0 贴图使用账。
