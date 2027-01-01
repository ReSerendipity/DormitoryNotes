# V1b · 墙根绿带与边界树篱（v1_hedge_kit_s74）收尾报告

> 日期：2026-12-25 ｜ 仓库：C:/Users/<user>/repo/DormitoryNotes ｜ 分支 `main` ｜ HEAD `634a3d8`
> 状态：**V1b 收尾完成，工作区未 commit / 未 push**。只做 V1b（s74），未越界 V1c–V1e / V2–V5。
> 口径提醒：**门禁通过 ≠ 画面完成**。本批交付的是沿围墙墙根的绿篱/灌木底层，不是整体美术升级。

---

## 0. 摘要

- **资产**：新增单套件真模 `assets/art/models/veg/v1_hedge_kit_s74.glb`（5 mesh / 780 tris / 4 材质名 / images=0 / textures=0 / animations=0 / skins=0 / cameras=0 / lights=0；碰撞表为空 `{"units":"m","boxes":[]}`）。`check_glb.py` **RESULT PASS**（含 PIVOT 底面中心 PASS）。
- **代码**：`src/World/V1Environment.cs` 追加 `BuildV1BoundaryGreen`（组 `Campus/V1_Boundary` + 5 个 MultiMesh）；`SceneWiringAudit` 新增 **AUD-802**，checks **222 → 223**。`src/CampusSpike.cs` 未改（行数不变），`BuiltCount` 不变（`SPIKE_BUILT nodes=1818`）。
- **摆放**：绿篱 **81 段**（A/B/C 各 27）、灌木 **39 团**（A 20 / B 19），合计 120 实例，确定性表（无 Random）；南内侧墙根 + 西/东/北内侧墙根 + W/E/N 外侧土带，缺口/校门/落点/主路/广场/停车场/操场/楼体/湖全部让位。
- **门禁**：Rebuild 0 错/30 警；xUnit 772/772；gdUnit4Net 4/4（两次运行，均未清缓存）；静态三项 PASS；headless / `--audit` / `--p22-perf` ×3 全部在预算内或持平（dc=670 触顶未超）。
- **结论**：V1b 范围内资产、接入、审计、门禁、性能达标；视觉上南墙内侧墙根已出现连续绿带（见墙线补拍），但**外墙壁脚绿带在既有鸟瞰机位里几乎不可见**、早间阴影下绿篱偏暗，列为遗留风险。

---

## 1. 范围与不做项

### 1.1 本批做（仅 V1b）

1. Blender 建模导出 `v1_hedge_kit_s74.glb`（3 绿篱 + 2 灌木，零碰撞）。
2. `BuildV1BoundaryGreen` 接入：5 个 MultiMesh + 共享材质 + 确定性摆放 + 让位判据。
3. `SceneWiringAudit` 新增 AUD-802（只增不改）。
4. 固定机位 after 复拍（8 张，含墙线/缺口补拍）。
5. 全量门禁归档 `reports/archive/blender-migration/v1b/`。
6. 写本报告。

### 1.2 不做（硬约束）

- 不做 V1c–V1e / V2–V5；不改碰撞、导航、剧情、存档、`BuiltCount`、共享材质身份。
- 不改 8 个冻结 content_sites、B5d 行为、既有 AUD/P1a 断言；不改雾/天空/光照/DayNight。
- 不新建贴图、不引外部素材；不改既有 GLB/.blend/CC0 文件与哈希。
- 不改 `reports/archive/blender-migration/final-tour/` 原图；不 commit / 不 push。

---

## 2. 资产

| 项 | 路径 / 值 |
|---|---|
| Blender 生成脚本 | `art/tools/build_v1_hedge_kit_s74.py`（12,456 B） |
| `.blend` 源文件 | `art/src/veg/v1_hedge_kit_s74.blend`（106,180 B） |
| GLB | `assets/art/models/veg/v1_hedge_kit_s74.glb`（39,296 B） |
| 导入旁文件 | `assets/art/models/veg/v1_hedge_kit_s74.glb.import`（1,184 B） |
| 碰撞表 | `assets/art/models/veg/v1_hedge_kit_s74.colliders.json` = `{"units":"m","boxes":[]}` |
| 运行期材质 | 共享缓存 `V1HedgeLeafA/B`、`V1ShrubLeafA/B`（`GeometryKit.Solid`，AUD-541 口径） |

