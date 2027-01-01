# B4e · 铺地 / 停车场 / 校门地坪 / 前庭垫层（Path_TB2/TB3、ParkingPad/ParkingLot Surface、Vis_GateApronRoad/OuterGround、Vis_ForecourtSeamUnderlay）→ Blender 真模 GLB

> 日期：2026-12-24 ｜ 阶段：B4e（B4 系列第 5 件，B4 收口批）
> 范围：7 个可见铺地/地坪/垫层构造点 —— `Path_TB2`、`Path_TB3`、`ParkingPad`（`Slab()` 唯一调用）、
> `ParkingLot/Surface`、`Vis_GateApronRoad`、`Vis_GateOuterGround`、
> `Vis_ForecourtSeamUnderlay`（原 `PlaneMesh` intentional_effect）——
> 换单套多件真模 `paving_real_s67.glb`（7 mesh / 2,858 tris / 7 材质名 / images=0 / 附加碰撞 0）。
> 不碰停车位 MultiMesh、道闸 `ParkGate_*`、主路 `MainRoadSurface`、`Vis_WetForecourt` 石板模块、
> 盲道/排水沟/路缘（S13/S15 既有资产）、南门/门卫/湖/操场/围墙、B5 及 `WGlowD_*`/`WGlowT_*`
> 等锁定项；未 commit / 未 push。

## 0. 摘要

7 个代码盒/面片（6 个 `GeometryKit.Box` 源码构造点 + 1 个 `PlaneMesh` 垫层）升级为
Blender 5.3 真模套件 `paving_real_s67`：6 块铺地保留各自旧盒完整包络
（包络内做周边倒角石沿 + 内凹面板，落差 6–20mm、倒角 6–10mm；不做穿出包络的凸起），
前庭垫层保留 `34×68m` 单面 2 三角零厚四边形。运行期覆盖回共享 `GeometryKit` 材质
（`PathCement2` / `PathCement3` / `ParkingAsphalt` / `GateApronRoad` / `GateOuterDirt` /
`ForecourtSeamUnderlay`），零新增碰撞、零交互；`ParkingPad_Collider` 仍由 `Slab` helper
的 `StaticBox` 承担，`Slab` 现只建碰撞与 `BuiltCount += 2`。

**前庭垫层定案**：原 `Vis_ForecourtSeamUnderlay` 是代码 `PlaneMesh`（`intentional_effect`
分类、不在旧护栏 `GeometryKit.Box(` 口径内）。按“视觉一律 Blender GLB”与本批统一口径，
本轮把它一并迁入 `paving_real_s67.glb`（`Vis_ForecourtSeamUnderlay`，2 tris、零厚、法线 +Y、
`CastShadow=Off`、同一共享 `ForecourtSeamUnderlay` 材质、零碰撞）；因此 `intentional_effect`
从 8 降到 7，它不是“保留代码面片”的例外，特此说明。

审计同步：删 7 条 SITES 锚点并重锚其余 32 条；旧护栏
`GeometryKit.Box(` 另删 6 处源码构造点，`hits 26 → 20`（CampusSpike 25→19 + PlayerAvatar 1）；
`audit_code_geometry --check`：**content_sites 50 → 43**、扫描 **122 → 115**、
0 stale / 0 unclassified。`--audit` 未改锁（221/0 通过），P1a 未改（1332 通过）。

收口门禁（B4 最终清理态实测；原始日志 `b4e/final-*`，同份归档到 `b4c/final-*` / `b4d/final-*`）：
Rebuild 0 错 / 30 条既有 addon 警告；xUnit 772/772；gdUnit4Net 4/4；
`check_no_code_geom` PASS files=2 hits=20 baseline=20；
`audit_code_geometry --check` PASS content_sites=43 baseline=43（扫描 115）；
`check_local_paths` PASS files=2665；headless `SPIKE_BUILT 1818` / `SPIKE_PASS built=1818` /
`DORM2F_WALK 4/4` / `P1A_PASS checks=1332`；`--audit` `checks=221 na=1 failures=0 groups=48/48`；
`--p22-perf` 21.73 / 20.57 / 22.04 ms。运行期探针 14/14 通过；铺地 before/after 5 机位归档 `b4e/`。

