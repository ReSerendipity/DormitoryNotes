# B4a · 操场跑道 4 直段 + 足球场 + 四角弧段 12 段（17 个可见代码盒 → Blender 真模 GLB）

> 日期：2026-12-23 ｜ 阶段：B4a（B4 系列第 1 件；只做 `BuildPlayground` 的 17 个可见代码盒）
> 范围：4 条直段 `Track_North/South/West/East`（18×0.08×3.6 @ z±13；3.6×0.08×14 @ x∓15）、
> 足球场 `Field`（26.4×0.08×22.4 @ (0,0.03,0)）、四角 1/4 圆弧 12 段 `TrackArc_<c>_<s>`
> （每段局部 3.6×0.08×3.1 @ (6,0.02,0)，挂旋转组 `TrackArcP_<c>_<s>`）。
> 换 `playground_track_s63.glb`（17 mesh / 9,224 tris / 2 兜底材质名 / images=0 / 附加碰撞 0）。
> 不碰停车场（B4e）、广场、湖、校门地坪、已资产化的 `site_goal`/`site_track_line`、
> `ExtFog_Ground_Playground`、`TrackCenter` 或 B5 批次；不改 `devtools/Audit/SceneWiringAudit.cs`
> 与 `devtools/P1aSelfTest.cs`；未 commit / 未 push。

## 0. 摘要

操场 17 个可见代码盒（6 个 `GeometryKit.Box(` 构造点：4 直段 + Field + 弧段循环）升级为单套
多件真模 GLB `playground_track_s63`：每件保留原语义名/锚点/包络，运行期用共享 `TrackRed` /
`FieldGreen` 材质逐件覆盖。12 个 `TrackArcP_` 旋转组仍在 C# 内创建（名字/弧心/30° 角度不变），
AUD-617 系列前缀计数与 `BuiltCount=1818` 口径不变，零新增碰撞/交互。