GLB 顶层明细（`glb-detail.log`）：nodes=6（1 root + 5 mesh），root 无旋转/平移/缩放；每 mesh 单 primitive（材质槽=1）。

| Mesh | tris | 尺寸（长×高×深, m） | GLB 材质槽 | 说明 |
|---|---:|---|---|---|
| `Hedge_A` | 150 | 3.20 × 1.294 × 0.90 | 0 (`V1HedgeLeafA`) | 圆顶分层绿篱，倒角+锥度+顶面正弦起伏 |
| `Hedge_B` | 130 | 3.00 × 1.130 × 0.80 | 1 (`V1HedgeLeafB`) | 小平顶窄绿篱，小圆角+微锥度 |
| `Hedge_C` | 180 | 3.50 × 1.291 × 1.00 | 0 (`V1HedgeLeafA`) | 双层（裙边+圆顶）阶梯绿篱 |
| `Shrub_A` | 160 | 1.29 × 1.084 × 1.10 | 2 (`V1ShrubLeafA`) | 双球 jitter 灌木团 |
| `Shrub_B` | 160 | 1.32 × 1.203 × 1.13 | 3 (`V1ShrubLeafB`) | 双球 jitter 灌木团（错位布局） |
| **合计** | **780** | — | 4 材质名 | 5 mesh |

- 计数核对：`images=0 / textures=0 / animations=0 / skins=0 / cameras=0 / lights=0 / extensions=[]`。
- `python art/tools/check_glb.py assets/art/models/veg/v1_hedge_kit_s74.glb --max-tris 3000 --require-mesh Hedge_A --require-mesh Hedge_B --require-mesh Hedge_C --require-mesh Shrub_A --require-mesh Shrub_B`（`check_glb.log`）：ROOT/CAMERA/LIGHT/MESH/TRIS/MATERIAL/**PIVOT**/ORIENT 全 PASS，**RESULT PASS**（本批 5 件 pivot 均在自身底面中心，未出现 V1a 的多件套件 PIVOT FAIL）。

---

## 3. C# 接入与节点清单

- `src/World/V1Environment.cs`（`public partial class CampusSpike`）：
  - `BuildV1Environment` 追加 `BuildV1BoundaryGreen(campus)`（未改 `CampusSpike.cs`）。
  - `InstantiateKitAsset(V1VegAssetDir, campus, "v1_hedge_kit_s74", "V1BoundaryKit")` + `FindKitMesh` 取 5 mesh + `ReleaseKitRoot`；缺资产只 `GD.PushError`，不回退代码几何。
  - 组 `Campus/V1_Boundary` 下 5 个 `MultiMeshInstance3D`：
    1. `V1_Boundary_Hedge_A`（27）
    2. `V1_Boundary_Hedge_B`（27）
    3. `V1_Boundary_Hedge_C`（27）
    4. `V1_Boundary_Shrub_A`（20）
    5. `V1_Boundary_Shrub_B`（19）
  - 材质：`V1HedgeLeafA (0.20,0.31,0.16)`、`V1HedgeLeafB (0.24,0.36,0.19)`、`V1ShrubLeafA (0.22,0.33,0.17)`、`V1ShrubLeafB (0.26,0.38,0.20)`，全部 `GeometryKit.Solid` 缓存实例；逐面换回共享材质 + `MaterialOverride`；`CastShadow=Off`。
  - 摆放：7 条墙线（南/北内 & 西/东内 & 西/东/北外）按 `(起点, 段数)` 确定性铺排，pitch 3.25m；实例 yaw 抖动 ±4°、缩放 0.94–1.08，种类按全局序号 %3 / %2 轮转（无连续同款）。
  - 让位 helper：`V1ReserveRects`（14 个保留矩形：主路走廊另有 `|x|≤4.5`、广场 r≤12、湖面 r≤15、操场/跑道、停车场、宿舍/食堂/一/二/三号楼、图书馆、门卫室、校门门洞、四段墙体）+ `PointAllowed(x,z)`（V1c/V1d 可复用）。绿篱 candidates 先过 `PointAllowed`，灌木另做与绿篱 ≥1.35m、互相 ≥1.2m 的间距检查。