## 1. 门禁实测

| 门禁 | B4e 基线（B4d 后读数） | B4e 收口（B4 最终清理态） | 日志（`reports/archive/blender-migration/b4e/`） |
|---|---|---|---|
| `dotnet build --no-incremental` | 0 错 / 30 addon 警告 | **0 错 / 30 条 addon 警告** | `final-rebuild.log` |
| xUnit `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | 772/772 | **772/772（失败 0）** | `final-xunit.log` |
| gdUnit4Net `dotnet test tests/Integration/...Integration.Tests.csproj --nologo` | 4/4 | **4/4**（`GODOT_BIN` 指向 console exe） | `final-gdunit4.log` |
| `python art\tools\check_no_code_geom.py` | PASS hits=26 baseline=26 | **PASS files=2 hits=20 baseline=20** | `final-check_no_code_geom.log` |
| `python art\tools\audit_code_geometry.py --check` | PASS content_sites=50（扫描 122） | **PASS content_sites=43 baseline=43**（扫描 **115**；0 stale / 0 unclassified） | `mid-audit-check.log` / `final-audit_code_geometry.log` |
| `python tools\check_local_paths.py` | PASS files=2665 | **PASS files=2665** | `final-check_local_paths.log` |
| `godot --headless --path . --quit-after 30000` | `SPIKE_BUILT 1818` / `SPIKE_PASS built=1818` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332` | **逐项相同**（`walked=101.4m time=15.7s on_floor=True`，`max_y=3.85 fell=False`） | `final-headless.log` |
| `godot --headless --path . -- --audit` | `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48` | **相同**（`unimplemented=0`） | `mid-audit.log` / `final-audit.log` |
| `godot --path . -- --p22-perf` ×3 | —（B4b 27.18–28.05 ms） | **21.73 / 20.57 / 22.04 ms；dc 691；prim 1,326,869；vram 1756** | `final-p22-perf-1..3.log` |

- **B4e 收口审计口径**：扫描命中 **115** = `collision_aux` 66（不变）＋非碰撞 49
  = 内容/锁定/兜底/特效 **43** ＋ `excluded_infra` 6。43 处分类：
  `audit_locked` **6**、`visible_model` **16**（CampusSpike 14 + ClassroomPilot 2）、
  `intentional_effect` **7**（原 8，删 `Vis_ForecourtSeamUnderlay` 的 `PlaneMesh` 锚点）、
  `fallback` **14**。旧护栏口径 **20**（`src/CampusSpike.cs` 19 + `src/PlayerAvatar.cs` 1）。
- B4e 阶段 `mid-rebuild.log` 仅增量构建 0 错/0 警告（未重新列出 30 条既有 addon 警告）；
  最终 `final-rebuild.log` 用 `--no-incremental` 重跑完整构建得 0 错 / 30 条 addon 警告，
  与既有基线一致。
- 本机运行需 `DOTNET_ROOT=%USERPROFILE%\.dotnet` 并前置于 `PATH`；headless/audit 用
  Godot .NET console exe 全路径；`--p22-perf` 与 GUI 实拍同样需要该环境变量（缺失时
  Godot 会报 `Could not load System.Runtime` 并停在窗口，不产生有效读数）。

## 2. 资产与 Blender 生成

| 项 | 路径 / 值 |
|---|---|
| Blender 生成脚本（新增） | `art/tools/build_paving_real_s67.py`（8,511 B） |
| `.blend` 源文件（新增） | `art/src/site/paving_real_s67.blend`（130,950 B） |
| GLB（新增） | `assets/art/models/site/paving_real_s67.glb`（158,948 B） |
| 碰撞表（新增） | `assets/art/models/site/paving_real_s67.colliders.json`（36 B，`{"units":"m","boxes":[]}`） |
| 导入旁文件（新增） | `assets/art/models/site/paving_real_s67.glb.import`（1,183 B） |