收口门禁全绿：Rebuild 0 错 / 30 条既有 addon 警告；xUnit 772/772；gdUnit4Net 4/4；
`check_no_code_geom` **hits 34 → 28**（CampusSpike 33→27 + PlayerAvatar 1）；
`audit_code_geometry --check` **content_sites 64 → 58、扫描 136 → 130**（0 stale / 0 unclassified）；
headless `SPIKE_PASS built=1818` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332`；
`--audit` `checks=221 na=1 failures=0 groups=48/48`。运行期探针 17/17 通过（ArrayMesh、共享材质身份、
世界 AABB 与旧盒等价、弧段局部 (6,0.02,0)/零旋转、零碰撞/零交互）；截图 before/after 各 6 张归档 `b4a/`。

## 1. 门禁实测（B4a 开工基线 → 收口）

| 门禁 | B4a 基线 | B4a 收口 | 日志（`reports/archive/blender-migration/b4a/`） |
|---|---|---|---|
| `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` | 0 错 / 30 条 addon 警告 | **0 错 / 30 条 addon 警告**（全在 `addons/dialogue_manager`） | `baseline-rebuild.log` / `final-rebuild.log` |
| xUnit `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | 772/772 | **772/772（失败 0）** | `baseline-xunit.log` / `final-xunit.log` |
| gdUnit4Net `dotnet test tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj --nologo` | 4/4 | **4/4**（标准命令直接通过，缓存已热；冷打包注记仍适用） | `baseline-gdunit4.log` / `final-gdunit4.log` |
| `python art\tools\check_no_code_geom.py` | PASS files=2 hits=34 baseline=34 | **PASS files=2 hits=28 baseline=28** | `baseline-check_no_code_geom.log` / `final-check_no_code_geom.log` |
| `python art\tools\audit_code_geometry.py --check` | PASS content_sites=64 baseline=64（扫描 136） | **PASS content_sites=58 baseline=58**（扫描 **130**；0 stale / 0 unclassified） | `baseline-audit_code_geometry.log` / `final-audit_code_geometry.log` |
| `python tools\check_local_paths.py` | PASS files=2665 | **PASS files=2665** | `baseline-check_local_paths.log` / `final-check_local_paths.log` |
| `godot --headless --path . --quit-after 30000` | `SPIKE_BUILT 1818` / `SPIKE_PASS built=1818` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332` | **逐项相同**（`walked=101.4m time=15.7s on_floor=True`，`max_y=3.85 fell=False`） | `baseline-headless.log` / `final-headless.log` |
| `godot --headless --path . -- --audit` | `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0` | **相同** | `baseline-audit.log` / `final-audit.log` |

- 收口 `audit_code_geometry --check` 读数：扫描命中 **130**（基线 136，−6 构造点）= `collision_aux` 66（不变）
  ＋非碰撞 64 = 内容/锁定/兜底/特效 **58** ＋ `excluded_infra` 6。58 处分类：`visible_model` **26**
  （CampusSpike 24 + ClassroomPilot 2）、`audit_locked` 10、`intentional_effect` 8、`fallback` 14。
  旧护栏口径复核 **28** 处（`src/CampusSpike.cs` 27 + `src/PlayerAvatar.cs` 1）。
- 本机 Godot 运行需 per-user SDK：`DOTNET_ROOT=%USERPROFILE%\.dotnet`、`PATH` 前置同一目录；
  headless/audit 用 `Godot_v4.7.2-stable_mono_win64_console.exe` 全路径（`godot` 未入 PATH）。
- 收口前已删除临时探针 `devtools/B4aProbe.cs` 并 `git checkout -- devtools/DevToolsEntry.cs`；
  `final-*` 门禁为清理后的最终代码实测。`reports/**/*.png`、`*.log` 被 gitignore。

## 2. 资产与 Blender 生成

| 项 | 路径 / 值 |
|---|---|
| Blender 生成脚本（新增） | `art/tools/build_playground_track_s63.py`（9,779 B） |
| `.blend` 源文件（新增） | `art/src/site/playground_track_s63.blend`（122,777 B） |
| GLB（新增） | `assets/art/models/site/playground_track_s63.glb`（424,920 B） |
| 碰撞表（新增） | `assets/art/models/site/playground_track_s63.colliders.json`（36 B，`{"units":"m","boxes":[]}`） |
| 导入旁文件（新增） | `assets/art/models/site/playground_track_s63.glb.import`（1,197 B），Godot headless `--import` 生成 |

- GLB 顶层：**17 mesh / 18 node（1 根 + 17 mesh）/ 2 material 名（`TrackRed`、`FieldGreen`）/
  0 image / 0 texture / 0 animation / 0 camera / 0 light**；每件单材质槽，根无旋转。
- 复现命令（Blender 5.3）：
  `blender.exe -b --factory-startup -P art\tools\build_playground_track_s63.py -- --out art\src\site\playground_track_s63.blend`
  再 `blender.exe -b art\src\site\playground_track_s63.blend -P art\tools\export_kit.py -- --out assets\art\models\site --only playground_track_s63 --no-tex`，
  最后 `godot --headless --path . --import`。
- `check_glb.py --max-tris 12000 --require-mesh Track_North/.../TrackArc_3_2`：ROOT/CAMERA/LIGHT/MESH/
  TRIS 9224/MATERIAL 1 槽/ORIENT 均 **PASS**；**PIVOT FAIL 为预期**——多件语义套件按原世界锚点分散摆放，
  不存在单一底面中心 pivot（B3b/B3c 同口径），报告不写作全绿。

### 2.1 几何清单（Playground 局部系，1 unit = 1m；每件包络 = 旧盒包络）

| Mesh 语义名 | tris | 对象节点锚点（局部，m） | yaw | 对象局部 AABB（m） | 造型 |
|---|---:|---|---:|---|---|
| `Track_North` | 540 | `(0, 0.02, 13)` | 0° | x ±9，y ±0.04，z ±1.8 | 倒角周边框（0.18 宽，全高 0.08）+ 内凹面板（顶面低 1cm） |
| `Track_South` | 540 | `(0, 0.02, -13)` | 0° | 同上 | 同上 |
| `Track_West` | 540 | `(-15, 0.02, 0)` | 0° | x ±1.8，y ±0.04，z ±7 | 同上 |
| `Track_East` | 540 | `(15, 0.02, 0)` | 0° | 同上 | 同上 |
| `Field` | 584 | `(0, 0.03, 0)` | 0° | x ±13.2，y ±0.04，z ±11.2 | 倒角周边框（0.25 宽）+ 内凹草面 + 2mm 深中线浅槽（同材质） |
| `TrackArc_<c>_<s>` ×12 | 540×12 | 弧心 + R(−angle)·(6,0.02,0) | −angle | x ±1.8，y ±0.04，z ±1.55 | 倒角框 + 内凹面板；段间保持原发丝缝 |

> `TrackArc` 的 GLB 节点锚点 = 弧心 `(±9,0,±7)` 加旋转后的 `(6,0.02,0)`（例 `TrackArc_0_0 =
> (-10.5529,0.02,12.7956)` / yaw −105°）；运行期 `AdoptKitMesh` 再把节点钉回各 `TrackArcP_` 的
> 局部 `(6,0.02,0)`、局部旋转归零，最终世界变换与旧「pivot + BoxMesh」逐值一致。
> 世界 AABB 实测（探针，含 Playground (-36,-28) 偏移）：直段/Field 与旧盒误差 <0.003 m；
> 弧段为旋转盒世界包络（约 3.93×0.08×4.28）与旧旋转盒等价。

## 3. 运行期探针（`after-probe.log`，临时 `B4aProbe`，清理前最终接线态）

- **计数**：`Playground` 子树 `Track_` 前缀 = 4、`TrackArc_` = 12、`TrackArcP_` = 12、`Field` = 1；
  `Goal_Field` MultiMesh 实例 = 2、`TrackLine_Field` = 36、`TrackCenter` 锚点在树。
- **17 件网格**：全部 `MeshInstance3D` + **`ArrayMesh`**（零 `BoxMesh/CylinderMesh/...`）、可见；
  材质引用身份与再次取回的 `GeometryKit.Solid("TrackRed", ...)` / `GeometryKit.Textured("FieldGreen", ...)`
  缓存实例 **ReferenceEquals 一致**（13 件共用 TrackRed、Field 单独 FieldGreen；AUD-541 口径）。
- **锚点/包络**：4 直段 + Field 局部位置与旧盒中心一致、父节点 = `Playground`；12 弧段父节点 =
  对应 `TrackArcP_`、局部位置 `(6,0.02,0)`、局部旋转归零；世界 AABB 与旧盒/旧旋转盒等价（<0.003 m）。
- **旋转组**：12 个 `TrackArcP_` 的位置 `(±9,0,±7)` 与 yaw `−angle`（105/135/165、15/45/75、
  195/225/255、285/315/345）逐值核对通过。
- **碰撞/交互**：`Playground` 子树 `StaticBody3D=0`、`CollisionShape3D=0`、`InteractableObject=0`
  （GLB `.colliders.json` `boxes=[]`，套件不新增碰撞/交互）。
- 收尾：`B4A_PROBE_DONE ok=True failures=0`。

## 4. C# 接入（`src/CampusSpike.cs`，B4a 收口行号）

- `BuildPlayground`（L4548）：`area`（Playground @ (-36,0,-28)）仍在 L4550-4551；`trackRed`（L4555-4556）
  与 `fieldGreen`（L4557-4558）共享材质定义原样。
- 删除 6 个 `GeometryKit.Box(` 构造点：4 直段 + Field（旧 L4561-4571）与弧段循环内盒（旧 L4623-4624）。
- 保留 12 个旋转组创建（L4607-4620：`arcCenters`/`arcAngles` 数据、`TrackArcP_<c>_<s>` 名、
  `Position`、`RotationDegrees=(0,-angle,0)`），新增 `arcPivots` 列表仅用于回挂真模。
- 新增真模接入块（L4622-4653）：`InstantiateKitAsset(SiteAssetDir, area, "playground_track_s63",
  "PlaygroundTrackKit")`；`area` 与 12 个 pivot 已入 SceneTree 后再摘 kit（B3b 教训：先入树再
  `AdoptKitMesh`，依赖 `GlobalTransform`）；5 件直段/草皮挂 `area` 并显式钉回原局部锚点，
  12 弧段挂对应 pivot 并钉回 `(6,0.02,0)`；末尾 `ReleaseKitRoot(trackKit)`；缺失时 `GD.PushError`，
  不回退代码几何。
- 口径不变：`BuiltCount += 4 + 1 + 12 + 1`（L4657，`built=1818` 不变）；`SiteTiles.Row` 的
  `Goal_Field`/`TrackLine_Field`（L4569-4595）、`ExtFog_Ground_Playground` 注释与后续雾粒子挂点、
  `TrackCenter`（`BuildSceneContent`，L2745 起）均未改；`SceneWiringAudit.cs` / `P1aSelfTest.cs` 未改。

## 5. 移除的可见代码几何（构造点 + 旧行 → 处置）

| 函数 | 旧节点名（构造点） | 旧行（B4a 基线） | 实例数 | 处置 |
|---|---|---|---:|---|
| `BuildPlayground` | `Track_North`（18×0.08×3.6 @ (0,0.02,13)） | `src/CampusSpike.cs:4561` | 1 | 删除；GLB `Track_North` 经 AdoptKitMesh 挂回 `Playground`（L4636/4644） |
| `BuildPlayground` | `Track_South`（18×0.08×3.6 @ (0,0.02,-13)） | `:4563` | 1 | 删除；GLB `Track_South` 挂回（L4637） |
| `BuildPlayground` | `Track_West`（3.6×0.08×14 @ (-15,0.02,0)） | `:4565` | 1 | 删除；GLB `Track_West` 挂回（L4638） |
| `BuildPlayground` | `Track_East`（3.6×0.08×14 @ (15,0.02,0)） | `:4567` | 1 | 删除；GLB `Track_East` 挂回（L4639） |
| `BuildPlayground` | `Field`（26.4×0.08×22.4 @ (0,0.03,0)） | `:4570` | 1 | 删除；GLB `Field` 挂回（L4640） |
| `BuildPlayground` | `TrackArc_<c>_<s>`（3.6×0.08×3.1 @ (6,0.02,0)，pivot 旋转） | `:4623` | 12 | 删除；GLB 12 件挂回对应 `TrackArcP_`（L4647-4652） |

> 17 个可见盒实例全部移除；旧盒 12 tris/件共 204 tris → 新真模 17 件共 9,224 tris。
> `TrackArcP_` 12 旋转组不是可见网格、仍由 C# 创建，AUD-617c 计数与语义不变。

## 6. AUD-617 兼容说明（断言未改，实测全过）

- AUD-617（`Track_`=4）、AUD-617b（分道白线 36）、AUD-617c（`TrackArc_`=12 + `TrackArcP_`=12）、
  AUD-617d（`Field`=1）、AUD-617e（`TrackCenter`）、AUD-617f（足球门×2）判据全部只读**名称前缀/**
  **MultiMesh 实例数/锚点存在性**，不读网格类型；本批保留全部节点名/数量/锚点，故无需改断言。
- `--audit` 实测 `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48`（与基线一致）；
  `P1A_PASS checks=1332`（总数与基线一致）。运行期探针独立复核 4/12/12/1 与 2/36 计数通过。

## 7. 审计同步

| 文件 | 改动 | 实测 |
|---|---|---|
| `art/tools/audit_code_geometry.py` | 文件头补 B4a 说明；删除 6 条构造点锚点（`Track_North` L229-230、`Track_South` L231、`Track_West` L232、`Track_East` L233、`Field` L234-235、`TrackArc_` L236-238）；`CampusSpike.cs` 其后 **14 条锚点整体 +28 行**重锚（Surface 4646→4674、Vis_GateApronRoad 5571→5599、Vis_GateOuterGround 5579→5607、UnitSphere 5950→5978、Slab 5954→5982、Pillar 5961→5989、WGlowT_ 6179→6207、DuskPane_ 6276→6304、WGlowT_W BoxMesh 6676→6704、Building Box 6844→6872、Canteen_RoofTrim 6852→6880、TeachingBuilding SurfaceTool 6988→7016、WallPoster203 8135→8163、Lamp Pool 8544→8572；分类/批号/锁/描述不变） | `--check` 0 stale / 0 unclassified |
| `art/tools/code_geometry_baseline_v2.json` | `--update-baseline` 重冻：content_sites 64 → **58**；扫描命中 136 → **130**（collision_aux 66、non_collision 64、excluded_infra 6）；CampusSpike visible_model 30→**24**（总 32→**26**） | `CHECK_CODE_GEOM_V2_PASS content_sites=58 baseline=58` |
| `art/tools/code_geom_baseline.json`（旧护栏） | `--update` 重冻：hits 34 → **28**（CampusSpike 33→27、PlayerAvatar 1 不变） | `CHECK_NO_CODE_GEOM_PASS files=2 hits=28 baseline=28` |
| `README.md` | 「剩余代码几何」段更新 28 处/2 文件并记 B4a 的 6 个 `GeometryKit.Box(` 构造点入口径；B0 全量基线读数更新为 **130 命中 / 58 内容点 / 可见低质模型 26 / 锁定 10**，执行记录列表加 `B4a-playground-track.md` | 与 `--check`/旧护栏一致 |
| `devtools/Audit/SceneWiringAudit.cs` / `devtools/P1aSelfTest.cs` | 本阶段**未改**；AUD-617 系列与 P1a 1332 项全过 | `--audit 221/0`、`P1A 1332` |

## 8. 截图对照（归档 `reports/archive/blender-migration/b4a/`）

`b4a/before/` 为本批开工前现有 `--p1props-shot` 实拍照（6 张 1564×1021 PNG），`b4a/after/` 为收口后
同机位同时刻（09:00）实拍；`b4a/view/` 为 6 组左右并排 `*-before-after.jpg` + `contact-sheet.jpg`
（本地取证，gitignored，未入库）。`before-shot.log` / `after-shot.log` 记录出图。

| 视角 | before / after | 观察 |
|---|---|---|
| `s16-field-0900` `(-18,1.65,-31.5)` 看球门/三道线/弧段 | 同名 before/after | 旧：平红盒 + 平草盒；新：草皮周边框/中线浅槽与跑道边框在斜射光下可读，颜色/标高/占位与旧一致；球门、白线、弧段位置不变 |
| `s16-trackline-0900` `(-45,1.65,-40.2)` 看南直段三道白线 | 同名 before/after | 新直段边框与内凹面板层次可见，白线模块与胶面基条落位/遮挡关系不变；无悬浮/穿模 |
| `s16-wall-0900` / `s16-breach-0900` | 同名 before/after | 围墙/缺口 regression：目视一致（非本批对象） |
| `s16-hoop-0900` / `s16-parking-0900` | 同名 before/after | 篮球架/停车场 regression：目视一致（非本批对象） |

**视觉检查结论**：未发现旧 `BoxMesh` 残留、部件跌回原点、悬浮或穿模；跑道/草皮世界包络与旧盒等价，
弧段发丝缝保留（12 段互不重叠）；共享材质观感与旧一致（`--no-tex` + 运行期覆盖，无贴图复制）。

## 9. 性能

`--p22-perf`（Arc 核显 / Vulkan Forward+ / Medium，21:30 机位 `(-14,1.7,-30)`，预热 60 帧 + 8 段交替
去漂移；原始日志 `p22-perf-after1..3.log`）：

| 运行 | frame_ms | dc | prim | vram_mb | drift slope |
|---|---:|---:|---:|---:|---:|
| B4a #1 | 22.81 | 689 | 1,351,983 | 1756 | +0.346 ms/段 |
| B4a #2 | 25.54 | 688 | 1,350,580 | 1756 | +0.078 ms/段 |
| B4a #3 | 27.90 | 688 | 1,350,580 | 1756 | −0.629 ms/段 |
| B3d #1-3 参照 | 25.48 / 26.43 / 29.05 | 688 | 1,346,356 | 1755 | −0.658 / +0.324 / +0.644 |

- `dc 688–689`（+0~1）；`vram_mb 1756`（+1 MB，无新贴图，images=0，仅网格缓冲）；三角面 +4.2k~5.6k
  （+0.3~0.4%，与新增 9,224 tris 中落入该机位视锥的部分一致）。帧时 22.8–27.9 ms 落在既有波动区间
  （B3d 25.5–29.1 ms），无回归迹象。最坏情况 17 个 ArrayMesh 全入视锥时理论 +17 dc（旧 17 盒部分可合批），
  属 B3b/B3c 后同口径成本；p22 机位读数无可见影响。

## 10. 遗留风险 / 注意

1. **真模细节为同材质浅槽**：直段/弧段为 1 cm 内凹面板、Field 为 1 cm 内凹 + 2 mm 中线浅槽，
   全部走同一共享材质；远观与旧盒几乎一致，近景/斜射光下可见边框层次。若后续要做明显跑道纹理/草皮
   条纹，需要贴图路线（超出本阶段红线）。
2. **弧段发丝缝按原设计保留**：弦长 3.1 < 弧距 3.106，12 段世界 AABB 互不重叠（探针按原角度/弧心
   复核，避免 z-fighting 的取舍不变）。
3. **`TrackArcP_` 为空旋转组**：仅作语义/审计锚点与弧段父级，无可见网格、无碰撞；与旧结构一致。
4. **gdUnit4 冷打包超时**：本次标准命令直接 4/4（热缓存）；新增 1 个 GLB 后冷缓存环境仍可能超过默认
   `CompileProcessTimeout=120000ms`（B3c 注记/临时 runsettings 预热方案仍适用）。
5. **审计锚点易碎**：`audit_code_geometry.py` 按 file+line 精确锚定；当前 v2 基线 content_sites=58 /
   hits=130、旧护栏 hits=28；B4a 后任何改动 `CampusSpike.cs` 行数的批次必须重锚并跑 `--check`。
6. **工作区状态**：保留 B0/B1/B2/B3a/B3b/B3c/B3d 未提交改动 + B4a 新增/修改：`src/CampusSpike.cs`、
   `art/tools/audit_code_geometry.py`、`art/tools/code_geometry_baseline_v2.json`、
   `art/tools/code_geom_baseline.json`、`README.md`、`art/tools/build_playground_track_s63.py`、
   `art/src/site/playground_track_s63.blend`、
   `assets/art/models/site/playground_track_s63.{glb,glb.import,colliders.json}`、
   `reports/archive/blender-migration/B4a-playground-track.md`、`reports/archive/blender-migration/b4a/**`；
   `devtools/B4aProbe.cs` 已删除、`devtools/DevToolsEntry.cs` 已还原（`git status` 无该文件改动）；
   **未 commit / 未 push**。

## 11. 可重现命令（Blender 5.3 / Godot 4.7.2 mono，仓库根执行）

```powershell
# 建模 + 导出（--no-tex，运行期 GeometryKit 共享材质；零碰撞）
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P art\tools\build_playground_track_s63.py -- --out art\src\site\playground_track_s63.blend
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b art\src\site\playground_track_s63.blend -P art\tools\export_kit.py -- --out assets\art\models\site --only playground_track_s63 --no-tex
$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"; $env:PATH = "$env:DOTNET_ROOT;$env:PATH"
godot --headless --path . --import

# 验收
python art\tools\check_glb.py assets\art\models\site\playground_track_s63.glb --max-tris 12000 --require-mesh Track_North --require-mesh Track_South --require-mesh Track_West --require-mesh Track_East --require-mesh Field --require-mesh TrackArc_0_0 --require-mesh TrackArc_3_2   # 仅 PIVOT 预期 FAIL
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