### 3.1 与工单字面要求的一处偏离（如实记录）

- 工单要求 `MultiMesh.CustomAabb = campusFoliageBounds`。实测该盒（x[-60,60]、y[0,16]、z[-135,35]）**容不下本批强制摆放**的南侧内墙根（z≈49.7）与 W/E/N 外侧土带（x≈±61.2、z≈-136.2）：直接把 CustomAabb 设为它时整批被视锥剔除（墙线补拍图为证，多次 A/B 复现），截图中绿带完全消失。
- 处理：改用 `V1BoundaryAabb(batch)` = **campusFoliageBounds 与本批实例实际包围盒的最小外接并集**（`AddV1BoundaryBatch` 内逐批计算）。功能等价于「包含 campusFoliageBounds 的可用包围盒」，不再整批消失。其余口径（共享材质/不投影/零碰撞）不变。
- 未改 `campusFoliageBounds` 本身（位于 `CampusSpike.cs`，该行数/基线冻结）。

---

## 4. 审计影响

- `SceneWiringAudit` 新增 **AUD-802**（`AuditV1Boundary`，只增不改）：`V1_Boundary` 组在树、5 个 MultiMesh 节点齐备、组内零碰撞、`MaterialOverride` 与每个 mesh surface 均为 `GeometryKit.IsSharedMaterial`、`CastShadow=Off`、实例数落在绿篱 75–90 / 灌木 35–45。
- `--audit` 读数：**checks 222 → 223，na=1 failures=0 groups=48/48 unimplemented=0**（`audit.log`）。通过项不逐条打印（`Check()` 只打印失败）。
- `audit_code_geometry.py --check`：**PASS content_sites=8 baseline=8**（0 stale / 0 unclassified）。`V1Environment.cs` 命中代码几何模式 0；`check_no_code_geom.py`：**PASS files=1 hits=1 baseline=1**。
- `src/CampusSpike.cs` 本批**零改动**（`git diff --stat` 仅含 B0–B6 既有未提交改动，无本批新增行）。

---

## 5. 门禁实测（日志在 `reports/archive/blender-migration/v1b/`）

| # | 命令（PowerShell，仓库根；先设 `DOTNET_ROOT`/`PATH`） | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild --nologo` | **0 错 / 30 警** | `build.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | **已通过 772 / 总计 772，失败 0** | `xunit.log` |
| 3 | `$env:GODOT_BIN=$godot; dotnet test tests/Integration/... --nologo` ×2 | **4 / 4，失败 0**（**两次均未清缓存，非冷缓存口径**） | `gdunit4-cold.log`、`gdunit4.log` |
| 4 | `python art/tools/check_no_code_geom.py` | **PASS files=1 hits=1 baseline=1** | `check_no_code_geom.log` |
| 5 | `python art/tools/audit_code_geometry.py --check` | **PASS content_sites=8 baseline=8** | `audit_code_geometry.log` |
| 6 | `python tools/check_local_paths.py` | **PASS files=2665** | `check_local_paths.log` |
| 7 | `& $godot --headless --path . --quit-after 30000` | `SPIKE_BUILT nodes=1818`；`SPIKE_PASS built=1818 waypoints=5 walked=101.4m on_floor=True`；`DORM2F_WALK waypoints=4/4 fell=False`；`P1A_PASS checks=1332`；既有噪声 `Node not found: "Camera3D" (P1fStepWalker)` | `spike.log` |
| 8 | `& $godot --headless --path . -- --audit` | **SCENE_AUDIT_PASS checks=223 na=1 failures=0 groups=48/48 unimplemented=0** | `audit.log` |
| 9 | `& $godot --path . --resolution 1564x1021 -- --p22-perf --quality=Medium` ×3 | 见 §6 | `p22-perf-1/2/3.log` |
| 10 | `python art/tools/check_glb.py ... --max-tris 3000 --require-mesh ...` | ROOT/CAMERA/LIGHT/MESH/TRIS/MATERIAL/PIVOT/ORIENT 全 PASS；**RESULT PASS** | `check_glb.log` |
| 11 | `& $godot --headless --path . -- --v1b-probe`（清理前） | **V1B_PROBE_RESULT PASS failures=0 instances=120 hedges=81 shrubs=39 colliders=0** | `probe-headless.log` |