- GLB 顶层：**7 mesh 节点（`ParkingPad` / `Path_TB2` / `Path_TB3` / `Surface` /
  `Vis_GateApronRoad` / `Vis_GateOuterGround` / `Vis_ForecourtSeamUnderlay`）+ 1 根**；
  7 个材质名（兜底/同名：`ParkingAsphalt`、`PathCement2`、`PathCement3`、`ParkingLotAsphalt`、
  `GateApronRoad`、`GateOuterDirt`、`ForecourtSeamUnderlay`）；
  **images=0 / textures=0 / animations=0 / skins=0 / cameras=0 / lights=0**；每件单材质槽、
  根无旋转；`colliders=0`。
- 复现命令见 §10；`check_glb.py --max-tris 6000 --require-mesh` 7 件全点名：
  ROOT / CAMERA / LIGHT / MESH / TRIS 2858 / MATERIAL 1 槽 / ORIENT 均 PASS；
  **PIVOT FAIL 为预期**（多件套件按各自旧节点中心建；`ymin=-0.0500`），报告不写作全绿。

### 2.1 几何清单（node-local，1 unit = 1m；锚点 = 旧节点中心）

| Mesh 语义名 | tris | 局部 AABB（min..max，m） | 旧盒/旧面片等价 | 细节（周边石沿 + 内凹面板） |
|---|---:|---|---|---|
| `ParkingPad` | 476 | x ±5.00，y ±0.030，z ±3.50 | Box 10×0.06×7 | 沿宽 0.18、凹陷 8mm、倒角 7mm；材质 `ParkingAsphalt` |
| `Path_TB2` | 476 | x ±5.00，y ±0.040，z ±1.50 | Box 10×0.08×3 | 沿宽 0.16、凹陷 8mm、倒角 8mm；`PathCement2` |
| `Path_TB3` | 476 | x ±15.50，y ±0.040，z ±1.50 | Box 31×0.08×3 | 沿宽 0.16、凹陷 8mm、倒角 8mm；`PathCement3` |
| `Surface` | 476 | x ±16.00，y ±0.050，z ±13.00 | Box 32×0.10×26 | 沿宽 0.30、凹陷 12mm、倒角 10mm；`ParkingLotAsphalt`（运行期共享 `ParkingAsphalt`） |
| `Vis_GateApronRoad` | 476 | x ±3.50，y ±0.020，z ±9.00 | Box 7×0.04×18 | 沿宽 0.14、凹陷 6mm、倒角 6mm；`GateApronRoad` |
| `Vis_GateOuterGround` | 476 | x ±110.00，y ±0.050，z ±80.00 | Box 220×0.10×160 | 沿宽 1.20、凹陷 20mm、倒角 10mm；`GateOuterDirt` |
| `Vis_ForecourtSeamUnderlay` | 2 | x ±17.00，y 0（浮点 1e−5），z ±34.00 | Plane 34×68（零厚） | 单面 2 三角，法线 +Y；材质 `ForecourtSeamUnderlay` |
| **合计** | **2,858** | — | — | 7 mesh |

### 2.2 UV 与运行期材质口径

- 6 块铺地顶/底采用**归一化 0..1 足迹 UV**（u=0.5+x/sizeX、v=0.5+z/sizeZ），运行期沿用
  既有 `GeometryKit.Textured` 的 `Uv1Scale` 保证铺贴密度：
  `PathCement2/3 (5,1,1)`、`ParkingAsphalt (10/3,7/3,1)`、`GateApronRoad (3.5,9,1)`、
  `GateOuterDirt (60,60,1)`；侧沿/倒角用 0..1 兜底。`ForecourtSeamUnderlay` 为深灰纯色
  `Solid`（roughness 0.96），无贴图。
- 运行期 `AdoptKitMesh` 逐件覆盖共享实例：
  `parkingPadMat = GeometryKit.Textured("ParkingAsphalt", SurfaceTextures.Asphalt,
  (10/3,7/3,1))`；`GeometryKit.Textured("PathCement2"/"PathCement3", Cement, (5,1,1))`；
  `GeometryKit.Textured("GateApronRoad", Asphalt, (3.5,9,1), tint 0.94)`；
  `GeometryKit.Textured("GateOuterDirt", Dirt, (60,60,1))`；`seamUnderlay =
  GeometryKit.Solid("ForecourtSeamUnderlay", ...)`（roughness 0.96）。
