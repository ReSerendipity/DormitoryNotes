# V1a · 外围地形与远景层（v1_outer_backdrop_s73）收尾报告

> 日期：2026-12-24 ｜ 仓库：C:/Users/<user>/repo/DormitoryNotes ｜ 分支 `main` ｜ HEAD `634a3d8`
> 状态：**V1a 收尾完成，工作区未 commit / 未 push**。本批只做 V1a（外围地形 + 远景树线/楼群），未越界 V1b–V1e / V2–V5。
> 口径提醒：**门禁通过 ≠ 画面完成**。本批交付的是校园外围一圈地形与远景剪影的环境底层，不是整体美术升级；既有空草皮、立面密度、光照层次仍是后续 V1b–V4 的范围。

---

## 0. 摘要

- **资产**：新增单套件真模 `assets/art/models/site/v1_outer_backdrop_s73.glb`（6 mesh / 3,428 tris / 3 材质名 / images=0 / textures=0 / animations=0 / skins=0 / cameras=0 / lights=0；碰撞表为空）。`check_glb.py` 除 **PIVOT FAIL（多件套件预期）**外全 PASS，不写作全绿。
- **代码**：`src/World/V1Environment.cs` 新增 `Campus/V1_Backdrop` 组与 6 个子节点（1 件地形 MeshInstance3D + 5 个 MultiMesh，共 138 实例：天际线 18 + 远景树 120）；`src/CampusSpike.cs` 仅插入 1 行 `BuildV1Environment(campus);`。零碰撞/交互/灯光/Label3D，`BuiltCount` 不变（`SPIKE_BUILT nodes=1818`）。
- **审计**：`SceneWiringAudit` 新增 **AUD-801**，`--audit` checks **221 → 222**（na=1 / failures=0 / groups=48/48）；`audit_code_geometry.py --check` 保持 **content_sites=8 baseline=8**（扫描 79，0 stale / 0 unclassified），`V1Environment.cs` 命中 0。
- **截图**：修正截图工具相机口径后重拍 4 张（01/03/12/13），与 `final-tour/` 原图**同机位同时刻**（经验证 FOV 口径一致，红色地标包围盒逐像素对齐）。
- **门禁**：Rebuild 0 错/30 警；xUnit 772/772；gdUnit4Net 4/4（未清缓存，非冷缓存验证）；静态三项 PASS；headless / `--audit` / `--p22-perf` ×3 全部在预算内或持平（dc 665 触顶 +6）。
- **结论**：V1a 范围内资产、接入、审计、门禁、性能均达标；视觉上「墙外纯色虚空」问题被打破，但**南门正门外中轴视野仍偏空**、远景为低模剪影，列为遗留风险。

---

## 1. 范围与不做项

### 1.1 本批做（仅 V1a）

1. 核对并收口既有 V1a 资产/代码/审计/探针结果（不推倒重来）。
2. 删除临时工具 `devtools/V1aProbe.cs`、`devtools/V1aShot.cs`（含 .uid，如有），把 `devtools/DevToolsEntry.cs` 还原到 `git diff` 为空。
3. 排查并修正 12/13 号机位取景差异，重拍 01/03/12/13 四张，与 `final-tour/` 同机位同时刻。
4. 视觉验收（板边/虚空、遮挡/z-fight、剪影落地/成组）。
5. 复跑全部门禁并归档日志到 `reports/archive/blender-migration/v1a/`。
6. 写本报告。

### 1.2 不做（硬约束）

- 不做 V1b–V1e / V2–V5；不改碰撞、导航、剧情、存档、`BuiltCount` 统计口径、共享材质身份。
- 不改 8 个冻结 content_sites、B5d 行为、既有 AUD/P1a 断言；除既有 1 行 hook 外不改 `src/CampusSpike.cs` 行数语义。
- 不改雾/天空/光照/DayNight；不新建贴图、不引外部素材；不改既有 GLB/.blend/CC0 文件与哈希。
- 不改 `reports/archive/blender-migration/final-tour/` 原图；不 commit / 不 push。

---

## 2. 资产