> gdUnit4Net 说明：本批两次运行为连续热缓存（第二次 886ms、第一次 954ms），**未执行清缓存首跑**，因此不能声称「冷缓存首次即绿」；冷缓存超时风险与历史批次相同（首次打包/导入可能超默认 120s）。
> 运行期探针在**清理前**完成并 PASS；工具删除后无法复跑（与 V1a 同口径）。

---

## 6. 性能（`--p22-perf` ×3，GUI 前台，固定窗口/视口 **1564×1021**，Medium）

| 次 | frame_ms | dc | prim | vram_mb | lows avg / p1 / worst |
|---|---:|---:|---:|---:|---|
| 1 | 23.58 | 670 | 875,905 | 1757 | — |
| 2 | 22.66 | 670 | 875,905 | 1757 | — |
| 3 | 23.04 | 670 | 875,905 | 1757 | — |

**3 次中位 frame_ms = 23.04 ms**。

预算对照（相对 V1a 基线 dc=665 / prim=875,125 / vram=1757MB / frame 中位 24.52ms）：

| 指标 | 本批预算 | 实测 | 结论 |
|---|---|---|---|
| dc | ≤ +5（总 ≤670） | 670（+5） | **触顶但未超**；后续批次再加独立 MultiMesh 有超限风险 |
| prim | ≤ +20k | 渲染可见 +780；本批实例三角形总量 18,660（81×均 153.3 + 39×160） | 通过（渲染读数受视锥裁剪；实例总量亦 < +20k） |
| vram | ≤ 1800 MB | 1757 MB（+0） | 通过 |
| frame_ms 中位 | ≤ 27.5 ms | 23.04 ms | 通过 |

**测量口径警示（重要）**：`--p22-perf` 未固定窗口尺寸时，本机窗口会落到 1920×1061，UI/HUD 额外带来约 **+27 dc**、帧时间升至 ~32ms（同场景同代码读数 dc=692/697、frame≈32ms）。固定 `--resolution 1564x1021` 后与 V1a 基线口径一致（关边界诊断读数 dc=664、prim=873,722、vram=1757、frame=25.15ms）。**工单预算读数按 1564×1021 口径**；若验收方用其它窗口尺寸复测，dc/frame 会因 UI 规模不同而漂移，需先统一分辨率。

---

## 7. 固定机位前后对照（相对路径）

before = `final-tour/` 原图（未改动）；after = `v1b/after/` 本批重拍。