- `Surface` 在 `BuildParkingLot` 里仍调用 `GeometryKit.Solid("ParkingAsphalt", ...)`；因
  `CampusSpike` 先在 L787 用同名 `Textured("ParkingAsphalt", ...)` 填了 `SolidCache`，
  `Solid` 返回同一共享实例（探针 `ReferenceEquals(ParkingPad.MaterialOverride,
  Surface.MaterialOverride) == true`，`Uv1Scale=(3.3333,2.3333,1)`），与旧代码行为一致。
- `Vis_ForecourtSeamUnderlay` 保留 `CastShadow=Off`（运行期在 `AdoptKitMesh` 后设置），
  位置 `(0,0.009,-16)` 与原 `PlaneMesh` 完全一致，位于 `Vis_WetForecourt` 石板下 9mm。

## 3. 运行期探针（`mid-probe.log`，临时 `B4eProbe`，清理前最终接线态）

- 7 件均 `MeshInstance3D` + **`ArrayMesh`**，父节点与旧口径一致：
  `Path_TB2`/`Path_TB3`/`ParkingPad`/`Vis_ForecourtSeamUnderlay` → `Campus`；
  `Surface` → `ParkingLot`（`ParkingLot` 位置 `(36,0,-24)`）；
  `Vis_GateApronRoad`/`Vis_GateOuterGround` → `PerimeterWalls`。
- 位置/AABB 逐值核对：`Path_TB2` `(-9.5,-0.01,-68.5)` / `(10,0.08,3)`；
  `Path_TB3` `(-20,-0.01,-68.5)` / `(31,0.08,3)`；
  `ParkingPad` `(-34.7,0.03,-58.8)` / `(10,0.06,7)`；
  `Surface` `(0,-0.02,0)`（局部，父 ParkingLot） / `(32,0.1,26)`；
  `Vis_GateApronRoad` `(0,0.02,60)` / `(7,0.04,18)`；
  `Vis_GateOuterGround` `(0,-0.11,149)` / `(220,0.1,160)`；
  `Vis_ForecourtSeamUnderlay` `(0,0.009,-16)` / `(34,~0,68)`。
- 材质全部 `ReferenceEquals` 共享实例一致；`ParkingPad` 与 `Surface` 共用同一 `ParkingAsphalt`。
- 垫层：单 surface、2 三角、法线全 +Y、`CastShadow=Off`、位置正确。
- 碰撞：`ParkingPad_Collider` 仍在 `Campus`，`StaticBody3D` 位置 `(-34.7,0.03,-58.8)`，
  单 `BoxShape3D` `10×0.06×7`；7 件叶子均无子节点/无 `CollisionShape3D`/非 `InteractableObject`。
- 套件根 `PavingRealKit` / `PavingRealKitSeam` / `PavingRealKitLot` / `PavingRealKitGate`
  全部释放（树中不可见）；收尾 `B4E_PROBE_DONE ok=True failures=0`（14 项检查全过）。

## 4. C# 接入（`src/CampusSpike.cs`，当前行号）

- **停车坪 + 本批套件根**（`BuildCampus` L784–800）：先在 `Campus` 建 `parkingPadMat`
  与 `Slab(campus, "ParkingPad", (10,0.06,7), (-34.7,0.03,-58.8))`（collider-only），
  再 `InstantiateKitAsset(SiteAssetDir, campus, "paving_real_s67", "PavingRealKit")`，
  `AdoptKitMesh(pavingKit, "ParkingPad", campus, parkingPadMat, (-34.7,0.03,-58.8))`。
- **二三号楼步道**（L1092–1103）：`pathCement2/3` 仍各自取 `PathCement2/3` 共享材质；
  `AdoptKitMesh(pavingKit, "Path_TB2", campus, pathCement2, (-9.5,-0.01,-68.5))`、
  `Path_TB3 ... (-20,-0.01,-68.5)`；末尾 `ReleaseKitRoot(pavingKit)`；
  `BuiltCount += 2` 保持。