| 项 | 路径 / 值 |
|---|---|
| Blender 生成脚本 | `art/tools/build_v1_outer_backdrop_s73.py`（19,881 B） |
| `.blend` 源文件 | `art/src/site/v1_outer_backdrop_s73.blend`（169,906 B） |
| GLB | `assets/art/models/site/v1_outer_backdrop_s73.glb`（157,724 B） |
| 导入旁文件 | `assets/art/models/site/v1_outer_backdrop_s73.glb.import`（1,201 B） |
| 碰撞表 | `assets/art/models/site/v1_outer_backdrop_s73.colliders.json` = `{"units":"m","boxes":[]}` |
| 运行期材质 | 共享缓存 `V1OuterTerrain` / `V1Skyline` / `V1FarFoliage`（`GeometryKit.Textured/Solid`，AUD-541 口径） |

GLB 顶层明细（`reports/archive/blender-migration/v1a/glb-detail.log`）：nodes=7（1 root `v1_outer_backdrop_s73` + 6 mesh），root 无旋转/平移/缩放；每 mesh 单 primitive（材质槽=1）。

| Mesh | tris | GLB 材质名 | 说明 |
|---|---:|---|---|
| `OuterTerrain` | 2,720 | `V1OuterTerrain` | 800×900 m 地形裙边，网格 35×42 顶点 |
| `Skyline_Town_A` | 286 | `V1Skyline` | 平顶礼堂+山墙住宅+台阶块+水塔剪影 |
| `Skyline_Town_B` | 268 | `V1Skyline` | 锯齿厂房+烟囱+公寓+水塔+筒仓剪影 |
| `FarTree_A` | 46 | `V1FarFoliage` | 高大针叶塔松剪影 |
| `FarTree_B` | 52 | `V1FarFoliage` | 阔叶双冠剪影 |
| `FarTree_C` | 56 | `V1FarFoliage` | 双干白杨剪影 |
| **合计** | **3,428** | 3 材质名 | 6 mesh |

- 计数核对：`images=0 / textures=0 / animations=0 / skins=0 / cameras=0 / lights=0 / extensions=[]`。
- `python art/tools/check_glb.py ... --max-tris 6000 --require-mesh OuterTerrain --require-mesh Skyline_Town_A --require-mesh Skyline_Town_B --require-mesh FarTree_A --require-mesh FarTree_B --require-mesh FarTree_C`（`check_glb.log`）：
  - PASS：ROOT 单根 / CAMERA 无相机 / LIGHT 无灯光 / MESH 必需 mesh / TRIS 3428≤6000 / MATERIAL slots=1 / ORIENT 根无旋转。
  - **FAIL：PIVOT 底面中心（cx=0.0000 cz=-50.0000 ymin=-0.1400 tol=0.0050）——多件套件按各自旧节点/地形中心建，属预期，不是画面缺陷；RESULT FAIL 为预期项组合，报告不得写作全绿。**

---

## 3. C# 接入与节点清单

- 新增 `src/World/V1Environment.cs`（`public partial class CampusSpike`）：
  - `BuildV1Environment(campus)` → `BuildV1Backdrop(campus)`，建组 `Campus/V1_Backdrop`。
  - `InstantiateKitAsset(SiteAssetDir, campus, "v1_outer_backdrop_s73", "V1BackdropKit")`，`FindKitMesh` 取 6 mesh，`ReleaseKitRoot(kit)`；缺资产只 `GD.PushError`，不回退代码几何。
  - 地形：`MeshInstance3D` `V1_Backdrop_OuterTerrain`，`CastShadow=Off`，`CustomAabb=(-400,-1,-500)/800×16×900`。
  - 批次：`MultiMeshInstance3D` + `MultiMesh(TransformFormat=Transform3D)`，`CastShadow=Off`，逐面换回共享材质；实例数 **Skyline_A=10 / Skyline_B=8 / FarTree_A=45 / FarTree_B=45 / FarTree_C=30**（合计 138 = 18 楼 + 120 树）。
  - 摆放：确定性表（无 Random）；全部位于校园与 16 m 外环带之外（x<-85 / x>85 / z<-160 / z>62），避开 `Vis_GateOuterGround` 顶面，南门轴线 |x|<12 m 留开口；基座高度取与 Blender 同一解析地形公式（`V1TerrainHeight`/`V1TerrainMeshHeight`）。
