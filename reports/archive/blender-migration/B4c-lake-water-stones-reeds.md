# B4c · 湖面 / 汀步石 / 芦苇（WaterSurface / Rock_0..2 / Reed_i_j）→ Blender 真模 GLB

> 日期：2026-12-24 ｜ 阶段：B4c（B4 系列第 3 件；只做 `BuildLake` 的水面 / 3 块汀步石 / 18 株芦苇）
> 范围：删除 `GeometryKit.Cylinder("WaterSurface", ...)`、`SpherePart("Rock_...")`
> 与 18 个 `GeometryKit.Cylinder("Reed_...")`，换单套多件真模 `lake_real_s65.glb`
> （22 mesh / 6,552 tris / 3 材质名 / images=0 / 附加碰撞 0）。
> 不碰湖底 `LakeBed`、岸线 `ShoreBank_*`、外坡散石 `SlopeRocks_*`、湖岸树/芦苇灯位、
> `Lake` 根与碰撞 `LakeWaterZone` / 语义区 `LakeZoneArea`、B4d/B4e 资产与 B5 批次；未 commit / 未 push。

## 0. 摘要

湖面、3 块汀步石与 18 株芦苇由代码基元升级为 Blender 5.3 真模套件 `lake_real_s65`：
保留每个节点的语义名、锚点、包络尺寸与高度口径（水面 28×0.1×28 世界顶面 0.35；
岩石三件 AABB 逐值等价；芦苇 18 株高度 0.95/1.17/1.39、底/顶不变），新增水面 96 边
旋转体、岩石倒角卵石、芦苇锥度主秆 + 三种弯曲尖叶 + 香蒲穗头。材质仍运行期覆盖回
`GeometryKit` 共享实例（`LakeWater` / `LakeRock` / `ReedGreen`），P1a 水面 UV 漂移 /
tint 断言读 `MaterialOverride` 未改；零新增碰撞、零交互。

三条 SITES（旧 L3640 水面 `audit_locked`、旧 L3751 芦苇可见模型、旧 L3791 汀步石
`UnitSphere`）先删锚点并重锚其后 15 条；AUD-730/732 先改锁为 `ArrayMesh + AABB`
等价判据，再删 `SpherePart()` 辅助方法（`UnitSphere` 字段仍为 `Weed_*/Blade_*` 使用）。
`audit_code_geometry --check`：**content_sites 55 → 52**、扫描 **127 → 124**，
0 stale / 0 unclassified；旧护栏 `GeometryKit.Box(` 在 B4c 本级不变（28），B4 最终状态见 B4e 报告。

收口门禁（B4 最终清理态统一复跑；同份日志归档 `b4c/final-*` 与 `b4e/final-*`）：
Rebuild 0 错 / 30 条既有 addon 警告；xUnit 772/772；gdUnit4Net 4/4；
`check_no_code_geom` 最终 hits=20 baseline=20（B4c 本级仍 28）；
`audit_code_geometry --check` 最终 content_sites=43 baseline=43（B4c 本级 52）；
`check_local_paths` PASS files=2665；headless `SPIKE_BUILT 1818` / `SPIKE_PASS built=1818`
/ `DORM2F_WALK 4/4` / `P1A_PASS checks=1332`；`--audit` `checks=221 na=1 failures=0 groups=48/48`；
`--p22-perf` 21.73 / 20.57 / 22.04 ms。运行期探针 10/10 通过；湖景 before/after 6 机位
归档 `b4c/`。

## 1. 门禁实测与口径说明

