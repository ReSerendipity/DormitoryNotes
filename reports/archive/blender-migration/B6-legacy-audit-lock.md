# B6 · 遗留 audit_locked / intentional_effect 专项评估与收口

> 日期：2026-12-24 ｜ 阶段：B6（B5 之后的遗留收口批）
> 范围：B0 全量基线剩余 **13 个 content_sites**（`audit_locked` 6 + `intentional_effect` 7）逐项处置。
> 迁移 5 处（`Canteen_RoofTrim` + 4 组夜景/黄昏亮窗），冻结 8 处（`SouthGate_BeamMesh` + 7 处有意特效）。
> 未 commit / 未 push；保留 B0–B5e 全部未提交改动。

## 0. 摘要

- 把「立面遗留件」一次性真模化：单套件 `facade_residual_s72.glb`（3 mesh / 132 tris / images=0 / 附加碰撞 0），
  含 `GlowPaneTeach`（1.74×1.44×0.012）、`GlowPaneDorm`（1.42×1.26×0.012）、`Canteen_RoofTrim`
  （15.6×0.6×11.6），分别替换主楼/黄昏亮窗（14+5 片）、宿舍亮窗（2 片）、食堂屋面板（1 片）。
- **先改锁后迁几何**：AUD-412 由「四片必须是 `BoxMesh`」升级为「`ArrayMesh` + 共享发光材质实例身份 +
  等价包络」，实质更严（改名/换材质/改尺寸都会红）；AUD-430 无需改动（B1 起已读 `Mesh.GetAabb().Size.Y`）。
- `DayNightLighting` 按名包含 `WGlowD/WGlowT`、`WindowLightRules` 按名尾序号错峰、`VisualMeshBatcher`
  跳过 `WGlow*` 前缀、`P1aSelfTest` 的 `WGlowT_0`/`WGlowD_0` 路径与可见性断言，全部原样通过。
- 旧护栏 `GeometryKit.Box(` 命中 **6 → 1**（仅剩不可见贴图载体 `SouthGate_BeamMesh`）；
  全量扫描命中 **84 → 79**，content_sites **13 → 8**。
- 收口门禁全绿；运行期探针 50/50；before/after 截图 4 组归档 `b6/`。

## 1. 处置矩阵（13 项逐条）

| # | 站点 | 依赖 / 锁 | 视觉·语义·性能 | 分类 |
|---|---|---|---|---|
| 1 | `SouthGate_BeamMesh`（CampusSpike.cs:887，`Visible=false`） | AUD-402/552：`GateConcrete`(CC0 `Concrete030`) **全树唯一**使用者；AUD-431 只查空节点 `SouthGate_Beam` | 不可见，零视觉；删除即红 AUD-402/552，无等效可见网格可接替 | **必须保留代码几何** |
| 2 | `WGlowD_0/1`（BuildLightingProps） | AUD-411=25；AUD-412 钉 `BoxMesh`；P1a 4142/4232/4262 | 平面发光片，GLB 等价；保名/父级/材质即保语义 | **可迁移 GLB（已迁）** |
| 3 | `WGlowT_0..13`（BuildFacadeWindows，14 片） | AUD-411/412；P1a 4140-4141 直接路径；DayNightLighting 按名含 `WGlowT`；错峰读名尾序号 | 同上 | **可迁移 GLB（已迁）** |
| 4 | `DuskPane_<i>` ×5（同批） | `DuskLitWindows` 组名被 DayNightLighting/P22GateShot 取证；与 WGlowT 同坐标同尺寸，18:00 重合 | 与 WGlowT 同几何，必须同批 | **可迁移 GLB（已迁）** |
| 5 | `Canteen_RoofTrim`（Building()） | AUD-430 自 B1 起已读 AABB；AUD-429 零碰撞 | 静态屋面薄板，无交互；共享 `RoofTrim` 材质 | **可迁移 GLB（已迁）** |
| 6 | `ExtFog_Ground_Playground/DrawPass1` | P1a 4162/4175 强转 `(PlaneMesh)` 并验 `Orientation==Y` | 粒子 DrawPass，换类型必红 P1a | **保留** |
| 7 | `WallPoster203` | 无类型锁；QuadMesh + PngAsset | 有意贴花面片 | **保留** |
| 8 | `Lamp_<NN>_Pool` ×19 | DayNightLighting 按 `*_Pool` 收集写 `pool_strength` | 有意光斑面片 | **保留** |
| 9 | `ClassroomBoardArt` | 无锁 | 有意贴花面片 | **保留** |
| 10 | `DelusionFigure` / `DelusionDoor` | 运行时临时节点 + Area3D 凝视 + DelusionFade 生命周期 | 资产化难保生命周期 | **保留** |
| 11 | `PlayerAvatar/BlobShadow` | 程序化 alpha 贴片（64²） | 有意贴花面片 | **保留** |