- **前庭垫层**（`BuildWetForecourt` L4551–4566）：删除原 `MeshInstance3D + PlaneMesh` 构造；
  以 `PavingRealKitSeam` 实例化同 GLB，`AdoptKitMesh(..., "Vis_ForecourtSeamUnderlay",
  campus, seamUnderlay, (0,0.009,-16))` 后设 `CastShadow=Off`，释放 kit 根。
- **停车场沥青面**（`BuildParkingLot` L4728–4740）：`PavingRealKitLot` 挂到 `area`（ParkingLot），
  `AdoptKitMesh(lotPavingKit, "Surface", area, asphalt, (0,-0.02,0))`，释放 kit 根。
- **校门地坪**（`BuildGateApron` L5670–5684）：`PavingRealKitGate` 挂到 `parent`
  （`PerimeterWalls`），依次摘 `Vis_GateApronRoad` `(0,0.02,60)`、`Vis_GateOuterGround`
  `(0,-0.11,149)`，释放 kit 根。
- **`Slab` helper**（L6058–6062）：删除视觉盒，只保留
  `parent.AddChild(GeometryKit.StaticBox(name + "_Collider", size, pos)); BuiltCount += 2;`。
  `BuiltCount` 总计不变：headless `SPIKE_BUILT nodes=1818`。
- 既有 `GateApronAsphalt` 引用口径（L5650–5652 的 `_ = asphalt`）保留，未动；
  `paving_real_s67.glb` 缺失时只 `GD.PushError`，不回退代码几何。`SceneWiringAudit.cs` / `P1aSelfTest.cs`
  本批未改（AUD-618/618b/618c 停车位/道闸、AUD-541/402/552 等全部原样通过）。

## 5. 移除的可见代码几何与审计同步

| 函数 | 旧节点名（构造点） | 旧行（B4e 前） | 实例数 | 处置 |
|---|---|---|---:|---|
| `BuildCampus` | `Path_TB2`（`GeometryKit.Box("Path_TB2", 10×0.08×3, ...)`） | `src/CampusSpike.cs:1079-1081` | 1 | 删除；GLB `Path_TB2` 挂回 `campus` |
| `BuildCampus` | `Path_TB3`（`GeometryKit.Box(..., 31×0.08×3, ...)`） | `:1083-1085` | 1 | 删除；GLB `Path_TB3` 挂回 `campus` |
| `BuildWetForecourt` | `Vis_ForecourtSeamUnderlay`（`new MeshInstance3D { Mesh = new PlaneMesh ... }`） | `:4534-4542`（SITES 旧锚 `PlaneMesh` L4537） | 1 | 删除；GLB 单面 2 三角挂回 `campus` |
| `BuildParkingLot` | `Surface`（`GeometryKit.Box("Surface", 32×0.1×26, ...)`） | `:4704-4705` | 1 | 删除；GLB `Surface` 挂回 `ParkingLot` |
| `BuildGateApron` | `Vis_GateApronRoad`（`GeometryKit.Box(..., 7×0.04×18, ...)`） | `:5629-5630` | 1 | 删除；GLB 挂回 `PerimeterWalls` |
| `BuildGateApron` | `Vis_GateOuterGround`（`GeometryKit.Box(..., 220×0.1×160, ...)`） | `:5637-5638` | 1 | 删除；GLB 挂回 `PerimeterWalls` |
| `CampusSpike.Slab` | `Slab` 视觉盒（`GeometryKit.Box(name, size, pos, mat)`，唯一调用 `ParkingPad`） | `:6012`（现 helper L6058） | 1 | 删除；helper 只保留 `ParkingPad_Collider` 与 `BuiltCount += 2` |