| 门禁 | B4c 基线（B4b 收口） | B4c 阶段实测 | 日志 |
|---|---|---|---|
| Rebuild | 0 错 / 30 条 addon 警告 | **0 错 / 30 条 addon 警告**（`mid-rebuild.log`；`final-rebuild.log` 为 B4 最终清理态） | `b4c/mid-rebuild.log` / `b4c/final-rebuild.log` |
| xUnit | 772/772 | **772/772（失败 0）**（B4 最终统一复跑） | `b4c/final-xunit.log` |
| gdUnit4Net | 4/4 | **4/4**（B4 最终统一复跑，标准命令热缓存直过） | `b4c/final-gdunit4.log` |
| `check_no_code_geom` | PASS hits=28 baseline=28 | **28 不变**（B4c 本级；最终 B4e 后 20/20） | `b4c/mid-check_no_code_geom.log` / `b4c/final-check_no_code_geom.log` |
| `audit_code_geometry --check` | PASS content_sites=55（扫描 127） | **PASS content_sites=52**（扫描 **124**；0 stale / 0 unclassified） | `b4c/mid-audit-check.log` / `b4c/final-audit_code_geometry.log` |
| `check_local_paths` | PASS files=2665 | **PASS files=2665**（B4 最终统一复跑） | `b4c/final-check_local_paths.log` |
| headless | `SPIKE_BUILT 1818` / `P1A 1332` / `DORM2F 4/4` | **逐项相同**（`mid-headless.log` 与 `final-headless.log` 均通过） | `b4c/mid-headless.log` / `b4c/final-headless.log` |
| `--audit` | `checks=221 na=1 failures=0 groups=48/48` | **相同**（`mid-audit.log` 与 `final-audit.log` 均通过） | `b4c/mid-audit.log` / `b4c/final-audit.log` |
| `--p22-perf` ×3 | B4b 27.18 / 27.36 / 28.05 ms | **21.73 / 20.57 / 22.04 ms；dc 691；prim 1,326,869；vram 1756** | `b4c/final-p22-perf-1..3.log` |

**口径说明（如实记录）**：

- B4c 阶段当时完成并归档的是 `mid-*`：Rebuild、探针、审计 `--check`/`--update-baseline`、
  旧护栏、headless 与 `--audit`。B4c 落码后未在 B4d 落码前单独跑 xUnit / gdUnit4Net /
  `check_local_paths` / `--p22-perf`；这批跨阶段门禁与 B4d/B4e 一起在 **B4 最终清理态**
  （无临时探针/截图工具、`DevToolsEntry.cs` 已还原）统一复跑，原始日志存于 `b4e/final-*`，
  同份复制到 `b4c/final-*` 与 `b4d/final-*`。本报告不把最终态读数写成 B4c 当级数值，
  表中同时保留 B4c 本级读数与最终读数。
- B4c 本级审计读数：扫描 **124** = `collision_aux` 66 + 非碰撞 58
  = 内容/锁定/兜底/特效 **52** + `excluded_infra` 6。52 处分类：`audit_locked` **6**
  （`WaterSurface` 锚点删除后 7→6）、`visible_model` **24**（CampusSpike 22 + ClassroomPilot 2；
  删 `Reed_` 与汀步石 `UnitSphere` 两条）、`intentional_effect` **8**、`fallback` **14**。
  旧护栏指向仍 28（CampusSpike 27 + PlayerAvatar 1）。
- 本机运行需 `DOTNET_ROOT=%USERPROFILE%\.dotnet` 并前置于 `PATH`；headless/audit 用
  Godot .NET console exe 全路径。

## 2. 资产与 Blender 生成

| 项 | 路径 / 值 |
|---|---|
| Blender 生成脚本（新增） | `art/tools/build_lake_real_s65.py` |
| `.blend` 源文件（新增） | `art/src/site/lake_real_s65.blend`（165,088 B） |
| GLB（新增） | `assets/art/models/site/lake_real_s65.glb`（319,624 B） |
| 碰撞表（新增） | `assets/art/models/site/lake_real_s65.colliders.json`（36 B，`{"units":"m","boxes":[]}`） |
| 导入旁文件（新增） | `assets/art/models/site/lake_real_s65.glb.import`（1,176 B） |