- `src/CampusSpike.cs`：`BuildCampus(...)` 末尾插入 1 行 `BuildV1Environment(campus);`（第 1164 行），无其他改动。
- 节点清单（`Campus/V1_Backdrop` 下）：
  1. `V1_Backdrop_OuterTerrain`（MeshInstance3D）
  2. `V1_Backdrop_Skyline_A`（MultiMeshInstance3D）
  3. `V1_Backdrop_Skyline_B`（MultiMeshInstance3D）
  4. `V1_Backdrop_FarTree_A`（MultiMeshInstance3D）
  5. `V1_Backdrop_FarTree_B`（MultiMeshInstance3D）
  6. `V1_Backdrop_FarTree_C`（MultiMeshInstance3D）
- 运行期探针（清理前，`probe-headless.log` / `probe-gui.log`）：`V1A_PROBE_RESULT PASS failures=0 instances=138 trees=120 skyline=18`；组内零碰撞/零灯/零 Label；`BuiltCount=1818`；批次落地 `sink=[0.10,0.24]m`（无悬空）；6 节点/共享材质/`cast_shadow=Off` 全 PASS。

---

## 4. 审计影响

### 4.1 运行期场景审计（先增检查，再验证）

- `devtools/Audit/SceneWiringAudit.cs` 新增 **AUD-801**（`AuditV1Backdrop`）：`V1_Backdrop` 组存在、6 个约定节点齐备、组内零碰撞、`V1_Backdrop_OuterTerrain` 为 `ArrayMesh` 且挂共享材质 + `CastShadow=Off`。
- `--audit` 读数：**checks 221 → 222**，`na=1 failures=0 groups=48/48 unimplemented=0`（`audit.log`）。通过项不逐条打印（`Check()` 只打印失败），AUD-801 由 checks 总数 222 与清理前探针共同佐证。

### 4.2 代码几何全量审计（重锚说明）

- `src/CampusSpike.cs` 因新增 1 行 hook，`art/tools/audit_code_geometry.py` 的 CampusSpike 锚点整体顺移重锚；`--check` 实测 **PASS content_sites=8 baseline=8**（扫描 79 = collision_aux 66 + 内容 8 + excluded_infra 5；**0 stale / 0 unclassified**，`audit_code_geometry.log`）。
- `src/World/V1Environment.cs` 未命中任何代码几何模式（summary 文件分布中不出现），即 **V1Environment.cs 命中 0**；未新增 `GeometryKit.Box/Cylinder/Sphere`、`new *Mesh`、`SurfaceTool` 等可见几何。
- 基线 `art/tools/code_geometry_baseline_v2.json` 未改（content_sites 8 不变）；旧护栏 `check_no_code_geom.py` 保持 `files=1 hits=1 baseline=1`。
- `P1aSelfTest.cs` 未改：`P1A_PASS checks=1332` 原样。

---

## 5. 门禁实测（全部为本批实际命令输出，日志在 `reports/archive/blender-migration/v1a/`）