- **审计表同步**（`art/tools/audit_code_geometry.py`）：
  - 删除 7 条 SITES 锚点（旧行 1079 Path_TB2、1083 Path_TB3、4537 `PlaneMesh`
    Vis_ForecourtSeamUnderlay、4704 Surface、5629 Vis_GateApronRoad、5637
    Vis_GateOuterGround、6012 Slab 视觉盒）。
  - 文件头补 B4e 说明；其余 32 条 CampusSpike 锚点按新行号重锚，示例：
    `SouthGate_BeamMesh` 873→887、`WGlowD_0` 3007→3024、`Tread_S` 3401→3418、
    `UnitSphere 字段` 6008→6054、`WGlowT_` 6238→6285、`DuskPane_` 6335→6382、
    `WGlowT_W` 6735→6782、`Building Box` 6903→6950、`Canteen_RoofTrim` 6911→6958、
    `SurfaceTool` 7047→7094、`WallPoster203` 8194→8241、`Lamp Pool` 8603→8650
    （以及 Capsule/Sphere/Box、PlaneMesh fog、Tread/Apron、UnitSphere、Pebble、SouthEdge 等其余锚点）。
  - `--check`：0 stale / 0 unclassified；`--update-baseline` 重冻
    `art/tools/code_geometry_baseline_v2.json`：content_sites 50 → **43**（扫描 122 → **115**；
    CampusSpike `visible_model` 20→14、`intentional_effect` 4→3）。
  - 旧护栏 `art/tools/code_geom_baseline.json` 用 `check_no_code_geom.py --update` 重冻：
    hits **26 → 20**（`src/CampusSpike.cs` 25→19 + `src/PlayerAvatar.cs` 1；删去
    Path_TB2/Path_TB3/Surface/Vis_GateApronRoad/Vis_GateOuterGround/Slab 六处源码
    `GeometryKit.Box(` 调用点）。
- **无 AUD / P1a 改锁**：本批未新增/修改审计锁或 P1a 断言；`--audit` 实测
  `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48`，`P1A_PASS checks=1332`。
- **README.md 同步**：剩余代码几何更新为 **20 处 / 2 个文件**（CampusSpike 19、PlayerAvatar 1），
  B0 全量基线更新为 **115 命中 / 43 内容点 / 可见模型 16 / 锁定 6 / 有意特效 7 / 兜底 14**，
  并补 B4c/B4d/B4e 报告与批次执行记录。

## 6. 截图对照（归档 `reports/archive/blender-migration/b4e/`）

- `b4e/before/` 5 张与 `b4e/after/` 5 张：同一临时 `B4Shot`（已删）同机位/同光照拍摄；
  before 隐藏 7 件新 GLB mesh，用原共享材质与旧 `BoxMesh`/`PlaneMesh` 尺寸/位置临时恢复旧几何；
  after 为当前真模。`before-shot.log` / `after-shot.log` 记录出图；
  `b4e/view/` 含 5 组左右并排 JPG 与 `contact-sheet.jpg`。
- 新旧铺地主要在包络周边倒角/内凹面板细节不同，像素平均差约 2/255；无位置/包络/材质颜色漂移。

| 视角 | 文件（before / after 同名） | 机位（player 位置 / yaw / pitch） | 观察 |
|---|---|---|---|
| 停车场 W5 | `parking-lot.png` | `(36,0.2,-8) / 0° / 0.16` | 停车场 `Surface` 32×26 与车位线/挡车器关系不变，无穿模/悬浮 |
| 停车坪 | `parking-pad.png` | `(-31,0.2,-50.5) / 24° / -0.12` | `ParkingPad` 10×7 包络/位置不变，倒角边沿可读 |
| 二三号楼步道 | `paths-tb.png` | `(-30,0.2,-62.5) / -61.4° / -0.12` | `Path_TB2`/`Path_TB3` 位置与宽度不变，旧两盒相对关系保持 |
| 湿前庭 | `forecourt.png` | `(1.4,0.2,-3) / 4° / 0.02` | 石板/主路未动；垫层仍在石板下 9mm 无露边 |
| 校门地坪 | `gate-apron.png` | `(0,0.2,41) / 180° / 0.07` | `Vis_GateApronRoad` 7×18 与 `Vis_GateOuterGround` 220×160 连续，远处无空洞 |

## 7. 性能