- GLB 顶层：**22 mesh 节点（`WaterSurface`、`Rock_0..2`、`Reed_0_0..Reed_5_2`）+ 1 根**；
  3 个材质名：`LakeWater` / `LakeRock` / `ReedGreen`；**images=0 / textures=0 /
  animations=0 / skins=0 / cameras=0 / lights=0**；每件单材质槽、根无旋转；`colliders=0`。
- 复现命令见 §11；`check_glb.py --max-tris 9000 --require-mesh WaterSurface --require-mesh
  Rock_0 --require-mesh Rock_1 --require-mesh Rock_2 --require-mesh Reed_0_0 --require-mesh Reed_5_2`：
  ROOT / CAMERA / LIGHT / MESH / TRIS 6552 / MATERIAL 1 槽 / ORIENT 均 PASS；
  **PIVOT FAIL 为预期**（多件套件按各自旧节点局部原点建，无单一底面中心 pivot；B3d/B4a/B4b 同口径），
  报告不写作全绿。

### 2.1 几何清单（node-local，1 unit = 1m；锚点 = 旧节点中心）

| Mesh 语义名 | tris | 局部 AABB（min..max，m） | 旧几何等价 | 细节 |
|---|---:|---|---|---|
| `WaterSurface` | 768 | x/z ±14.000，y ±0.050 | `CylinderMesh` r14 × h0.1 | 96 边旋转体，顶/底平面圆 UV，顶面世界 0.35 |
| `Rock_0` | 320 | x ±0.550，y ±0.300，z ±0.500 | `SphereMesh` 缩放 (1.10,0.60,1.00) | 倒角卵石，局部 AABB 逐值保持 |
| `Rock_1` | 320 | x ±0.475，y ±0.300，z ±0.450 | `SphereMesh` 缩放 (0.95,0.60,0.90) | 同上 |
| `Rock_2` | 320 | x ±0.400，y ±0.300，z ±0.400 | `SphereMesh` 缩放 (0.80,0.60,0.80) | 同上 |
| `Reed_i_j` (6×3=18) | 268/株（共 4,824） | x/z 约 −0.078..+0.078，y ±h/2 | 旧 `Cylinder` 4 边 × 半径 0.025，y 高度 h | 锥度主秆 + 3 种弯曲尖叶 + 香蒲穗头；h=0.95/1.17/1.39 与锚点保持 |
| **合计** | **6,552** | — | — | 22 mesh |

### 2.2 运行期材质与 UV 口径

- 运行期三材质全部用共享 `GeometryKit` 实例覆盖：
  `water = GeometryKit.Textured("LakeWater", SurfaceTextures.Water, new Vector3(7,7,1))`、
  `rock = GeometryKit.Solid("LakeRock", ...)`、`reed = GeometryKit.Solid("ReedGreen", ...)`；
  探针逐件 `ReferenceEquals` 验证 `MaterialOverride` 与共享缓存实例一致。
- 水面顶/底盖：**平面圆映射** `u=0.5+x/(2R)`、`v=0.5+z/(2R)`（0..1 跨 28m 直径），
  配合 `Uv1Scale=(7,7,1)` 得到 4m/格，与 `SurfaceTextures.Water` 的 def 口径一致；
  侧壁走柱面周向映射。旧 `CylinderMesh` 顶盖退化扇形 UV 在此被有意修正（详见 §9.1）。
- 岩石/芦苇采用柱面/球面兜底 UV；它们运行期用纯色 `Solid` 共享材质，无贴图依赖。
- 芦苇高度与锚点严格保持（底 `−h/2`、顶 `+h/2`，中心 = 旧柱中心）；锥度秆顶半径小于底半径，
  叶片径向伸出最大约 0.078–0.080m（旧圆柱半径 0.025m），属**有意轮廓升级**，见 §9.2。

## 3. 运行期探针（`mid-probe.log`，临时 `B4cProbe`，清理前最终接线态）