| # | 命令（PowerShell，仓库根；先设 `DOTNET_ROOT`/`PATH`） | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild --nologo` | **0 个错误 / 30 个警告** | `build.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | **已通过 772 / 总计 772，失败 0** | `xunit.log` |
| 3 | `$env:GODOT_BIN=$godot; dotnet test tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj --nologo` | **已通过 4 / 总计 4，失败 0**（**未清缓存，非冷缓存验证**） | `gdunit4.log` |
| 4 | `python art/tools/check_no_code_geom.py` | **CHECK_NO_CODE_GEOM_PASS files=1 hits=1 baseline=1** | `check_no_code_geom.log` |
| 5 | `python art/tools/audit_code_geometry.py --check` | **CHECK_CODE_GEOM_V2_PASS content_sites=8 baseline=8**（扫描 79；0 stale / 0 unclassified） | `audit_code_geometry.log` |
| 6 | `python tools/check_local_paths.py` | **CHECK_LOCAL_PATHS_PASS files=2665** | `check_local_paths.log` |
| 7 | `& $godot --headless --path . --quit-after 30000` | `SPIKE_BUILT nodes=1818`；`SPIKE_PASS built=1818 waypoints=5 walked=101.4m on_floor=True`；`DORM2F_WALK waypoints=4/4 fell=False`；`P1A_PASS checks=1332`；既有噪声 `Node not found: "Camera3D" (P1fStepWalker)` | `spike.log` |
| 8 | `& $godot --headless --path . -- --audit` | **SCENE_AUDIT_PASS checks=222 na=1 failures=0 groups=48/48 unimplemented=0** | `audit.log` |
| 9 | `& $godot --path . -- --p22-perf --quality=Medium` ×3 | 见 §6 | `p22-perf-1/2/3.log` |
| 10 | `python art/tools/check_glb.py assets/art/models/site/v1_outer_backdrop_s73.glb --max-tris 6000 --require-mesh ...` | ROOT/CAMERA/LIGHT/MESH/TRIS/MATERIAL/ORIENT PASS；**PIVOT FAIL 预期**；RESULT FAIL | `check_glb.log` |

> gdUnit4Net 说明：本批未执行“清缓存后首跑”，因此**不能声称冷缓存首次即绿**；实测为热缓存 4/4。历史上 B4c/B4e/B5d/B6 的冷缓存首跑曾出现 3 条超时、热缓存重跑 4/4，后续批次清缓存时需保留两份日志。

---

## 6. 性能（`--p22-perf` ×3，GUI 前台、无其它 Godot 进程、默认 Medium）

| 次 | frame_ms | dc | prim | vram_mb | lows avg / p1 / worst |
|---|---:|---:|---:|---:|---|
| 1 | 25.05 | 665 | 875,125 | 1757 | 25.05 / 27.31 / 27.31 ms |
| 2 | 24.52 | 665 | 875,125 | 1757 | 24.52 / 25.00 / 25.00 ms |
| 3 | 23.43 | 665 | 875,125 | 1757 | 23.43 / 26.39 / 26.39 ms |

**3 次中位 frame_ms = 24.52 ms**。

预算对照（B6 参照：24.52/24.53/25.47 ms；dc 659/659/658；prim 869,673/869,673/868,270；vram 1756 MB）：

| 指标 | 预算 | 实测 | 结论 |
|---|---|---|---|
| dc | ≤ +6（总 ≤665） | 665（+6） | **触顶但未超**；后续批次再加独立实例有超限风险 |
| prim | ≤ +15k | 875,125（+5,452） | 通过 |
| vram | ≤ 1800 MB | 1757 MB | 通过（+1 MB） |
| frame_ms 中位 | ≤ 27.5 ms | 24.52 ms | 通过 |

宿主负载说明：测量时后台存在 妙手 / Doubao / RayLink 等进程；三次读数稳定，dc/prim/vram 完全一致，frame_ms 中位与 B6 参照持平（24.52 ms）。不写作“全绿”，只陈述实测。

---

## 7. 固定机位前后对照（相对路径）

before = `final-tour/` 原图（未改动）；after = `v1a/after/` 本批重拍。

| # | 时刻 | 机位（位置 / yaw / pitch） | before | after |
|---|---|---|---|---|
| 01 | 09:00 | `(0,1.65,13)` yaw 0° pitch 0.03 | `reports/archive/blender-migration/final-tour/01-gate-campus-0900.png` | `reports/archive/blender-migration/v1a/after/01-gate-campus-0900.png` |
| 03 | 09:00 | `(0,1.65,41)` yaw 180° pitch 0.07 | `reports/archive/blender-migration/final-tour/03-outer-gate-apron-0900.png` | `reports/archive/blender-migration/v1a/after/03-outer-gate-apron-0900.png` |
| 12 | 15:00（关雾） | `(42,36,8)` yaw 47° pitch −0.60 | `reports/archive/blender-migration/final-tour/12-aerial-campus-1500.png` | `reports/archive/blender-migration/v1a/after/12-aerial-campus-1500.png` |
| 13 | 15:00（关雾） | `(0,50,72)` → `(0,0,-28)` yaw 0° pitch −0.464 | `reports/archive/blender-migration/final-tour/13-aerial-ring-1500.png` | `reports/archive/blender-migration/v1a/after/13-aerial-ring-1500.png` |

