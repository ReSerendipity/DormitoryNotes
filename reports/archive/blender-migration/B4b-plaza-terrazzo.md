# B4b · 广场三层圆盘（PlazaApron / PlazaRing / PlazaTerrazzoInner）→ Blender 真模 GLB

> 日期：2026-12-23 ｜ 阶段：B4b（B4 系列第 2 件；只做 `BuildPlazaTerrazzo` 三层圆盘）
> 范围：宿舍前广场三层同心圆盘——外圈散水 `PlazaApron`、压边环 `PlazaRing`、水磨石内盘
> `PlazaTerrazzoInner`（3 个 `GeometryKit.Cylinder(` 构造点 → 单套多件真模 `plaza_terrazzo_s64.glb`）。
> 换 3 mesh / 6,400 tris / 3 材质名 / images=0 / 附加碰撞 0。
> 不碰湖面/汀步石/芦苇（B4c）、停车场、广场周边其它资产、B5 批次；未 commit / 未 push。

## 0. 摘要

广场三层装饰圆盘由 3 个代码 `CylinderMesh` 升级为单套多件真模 GLB `plaza_terrazzo_s64`：
每件保留原语义节点名/锚点/直径/厚度/顶面标高（AABB 与旧圆柱逐值等价），在包络内加了
顶缘倒角与浅同心伸缩缝；材质仍走 `GeometryKit` 共享实例（`PlazaApron` / `PlazaRing` /
`PlazaTerrazzo`），运行期逐件覆盖，零新增碰撞/交互。

三条 `audit_locked` SITES（AUD-611/612/613 锁定）先改断言再删锚点：AUD-611 由
「必须 CylinderMesh」改为「ArrayMesh + AABB 与旧圆柱等价（直径×高度）」；AUD-612 用
AABB X 尺寸保持分层直径递增；AUD-613 保留节点 `Position.Y` 递增并加世界顶面标高校验
（0.010/0.025/0.035）；AUD-614 零碰撞原样保留。`--audit` 221/0 通过。