- `Lake` 节点在树；`WaterSurface` 为 `MeshInstance3D` + **`ArrayMesh`**，局部 `pos=(0,0.3,0)`，
  `size=(28,0.1,28)`，`MaterialOverride` 与 `GeometryKit.Textured("LakeWater", ...)` 同一实例。
- 3 块 `Rock_0/1/2` 全部 `ArrayMesh`，位置 `(12,0.3,-2)` / `(-11,0.26,4)` / `(3,0.24,11.5)`，
  AABB `(1.1,0.6,1.0)` / `(0.95,0.6,0.9)` / `(0.8,0.6,0.8)`，共享 `LakeRock` 实例一致。
- 18 株 `Reed_i_j` 全部 `ArrayMesh`，锚点/高度与旧公式一致，共享 `ReedGreen` 实例一致。
- 迁移 22 件全为 `ArrayMesh`（旧 `CylinderMesh`/`SphereMesh`/`UnitSphere` 残留 0）。
- `Lake` 子树语义/碰撞未变：`StaticBody3D=1`（`LakeWaterZone`）、`Area3D=1`（`LakeZoneArea`）、
  `CollisionShape3D=2`、`InteractableObject=0`。
- `LakeRealKit` 根已释放；`Lake` 直接子 mesh = 23（22 迁移件 + 未动的 `LakeBed`）。
- 收尾：`B4C_PROBE_DONE ok=True failures=0`（10 项检查全过）。

## 4. C# 接入（`src/CampusSpike.cs`，B4e 后行号）

- `BuildLake`（函数 L3662 起；B4e 后接入块 L3679–3801）：在 `lake` 与共享材质已入树后调用
  `InstantiateKitAsset(SiteAssetDir, lake, "lake_real_s65", "LakeRealKit")`；
  先入树再 `AdoptKitMesh`（依赖 `GlobalTransform`），分别钉回旧局部锚点：
  - `WaterSurface` → `lake`，`(0, 0.3, 0)`（L3689）
  - `Rock_0..2` 循环 → `lake`，`rocks[i]` 三坐标（L3726–3729）
  - `Reed_i_j` 循环 → `lake`，`basePos + (j*0.14−0.14, h*0.5, −( (j%2)*0.12−0.06))`（L3788–3800）
  - 末尾 `ReleaseKitRoot(lakeKit)`（L3801）；缺失时 `GD.PushError`，不回退代码几何。
- 口径不变：`BuiltCount += 3 + bankCount + 1 + rocks.Length + 10 + 6 * 3` 未动
  （headless `SPIKE_BUILT nodes=1818` 不变）；`Lake` 根、`LakeBed`、`ShoreBanks`、
  `SlopeRocks_*`（`Weed_*`/`Blade_*` 仍走 `UnitSphere`）、水体阻挡盒与 `LakeZoneArea`、
  湖岸交互/线索全部保留。
- 删除 `SpherePart()` 辅助方法（B4c 基线 L3782–3795，14 行；删除后无调用者、无 CS0219/CS0169
  新增警告，30 条既有 addon 警告不变）；`UnitSphere` 字段保留，`BuildOutsideRing` 的
  `Weed_*/Blade_*` 仍使用，其 `excluded_infra` 锚点保留并重锚。
- `devtools/Audit/SceneWiringAudit.cs` 只改 AUD-730/732（见 §6）；`devtools/P1aSelfTest.cs`
  **未改**（水面 UV 漂移/tint 检查仍读 `WaterSurface.MaterialOverride`，`P1A_PASS checks=1332`）。

## 5. 移除的可见代码几何与审计同步