无「可删除死载体」项：13 项均仍有真实消费者（贴图账 / 昼夜分组 / 取证 / 特效）。

## 2. 判据变更（先改锁，后迁几何）

### AUD-412（`SceneWiringAudit.cs`，旧 1569-1575）

- **旧判据**：`WGlowT_0/WGlowT_1/WGlowD_0/WGlowD_1` 四片 `Mesh is BoxMesh`。
- **新判据**：四片 `Mesh is ArrayMesh` 且 `MaterialOverride` 引用相等
  （teach 两片 == `GeometryKit.GetCached("WindowGlowLit")`，dorm 两片 == `...("WindowGlowDorm")`）
  且 `Mesh.GetAabb().Size` 与旧盒等价（1.74×1.44×0.012 / 1.42×1.26×0.012，容差 5mm）。
- **实测**：`--audit SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48`。
- **原因**：亮窗片由代码盒迁到 Blender 真模（ArrayMesh）。新判据比旧判据**更严**——额外核对
  共享发光材质身份与包络尺寸，改名、换材质、改尺寸任一发生都会红；不是放宽。
- 变更顺序：先改 AUD-412 并跑 `--audit` 确认仍绿（旧几何也满足新判据中的材质/包络部分，仅类型项待迁移），
  再迁几何，复跑 `--audit` 全绿。

### AUD-430（未改）

`Canteen_RoofTrim` 判据自 B1（宿舍屋面迁 GLB）起已是
`slab?.Mesh?.GetAabb().Size.Y ≤ 0.7f` + 压顶节点 translation 关系，**不读 `BoxMesh`**；
本批只把过期注释（「AUD-430 判 Canteen_RoofTrim 是 BoxMesh 薄板」）改为实况，断言未动。

### P1a / 其它

`P1aSelfTest.cs` 未改：其窗光断言只取节点（`RequireNode<MeshInstance3D>("../Campus/TeachingScaleRoot/WGlowT_0")`、
`GetNode<MeshInstance3D>("../Campus/WGlowD_0")`）与 `Visible` 分档（4232/4262），不读 Mesh 类型。

## 3. 资产

| 项 | 路径 / 值 |
|---|---|
| Blender 脚本（新增） | `art/tools/build_facade_residual_s72.py` |
| `.blend` 源文件（新增） | `art/src/teach/facade_residual_s72.blend` |
| GLB（新增） | `assets/art/models/teach/facade_residual_s72.glb`（18,304 B） |
| 碰撞表（新增） | `facade_residual_s72.colliders.json`（空盒） |
| 导入旁文件（新增） | `facade_residual_s72.glb.import` |

- GLB 顶层 3 mesh：`GlowPaneTeach`(44 tris)、`GlowPaneDorm`(44)、`Canteen_RoofTrim`(44)；
  材质名 `WindowGlowLit`/`WindowGlowDorm`/`RoofTrim`；images=0 / textures=0 / cameras=0 / lights=0 /
  colliders=0；每件单材质槽。
- `check_glb.py --max-tris 6000 --require-mesh ...`：ROOT/CAMERA/LIGHT/MESH/TRIS/MATERIAL/ORIENT PASS；
  **PIVOT FAIL 为预期**（多件套件按各自局部中心建，`ymin=-0.720`），报告不写作全绿。

### 3.1 几何清单（node-local，1 unit = 1 m；锚点 = 旧节点中心）

| Mesh | tris | 局部 AABB | 旧等价 |
|---|---:|---|---|
| `GlowPaneTeach` | 44 | 1.74×1.44×0.012 | WGlowT/DuskPane BoxMesh 1.74×1.44×0.012 |
| `GlowPaneDorm` | 44 | 1.42×1.26×0.012 | WGlowD BoxMesh 1.42×1.26×0.012 |
| `Canteen_RoofTrim` | 44 | 15.6×0.6×11.6 | Building() RoofTrim BoxMesh size+(1.6,0,1.6) ×0.6 |
| **合计** | **132** | — | 3 mesh |

## 4. C# 接入（`src/CampusSpike.cs`）

- 新增 `LoadResidualPane()` + `GlowPaneTeachMesh()`/`GlowPaneDormMesh()` 懒加载共享网格
  （kit 根 `FacadeResidualKit` 用完即 `ReleaseKitRoot`；缺失只 `GD.PushError`，不回退代码几何）。