### 7.1 取景差异根因与修正（重点）

- **现象**：上一执行者的 `v1a/after/12-aerial-campus-1500.png`、`13-...` 明显比 final-tour「更近/更大」。
- **根因（实测）**：首轮 `V1aShot.cs` **复用玩家 `Camera3D`**。诊断渲染实测抓拍瞬间 `playercam.Fov=50`（玩家越肩/第一人称逻辑把 FOV 收敛到 50），而 final-tour 截图工具使用**独立自由相机**。用同一场景渲染候选比对：FOV=50 时 13 号红色地标（操场跑道+旗）包围盒相对 final-tour 约为 **1.50×（宽）/1.57×（高）**，12 号同样更大；FOV=68 仍大约 1.03–1.05×；**FOV=70 时 13 号包围盒与 final-tour 完全一致**（`(413,359)-(996,630)`，比值 1.000/1.000），12 号 `(246,223)-(1474,847)` 比值 1.000/1.005，01 号红旗包围盒 `(353,381)-(522,495)` 逐像素一致；03 号门柱掩码高度比 1.000、右缘重合，网格目视差异仅数像素。
- **修正**：`V1aShot.cs` 改为新建独立 `Camera3D`（`TopLevel=true`、`Current=true`、`KeepAspect=KeepHeight`），**Fov=70**；机位坐标、yaw/pitch 约定（`RotationDegrees=(RadToDeg(pitch), yaw, 0)`）、推进时钟、15:00 两张临时关雾/拍完还原的口径全部不变。
- **证据留档**：`reports/archive/blender-migration/v1a/shot-f68-investigation.log`（中间 FOV=68 试验）；最终日志 `reports/archive/blender-migration/v1a/shot.log`（FOV=70，四张 `V1A_SHOT_SAVED`）。
- **未改动** `final-tour/` 任何原图；仅覆盖 `v1a/after/` 四张（重拍目标即此）。

---

## 8. 视觉验收（如实判定）

用重拍图与 final-tour 原图逐张对照，并对既有建筑/地坪区域做灰度 MAE（0–255，越小越一致）：

| 检查项 | 结果 |
|---|---|
| 12/13 关雾鸟瞰周圈是否还有既有板边/纯色虚空 | **已打破**：墙外一圈为 OuterTerrain 起伏地形 + 远景树线 + 环带楼群剪影，不再是纯色平面。地形远缘与天空在画面上缘形成自然地平线（final-tour 亦有旧地面外缘线，属同类现象）。 |
| 03 门外是否有地形+树线+远景 | **部分达标**：门外已铺地形，左右画缘各有一棵远景树；但南门轴线正前方（|x|<12 留开口）到大片开阔地为止，**中轴信息密度仍低**（见遗留风险 1）。 |
| 既有建筑/地坪/校门是否被遮挡或 z-fight | **未见遮挡/z-fight**。既有区域 MAE：13 主楼 (500,330)-(950,560)=2.83、前庭铺装=1.98、停车场=1.96；12 操场=2.97、停车=1.89；01 教学楼=2.41；03 校门=3.71。12 主楼 ROI MAE=8.45 系**新增背景树/楼进入 ROI 边缘**所致，非本体变化。 |
| 远景剪影是否成组、不贴脸、不悬空、无更大漂浮板边 | 18 栋楼分 6 组环带分布、120 棵树成组；摆放半径 94.9–156.2 m（树）/170–258 m（楼），不贴脸；基座按地形高度落地（探针 `sink=[0.10,0.24]m`，无悬空）；画面内未见比地形外缘更大的悬浮板边。 |
| 01 校内看校门/主楼 | 构图与 final-tour 一致；右侧墙外新增远景楼群，院内视角无遮挡，校门/名碑/铁栅关系不变。 |

结论：V1a 的「围墙外环境底层」目标达成；但这是**密度与边界的第一层**，场景中景/近景密度、立面、地面、光照仍是后续批次范围，不能据此说「画面完成」。