| 函数 | 旧节点名（构造点） | 旧行（B4c 前） | 实例数 | 处置 |
|---|---|---|---:|---|
| `BuildLake` | `WaterSurface`（`GeometryKit.Cylinder("WaterSurface", 0.1f, 28f, (0,0.3,0), water)`） | `src/CampusSpike.cs:3640-3641` | 1 | 删除；GLB `WaterSurface` 经 `AdoptKitMesh` 挂回 `lake` |
| `BuildLake` | `Rock_0/1/2`（`SpherePart(...)`，`SphereMesh` 缩放） | `:3682-3683` | 3 | 删除；GLB `Rock_i` 挂回 `lake` |
| `BuildLake` | `Reed_i_j`（`GeometryKit.Cylinder(..., h, 0.05f, ...)`） | `:3751-3753` | 18 | 删除；GLB `Reed_i_j` 挂回 `lake` |
| `CampusSpike` | `SpherePart(...)` 私有辅助方法 | `:3782-3795` | — | 删除（仅清几何构造辅助；`UnitSphere` 字段保留） |

- **审计表同步**（`art/tools/audit_code_geometry.py`）：
  - 删除 3 条 SITES 锚点：`WaterSurface` 旧 L3640（`audit_locked`）、`Reed_` 旧 L3751
    （`visible_model`，runtime 18）、汀步石 `UnitSphere`/`Rock` 旧 L3791/3793（`visible_model`，runtime 3）。
  - 文件头补 B4c 说明；`CampusSpike.cs` 其后 **15 条现存锚点整体 −3 行**重锚：
    `Vis_ForecourtSeamUnderlay` 4522→4519、`ParkingLot/Surface` 4689→4686、
    `Vis_GateApronRoad` 5614→5611、`Vis_GateOuterGround` 5622→5619、
    `UnitSphere 字段` 5993→5990、`Slab` 5997→5994、`Pillar` 6004→6001、
    `WGlowT_` 6222→6219、`DuskPane_` 6319→6316、`WGlowT_W` 6719→6716、
    `Building Box` 6887→6884、`Canteen_RoofTrim` 6895→6892、
    `TeachingBuilding SurfaceTool` 7031→7028、`WallPoster203` 8178→8175、
    `Lamp Pool` 8587→8584。
  - `--check`：0 stale / 0 unclassified；`--update-baseline` 重冻
    `art/tools/code_geometry_baseline_v2.json`：content_sites 55 → **52**（扫描 127 → **124**；
    CampusSpike `audit_locked` 7→6、`visible_model` 24→22）。
  - 旧护栏 `art/tools/code_geom_baseline.json` **本批未改**（删的是 `CylinderMesh`/
    `SphereMesh`/`UnitSphere`，不在 `GeometryKit.Box(` 口径内，hits 保持 28）。

## 6. AUD-730 / AUD-732 改锁证据（先改锁，后删锚点）

`devtools/Audit/SceneWiringAudit.cs` 基线（B4b 后）→ B4c 后：

- **AUD-730（水面几何）**
  - 改动前（旧 L3396–3399）：`water?.Mesh is CylinderMesh wm && wm.Height≈0.1 &&
    wm.TopRadius≈14 && water.GlobalPosition.Y + wm.Height/2 ≈ 0.35`。
  - 改动后（现 L3396–3405）：`water?.Mesh is ArrayMesh`，且
    `water.GetAabb().Size.X≈28`、`Z≈28`、`Y≈0.1`（±0.01），
    `water.GlobalPosition.Y + waterSize.Y/2 ≈ 0.35`（±0.01）；消息文案改为报告
    `ArrayMesh AABB 28.0×0.10×28.0`。
- **AUD-732（水面南缘推给 `Lake` 位置）**
  - 改动前（旧 L3427–3431）：`water?.Mesh is CylinderMesh wm2`，
    `waterSouth = lake.GlobalPosition.Z + wm2.TopRadius`。
  - 改动后（现 L3427–3435）：`water?.Mesh is ArrayMesh`，
    `waterSouth = lake.GlobalPosition.Z + Mathf.Max(waterSize.X, waterSize.Z) * 0.5f`。
- 其余 AUD（含 AUD-729/731/733/734）未动；`--audit` 实测
  `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0`（mid 与 final 均过）。