| # | 时刻 | 机位（位置 / yaw / pitch） | before | after |
|---|---|---|---|---|
| 01 | 09:00 | `(0,1.65,13)` yaw 0° pitch 0.03 | `reports/archive/blender-migration/final-tour/01-gate-campus-0900.png` | `reports/archive/blender-migration/v1b/after/01-gate-campus-0900.png` |
| 03 | 09:00 | `(0,1.65,41)` yaw 180° pitch 0.07 | `.../final-tour/03-outer-gate-apron-0900.png` | `.../v1b/after/03-outer-gate-apron-0900.png` |
| 07 | 09:00 | `(-18,1.65,-31.5)` yaw 122° pitch 0.02 | `.../final-tour/07-playground-track-0900.png` | `.../v1b/after/07-playground-track-0900.png` |
| 09 | 13:00 | `(28,2.0,-63.5)` → `(16,2.2,-71)` | `.../final-tour/09-plaza-terrazzo-1300.png` | `.../v1b/after/09-plaza-terrazzo-1300.png` |
| 12 | 15:00（关雾） | `(42,36,8)` yaw 47° pitch −0.60 | `.../final-tour/12-aerial-campus-1500.png` | `.../v1b/after/12-aerial-campus-1500.png` |
| 13 | 15:00（关雾） | `(0,50,72)` → `(0,0,-28)` | `.../final-tour/13-aerial-ring-1500.png` | `.../v1b/after/13-aerial-ring-1500.png` |
| 补拍 | 09:00 | 墙线 `(9,1.65,45.2)` yaw 216° pitch 0.02 | — | `.../v1b/after/v1b-wall-line-0900.png` |
| 补拍 | 09:00 | 缺口 `(-28,1.65,45.5)` yaw 180° pitch 0.14 | — | `.../v1b/after/v1b-gap-0900.png` |

- 截图口径：`--quality=Medium`、独立自由相机（`Camera3D` `TopLevel=true`/`Current=true`、`Fov=70`、`KeepAspect=KeepHeight`），隐藏玩家可视子树与 UI；12/13 拍摄瞬间临时停 `EnvironmentManager`/`DayNightLighting` 处理并关雾，拍完还原。出图尺寸 **1564×1021**（工具内显式设定 `Window.Size`，避免系统窗口状态漂移；漂移实测会把尺寸带到 1920×1061）。
- 前后差分量级（既有 final-tour 原图 vs after）：01 MAE=2.30 / 变化像素 1.16%；03 MAE=3.98 / 2.88%。12/13 全幅 MAE≈24.8/28.9、变化像素≈20%/25%，**与 V1a 同口径重拍读数（24.76/28.83、19.65%/24.78%）基本一致**，属关雾鸟瞰重拍的既有差异，不是 V1b 引入。

---

## 8. 视觉验收（如实判定）

| 检查项 | 结果 |
|---|---|
| 南墙内侧墙根是否还有硬切空平面 | **已打破**：墙线补拍 `(9,1.65,45.2)` 中，南墙内侧出现连续绿篱带（A/B/C 三种模块交替，圆顶/平顶/双层轮廓），沿墙脚落地（基底 y=-0.07 与土带顶齐平），不再是裸土+草硬切。 |
| 校门/缺口/落点 3m 内是否遮挡 | **无遮挡**：校门 x∈[-8,8]、南缺口 [-32,-24]、北缺口 [26,34]、西缺口 [-42,-34]、东缺口 [-24,-16] 均不入表；缺口补拍 `(-28,1.65,45.5)` 中缺口净空，未见绿篱/灌木侵入。 |
| 悬空/穿地/z-fight | **未见**：所有实例基底为墙线基准 y（南内 -0.07、其余内侧 0、外侧 -0.07），墙线补拍与鸟瞰中无悬空或穿地；组内零碰撞，无新 z-fight 源。 |
| 是否挡主路/门口 | **未挡**：`|x|≤4.5` 走廊、校门门洞、门卫室/楼体/停车场/操场/湖均在保留区；主路、校门口视线关系与 before 一致。 |
| 实例重复/同款连排 | **无连续同款**：绿篱全局按 A→B→C 轮转（各 27），灌木按 A/B 交替（20/19）。 |
| 外墙侧绿带可见性 | **偏弱**：W/E/N 外侧土带排在既有 fixed 机位（01/03/12/13）里大多被墙身遮挡或缩成细线；13 号南侧鸟瞰仅见零星外侧绿点。见遗留风险 1。 |
| 绿篱观感 | 形状非盒感（圆顶/锥度/分层），但 **09:00 逆光面偏暗**，绿带读数偏深；已把共享材质从近黑绿提亮到中低明度绿（见 §3），仍列风险 2。 |