`--p22-perf`（Arc 核显 / Vulkan Forward+ / Medium，21:30 机位，预热 + 交替去漂移；
B4 最终清理态 3 次，原始日志 `b4e/final-p22-perf-1..3.log`）：

| 运行 | frame_ms | dc | prim | vram_mb | drift slope |
|---|---:|---:|---:|---:|---:|
| B4e #1 | 21.73 | 691 | 1,326,869 | 1756 | +0.025 ms/段 |
| B4e #2 | 20.57 | 691 | 1,326,869 | 1756 | +0.051 ms/段 |
| B4e #3 | 22.04 | 691 | 1,326,869 | 1756 | +0.033 ms/段 |
| B4b 参照 | 27.18–28.05 | 688 | 1,349,524 | 1756 | −0.090 ~ +0.504 |

- 无新增贴图（images=0），vram 1756 MB 与 B4b 持平；dc 691（较 B4b 688 +3）、
  prim 1,326,869（较 B4b 1,349,524 −22,655）来自真模替换后网格/材质合批重新组合
  （几何与面数重新组合、无新增贴图；非单批单独贡献）；帧时 20.6–22.0 ms
  落在近期热机波动区间内，无回归迹象。
- 备注：清理临时截图工具后按完整最终态复跑 3 次；此前一次带临时探针构建的预热跑读数更散
  （28.34/23.90/25.10 ms，同 dc/prim/vram），故以无临时工具的 `final-p22-perf-1..3.log` 为准。

## 8. 遗留风险 / 注意

1. **前庭垫层迁 GLB 的定案**：`Vis_ForecourtSeamUnderlay` 已从 `PlaneMesh` intentional_effect
   改为 GLB 单面 2 三角，保留同一材质/位置/不投影/零碰撞。若后续决定“垫层属有意代码面片、
   不迁 GLB”，可只回退这一件（重加 `PlaneMesh`、恢复锚点与 `intentional_effect` 8），
   不影响其余 6 件铺地与 B4 其它批次；本轮按统一 GLB 口径收口并如实记录分类下降。
2. **`Path_TB2` / `Path_TB3` 旧重叠关系原样保留**：两件旧代码本就同 z/y 且 x 区间部分重叠
   （分别宽 10m/31m，中心 x=-9.5/-20），本批按旧锚点/包络 1:1 迁移，未擅自调整位置或消除重叠。
3. **`Slab` / `Pillar` 只建碰撞**：两个 helper 不再产生视觉盒，只保留同名 `StaticBox` 与
   `BuiltCount` 口径；GLB 缺失时只 `GD.PushError`，无代码几何回退（与 B4a–B4c 一致）。
4. **`check_glb` PIVOT 预期 FAIL**：多件语义套件按各自旧局部原点建，无单一底面中心 pivot；
   其余 6 项 PASS，报告不写作全绿。
5. **审计锚点易碎**：最终基线 content_sites=43 / 扫描 115 / 旧护栏 hits=20；此后任何改
   `CampusSpike.cs` 行数的批次都必须重锚 `art/tools/audit_code_geometry.py` 并跑 `--check`
   （同时跑 `check_no_code_geom.py` 确认只降不升）。
6. **B4c/B4d/B4e 最终门禁统一复跑**：`b4e/final-*` 是 B4 最终清理态（临时探针/截图工具删除、
   `DevToolsEntry.cs` 还原）的实测日志，同份归档到 `b4c/final-*` 与 `b4d/final-*`；
   B4c/B4d 阶段自身读数分别见各自报告与 `mid-*` 日志。
7. **6 块铺地统一“多米诺式”浅凹与 UV 归一化**：`ParkingPad`/`Path_TB2`/`Path_TB3`/`Surface`/
   `Vis_GateApronRoad`/`Vis_GateOuterGround` 均按“周边石沿 + 内凹面板”建（凹陷 6–20mm、
   倒角 6–10mm），并非像素级复刻旧盒绝对平面；顶/底 UV 改为 0..1 足迹归一化并沿用各
   `GeometryKit.Textured` 的 `Uv1Scale`（不新增贴图，运行期仍覆盖共享材质实例）。
   P1a/审计不读铺地 UV 数值；若后续要求与旧盒纹路逐像素对位需另做纹理对位。