- P1a 水面检查（`devtools/P1aSelfTest.cs` 约 L4359–4375）读
  `WaterSurface.MaterialOverride` 验证 UV 漂移/tint，未改；`P1A_PASS checks=1332` 不变。

## 7. 截图对照（归档 `reports/archive/blender-migration/b4c/`）

- `b4c/after/` 6 张：当前 B4c 真模实拍（临时 `B4Shot`，同机位/同光照；`after-shot.log`）。
- `b4c/before/` 6 张：迁移前旧代码实拍参照——`lakebank.png` / `lakewide.png` 复制自
  迁移前入库图 `reports/s17-lakebank-1300.png` / `reports/s17-lakewide-1300.png`
  （2026-12-19；未改动被跟踪原图）；`lake_close_*.png` 复制自早于 B4c 的旧远近景取证
  `reports/_lake_close_*.png`（2026-12-02，未跟踪）。before 与 after 机位/时刻一致，
  但 before 为不同代码时点的存档图，不宣称同帧光照完全一致。
- `b4c/view/`：6 组 `*-before-after.jpg` 左右并排 + `contact-sheet.jpg`（本地取证，gitignored）。

| 视角 | after 文件 | 机位（player 位置 / yaw / pitch） | 观察 |
|---|---|---|---|
| 湖岸近景 13:00 | `lakebank.png` | `(-18.7,0.2,-89.3) / -50° / -0.12` | 水面、岸线与 3 块汀步石可见；无圆柱/球体旧轮廓残留 |
| 湖面全景 13:00 | `lakewide.png` | `(-14,0.2,-84) / -24° / 0.08` | 水面 28m 盘面与对岸岸线连续，无 z-fighting/悬浮 |
| 汀步石 0 近景 | `lake_close_stone0.png` | `(6,0.2,-101) / 0° / 0.30` | 半沉卵石轮廓与旧包络一致，倒角/起伏在 |
| 汀步石 1 近景 | `lake_close_stone1.png` | `(-17,0.2,-95) / 0° / 0.30` | 同上 |
| 汀步石 2 近景 | `lake_close_stone2.png` | `(-3,0.2,-87.5) / 0° / 0.30` | 同上 |
| 岸线/芦苇近景 | `lake_close_bank.png` | `(-18.5,0.2,-90.9) / 0° / 0.25` | 芦苇簇轮廓更清晰，锚点/高度不漂 |

## 8. 性能

`--p22-perf`（Arc 核显 / Vulkan Forward+ / Medium，21:30 机位，预热 + 交替去漂移；
B4 最终清理态 3 次，日志 `b4c/final-p22-perf-1..3.log`，与 `b4e/final-*` 同份）：

| 运行 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| #1 | 21.73 | 691 | 1,326,869 | 1756 |
| #2 | 20.57 | 691 | 1,326,869 | 1756 |
| #3 | 22.04 | 691 | 1,326,869 | 1756 |
| B4b 参照 | 27.18–28.05 | 688 | 1,349,524 | 1756 |

- 无新增贴图（images=0），vram 1756 MB 与 B4b 持平；B4 终态帧时 20.6–22.0 ms 落在近期波动区间内，
  无回归迹象；dc 691（较 B4b 688 +3）、prim 1,326,869（较 B4b 1,349,524 −22,655）
  是真模替换后网格/材质合批重新组合的结果（无新增贴图，非单一批次单独贡献）。

## 9. 遗留风险 / 注意

1. **水面 UV 有意修正**：旧 `CylinderMesh` 顶盖 UV 是退化扇形；新水面顶/底改
   **平面圆映射**（u/v 0..1 跨 28m 直径），配合共享 `LakeWater` 的 `Uv1Scale=(7,7,1)`
   得到 4m/格，保持 `SurfaceTextures.Water` 的 def 口径与 P1a UV 漂移/tint 采读对象不变。
   若需像素级复刻旧扇形纹路，可改回，但当前判定为修缺陷。
