# B2 · 教学楼二/三整栋真模 + 剩余立面收口（食堂窗 / 两翼玻璃 / 雨水管 / 消防栓）报告

> 范围：B2a 教学楼二/三（`TeachingBuilding2`、`TeachingBuilding3`）整栋真模化；B2b 剩余立面收口（食堂 7 樘窗、两翼 69 片玻璃、6 根雨水管、2 个消防栓）。
> 不涉及：B1 宿舍（2F 贴墙窗/过渡壳留给 B5）、B4 场地、B5 `Canteen_RoofTrim` / 女儿墙 / 其他低模补件、主教学楼 84 樘已资产化窗、宿舍窗。
> 仓库：`C:\Users\<user>\repo\DormitoryNotes`（HEAD `634a3d8` 之上保留 B0/B1 未提交改动；未 commit / 未 push）。

## 1. 门禁实测（B2 开工基线 → B2 收口）

| 门禁 | B2 开工基线（B1 后） | B2 收口实测 | 日志 |
|---|---|---|---|
| `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` | 0 错 / 30 警 | **0 错 / 30 警**（全在 `addons/dialogue_manager`） | `b2/baseline-rebuild.log` → `b2/final-rebuild.log` |
| `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | 772/772 | **772/772（失败 0）** | `b2/baseline-xunit.log` → `b2/final-xunit.log` |
| gdUnit4Net（`GODOT_BIN`）`dotnet test tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj --nologo` | 4/4 | **4/4** | `b2/baseline-gdunit4.log` → `b2/final-gdunit4.log` |
| `python art\tools\check_no_code_geom.py` | PASS hits=39 baseline=39（CampusSpike 38 + PlayerAvatar 1） | **PASS hits=34 baseline=34**（CampusSpike 38→33，PlayerAvatar 1） | `b2/baseline-check_no_code_geom.log` → `b2/final-check_no_code_geom.log` |
| `python art\tools\audit_code_geometry.py --check` | PASS content_sites=96 baseline=96（0 stale / 0 unclassified） | **PASS content_sites=84 baseline=84**（0 stale / 0 unclassified；扫描命中 168→156、非碰撞 102→90） | `b2/baseline-audit_code_geometry.log` → `b2/final-audit_code_geometry.log` |
| `python tools\check_local_paths.py` | PASS files=2665 | **PASS files=2665** | `b2/baseline-check_local_paths.log` → `b2/final-check_local_paths.log` |
| `--audit`（headless） | `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0` | **`SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0`** | `b2/baseline-audit.log` → `b2/final-audit.log` |
| headless（`--headless --quit-after 30000`） | SPIKE_PASS built=1818 / DORM2F_WALK 4/4 / P1A_PASS checks=1332 | **SPIKE_PASS built=1818 / DORM2F_WALK 4/4（fell=False max_y=3.85）/ P1A_PASS checks=1332** | `b2/baseline-headless.log` → `b2/final-headless.log` |

- 阶段中间记录：B2a 完成后 `b2/b2a-audit.log` 已全绿（221/failures=0，built=1818、DORM2F_WALK 4/4、P1A=1332）；B2b 首轮 `b2/b2b-audit.log` 出现 1 条 `AUD-707` 失败（断言只读到南墙主批 3 个实例、漏计山墙 `_Gable` 批 4 个），改成「主批 + `_Gable` 批合计」后 `b2/b2b-audit.log` 复跑 221/failures=0。
- 收口前已删除临时取证工具 `devtools/B2Shot.cs` 并 `git checkout -- devtools/DevToolsEntry.cs`，随后重新 Rebuild 并复跑上表所有门禁（即表中 `final-*` 结果）。
- 无任何审计断言被放宽或绕过：AUD-411/412/421/422/423/424/425~427/430/431/706/707/708/712 全部通过；`DORM2F_WALK` 4/4 不回归。

## 2. 新增 / 修改资产与生成脚本

全部 `art/tools/export_kit.py --no-tex`（运行期共享图集/共享材质，不内嵌贴图；未覆盖 S51–S53 teach 资产与 S56 宿舍资产）。

| 资产（GLB） | 源 .blend / 生成脚本 | mesh 与 tri 数（GLB 复核） | 说明 |
|---|---|---|---|
| `assets/art/models/teach/teach_tb23_real_s58.glb`（1,980,420 B） | `art/src/teach/teach_tb23_real_s58.blend` / `art/tools/build_teach_tb23_s58.py` | 8 mesh，**30,330 tris**：`TeachingBuilding2` **12,642**、`TeachingBuilding3` **13,920**、`Pillar_2/3_-1..1` **628×6 = 3,768** | **真模（非盒壳）**：每栋 0.3m 实厚外墙 + 正面 1.2×2.4 门洞（x=各自 basePos.X） + 门厅隔墙/前室开口（hallDepth 3.2、隔墙占位与 `BuildingWithDoor` 碰撞一致） + 门厅地坪薄板；南/山墙 4 层真窗洞 + 窗套/窗台/过梁；勒脚、3 道层间腰线、转角壁柱、3m 分格缝、叠级檐口、屋面板、女儿墙+压顶；单材质单 primitive（teach 图集 wall/concrete/plinth 分区，世界尺度 UV）。TB2 南窗 2 列×4 层 + 山墙 16；TB3 南窗 4 列×4 层 + 山墙 16；共 **56 樘**真窗洞（窗心 y=1.7/4.7/7.7/10.7，避开正门、门廊与楼名牌匾；与既有 `teach_porch_trim.glb` 柱础/柱帽/雨棚/牌匾衔接，不重复柱础柱帽）。节点名 `Pillar_2_-1..1`/`Pillar_3_-1..1` 沿用旧名。 |
| `assets/art/models/cant/cant_window_real_s59.glb`（67,524 B） | `art/src/teach/b2_facade_s59.blend` / `art/tools/build_b2_facade_s59.py` | 5 mesh，**2,584 tris**：`CantWin_Frame_W16` 1,008、`CantWin_Frame_W18` 1,008、`CantWin_Glass_W16` 12、`CantWin_Glass_W18` 12、`CantWin_Sill` 544 | 食堂真模窗模块：带进深窗套、中梃、窗台/窗楣，适配既存 cant_shell 墙洞（南墙 3 樘洞宽 1.6、山墙 4 樘洞宽 1.8；局部原点=窗心、+Z 朝外）；玻璃 12 tris/型，走共享 WindowGlass 材质（材质由 C# Override，GLB 不带贴图）。 |
| `assets/art/models/teach/teach_wing_glass_s59.glb`（85,872 B） | 同上 | 1 mesh，**828 tris**（69 片 × 12 tri，世界坐标，单节点 1 dc） | 两翼 56 + 山墙侧 12 + 连桥 1 = 69 片薄玻璃合并 mesh；逐片逐面 0..1 UV，顶=y_top→v=0、底→v=1（导出时已按 Godot 口径翻转 v），与旧 BoxMesh 面 UV 同向 → WindowGlass 竖向天光渐变/透明度/夜景观感一致，无 z-fighting。 |
| `assets/art/models/site/facade_drainpipes_s59.glb`（152,440 B） | 同上 | 6 mesh，**6,432 tris**：`DrainPipe_{Teach,Canteen,Dorm}_{L,R}` 各 **1,072** | 竖管（16 边）+ 底部 90° 弯头出户（-Z）+ 雨水斗 + 3 道卡箍支臂；局部原点=原圆柱中心，y∈[-H/2,+H/2]，H：Teach 16.2 / Canteen 4.2 / Dorm 12.0。 |
| `assets/art/models/site/hydrant_real_s59.glb`（75,492 B） | 同上 | 2 mesh，**2,296 tris**：`Hydrant_Body` 1,028、`Hydrant_Cap` 1,268 | 底座法兰+螺栓+栓体+双侧/前出水口（Body）；阀帽+五角螺母+闷盖+链条环（Cap）；底 y=0、顶 y=0.79。 |

B2 新增/改造网格合计 **42,470 tris**（TB2/3 外壳 26,562 + 柱身 3,768 + 食堂窗 2,584 + 两翼玻璃 828 + 雨水管 6,432 + 消防栓 2,296）。
每个 GLB 均带 `*.colliders.json`（`boxes=[]` 零碰撞）与导入生成的 `.glb.import`；新 GLB 经 `--headless --path . --import` 导入（`b2/b2b-import.log` EXIT=0）。

## 3. C# 改动点（当前行号为 B2 收口后）

- **`src/World/DormAssetKit.cs`**（B1 后扩展，L101–200 附近）：新增通用 `InstantiateKitAsset(dir, parent, asset, kitName)`（L122）、`FindKitMesh(kit, meshName)`（L137）、`AdoptKitMesh(kit, meshName, targetParent, mat, position)`（L158）、`ReleaseKitRoot(kit)`（L190）；B1 的 `AdoptDormKitMesh`/`ReleaseDormKit` 改为转调（L153/L188），Dorm 行为不变。
- **`src/CampusSpike.cs`**：
  - `BuildFacadeDetails`（L3047）：实例化 `facade_drainpipes_s59` 一次为 `FacadeDrainPipeKit`（L3062），作为 `drainPipeKit` 传给 Teach/Canteen/Dorm 三次 `BuildFacadeTrim`（L3063–3071），随后 `ReleaseKitRoot`（L3072）。
  - `BuildFacadeTrim`（L3136）：删除 `const float PipeD` 与 `GeometryKit.Cylinder("DrainPipe_<tag>_L/R")` 循环；改为 `AdoptKitMesh(drainPipeKit, "DrainPipe_"+tag+"_L/R", parent, pipeMat, new Vector3(cx±pipeX, pipeY, pipeZ))`（L3243/3245），节点名/原中心位置/高度/共享 `DrainPipe` 材质不变，`BuiltCount += 2` 不变；Parapet/`Canteen_RoofTrim` 未动。
  - `BuildTeachingExpansion`（L5663）：实例化 `teach_tb23_real_s58` 一次为 `TeachTB23Kit`（L5668）；`FindKitMesh` 取 `TeachingBuilding2`/`TeachingBuilding3` 真模壳传入 `BuildTeachingShell(..., shellMesh, kit)`；删 6 根 `Pillar_<index>_<p>` 的 `GeometryKit.Cylinder` 循环，改 `AdoptKitMesh(kit, "Pillar_"+index+"_"+p, campus, wallMat, (px,2.1,porchZ))`（L5742）；调用 `BuildTeachingExpansionWindows(campus)`（L5678）。既有 `teach_porch_trim.glb` 16 mesh + 逐件材质覆盖未动。
  - `BuildTeachingShell`（L5718）：两栋楼 `BuildingWithDoor` 传 `visualShellMesh`（材质仍 `TeachAtlas()` 共享缓存变体）；`if (shellMesh != null) BuiltCount++` 补原代码 RoofTrim 1 件，保 `built=1818`；`TeachingSign_2/3` Label3D、走廊语义体积 ×6、6 名室内门卫、碰撞三角面不动。
  - `BuildTeachingExpansionWindows`（L5794，新函数）：5 个 MultiMesh 批 `Vis_TBWinFrameBatch`(56) / `Vis_TBWinGlassBatch`(50) / `Vis_TBWinOpenGlassBatch`(6) / `Vis_TBWinBackdropBatch`(56) / `Vis_TBWinSurroundBatch`(56)，复用 `teach_window_module` / `_open` / `teach_window_surround` / `teach_window_backdrop` 与 `BuildTeachWindowBatch`（L6438）及锚点常量；内倒 6 樘 = `seq%9==4`；共享材质 helper `TeachWindowBackdropMaterial()`（L6347）/`TeachWindowGlassMaterial()`（L6358）。
  - `BuildFacadeWindows`（L6084）：删 `glassParts/frameParts/sillParts/AddPart/Window/AddWindowBatch`；食堂 7 樘改 `LoadCantSubMesh("cant_window_real_s59", …)`（L6222–6226）+ `BuildTeachWindowBatch` 建 5 批：`Vis_WinFrameBatch`(南墙 3, W16)、`Vis_WinFrameBatch_Gable`(山墙 4, W18)、`Vis_WinGlassBatch`(3)、`Vis_WinGlassBatch_Gable`(4)、`Vis_WinSillBatch`(7，共用窗台)；安装面由旧代码 ±0.01 偏移改为 cant_shell 墙外皮精确位（南 z=-40、东山墙 x=25、西山墙 x=11），窗心 y=2.7；宿舍 20 樘 DormWindow 路径未动；主教学楼 84 樘与 WGlow/DuskPane 未动。
  - `LoadSiteSubMesh`（L6401）改为转调新 `LoadKitSubMesh(dir, asset, nameToken)`（L6408），新增 `LoadCantSubMesh` 包装。
  - `BuildFacadeEquipment`（L6466）`FireHydrant`：改用 `InstantiateSiteAsset(SiteAssetDir, "hydrant_real_s59", root, "HydrantKit", Vector3.Zero)`（L6523）+ `OverrideSiteAssetMaterial("Hydrant_Body"→HydrantBody 红, "Hydrant_Cap"→HydrantCap 灰)`；根名 `Vis_Hydrant_00/01` 数量=2、位置不变、零碰撞。
  - `BuildTeachingFacadeProps`（L6590）：删 69 个 `GeometryKit.Box`（`Vis_WingGlassPane`×56 / `Vis_WingSideGlass`×12 / `Vis_TeachLinkGlass`×1），改单节点 `Vis_WingGlassPanes`（L6667，`Mesh=teach_wing_glass_s59` ArrayMesh，`MaterialOverride=wingGlass` 共享 WindowGlass，1 dc）；`WGlowT_W0..8` 9 片发光片、`WGlowT_*`、`WGlowD_0/1`、`DuskPane_*` 保持代码盒不动。
  - `BuildingWithDoor`（L6891）：删除非资产 `SurfaceTool` 可见壳分支与代码 `*_RoofTrim` 分支；`if (visualShellMesh != null)` 直接挂真模壳（L6991–6999）；`else` 仅保留 `!visualFromAsset` 的 `GD.PushError` 告警 + 零三角 `SurfaceTool` 占位（L7004，主楼/兜底按名查询）；`BuiltCount += 2` 固定（L7027，屋面由调用方另计 1 件）。碰撞 `ConcavePolygonShape3D` 三角面（`tris`）生成逻辑逐行未动。

## 4. 移除的可见代码几何（函数 + 节点名 + 旧行 → 新行）

| 函数 | 旧节点名（构造点） | 旧行（B2 前） | 处置 / 新行 |
|---|---|---|---|
| `BuildTeachingShell` | `Pillar_2/3_-1..1`（`GeometryKit.Cylinder` ×6） | `CampusSpike.cs:5710` | 删除循环；GLB 柱身经 `AdoptKitMesh` 挂回（L5742），节点名/位置保留 |
| `BuildFacadeTrim` | `DrainPipe_<tag>_L` / `DrainPipe_<tag>_R`（`Cylinder` ×6） | `:3235` / `:3237` | 删除；GLB `DrainPipe_*` 按名摘到 parent（L3243/L3245） |
| `BuildFacadeWindows` | `Vis_WinGlassBatch` 7 / `Vis_WinFrameBatch` 42 / `Vis_WinSillBatch` 7（`AddWindowBatch` 的 1³ `BoxMesh` 模板，56 实例） | `:6349`（模板）+ 食堂 `Window()` 循环 7 樘 | 删除 `AddWindowBatch`/`Window`；真模窗模块 MultiMesh 5 批（L6222 起） |
| `BuildFacadeEquipment` | `Vis_Hydrant_00/01/Body`、`/Cap`（`CylinderMesh` ×4） | `:6430` / `:6432` | 删除；`hydrant_real_s59` 2 mesh ×2 经 OverrideSiteAssetMaterial（L6523 起） |
| `BuildTeachingFacadeProps` | `Vis_WingGlassPane`（左翼/右翼各 28）、`Vis_WingSideGlass`（12）、`Vis_TeachLinkGlass`（1） | `:6570` / `:6573` / `:6576` / `:6579` | 删除 69 个 `GeometryKit.Box`；单节点 `Vis_WingGlassPanes`（L6667） |
| `BuildingWithDoor` | `TeachingBuilding2/3`（非资产分支 `SurfaceTool` 可见三角面外壳） | `:6915` | 删除分支（B2a 后无调用者）；TB2/3 改 `visualShellMesh` |
| `BuildingWithDoor` | `TeachingBuilding2/3_RoofTrim`（代码 `Box` 屋面板） | `:6946` | 删除分支；并入 `teach_tb23_real_s58` 外壳 mesh（调用方补计 1 件） |
| `BuildingWithDoor` | `TeachingBuilding` 零三角占位（`SurfaceTool`） | `:6904` | 保留为 `excluded_infra` 兜底占位，现 `:7004` |

**保留未动（锁定项）**：`WGlowT_0..13`（现 `:6195`，audit_locked）、`DuskLitWindows/DuskPane_*`（现 `:6292`，audit_locked）、`WGlowD_0/1`、`WGlowT_W0..8`（现 `:6692`，两翼亮窗仍代码 `BoxMesh`，`WGlow=25` 计数与命名/父级不变）、`Canteen_RoofTrim`（现 `:6868`，audit_locked，AUD-430）、女儿墙 Parapet 系列、B1 宿舍壳/窗。
**未动红线**：`ConcavePolygonShape3D` 碰撞三角面、`StaticBox` 碰撞、走廊语义体积 ×6、6 名室内门卫、`TeachingSign_2/3` Label3D、BuiltCount 口径（1818）、`teach_porch_trim.glb` 实例与材质覆盖、`Canteen_RoofTrim`、`Canteen` 立面其他 B5 低模件、围墙 `Pillar_*_Field` 命名空间。

## 5. 同步修改的审计断言 / 基线

| 文件:行 | 旧判据 / 数值 | 新判据 / 数值 | 实测 |
|---|---|---|---|
| `devtools/Audit/SceneWiringAudit.cs:1637-1676`（AUD-707） | 食堂旧三批：玻璃 7 / 框 **42** / 台 7；仅主楼 84 + 宿舍 20 | 食堂真模窗：`Vis_WinGlassBatch`(3)+`_Gable`(4)=**7**、`Vis_WinFrameBatch`(3)+`_Gable`(4)=**7**、`Vis_WinSillBatch`(7)=**7**；另校验 TB2/3 真模窗 56/50/6/56/56（框/关玻璃/内倒/背板/套） | 框 7 / 玻璃 7 / 台 7；TB 56/50/6/56/56 ✓ |
| `devtools/Audit/SceneWiringAudit.cs:1677-1679`（AUD-708） | `Vis_Win`、`Vis_TeachWin` 前缀下零碰撞 | 前缀增补 `Vis_TBWin`（TB2/3 新窗批零碰撞） | 通过 |
| `devtools/Audit/SceneWiringAudit.cs:1658-1666` | —（B2a 新增 TB 窗批检查） | 读取 `Vis_TBWinFrameBatch/GlassBatch/OpenGlassBatch/BackdropBatch/SurroundBatch` 实例数 | 56/50/6/56/56 ✓ |
| `art/tools/audit_code_geometry.py` SITES | 56 条 CS 锚点（B1 后行号），content_sites 96 | **删 12 条**已迁移构造点（DrainPipe L/R、Pillar_*、AddWindowBatch 模板、Hydrant Body/Cap、两翼玻璃 4 条、BuildingWithDoor SurfaceTool/RoofTrim 2 条）；**44 条**按 B2 后行号重锚（分类/批号/锁未变）；`TeachingBuilding` 零三角占位保留 `excluded_infra`（`:7004`）；`WGlowT_W0..8` 保留并更新注释；表头加 B2 变更说明 | `--check` 0 stale / 0 unclassified，content_sites **96→84** |
| `art/tools/code_geometry_baseline_v2.json` | content_sites=96（CampusSpike visible_model 61…） | `--update-baseline` 重写：content_sites=84、CampusSpike visible_model 61→49 | `--check` PASS content_sites=84 baseline=84 |
| `art/tools/code_geom_baseline.json`（旧护栏） | hits=39（CampusSpike 38 + PlayerAvatar 1） | `--update` 重写：hits=34（CampusSpike 38→33 = 删翼玻璃 4 + BuildingWithDoor 旧 `GeometryKit.Box` 1；PlayerAvatar 1） | `CHECK_NO_CODE_GEOM_PASS hits=34 baseline=34` |
| `devtools/P22GateShot.cs:1771-1773` | 按 `Contains("Vis_WinGlassBatch"/"Vis_WinFrameBatch"/"Vis_WinSillBatch")` 关件 | **无需修改**：`Contains` 同时命中主批与 `_Gable` 批；`DayNightLighting` 精确找 `Vis_WinGlassBatch` 仍取到两批共享的 WindowGlass 材质实例 | 代码审查确认；编译/审计通过 |
| `devtools/P1aSelfTest.cs` | B1 后 1332 checks | 本批未改任何断言 | `P1A_PASS checks=1332` |

## 6. 截图对比（before / after / view 归档）

> 归档根：`reports/archive/blender-migration/b2/`（整目录为本地取证归档，未 commit）。`before/`（B2 前旧几何，`--b2-shot` 31 张 + 备份）、`after_b2a/`（B2a 后窗/壳，32 张）、`after/`（B2 最终 40 张）、`after-gui/`（仓库既有 GUI 门控新图 46 张：`final/s18-*.png` 11 + `s10-*`/`s11-*`/`s13-*`/`s26-*` 15 + `p22-b2-*` 20）、`view/`（1000–1100px JPEG 预览：`before-*.jpg`、`a1-*.jpg`、`after-*.jpg`、`gui-*.jpg`）。
> 临时取证入口 `devtools/B2Shot.cs` + `DevToolsEntry.cs` 注册已在收口前删除/还原（未提交工具改动）。
> 会覆盖已入库图片的既有 GUI 门控：`--p1final-shot`（`reports/archive/blender-migration/final/s18-*.png` 11 张）先备份到 `b2/before/gui-tracked/final/`，`--p1s26-shot`（`reports/s26-*.png` 3 张）新图归档 `b2/after-gui/`（原件由 git 跟踪）；全部拍完后 `git checkout --` 还原 14 张，`git status --short -- 'reports/**/*.png' 'reports/*.png'` 为空（入库图片零改动）。`--p1site-shot`/`--p1t-teach`/`--p1t-teach-s11`/`--p22-shot --p22-tag=b2*` 输出本不在 git 跟踪内（`reports/s10-*`、`s11-*`、`s13-*`、`p22-b2-*`），新图同样归档 `b2/after-gui/`。

| 区域 | 视角 | before | after（预览） | 结论 |
|---|---|---|---|---|
| 教学楼二/三 | TB2 东北俯视 / 西山墙 / 东山墙 | `b2/before/tb2-ne-above.png`、`tb2-west-gable.png`、`tb2-east-gable.png` | `b2/after/tb2-ne-above.png` 等（`view/after-tb2-*.jpg`） | 真窗洞（框/玻璃内嵌进墙 0.3m 洞）+ 窗套/窗台/过梁、3 道腰线、勒脚、转角壁柱、女儿墙压顶；无悬空/漏光/穿模 |
| 教学楼二/三 | 门廊近景（TB2 南立面 2.5m 窄巷） | `b2/before/tb2-south-alley.png` | `b2/after/tb2-south-alley.png` | 6 根 GLB 柱身与既有 `teach_porch_trim` 柱础/柱帽/雨棚/牌匾精确衔接，无重复柱础、无接缝悬空（TB2 南立面夹在主楼与 TB2 间窄巷，正拍受限） |
| 教学楼二/三 | TB3 西北俯视 / 西南露墙条 / 西山墙 | `b2/before/tb3-nw-above.png`、`tb3-south-west-strip.png`、`tb3-west-gable.png` | `b2/after/…同名` | TB3 4 列南窗（避开左翼重叠区与牌匾）+ 山墙两列窗、檐口/女儿墙正常；TB3 西南露墙段（与左翼大盒重叠段）外观无破面 |
| 教学楼二/三 | 室内看门厅隔墙/前室开口（第一人称 `*-fp` 补拍） | `b2/before/tb2-hall-partition.png`、`tb2-hall-front.png`（第三人称，旧代码外壳无门厅内衬） | `b2/after/tb2-hall-partition-fp.png`、`tb2-hall-front-fp.png`、`tb2-hall-angle-fp.png` | 从门厅内看隔墙背面为完整双面墙体（无消失/漏光）；从门厅内朝南看 1.2×2.4 门洞可见 0.3m 墙厚与门套侧壁，门外柱础/柱身/街景正常 |
| 食堂 | 南立面日景（第三人称 + 第一人称） | `b2/before/canteen-south.png`（旧 56 代码盒窗：薄框贴片） | `b2/after/canteen-south.png`、`canteen-south-fp.png`（`view/after-canteen-south-fp.jpg`） | 3 樘南窗换真模深窗套+中梃+窗台/窗楣，与 cant_shell 墙洞贴合；“食堂”匾/雨棚/立面灰调不变，无 z-fighting |
| 食堂 | 东山墙 / 西山墙 | `b2/before/canteen-east-gable.png`、`canteen-west-gable.png` | `b2/after/…同名` | 共 4 樘山墙窗（z=-46/-42）与洞位对齐（x=25 / 11 墙外皮），早餐窗口/打饭窗/空调位不受影响 |
| 食堂 | 12:00 正午直射 / 17:50 黄昏 / 21:00 夜景 | `b2/before/canteen-south-noon.png`、`-dusk.png`、`-night.png` | `b2/after/…同名` | 正午窗台/窗楣投影正常；黄昏/夜景窗玻璃明暗与旧一致（共享 WindowGlass 材质，食堂无 WGlow 落在 7 樘内） |
| 两翼 | 左翼/右翼正立面、山墙侧玻璃、连桥 | `b2/before/wing-left-front.png`、`wing-right-front.png`、`wing-side-glass.png` | `b2/after/…同名`（`view/after-wing-left-front.jpg` vs `view/before-wing-left-front.jpg`） | 69 片 GLB 玻璃在日景/黄昏/夜景下竖向天光渐变（上亮下暗）、透明度与旧 BoxMesh 逐像素观感一致；无 z-fighting；连桥玻璃（`p22-b2-link`）正常 |
| 两翼 | 黄昏 `17:50` / 夜景 `21:00`（`WGlowT_W*` 仍代码盒） | `b2/before/wing-left-dusk.png`、`wing-left-night.png`、`wing-right-night.png` | `b2/after/…同名`；`after-gui/p22-b2-dusk-1759.png`、`-dusk-1800.png`、`s26-wings-night-2100.png` | 两翼 9 片 `WGlowT_W*` 亮窗位置/数量/父级不变，与玻璃无共面闪烁；`18:00` 换批重合正常 |
| 雨水管 | Teach 左（后侧西角）、Canteen 左/右（北侧背立面）、Dorm 左/右 | `b2/before/pipe-teach-l.png`、`pipe-canteen-*.png`（旧机位偏，未正对背侧管）、`pipe-dorm-l.png` | `b2/after/pipe-teach-l-fp.png`、`pipe-canteen-l-fp.png`、`pipe-canteen-r-fp.png`、`pipe-dorm-l-fp.png`、`pipe-dorm-r-fp.png` | 6 根真模雨水管（竖管+底弯头+雨水斗+3 道卡箍）贴合三栋楼背侧两角，原位置/高度/深色 DrainPipe 材质不变；无悬空；相机机位按实际背侧坐标 (bx±pipeX, H/2, z0-0.06) 校正 |
| 消防栓 | `Vis_Hydrant_00`（校门前）/`01`（TB2 北侧）近景 | `b2/before/hydrant-00.png`、`hydrant-01.png`（旧两段圆柱） | `b2/after/hydrant-00-fp.png`、`hydrant-01-fp.png`（`view/after-hydrant-00-fp.jpg`） | 真模红栓体+双/前出水口+灰阀帽/螺母/链条，底座落地（y=0），根名/位置不变、零碰撞 |
| 既有 GUI 门控回归 | `--p1final-shot`：`s18-teach-0900`、`s18-canteen-0900`、`s18-aerial-1500`、`s18-class-*`、`s18-dorm-0900`、`s18-gate/library` 等 11 张 | 已入库原图（备份 `b2/before/gui-tracked/final/`） | `b2/after-gui/final/`、`view/gui-s18-teach-0900.jpg`、`gui-s18-canteen-0900.jpg` | 两翼玻璃渐变/食堂真模窗/远景天际线正常，无遮挡/翻面 |
| 既有 GUI 门控回归 | `--p1t-teach`（s10 3 张）、`--p1t-teach-s11`（s11 4 张）、`--p1site-shot`（s13 6 张）、`--p1s26-shot`（s26 3 张） | 对照旧图（s26 在 git 跟踪，已备份/还原） | `b2/after-gui/s10-*`、`s11-*`、`s13-*`、`s26-*`；`view/gui-s10-*.jpg`、`gui-s11-*.jpg`、`gui-s13-*.jpg`、`gui-s26-*.jpg` | 教学楼南立面/门厅/走廊、窗近景、食堂正面/打饭窗口、两翼正面/连桥/夜景全部正常；门厅/走廊内墙/楼板无缺失 |
| 既有 GUI 门控回归 | `--p22-shot --p22-tag=b2`（10 张）+ `--p22-facade` + `--p22-link` + `--p22-duskpair` + `--p22-windowramp`（5 时刻） | —（新 tag） | `b2/after-gui/p22-b2-*.png`（20 张）；`view/gui-p22-b2-*.jpg` | P22 越肩/黄昏/夜、主楼立面、连桥、17:59/18:00 换批、亮窗渐亮全部正常；WGlow 计数/时段切换无回归 |

**检查结论**：未发现悬空、穿模、漏光、z-fighting、UV 拉伸、材质丢失。所有新 GLB 材质均经代码 `MaterialOverride` 指向共享缓存（`TeachAtlas`/`HouseAtlas`/`DrainPipe`/`WindowGlass`/`Vis_HydrantBody|Cap`/`TeachWindow*Material`，AUD-541/706 通过）。两翼玻璃 GLB 的 WindowGlass 竖向渐变已由 before/after 同机位截图（`view/before-wing-left-front.jpg` vs `view/after-wing-left-front.jpg`）与黄昏/夜景证实与旧 BoxMesh 一致，因此不需要保留 BoxMesh 也不需要审计例外白名单。

## 7. 性能（`--p22-perf`，同机对比）

| 项 | B1 收口参考（同机同法） | B2 收口 #1（`b2/perf-after.log`） | B2 收口 #2（`b2/perf-after2.log`） | 变化（对 B1） |
|---|---|---|---|---|
| `P22_PERF frame_ms` | 25.29 ms | 28.97 ms | 28.33 ms | +3.0~3.7 ms（同机噪声范围内；B1 自身 before/after 波动 28.34→25.29） |
| `lows` | avg 25.29 / p1 33.56 / worst 33.56 ms | avg 28.97 / p1 33.48 / worst 33.48 ms | avg 28.33 / p1 34.95 / worst 34.95 ms | p1 33.56→33.48~34.95 ms（尾部帧基本持平） |
| `dc` | 676 | **689** | **689** | **+13（+1.9%）** |
| `prim` | 1,286,314 | **1,328,522** | **1,328,522** | **+42,208（+3.28%）** |
| `vram_mb` | 1750 | **1752** | **1752** | +2 MB（无新增贴图，仅网格缓冲；`--no-tex` + 共享材质） |
| 去漂移 A/B | slope +0.518 ms/段，delta +0.92 ms | slope −0.077 ms/段，delta +1.16 ms | — | 探针 8 段交替（预热 60 帧后）正常 |

**dc +13 拆解**（与代码逐项对应）：
- TB2/3 外壳：旧「Wall SurfaceTool + 代码 RoofTrim」2 dc/栋 → 新单 mesh 壳 1 dc/栋：**−2**；新增 5 个 TB 窗 MultiMesh 批（框/关玻璃/内倒玻璃/背板/窗套）：**+5**。
- 食堂窗：旧 3 个 MultiMesh 批 → 新 5 批（南墙 3 樘主批 + 山墙 4 樘 `_Gable` 批，因既存洞宽 1.6/1.8 双版框+玻璃）：**+2**。
- 两翼玻璃：旧 69 个 `PrimitiveMesh` BoxMesh 由 `VisualMeshBatcher` 合批为 1 dc → 新单节点 `Vis_WingGlassPanes` ArrayMesh 1 dc：**±0**。
- 雨水管：旧 6 个 `CylinderMesh` 走合批（同材质）约 1 dc → 新 6 个 GLB ArrayMesh 各 1 dc：**约 +5**。
- 消防栓：旧 4 个 `CylinderMesh` 两材质合批约 2 dc → 新 4 个 GLB ArrayMesh：**约 +2**。
- 合计约 −2+5+2+0+5+2 = **+12~13**，与实测 +13 一致。prim +42,208（+3.28%）主要来自 TB2/3 外壳 26,562 tri、TB 56 樘真模窗配件、食堂窗 2,584 tri、雨水管 6,432 tri、消防栓 2,296 tri；与视觉收益匹配，dc 增幅 <2% 在可接受范围。

## 8. 遗留风险与备注

1. **TB3 与左翼盒重叠**：既存 `teach_wing_facade` 左翼盒 x[-42,-26] z[-72,-60] y[0,13] 与 TB3 西南部体量重叠（红线不动，B1 前就如此）。TB3 真模壳内隔墙北面内收 3mm（z=-71.997）避免与左翼背面 z=-72 共面；TB3 南窗列避开该重叠带（x=-45.45/-42.95/-37.05/-34.55，其中靠西列在左翼西侧露墙段）。近景以 `tb3-south-west-strip` 截图为证，无 z-fighting；如后续 B4/B5 移动左翼盒需重新对缝。
2. **TB2 南立面位于 2.5m 窄巷**：主楼与 TB2 间仅 2.5m，常规相机无法正拍 TB2 南立面；外观验收以 `tb2-south-alley` 门廊窄巷 + 东北俯视 + 东西山墙为准。TB2 南窗仅 2 列（x=-17.35/-10.65）对称布置在正门两侧，避开 1.6m 宽门廊雨棚与楼名牌。
3. **门厅隔墙/前室**：`BuildingWithDoor` 碰撞的隔墙仍是全宽无门洞（原代码口径），GLB 内隔墙/前室面按同一开口构造，从室内看有完整背墙与门厅地坪薄板（y=0.008）无缺墙漏光；`tb2-hall-partition-fp` 显示的是隔墙背面整面墙，属设计预期（前室进深 3.2m，尽头是隔墙）。室内截图采用临时第一人称机位补拍，已归档 `b2/after/*-fp.png` 与 `b2/view/after-*-fp.jpg`。
4. **食堂窗双版 + `_Gable` 批**：cant_shell 既存墙洞南墙宽 1.6、山墙宽 1.8，故模块做 W16/W18 两版框+玻璃（各 1,008/12 tri）；C# 侧拆成 5 批（`Vis_Win*Batch` 主批 3 樘 + `Vis_Win*Batch_Gable` 山墙 4 樘，窗台共用 `Vis_WinSillBatch` 7）。AUD-707 已改合计口径 7/7/7；`P22GateShot` 用 `Contains` 仍可整类隐藏；`DayNightLighting` 精确取 `Vis_WinGlassBatch` 材质实例与 `_Gable` 批共享。dc 代价 +2 已记入 §7。
5. **WGlow / DuskPane 仍为代码盒**：`WGlowT_W0..8`（两翼 9 片）、`WGlowT_0..13`、`WGlowD_0/1`、`DuskPane_*` 本批全部保留代码盒不动（AUD-411 WGlow=25、AUD-412、DayNightLighting、P22 dusk 判断锁定）；`audit_code_geometry.py` 中保留 `audit_locked`/可见盒条目并注明原因。若后续整体资产化须另立项同步改 AUD-411/412 与 P22 取证。
6. **雨水管相机校正**：6 根雨水管实际在三栋楼**北侧背立面**（`z0 - 0.06`，x=basePos.X ± (size.X/2 - 0.45)），旧 `before/pipe-canteen-*`/`pipe-dorm-*` 机位偏未正对；本次已用背侧正确坐标重拍 after `*-fp` 近景验证（before 仅 `pipe-teach-l` 正对可用），此差异属取证机位修正，非几何变化。
7. **B1 遗留（未动，归 B5）**：宿舍 2F 20 樘窗仍贴墙安装（`dorm_window_real.glb` 无真窗洞）；`DormitoryBuilding` 壳为 132-tri 过渡壳（456 tri 总）；`DormitoryBuilding_RoofTrim` 为 B1 真模件已保留；宿舍 3F/4F 薄踏板与 2F 实心踏步观感差异未改。
8. **B5 仍锁定项**：`Canteen_RoofTrim`（AUD-430 仍要求 BoxMesh 且 `Size.Y≤0.7`，代码 `:6868` 未动，content_sites 中仍 audit_locked）；`Parapet_/ParapetCap_` 8 件、`facade_parapets` 等其他 B5 补件、主楼 84 樘窗、宿舍窗均未改；`AUD-421/422/423/424/425~427/431` 全部通过。
9. **性能测量**：桌面 GUI `--p22-perf` 单次波动约 ±3ms（B1 自身 before/after 差 3ms）；B2 后连测两次 28.97/28.33ms、p1 33.48/34.95ms，与 B1 的 p1 33.56ms 持平；`dc 689`（+13）、`prim 1,328,522`（+3.28%）、`vram 1752MB`（+2MB）稳定可复现。未做移动端真机 Thermal 复测（非本批范围）。
10. **可重现命令**（Blender 5.3，仓库根执行）：
    ```powershell
    & "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup `
        -P art\tools\build_teach_tb23_s58.py -- --out art\src\teach\teach_tb23_real_s58.blend
    & "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b art\src\teach\teach_tb23_real_s58.blend `
        -P art\tools\export_kit.py -- --out assets\art\models\teach --only teach_tb23_real_s58 --no-tex
    & "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup `
        -P art\tools\build_b2_facade_s59.py -- --out art\src\teach\b2_facade_s59.blend
    # 4 个 collection 分别导出：cant_window_real_s59 → assets/art/models/cant；teach_wing_glass_s59 → teach；
    # facade_drainpipes_s59 / hydrant_real_s59 → site（均 --no-tex）
    ```
11. **工作区状态**：保留原 B0/B1 未提交改动（`README.md`、`art/tools/code_geom_baseline.json`、`devtools/Audit/SceneWiringAudit.cs`、`devtools/P1aSelfTest.cs`、`src/CampusSpike.cs`、`src/World/DormAssetKit.cs`、`dorm_*/dorm_shell_real_s57.*` 等）与 B2 新增未跟踪文件；`devtools/DevToolsEntry.cs` 已还原、`devtools/B2Shot.cs(.uid)` 已删除；未 commit / 未 push。