结论：V1b 目标「墙根不再是硬切空平面」在**南墙内侧**达成；外围三条外墙脚绿带已落位但被既有构图遮挡、存在感有限；**不能据此说「画面完成」**。

---

## 9. 临时工具清理确认

- 已删除 `devtools/V1bProbe.cs`、`devtools/V1bShot.cs` 及各自 `.uid`；`Get-ChildItem devtools -Filter 'V1b*'` 计数为 **0**。
- `devtools/DevToolsEntry.cs` 已从备份还原：`git diff --stat` 无输出、`git diff | wc -l` = 0，SHA256 与改前先备份的 `0ea4e4a9…fe18e6` 一致。
- 清理后重编译：主工程 `dotnet build -t:Rebuild` → **0 错 / 30 警**；devtools → 0 错 / 0 警；`--audit` 复核仍 **checks=223 failures=0**。
- 无残留 Godot 进程（清理过程中曾出现 2 个由超时命令遗留的 Godot 进程，已结束；复核 `Get-Process *odot*` 为空）。
- 临时中间件已删：`reports/archive/blender-migration/v1b/_crop_*.png`、`shot-diag.log`、`p22-perf-off*.log`、`v1b-import-tmp.log`、`%TEMP%/v1b_norm_check*.py`。

---

## 10. 遗留风险

1. **外侧墙脚绿带存在感弱**：W/E/N 外侧土带绿篱在 fixed 机位被墙身遮挡，12/13 鸟瞰仅零星可见；若要在鸟瞰里读出「环带绿篱」，需要调整机位或把外侧排挪到可见侧（属后续批次/验收口径）。
2. **绿篱早间偏暗**：09:00 南墙内侧为背光面，绿带读数深；已提亮材质，但若要更「精神」需再提明度或改光照（光照冻结，不宜动）。
3. **dc=670 触顶**：本批 +5 恰好等于预算上限，后续 V1c/V1d 再加独立 MultiMesh 批次会立即超限；需合批/复用既有批次或重估预算。
4. **测量口径敏感**：`--p22-perf` 必须固定 1564×1021 窗口，否则 UI 增量使 dc/frame 读数超标（§6 警示）；验收复测前需统一分辨率。
5. **gdUnit4Net 未做冷缓存首跑**：仅热缓存 4/4；冷缓存首跑超时风险同历史批次。
6. **探针工具已删**：后续批次若需复核 120 实例/共享材质/零碰撞，需要按 `V1bProbe` 口径重建临时探针（本批证据以清理前 PASS 日志为准）。
7. **工作区未提交**：B0–B6 + V1a + V1b 全部改动原样保留，未 commit / 未 push；报告与截图为本地取证。

---

## 11. 本批涉及文件

- 新增资产：`art/tools/build_v1_hedge_kit_s74.py`、`art/src/veg/v1_hedge_kit_s74.blend`、`assets/art/models/veg/v1_hedge_kit_s74.glb` (+`.glb.import`)、`assets/art/models/veg/v1_hedge_kit_s74.colliders.json`。
- 修改代码：`src/World/V1Environment.cs`（新增 `BuildV1BoundaryGreen` 等，未改 V1a 既有节点/资产）、`devtools/Audit/SceneWiringAudit.cs`（仅新增 AUD-802）。
- 新增报告/日志：`reports/archive/blender-migration/V1b-boundary-green.md` 及 `reports/archive/blender-migration/v1b/{build,xunit,gdunit4-cold,gdunit4,check_no_code_geom,audit_code_geometry,check_local_paths,spike,audit,p22-perf-1..3,check_glb,glb-detail,probe-headless,shot}.log`、`reports/archive/blender-migration/v1b/after/*.png`（8 张）。
- 已删临时工具：`devtools/V1bProbe.cs`、`devtools/V1bShot.cs`（含 `.uid`）；`devtools/DevToolsEntry.cs` 还原为无 diff。