2. **芦苇叶片径向伸展**：旧 `Cylinder` 半径 0.025m（直径 0.05m）；新芦苇簇主秆/穗头保持
   同高同锚点，但尖叶径向伸出最大约 0.078–0.080m，超出旧圆柱包络约 0.05m，属有意轮廓升级，
   未改动任何碰撞/交互/高度/间距口径。
3. **真模细节替换低模**：旧 `CylinderMesh`/`SphereMesh` 低模细节（固定径向段数）被
   Blender 真模替换；岩石三件 AABB 逐值等价，水面 28×0.1×28 与顶面 0.35 等价。
4. **`check_glb` PIVOT 预期 FAIL**：多件语义套件按各自旧局部原点建，无单一底面中心 pivot，
   其余 ROOT/CAMERA/LIGHT/MESH/TRIS/MATERIAL/ORIENT 6 项 PASS。
5. **审计锚点易碎**：`audit_code_geometry.py` 按 file+line 精确锚定；B4c 后任何改
   `CampusSpike.cs` 行数的批次必须重锚并跑 `--check`。当前最终基线以 B4e 后为准
   （content_sites=43 / 扫描 115 / 旧护栏 hits=20）。
6. **B4c 最终门禁为 B4 终态复跑**：`final-*` 日志包含 B4d/B4e 的最终行号/计数；
   B4c 本级数值保留在 `mid-*` 与 §1 表中，不混写。gdUnit4Net 在最终清理态
   标准命令热缓存直过 4/4；冷缓存首次编译超时风险与处理见 B4e 报告 §8.9。
7. **临时工具已清、DevToolsEntry 已还原**：`devtools/B4cProbe.cs(.uid)` 已删；
   截图临时 `devtools/B4Shot.cs(.uid)` 也已删；`git diff -- devtools/DevToolsEntry.cs` 为空。
   B4c 截图日志 `b4c/after-shot.log` 为清理前出图记录。
8. **导入进程注记**：`headless --import` 完成 `lake_real_s65.glb` 重导入并落盘
   `.glb.import` / `.godot/imported/...scn`；收尾阶段停在 `loading_editor_layout` 的进程已清理
   （B4d/B4e 导入日志同形），不是资产导入失败；其后 headless/audit/探针均正常加载该资产。
9. **工作区状态**：保留 B0–B4b 未提交改动 + B4c/B4d/B4e 改动；**未 commit / 未 push**。

## 10. 涉及文件

- 新增：`art/tools/build_lake_real_s65.py`、`art/src/site/lake_real_s65.blend`、
  `assets/art/models/site/lake_real_s65.{glb,glb.import,colliders.json}`、
  `reports/archive/blender-migration/B4c-lake-water-stones-reeds.md`、`reports/archive/blender-migration/b4c/**`。
- 修改：`src/CampusSpike.cs`、`devtools/Audit/SceneWiringAudit.cs`、
  `art/tools/audit_code_geometry.py`、`art/tools/code_geometry_baseline_v2.json`、`README.md`。

## 11. 可重现命令（Blender 5.3 / Godot 4.7.2 mono，仓库根执行）

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P art\tools\build_lake_real_s65.py -- --out art\src\site\lake_real_s65.blend
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b art\src\site\lake_real_s65.blend -P art\tools\export_kit.py -- --out assets\art\models\site --only lake_real_s65 --no-tex
$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"; $env:PATH = "$env:DOTNET_ROOT;$env:PATH"
godot --headless --path . --import
python art\tools\check_glb.py assets\art\models\site\lake_real_s65.glb --max-tris 9000 --require-mesh WaterSurface --require-mesh Rock_0 --require-mesh Rock_1 --require-mesh Rock_2 --require-mesh Reed_0_0 --require-mesh Reed_5_2   # 仅 PIVOT 预期 FAIL
dotnet build DormitoryNotesGodot.csproj -t:Rebuild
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