8. **单套件 4 处重复实例化**：`paving_real_s67.glb` 在 `Campus`（停车坪/步道）、
   `BuildWetForecourt`（前庭垫层）、`ParkingLot`（`Surface`）与 `PerimeterWalls`
   （校门地坪）共 4 处独立实例化，每次安装后立即 `ReleaseKitRoot`，运行期树中不残留
   套件根、零额外碰撞。资产与 `.godot/imported` 仅一份；若今后增删这 4 处任一处，
   需同步核对探针的套件根释放计数（`kitsLeft=0`）。
9. **gdUnit4Net 冷缓存超时风险**：本次 `final-gdunit4.log` 用标准命令热缓存直过 4/4
   （826 ms）；若清空 `.godot`/mono 缓存后首次编 addon C# 副本较慢，可能触发默认测试超时，
   需先 `dotnet build` 或延长时间重跑，并非集成测试失败。
10. **导入进程注记**：`headless --import` 显示 `paving_real_s67.glb` reimport DONE 并落盘
   `.glb.import` / `.godot/imported/paving_real_s67.glb-*.scn`；进程随后停在
   `loading_editor_layout` 未自行退出（`import-asset.log` 末尾保留该现场日志），已清理进程；
   其后探针、headless、audit、perf 均正常加载该资产。
11. **临时工具已清、DevToolsEntry 已还原**：`devtools/B4eProbe.cs(.uid)`、
   `devtools/B4Shot.cs(.uid)` 已删除；`git diff -- devtools/DevToolsEntry.cs` 为空；
   `b4e/mid-probe.log` / `before-shot.log` / `after-shot.log` 为清理前本地归档（gitignored）。
12. **工作区状态**：保留 B0–B4d 未提交改动 + B4e 改动；**未 commit / 未 push**。

## 9. 涉及文件

- 新增：`art/tools/build_paving_real_s67.py`、`art/src/site/paving_real_s67.blend`、
  `assets/art/models/site/paving_real_s67.{glb,glb.import,colliders.json}`、
  `reports/archive/blender-migration/B4e-paving-forecourt.md`、`reports/archive/blender-migration/b4e/**`。
- 修改：`src/CampusSpike.cs`、`art/tools/audit_code_geometry.py`、
  `art/tools/code_geometry_baseline_v2.json`、`art/tools/code_geom_baseline.json`、`README.md`。
- 同时收口相关：`reports/archive/blender-migration/B4c-lake-water-stones-reeds.md`、
  `reports/archive/blender-migration/B4d-south-gate.md` 及其 `b4c/`、`b4d/` 归档。

## 10. 可重现命令（Blender 5.3 / Godot 4.7.2 mono，仓库根执行）

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P art\tools\build_paving_real_s67.py -- --out art\src\site\paving_real_s67.blend
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b art\src\site\paving_real_s67.blend -P art\tools\export_kit.py -- --out assets\art\models\site --only paving_real_s67 --no-tex
$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"; $env:PATH = "$env:DOTNET_ROOT;$env:PATH"
godot --headless --path . --import
python art\tools\check_glb.py assets\art\models\site\paving_real_s67.glb --max-tris 6000 --require-mesh Path_TB2 --require-mesh Path_TB3 --require-mesh ParkingPad --require-mesh Surface --require-mesh Vis_GateApronRoad --require-mesh Vis_GateOuterGround --require-mesh Vis_ForecourtSeamUnderlay   # 仅 PIVOT 预期 FAIL
dotnet build DormitoryNotesGodot.csproj --no-incremental
dotnet test tests\DormitoryNotesGodot.Tests.csproj --nologo
$env:GODOT_BIN = "$env:USERPROFILE\TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"
dotnet test tests\Integration\DormitoryNotesGodot.Integration.Tests.csproj --nologo
python art\tools\check_no_code_geom.py
python art\tools\audit_code_geometry.py --check
python tools\check_local_paths.py
godot --headless --path . --quit-after 30000
godot --headless --path . -- --audit
godot --path . -- --p22-perf
```