- `BuildLightingProps`：`WGlowD_0/1` 改为 `new MeshInstance3D{ Name, Mesh=GlowPaneDormMesh(),
  MaterialOverride=dormLit, Position }`；**不设 `CastShadow`**（旧盒默认投影，逐行保持）。
- `BuildFacadeWindows`：`WGlowT_*`（14）与 `DuskPane_*`（5）改为 `Mesh=GlowPaneTeachMesh()`，
  保留 `Name/Position/MaterialOverride/CastShadow=Off/AttachWindowSpill` 逐行不动。
- `Building()`：屋面薄板改为 `InstantiateKitAsset(TeachAssetDir, parent, "facade_residual_s72",
  "FacadeResidualTrimKit")` + `AdoptKitMesh(..., "Canteen_RoofTrim", parent, trimMat, trimPos)`
  + `ReleaseKitRoot`；共享 `RoofTrim` 材质身份/位置/尺寸不变；`BuiltCount += 3` 口径不变。

## 5. 门禁实测（B6 收口态，日志 `b6/final-*`）

| 门禁 | 结果 |
|---|---|
| Rebuild `--no-incremental` | **0 错 / 30 条既有 addon 警告** |
| xUnit | **772/772**（失败 0） |
| gdUnit4Net | **4/4**（首次冷缓存 3 条超时失败，热缓存重跑通过，与 B4e/B5d 风险同因） |
| `check_no_code_geom.py` | **PASS files=1 hits=1 baseline=1** |
| `audit_code_geometry.py --check` | **PASS content_sites=8 baseline=8**（扫描 79；0 stale / 0 unclassified） |
| `check_local_paths.py` | **PASS files=2665** |
| headless `--quit-after 30000` | `SPIKE_BUILT 1818` / `SPIKE_PASS built=1818 walked=101.4m on_floor=True` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332` |
| `--audit` | `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0` |
| `--p22-perf` ×3 | **24.52 / 24.53 / 25.47 ms；dc=659/659/658；prim=869,673/869,673/868,270；vram=1756** |

- 性能：相对 B5 终态（24.39/24.58/22.75 ms，dc=673，prim=869,129，vram=1756）——
  frame_ms 在机器负载波动区间内；稳定量 `dc` **673 → 659**（-14）、`vram` 持平 1756、`prim` 基本持平，无回归。
- headless 仍存在既存 `Node not found: "Camera3D" (P1fStepWalker)` + NullReference 报错
  （B4e/B5 前既有，P1a 独立夹具无 Camera3D），`P1A_PASS 1332` 不受影响，非本批引入。

## 6. 运行期探针（临时 `devtools/B6Probe.cs`，收口已删）

`godot --headless --path . -- --b6-probe` → `B6_PROBE_DONE ok=True failures=0`（50 项全过）：

- `WGlow` 计数 25；四片硬锁件 `ArrayMesh` + 共享 `WindowGlowLit`/`WindowGlowDorm` 材质 + 精确包络；
- `WGlowT_0..13` 共享同一 mesh、各带 1 个 `Spill` 子灯；`WGlowD_0/1` 位置/包络精确；
- `DuskPane_0/3/6/9/12` 与对应 `WGlowT_i` 同网格/同材质（`DuskWindowGlow`）/同位置；计数 5；
- `Canteen_RoofTrim` `ArrayMesh`、包络 15.6×0.6×11.6、共享 `RoofTrim` 材质、位置 `(18,4.5,-45)`；
- kit 根 `FacadeResidualKit`/`FacadeResidualTrimKit` 均已释放；零额外 `StaticBody3D`。

## 7. 审计同步

- `art/tools/audit_code_geometry.py`：删除 5 条锚点（`WGlowD_0/1`、`WGlowT_`、`DuskPane_`、`Canteen_RoofTrim`），
  其后 3 条 CampusSpike 锚点（`SurfaceTool` 7111→7162、`WallPoster203` 8258→8309、`Lamp_Pool` 8667→8718）重锚；
  文件头补 B6 说明；`SouthGate_BeamMesh` 条目标记为「B6 冻结」。
- `--update-baseline` 重冻 `code_geometry_baseline_v2.json`：content_sites **13 → 8**、扫描 **84 → 79**
  （`audit_locked` 6→1，`intentional_effect` 7 不变）。
- `check_no_code_geom.py --update` 重冻 `code_geom_baseline.json`：hits **6 → 1**（`CampusSpike.cs` 1）。
- 复跑 `--check`：0 stale / 0 unclassified、PASS。

## 8. 截图（`reports/archive/blender-migration/b6/`）

临时 `B6Shot`（已删）同机位/同时段拍 before（隐藏新 GLB、按旧盒包络+共享材质临时重建）/ after（真模）：

| 视图 | 机位 / 时刻 | 文件 |
|---|---|---|
| 主楼南立面夜 | `(-14,1.7,-26)` → `(-14,7,-54)` / 21:30 | `{before,after}-night-mainblock.png` |
| 宿舍南立面夜 | `(17,2,-68)` → `(17,6.4,-79)` / 21:30 | `{before,after}-night-dorm.png` |
| 黄昏换批 | `(-2,1.70,9)` → `(-14,5.5,-54)` / 18:00 | `{before,after}-dusk-handoff.png` |
| 食堂屋面日 | `(18,10,-30)` → `(18,4.2,-45)` / 09:00 | `{before,after}-canteen-roof.png` |

- `view/*-before-after.jpg` 左右并排、`view/contact-sheet.jpg` 2×2 总览。
- 观察：亮窗夜间为 Unshaded 发光面，包络/位置/亮度档与旧盒一致；屋面薄板可见边缘有一圈细小倒角。
  新旧差异集中在面片边缘 2mm / 屋脊 12mm 倒角，无位置、颜色、亮度漂移。

## 9. 最终保留清单（冻结依据与后续约束）

| 项 | 保留理由 | 后续约束 |
|---|---|---|
| `SouthGate_BeamMesh` | 全树唯一 `GateConcrete`(CC0 Concrete030) 使用者，承载 AUD-402/552 使用账；不可见件资产化零视觉收益 | 任何人不得删除/改材质而不先给 6 张 CC0 贴图账的替代使用路径；如要资产化须单独立项并同步 AUD-402/552 |
| `ExtFog_Ground_Playground/DrawPass1` | P1a 4162/4175 强转 `PlaneMesh` + `Orientation==Y`；GPUParticles DrawPass 语义 | 若要迁移须先把 P1a 改为 ArrayMesh + AABB 判据，并验证粒子朝向/软边 sprite |
| `WallPoster203` / `ClassroomBoardArt` | 有意贴花面片（QuadMesh + 共享 PngAsset），无锁 | 若迁移须保节点名/父级/位置/UV 与双面 PngAsset 材质身份 |
| `Lamp_<NN>_Pool` ×19 | DayNightLighting 按 `*_Pool` 收集并写 `pool_strength`；加色 shader 面片 | 迁移须保 `_Pool` 命名后缀与共享 shader 材质、白天隐藏口径 |
| `DelusionFigure` / `DelusionDoor` | 运行时随机生成、Area3D 凝视判定、DelusionFade 自动销毁；资产生命周期难复刻 | 明确排除资产化，除非单独立项重做临时节点生命周期 |
| `PlayerAvatar/BlobShadow` | 64² 程序化 alpha 软阴影贴片，主路径保留调用 | 属主角资产批次，不在 B6 范围 |

## 10. 遗留风险 / 注意

1. 亮窗真模为 2mm 倒角面板，非纯平面；包络精确一致，夜间发光由共享 Unshaded 材质决定，观感不变。
2. `LoadResidualPane()` 资产缺失时每次重试并持续告警（与「不回退代码几何」口径一致）。
3. `gdUnit4Net` 冷缓存首跑可能超时失败（非域判据失败），热缓存复跑 4/4。
4. 工作区保留 B0–B6 未提交改动；**未 commit / 未 push**。
5. 临时 `devtools/B6Probe.cs` / `B6Shot.cs` 已删除，`git diff -- devtools/DevToolsEntry.cs` 为空，无残留 Godot 进程。

## 11. 涉及文件

- 新增：`art/tools/build_facade_residual_s72.py`、`art/src/teach/facade_residual_s72.blend`、
  `assets/art/models/teach/facade_residual_s72.{glb,glb.import,colliders.json}`、
  `reports/archive/blender-migration/B6-legacy-audit-lock.md`、`reports/archive/blender-migration/b6/**`。
- 修改：`src/CampusSpike.cs`、`devtools/Audit/SceneWiringAudit.cs`、
  `art/tools/audit_code_geometry.py`、`art/tools/code_geometry_baseline_v2.json`、
  `art/tools/code_geom_baseline.json`、`README.md`。

## 12. 可重现命令（Blender 5.3 / Godot 4.7.2 mono，仓库根执行）

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P art\tools\build_facade_residual_s72.py -- --out art\src\teach\facade_residual_s72.blend
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b art\src\teach\facade_residual_s72.blend -P art\tools\export_kit.py -- --out assets\art\models\teach --only facade_residual_s72 --no-tex
godot --headless --path . --import
python art\tools\check_glb.py assets\art\models\teach\facade_residual_s72.glb --max-tris 6000 --require-mesh GlowPaneTeach --require-mesh GlowPaneDorm --require-mesh Canteen_RoofTrim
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