---

## 9. 临时工具清理确认

- 已删除 `devtools/V1aProbe.cs`、`devtools/V1aShot.cs`；两文件无对应 `.uid` 残留（`Get-ChildItem devtools -Filter 'V1a*'` 为空）。
- `devtools/DevToolsEntry.cs` 已还原：`git diff --stat -- devtools/DevToolsEntry.cs` 无输出，`git diff -- devtools/DevToolsEntry.cs | Measure-Object -Line` 为 0（既有的重复插入已清除）。
- 清理后重编译：`dotnet build DormitoryNotesGodot.csproj -t:Rebuild` → **0 错 / 30 警告**。
- 无残留 Godot 进程（`Get-Process *odot*` 为空）。
- 说明：运行期探针在**清理前**完成并 PASS（`probe-headless.log` / `probe-gui.log`，19:47）；工具删除后无法复跑。`probe.log`（19:45）是更早的中间失败记录（`failures=5`，placement/land 未过），已被 19:47 的两份 PASS 日志取代，原样保留不删。
- 说明：本批重拍覆盖了 `v1a/shot.log`（原为上一执行者 FOV=50 首拍日志）；根因定位改由诊断渲染与候选对比完成，中间过程留档 `shot-f68-investigation.log`。

---

## 10. 遗留风险

1. **03 南门正中视野仍偏空**：受「南门轴线 |x|<12 m 留开口」与南侧刻意留白影响，门外中轴只有开阔地形直到远缘；不是纯色虚空，但缺少行道树/门房/远景焦点。补内容需改 `V1FarTreeSpecs`/新增布置并同步探针规格，超出本批“低成本参数修正”范围，故只记录。
2. **dc=665 触顶**：相对 B6 +6，正好等于预算上限；后续 V1b–V1e 若继续加独立实例可能超 665，需走 MultiMesh/合批或重估预算。
3. **远景为低模剪影**：树 46–56 tris/棵、楼 268–286 tris/组，远看成立、近看细节有限；V5 英雄资产或 V1 后续批次再升级。
4. **地形外缘地平线**：关雾鸟瞰时地形远缘（约 ±400/500 m）与天空交界清晰可见；属预期（final-tour 也有旧地面外缘），若要更自然需雾/过渡带，涉及雾口径，超出本批。
5. **gdUnit4Net 未做冷缓存验证**：本批只跑热缓存 4/4；后续清缓存批次需保留“首跑（可能 3 条超时）+ 热缓存重跑”两份日志。
6. **探针工具已删**：后续批次若需复核 138 实例/落地/共享材质，需要按 `V1aProbe` 口径重建临时探针（本批证据以清理前 PASS 日志为准）。
7. **工作区未提交**：B0–B6 + V1a 全部改动原样保留，未 commit / 未 push；报告与截图为本地取证（图片/日志多在 `.gitignore` 内）。

---

## 11. 本批涉及文件

- 新增资产：`art/tools/build_v1_outer_backdrop_s73.py`、`art/src/site/v1_outer_backdrop_s73.blend`、`assets/art/models/site/v1_outer_backdrop_s73.glb` (+`.glb.import`)、`assets/art/models/site/v1_outer_backdrop_s73.colliders.json`。
- 新增代码：`src/World/V1Environment.cs`（+`.uid`）。
- 修改代码：`src/CampusSpike.cs`（+1 行 hook）、`devtools/Audit/SceneWiringAudit.cs`（AUD-801）、`art/tools/audit_code_geometry.py`（锚点重锚，未改基线）。
- 新增报告/日志：`reports/archive/blender-migration/V1a-outer-backdrop.md` 及 `reports/archive/blender-migration/v1a/{build,xunit,gdunit4,check_no_code_geom,audit_code_geometry,check_local_paths,spike,audit,p22-perf-1..3,check_glb,glb-detail,shot,shot-f68-investigation,probe*,_tables}.log|txt`、`reports/archive/blender-migration/v1a/after/*.png`。
- 已删临时工具：`devtools/V1aProbe.cs`、`devtools/V1aShot.cs`；`devtools/DevToolsEntry.cs` 还原为无 diff。