收口门禁全绿：Rebuild 0 错 / 30 条既有 addon 警告；xUnit 772/772；gdUnit4Net 4/4；
`check_no_code_geom` hits=28 不变；`audit_code_geometry --check` **content_sites 58 → 55**
（扫描 130 → 127；audit_locked 10 → 7；0 stale / 0 unclassified）；headless
`SPIKE_BUILT/SPIKE_PASS built=1818` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332`；
`--audit` `checks=221 na=1 failures=0 groups=48/48`。运行期探针 14/14 通过；截图
before/after 各 4 机位 + 1 张 `--p2g-shot` 对照归档 `b4b/`。

## 1. 门禁实测（B4b 开工基线 → 收口）

| 门禁 | B4b 基线 | B4b 收口 | 日志（`reports/archive/blender-migration/b4b/`） |
|---|---|---|---|
| `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` | 0 错 / 30 条 addon 警告 | **0 错 / 30 条 addon 警告** | `baseline-rebuild.log` / `final-rebuild.log` |
| xUnit `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | 772/772 | **772/772（失败 0）** | `baseline-xunit.log` / `final-xunit.log` |
| gdUnit4Net `dotnet test tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj --nologo` | 4/4 | **4/4**（标准命令直接通过，缓存已热；冷打包注记仍适用） | `baseline-gdunit4.log` / `final-gdunit4.log` |
| `python art\tools\check_no_code_geom.py` | PASS files=2 hits=28 baseline=28 | **PASS files=2 hits=28 baseline=28** | `baseline-check_no_code_geom.log` / `final-check_no_code_geom.log` |
| `python art\tools\audit_code_geometry.py --check` | PASS content_sites=58 baseline=58（扫描 130） | **PASS content_sites=55 baseline=55**（扫描 **127**；0 stale / 0 unclassified） | `baseline-audit_code_geometry.log` / `final-audit_code_geometry.log` |
| `python tools\check_local_paths.py` | PASS files=2665 | **PASS files=2665** | `baseline-check_local_paths.log` / `final-check_local_paths.log` |
| `godot --headless --path . --quit-after 30000` | `SPIKE_BUILT 1818` / `SPIKE_PASS built=1818` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332` | **逐项相同**（`walked=101.4m time=15.7s on_floor=True`，`max_y=3.85 fell=False`） | `baseline-headless.log` / `final-headless.log` |
| `godot --headless --path . -- --audit` | `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0` | **相同** | `baseline-audit.log` / `final-audit.log` |
| `godot --path . -- --p22-perf` ×3 | —（B4a/B3d 参照 22.8–29.1 ms / dc 688–689 / vram 1755–1756） | **27.18 / 27.36 / 28.05 ms；dc 688；vram 1756**（详见 §7） | `final-p22-perf-1..3.log` |

- 收口 `audit_code_geometry --check` 读数：扫描命中 **127**（基线 130，−3 构造点）＝`collision_aux` 66（不变）＋非碰撞 61 ＝ 内容/锁定/兜底/特效 **55** ＋ `excluded_infra` 6。55 处分类：`visible_model` 26（CampusSpike 24 + ClassroomPilot 2）、`audit_locked` **7**、`intentional_effect` 8、`fallback` 14。
- 旧护栏口径复核 **28** 处（`src/CampusSpike.cs` 27 + `src/PlayerAvatar.cs` 1）；本批删的是 `GeometryKit.Cylinder(`，不在旧护栏 `GeometryKit.Box(` 口径内，故 hits 不变。
- 本机 Godot 运行需 per-user SDK：`DOTNET_ROOT=%USERPROFILE%\.dotnet`、`PATH` 前置同一目录；headless/audit 用 `Godot_v4.7.2-stable_mono_win64_console.exe` 全路径。

## 2. 资产与 Blender 生成

| 项 | 路径 / 值 |
|---|---|
| Blender 生成脚本（新增） | `art/tools/build_plaza_terrazzo_s64.py`（8,302 B） |
| `.blend` 源文件（新增） | `art/src/site/plaza_terrazzo_s64.blend`（218,691 B，0.209 MB） |
| GLB（新增） | `assets/art/models/site/plaza_terrazzo_s64.glb`（524,916 B） |
| 碰撞表（新增） | `assets/art/models/site/plaza_terrazzo_s64.colliders.json`（36 B，`{"units":"m","boxes":[]}`） |
| 导入旁文件（新增） | `assets/art/models/site/plaza_terrazzo_s64.glb.import`（1,192 B），Godot headless `--import` 生成 |

- GLB 顶层：**3 mesh 节点（`PlazaApron` / `PlazaRing` / `PlazaTerrazzoInner`）+ 1 根**；3 个材质名
  （与共享材质同名：`PlazaApron` / `PlazaRing` / `PlazaTerrazzo`）；**images=0 / textures=0 /
  animations=0 / cameras=0 / lights=0**；每件单材质槽、根无旋转；导出 `colliders=0`。
- 复现命令（Blender 5.3）：
  `blender.exe -b --factory-startup -P art\tools\build_plaza_terrazzo_s64.py -- --out art\src\site\plaza_terrazzo_s64.blend`
  再 `blender.exe -b art\src\site\plaza_terrazzo_s64.blend -P art\tools\export_kit.py -- --out assets\art\models\site --only plaza_terrazzo_s64 --no-tex`，
  最后 `godot --headless --path . --import`。
- `check_glb.py --max-tris 12000 --require-mesh PlazaApron/PlazaRing/PlazaTerrazzoInner`：
  ROOT / CAMERA / LIGHT / MESH / TRIS 6400 / MATERIAL 1 槽 / ORIENT 均 **PASS**；
  **PIVOT FAIL 为预期**——三件按各自旧节点局部原点建（node origin = 旧圆柱中心），套件无单一底面中心 pivot
  （B3b/B3c/B4a 同口径），报告不写作全绿。

### 2.1 几何清单（node-local，1 unit = 1m；每件包络 = 旧圆柱包络）

| Mesh 语义名 | tris | 局部 AABB（min .. max，m） | 旧圆柱等价 | 细节 |
|---|---:|---|---|---|
| `PlazaApron` | 1,792 | x/z ±10.200，y ±0.0200 | h0.04 × d20.4 | 顶缘倒角 0.03×0.006；外露环带浅同心缝 r9.72（宽 0.15、深 1.8mm） |
| `PlazaRing` | 1,792 | x/z ±9.500，y ±0.0225 | h0.045 × d19.0 | 同款倒角；外露环带浅缝 r9.05（宽 0.15、深 1.8mm） |
| `PlazaTerrazzoInner` | 2,816 | x/z ±8.400，y ±0.0200 | h0.04 × d16.8 | 同款倒角；内盘两道同心分格缝 r2.80 / r5.60（宽 0.18、深 1.5mm） |

> 三件均为 128 边旋转成型（lathe），最大半径在侧壁、倒角只收顶缘，故 AABB 严格等于旧圆柱；
> 层序/顶面标高不变（apron 0.010 < ring 0.025 < inner 0.035），无 z-fighting。
> 运行期 `AdoptKitMesh(..., position)` 把三件钉回旧节点位置：apron `(16,-0.010,-70)`、
> ring `(16,0.0025,-70)`、inner `(16,0.015,-70)`。

### 2.2 UV 口径说明（重要）

- 运行期材质不变：`GeometryKit.Textured("PlazaTerrazzo", SurfaceTextures.Terrazzo, new Vector3(6,6,1))`，
  tint 仍为白（无 tint），Uv1Scale 仍为 (6,6,1)。
- 新 mesh 顶/底盖使用**平面圆映射**：`u=0.5+x/(2R)`、`v=0.5+z/(2R)`（0..1 跨直径），
  侧壁走柱面 `u=atan2(x,z)/2π+0.5`、`v=(gy+half_h)/(2·half_h)`。
- 旧 `CylinderMesh` 顶盖 UV 经探针实测为**退化扇形**：中心顶点 uv≈(0.25,0.75)，
  外环 u=角度/2π、v=0（`CYL_TOPCAP`  dump 佐证），在部分光照下会拉出放射状条纹。
  本批改用平面圆映射后，水磨石按纹理自身图案均匀铺读（每直径 6× 平铺，~2.8m/格），
  这是**有意的 UV 修正**，已在 §8 风险中记录；tint 与 Uv1Scale 口径未动。

## 3. 运行期探针（`mid-probe.log`，临时 `B4bProbe`，清理前最终接线态）

- **计数/树**：`PlazaTerrazzo` 组在树，子网格恰 3 个；`PlazaTerrazzoKit` 空根已释放（`kit_root_released ok=True`）。
- **3 件网格**：全部 `MeshInstance3D` + **`ArrayMesh`**、可见、父节点 = `PlazaTerrazzo`、单 surface；
  材质引用与再次取回的 `GeometryKit.Solid("PlazaApron"/"PlazaRing", ...)` /
  `GeometryKit.Textured("PlazaTerrazzo", ...)` 缓存实例 **ReferenceEquals 一致**（AUD-541 口径）。
- **锚点/包络/顶面**：`pos=(16.000,-0.010,-70.000)/(16.000,0.0025,-70.000)/(16.000,0.015,-70.000)`；
  `aabbSize=(20.400,0.040,20.400)/(19.000,0.045,19.000)/(16.800,0.040,16.800)`；
  世界顶面 `worldTop=0.010/0.025/0.035`；直径序 内<环<外 成立。
- **碰撞/交互**：`PlazaTerrazzo` 子树 `StaticBody3D=0`、`CollisionShape3D=0`、`InteractableObject=0`。
- 收尾：`B4B_PROBE_DONE ok=True failures=0`（14 项检查全过）。

## 4. C# 接入（`src/CampusSpike.cs`，B4b 收口行号）

- `BuildPlazaTerrazzo`（L3577）：`PlazaTerrazzo` 组仍在 L3579-3580 先入 `Campus`（`campus.AddChild(plaza)`）；
  3 个共享材质定义（L3582-3585）与顶面常量（L3590-3591）原样；`const float cx=16f, cz=-70f` 保留，
  迁移后未再使用的 `const float r = 9f` 已删除（避免新增 CS0219 警告）。
- 删除 3 个 `GeometryKit.Cylinder(` 构造点（旧 L3592/3594/3596）。
- 新增真模接入块（L3591-3612）：`InstantiateKitAsset(SiteAssetDir, plaza, "plaza_terrazzo_s64",
  "PlazaTerrazzoKit")`；`plaza` 已在 SceneTree 后再摘 kit（B3b 教训：先入树再 `AdoptKitMesh`，
  依赖 `GlobalTransform`）；三件分别 `AdoptKitMesh` 到 `plaza` 并显式钉回旧局部锚点；
  末尾 `ReleaseKitRoot(plazaKit)`；缺失时 `GD.PushError`，不回退代码几何。
- 口径不变：`BuiltCount += 3`（L3613，`built=1818` 不变）；节点名 `PlazaApron` / `PlazaRing` /
  `PlazaTerrazzoInner`、组名 `PlazaTerrazzo`、位置/直径/高度/顶面层序、零碰撞全部保留；
  `SceneWiringAudit.cs` / `P1aSelfTest.cs` 中 P1a 无 Plaza 依赖（grep 复核），仅改 AUD-611~613。

## 5. 移除的可见代码几何（构造点 + 旧行 → 处置）

| 函数 | 旧节点名（构造点） | 旧行（B4b 基线） | 实例数 | 处置 |
|---|---|---|---:|---|
| `BuildPlazaTerrazzo` | `PlazaApron`（`GeometryKit.Cylinder(..., 0.04f, 20.4f, (16,-0.01,-70))`） | `src/CampusSpike.cs:3592` | 1 | 删除；GLB `PlazaApron` 经 `AdoptKitMesh` 挂回 `plaza`（L3601） |
| `BuildPlazaTerrazzo` | `PlazaRing`（`0.045f, 19.0f, (16,0.0025,-70)`） | `:3594` | 1 | 删除；GLB `PlazaRing` 挂回（L3603） |
| `BuildPlazaTerrazzo` | `PlazaTerrazzoInner`（`0.04f, 16.8f, (16,0.015,-70)`） | `:3596` | 1 | 删除；GLB `PlazaTerrazzoInner` 挂回（L3605） |

> 3 个可见圆柱实例全部移除（Godot `CylinderMesh` 默认 64 径向段）→ 新真模 3 件共 6,400 tris。
> 旧护栏 `GeometryKit.Box(` 口径不变（28）。

## 6. AUD-611/612/613 改锁前后断言证据（先改锁，后删锚点）

- **改动前**（B4b 基线，`devtools/Audit/SceneWiringAudit.cs` 旧 L3341-3357）：
  - AUD-611：`apron?.Mesh is CylinderMesh && ring?.Mesh is CylinderMesh && inner?.Mesh is CylinderMesh`，
    标签「广场三层环盘在树且均为 CylinderMesh」。
  - AUD-612：`dApron/dRing/dInner = CylinderMesh.TopRadius * 2f`，判 `dInner < dRing < dApron`。
  - AUD-613：仅判 `inner.Position.Y > ring.Position.Y > apron.Position.Y`。
  - AUD-614：`CountCollidersUnderPrefixes(_spike, "Plaza") == 0`（零碰撞）。
  - `audit_code_geometry.py` SITES：`PlazaApron`(L3592) / `PlazaRing`(L3594) /
    `PlazaTerrazzoInner`(L3596) 三条 `audit_locked`，locks 写明 AUD-611 必须 CylinderMesh 等。
- **改动后**（`SceneWiringAudit.cs` 新 L3341-3380）：
  - AUD-611：`apron/ring/inner` 均为 `ArrayMesh`，且 `GetAabb().Size` 与旧圆柱逐值等价
    （外 `20.4×0.04` / 环 `19.0×0.045` / 内 `16.8×0.04`，容差 ±0.01）。
  - AUD-612：改用 AABB X 尺寸 `dInner < dRing < dApron`（同上读数）。
  - AUD-613：保留 `Position.Y` 递增，并加世界顶面标高校验
    `topApron==0.010 / topRing==0.025 / topInner==0.035`（±0.01，`Position.Y + aabb.Size.Y/2`）。
  - AUD-614：**原样保留**（零碰撞，碰撞唯一真源仍为 Ground）。
- **实测**：`--audit` `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48`；
  `P1A_PASS checks=1332`（总数与基线一致，断言未减少）；运行期探针独立复核 3 件 ArrayMesh、
  AABB/顶面/材质身份/零碰撞全部通过。

## 7. 审计同步

| 文件 | 改动 | 实测 |
|---|---|---|
| `art/tools/audit_code_geometry.py` | 文件头补 B4b 说明；删除 3 条构造点锚点（`PlazaApron` L3592、`PlazaRing` L3594、`PlazaTerrazzoInner` L3596）；`CampusSpike.cs` 其后 **18 条锚点整体 +15 行**重锚（WaterSurface 3625→3640、Reed_ 3736→3751、Lake 汀步石 3776→3791、Vis_ForecourtSeamUnderlay 4507→4522、ParkingLot/Surface 4674→4689、Vis_GateApronRoad 5599→5614、Vis_GateOuterGround 5607→5622、UnitSphere 字段 5978→5993、Slab 5982→5997、Pillar 5989→6004、WGlowT_ 6207→6222、DuskPane_ 6304→6319、WGlowT_W 6704→6719、Building Box 6872→6887、Canteen_RoofTrim 6880→6895、TeachingBuilding SurfaceTool 7016→7031、WallPoster203 8163→8178、Lamp Pool 8572→8587；分类/批号/锁/描述不变） | `--check` 0 stale / 0 unclassified |
| `art/tools/code_geometry_baseline_v2.json` | `--update-baseline` 重冻：content_sites 58 → **55**；扫描命中 130 → **127**（collision_aux 66、non_collision 61、excluded_infra 6）；CampusSpike audit_locked 10→**7**，visible_model 24 不变 | `CHECK_CODE_GEOM_V2_PASS content_sites=55 baseline=55` |
| `art/tools/code_geom_baseline.json`（旧护栏） | **未改**（本次删的 `GeometryKit.Cylinder(` 不在旧护栏 `GeometryKit.Box(` 口径内，hits 仍 28：CampusSpike 27 + PlayerAvatar 1） | `CHECK_NO_CODE_GEOM_PASS files=2 hits=28 baseline=28` |
| `README.md` | 「剩余代码几何 28 处」段补 B4b（3 个 Cylinder 构造点不在旧护栏口径，hits 不变）；B0 全量基线读数更新为 **127 命中 / 55 内容点 / 可见低质 26 / 锁定 7**；执行记录列表加 `B4b-plaza-terrazzo.md` | 与 `--check`/旧护栏一致 |
| `devtools/Audit/SceneWiringAudit.cs` | 仅改 AUD-611~613（见 §6），AUD-614 及其余断言未动 | `--audit 221/0`、`P1A 1332` |

## 8. 截图对照（归档 `reports/archive/blender-migration/b4b/`）

- `b4b/before/` 4 张：迁移前旧代码（临时恢复 3 个 `GeometryKit.Cylinder` 的真实旧几何）实拍；
  `b4b/after/` 4 张 + `plaza-terrazzo-p2g.png`（现有 `--p2g-shot` 同机位）；
  `b4b/view/` 4 组左右并排 `*-before-after.jpg` + `contact-sheet.jpg`（本地取证，gitignored）。
  before/after 采用同一临时工具、同机位同时刻拍摄，光照一致。
- `before-shot.log` / `after-shot.log` / `after-p2g-shot.log` 记录出图；另存迁移前 `--p2g-shot`
  旧图一张于 `b4b/before/plaza-terrazzo.png`（早于本批、真实旧代码实拍）。

| 视角 | before / after | 观察 |
|---|---|---|
| `plaza-terrazzo-aerial` `(16,7.5,-53)→(16,0.1,-70)` | 同名 before/after | 三层同心圆盘层序/半径/标高与旧一致；倒角与浅同心缝在斜射光下可读，颜色/占位不变 |
| `plaza-terrazzo-topdown` `(16,16,-70.01)→(16,0,-70)` | 同名 before/after | 俯视：散水/压边环/内盘三层边界清晰，分格缝同心圆环可读；无穿模/悬浮 |
| `plaza-terrazzo-low` `(16,0.62,-58.5)→(16,0.02,-70)` | 同名 before/after | 低机位：层间高差 15/10mm 关系不变，边缘不倒卷、无 z-fighting |
| `plaza-terrazzo-edge` `(7.2,0.35,-61.5)→(9.2,0.03,-67.5)` | 同名 before/after | 西缘近景：倒角收边与环带细缝清楚，旧圆柱面/节点无残留 |

**视觉检查结论**：未发现旧 `CylinderMesh` 残留、部件跌回原点、悬浮或穿模；三层世界包络与旧圆柱
逐值等价（探针 <0.001 m），层序/顶面标高不变；水磨石顶面按纹理均匀铺读（见 §2.2 UV 说明）。

## 9. 性能

`--p22-perf`（Arc 核显 / Vulkan Forward+ / Medium，21:30 机位，预热 + 交替去漂移；原始日志
`final-p22-perf-1..3.log`）：

| 运行 | frame_ms | dc | prim | vram_mb | drift slope |
|---|---:|---:|---:|---:|---:|
| B4b #1 | 27.18 | 688 | 1,349,524 | 1756 | −0.090 ms/段 |
| B4b #2 | 27.36 | 688 | 1,349,524 | 1756 | +0.504 ms/段 |
| B4b #3 | 28.05 | 688 | 1,349,524 | 1756 | +0.046 ms/段 |
| B4a 参照 | 22.81–27.90 | 688–689 | 1,350,580–1,351,983 | 1756 | −0.63 ~ +0.35 |
| B3d 参照 | 25.48–29.05 | 688 | 1,346,356 | 1755 | −0.66 ~ +0.64 |

- `dc 688` 持平；`vram_mb 1756` 持平（无新贴图，images=0，仅网格缓冲）；新增 6,400 tris，
  本机位 prim 读数 **1,349,524**，与 B4a（1,350,580–1,351,983）同量级。帧时 27.2–28.1 ms 落在
  既有波动区间（B3d 25.5–29.1 ms），无回归迹象。最坏情况 3 个 ArrayMesh 全入视锥理论 +3 dc，属同口径成本。

## 10. 遗留风险 / 注意

1. **UV 口径有意修正**：旧 `CylinderMesh` 顶盖 UV 是退化扇形（中心 (0.25,0.75)、外环 u=角度/2π、v=0，
   探针 `CYL_TOPCAP` 实测），在特定光照下会拉放射状条纹；新套件改为平面圆映射（0..1 跨直径），
   `Uv1Scale=(6,6,1)` 与 tint 口径不变。若要求像素级复刻旧条纹，可把 cap UV 改回该扇形映射
   （本批判定为修缺陷而非回归）。
2. **多层叠合**：三件圆盘在 y 向互相嵌入（旧结构如此），靠顶面高差 15/10mm 区分层次；
   新件保持同一层序与标高，未新增共面，无 z-fighting。
3. **细节为同材质浅缝**：倒角 + 浅同心缝全部走同一共享材质；远观与旧几乎一致，近景/斜射光下可读。
   若后续要做明显分格嵌条/砖纹，需要贴图路线（超出本阶段红线）。
4. **`check_glb` PIVOT 预期 FAIL**：多件语义套件按各自旧节点局部原点建，无单一底面中心 pivot
   （B3d/B4a 同口径），其余 6 项 PASS。
5. **审计锚点易碎**：`audit_code_geometry.py` 按 file+line 精确锚定；当前 v2 基线
   content_sites=55 / 扫描 127、旧护栏 hits=28；B4b 后任何改动 `CampusSpike.cs` 行数的批次必须重锚并跑 `--check`。
6. **gdUnit4 冷打包超时**：本次标准命令直接 4/4（热缓存）；新增 1 个 GLB 后冷缓存环境仍可能超过默认
   `CompileProcessTimeout=120000ms`（B3c 注记/临时 runsettings 预热方案仍适用）。
7. **临时工具已清、DevToolsEntry 已还原**：`devtools/B4bProbe.cs(.uid)`、`devtools/B4bShot.cs(.uid)`
   删除，`git diff -- devtools/DevToolsEntry.cs` 为空；`mid-probe.log` / `before-shot.log` /
   `after-shot.log` 为清理前最终接线态的本地归档（gitignored）。
8. **工作区状态**：保留 B0/B1/B2/B3a/B3b/B3c/B3d/B4a 未提交改动 + B4b 新增/修改：
   `src/CampusSpike.cs`、`devtools/Audit/SceneWiringAudit.cs`、`art/tools/audit_code_geometry.py`、
   `art/tools/code_geometry_baseline_v2.json`、`README.md`、
   `art/tools/build_plaza_terrazzo_s64.py`、`art/src/site/plaza_terrazzo_s64.blend`、
   `assets/art/models/site/plaza_terrazzo_s64.{glb,glb.import,colliders.json}`、
   `reports/archive/blender-migration/B4b-plaza-terrazzo.md`、`reports/archive/blender-migration/b4b/**`；
   **未 commit / 未 push**。

## 11. 可重现命令（Blender 5.3 / Godot 4.7.2 mono，仓库根执行）

```powershell
# 建模 + 导出（--no-tex，运行期 GeometryKit 共享材质；零碰撞）
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P art\tools\build_plaza_terrazzo_s64.py -- --out art\src\site\plaza_terrazzo_s64.blend
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b art\src\site\plaza_terrazzo_s64.blend -P art\tools\export_kit.py -- --out assets\art\models\site --only plaza_terrazzo_s64 --no-tex
$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"; $env:PATH = "$env:DOTNET_ROOT;$env:PATH"
godot --headless --path . --import

# 验收
python art\tools\check_glb.py assets\art\models\site\plaza_terrazzo_s64.glb --max-tris 12000 --require-mesh PlazaApron --require-mesh PlazaRing --require-mesh PlazaTerrazzoInner   # 仅 PIVOT 预期 FAIL
dotnet build DormitoryNotesGodot.csproj -t:Rebuild
dotnet test tests\DormitoryNotesGodot.Tests.csproj --nologo
$env:GODOT_BIN = "C:\Users\<user>\TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"
dotnet test tests\Integration\DormitoryNotesGodot.Integration.Tests.csproj --nologo   # 需 GODOT_BIN
python art\tools\check_no_code_geom.py
python art\tools\audit_code_geometry.py --check
python tools\check_local_paths.py
godot --headless --path . --quit-after 30000
godot --headless --path . -- --audit
godot --path . -- --p22-perf
```
