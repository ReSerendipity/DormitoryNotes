# B3c · 5 个 HelpSource + 4 个活动点立柱（19 个 BoxMesh → Blender 真模 GLB）

> 日期：2026-12-23 ｜ 阶段：B3c（B3 系列第 3 件，只做 5 个取物立柱与 4 个活动点立柱）
> 范围：`BuildOneHelpSource` 的 `PostMesh / Cab_Skirt / Cab_Cap`（×5 = 15 个可见 `BoxMesh`）
> 与 `BuildRecreationSpots` 的 `Rec_*/SpotPost/PostMesh`（×4 = 4 个可见 `BoxMesh`）迁 Blender 真模套件
> `help_source_kit_s61.glb` / `rec_spot_post_s61.glb`（共 19 个 BoxMesh → 23 个真模 MeshInstance3D，
> 另新增 4 个活动点混凝土柱礅 `SpotPost_Foot`）。不碰早餐窗口、被褥卷、旗杆、电池或 B4+ 场地/广场/湖/停车场；
> 不改节点根名/位置、`ErrandItemSource`/`RecreationSpot` 配置、提示/时段/关闭文案、`BuiltCount`（1818）、
> 碰撞语义；未改 `devtools/Audit/SceneWiringAudit.cs` 与 `devtools/P1aSelfTest.cs`；未 commit / 未 push。

## 0. 摘要

9 处跑腿/活动点立柱的 19 个代码盒（3 个构造点 ×5 + 1 个构造点循环 ×4）升级为 2 套多件真模 GLB：
- `help_source_kit_s61`：3 mesh / **3,556 tris** / 2 个兜底材质名（每件单槽）/ images=0 / 附加碰撞 0；
  5 个 `HelpSource_*` 各自实例化一次，保留 `Post` StaticBody3D + `BoxShape3D (0.3,1.8,0.3)` 与
  `Cab_Skirt` / `Cab_Cap` 两个无碰撞视觉节点名/锚点。
- `rec_spot_post_s61`：2 mesh / **1,176 tris** / 2 个兜底材质名（每件单槽）/ images=0 / 附加碰撞 0；
  4 个 `Rec_*` 各自实例化一次，保留 `SpotPost` StaticBody3D + `PostShape` `BoxShape3D (0.3,2.0,0.3)`，
  `PostMesh` 原语义名/锚点不变，并新增 `SpotPost_Foot` 混凝土柱礅（无碰撞）。

收口门禁全绿：Rebuild 0 错 / 30 条既有 addon 警告；xUnit 772/772；gdUnit4Net 4/4；
`check_no_code_geom` hits=34 不变；`audit_code_geometry --check` **content_sites 74 → 70**（0 stale / 0
unclassified）；headless `SPIKE_PASS built=1818` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332`；
`--audit` `checks=221 na=1 failures=0 groups=48/48`。运行期探针 5+4 处节点/ArrayMesh/共享材质/AABB/碰撞/射线
全部通过；截图 before/after 各 12 张归档 `b3c/`。

## 1. 门禁实测（B3c 开工基线 → 收口）

| 门禁 | B3c 基线 | B3c 收口 | 日志（`reports/archive/blender-migration/b3c/`） |
|---|---|---|---|
| `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` | 0 错 / 30 条 addon 警告 | **0 错 / 30 条 addon 警告**（全在 `addons/dialogue_manager`） | `baseline-rebuild.log` / `final-rebuild.log` |
| xUnit `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | 772/772 | **772/772（失败 0）** | `baseline-xunit.log` / `final-xunit.log` |
| gdUnit4Net `dotnet test tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj --nologo` | 4/4 | **4/4**（见下注） | `baseline-gdunit4.log` / `final-gdunit4.log` |
| `python art\tools\check_no_code_geom.py` | PASS files=2 hits=34 baseline=34 | **PASS files=2 hits=34 baseline=34** | `baseline-check_no_code_geom.log` / `final-check_no_code_geom.log` |
| `python art\tools\audit_code_geometry.py --check` | PASS content_sites=74 baseline=74 | **PASS content_sites=70 baseline=70**（0 stale / 0 unclassified） | `baseline-audit_code_geometry.log` / `final-audit_code_geometry.log` |
| `python tools\check_local_paths.py` | PASS files=2665 | **PASS files=2665** | `baseline-check_local_paths.log` / `final-check_local_paths.log` |
| `godot --headless --path . --quit-after 30000` | `SPIKE_BUILT 1818` / `SPIKE_PASS built=1818` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332` | **逐项相同**（`walked=101.4m time=15.7s on_floor=True`，`max_y=3.85 fell=False`） | `baseline-headless.log` / `final-headless.log` |
| `godot --headless --path . -- --audit` | `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0` | **相同** | `baseline-audit.log` / `final-audit.log` |

- 收口 `audit_code_geometry --check` 读数：扫描命中 **142** = 碰撞 `collision_aux` 66 + 非碰撞 76 = 内容/锁定/兜底/特效 **70**
  + `excluded_infra` 6。70 处分类：`visible_model` 37（CampusSpike 35 + ClassroomPilot 2）、`audit_locked` 11、
  `intentional_effect` 8、`fallback` 14。旧护栏口径复核 34 处（`src/CampusSpike.cs` 33 + `src/PlayerAvatar.cs` 1）。
- **gdUnit4 打包注记**：新增 GLB 后 gdUnit4 的 `GodotProjectPacker` 触发引用工程重新打包（约 3.5 GB），冷打包耗时超过
  默认 `CompileProcessTimeout=120000ms`；本机用临时 `runsettings`（`CompileProcessTimeout=600000`，不入库）完成一次
  打包刷新后，按标准命令 `dotnet test tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj --nologo` 复测
  **4/4 通过**（进程耗时约 64 s 为解包/启动，测试本体 1 s）。CI 冷缓存环境需预留更长 CompileProcessTimeout。
- 临时取证工具 `devtools/B3cProbe.cs`（含 `.uid`）已删除、`devtools/DevToolsEntry.cs` 已 `git checkout --` 还原
  （`git status` 无该文件改动）；`final-*` 门禁为清理后的最终代码实测。`reports/**/*.png`、`*.log` 被 gitignore。

## 2. 资产与 Blender 生成

| 项 | 路径 / 值 |
|---|---|
| Blender 生成脚本（新增） | `art/tools/build_help_source_kit_s61.py`（14,280 B）、`art/tools/build_rec_spot_post_s61.py`（10,674 B） |
| `.blend` 源文件（新增） | `art/src/site/help_source_kit_s61.blend`（166,652 B）、`art/src/site/rec_spot_post_s61.blend`（114,777 B） |
| GLB（新增） | `assets/art/models/site/help_source_kit_s61.glb`（229,256 B）、`assets/art/models/site/rec_spot_post_s61.glb`（73,224 B） |
| 碰撞表（新增） | `help_source_kit_s61.colliders.json`、`rec_spot_post_s61.colliders.json`（均 `{"units":"m","boxes":[]}`） |
| 导入旁文件（新增） | `help_source_kit_s61.glb.import`（1,195 B）、`rec_spot_post_s61.glb.import`（1,188 B），Godot headless `--import` 生成 |

- `help_source_kit_s61` GLB：**3 mesh / 4 node（1 根 `help_source_kit_s61` + 3 mesh 子节点）/ 2 material 名
  （`HelpPostFrame`、`CabWood`，每件单材质槽）/ 0 image / 0 texture / 0 animation / 0 camera / 0 light**；
  根无旋转。`rec_spot_post_s61` GLB：**2 mesh / 3 node / 2 material 名（`RecSpotPost`、`RecSpotPostFoot`，每件单槽）/
  0 image / 0 texture / 0 animation / 0 camera / 0 light**；根无旋转。
- `check_glb.py` 两件均 **RESULT PASS**（ROOT 单根 / 无相机 / 无灯光 / 必需 mesh / TRIS ≤ 上限 / 材质槽 1 /
  PIVOT 底面中心 / ORIENT 根无旋转；见 `check_glb.log`）。

### 2.1 HelpSource 套件（相对 `HelpSource_*` 局部系；1 unit = 1m）

| Mesh 语义名 | tris | 对象锚点（局部，m） | 对象局部 AABB（m） | 运行期世界范围（相对根 `pos`） | 造型 |
|---|---:|---|---|---|---|
| `PostMesh` | 872 | `(0, 0.9, 0)` | x ±0.15，y -0.9..+0.9，z ±0.15 | x ±0.15，y 0..1.8，z ±0.15（原 `0.3×1.8×0.3` 包络） | 0.24 倒角钢柱身 + 0.30 柱脚座/柜顶箍环/中箍/上箍 + 0.28 柱头承托 + 四面上下两段凸雕嵌板（凸出 11 mm） |
| `Cab_Skirt` | 2,312 | `(0, 0.5, 0)` | x ±0.275，y -0.5..+0.5，z ±0.275 | x ±0.275，y 0..1.0，z ±0.275（原 `0.55×1.0×0.55` 包络） | 内收踢脚台座 + 底压条 + 四角立柱（0.075）+ 四面框架横档（下/中/上）+ 退芯板 + 凸芯板（上下两段）+ 正面拉手横杆/锁牌 + 顶部叠级檐口（顶 y=1.0） |
| `Cab_Cap` | 372 | `(0, 1.85, 0)` | x ±0.30，y -0.06..+0.04，z ±0.30 | x ±0.30，**y 1.79..1.89**，z ±0.30 | 台面下托板（内收 15 mm）+ 0.6×0.6 倒角主板 + 顶面四边围边浅槽（顶 1.890）+ 方颈箍（向下 2 cm 桥接原 1.8 柱顶与 1.81 台面底 1 cm 缝） |

> 5 个 HelpSource 节点位置与运行期实测（`after-probe.log`）：
> `HelpSource_LunchBox (11.2,0,-35)`、`SeatTag (-4.5,0,-46.2)`、`Homework (-4.5,0,-32.2)`、
> `DutyRoster (-4.5,0,-24.2)`、`MailParcel (20,0,-73.5)`。各件世界 AABB 都等于上表范围按根位置平移
> （例 DutyRoster：PostMesh `min=(-4.65,0,-24.35) size=(0.3,1.8,0.3)`；
> Cab_Skirt `min=(-4.775,0,-24.475) size=(0.55,1,0.55)`；
> Cab_Cap `min=(-4.8,1.79,-24.5) size=(0.6,0.1,0.6)`）。仅 `Cab_Cap` 为桥接柱顶向下延伸 2 cm
> （1.79 起），其余几何均落在旧 BoxMesh 包络内；木纹 UV 以 0.55 m 为一格（匹配 `CabWood` `Uv1Scale=(2,2,1)`）。

### 2.2 活动点立柱套件（相对 `Rec_*` / `SpotPost` 局部系；锚点 `(0, 1, 0)`）

| Mesh 语义名 | tris | 对象锚点（局部，m） | 运行期世界范围（相对 spot `pos`） | 造型 |
|---|---:|---|---|---|
| `PostMesh` | 960 | `(0, 1, 0)`（挂 `SpotPost`，局部 0） | x ±0.15，y 0.10..2.0，z ±0.15（原 `0.3×2.0×0.3` 包络内；柱脚 0..0.145 由柱礅包住） | 0.25 倒角木柱身 + 0.30 柱脚箍/中箍/上箍 + 柱头承托/顶冠叠级（0.30→0.26）+ 1.96..2.0 四坡攒尖柱帽 + 四面上下两段凸雕嵌板（凸 11 mm） |
| `SpotPost_Foot`（新增真模柱礅） | 216 | `(0, 1, 0)`（挂 `SpotPost`，局部 0） | x ±0.18，y 0..0.145，z ±0.18 | 0.36 见方下座（y 0..0.10，倒角 12 mm）+ 0.32 见方上收台（y 0.10..0.145，倒角 10 mm） |

> 4 个活动点位置与运行期实测：`Rec_Basketball (23,0,-34)`、`Rec_Running (6,0,-18)`、
> `Rec_Reading (-22,0,-51.5)`、`Rec_Store (9,0,-73.1)`。`SpotSign` Label3D 仍在 `(0,2.2,0.4)`、
> 字号/像素/颜色/文案原样（未改动 floating sign 位置；未加宽招牌板，避免无碰撞头高穿模）。

## 3. C# 接入（`src/CampusSpike.cs`，B3c 收口行号）

- `BuildOneHelpSource`（L1243）：删除 3 个 `BoxMesh` 构造与旧 `MeshInstance3D` 节点；保留
  `Post`（`StaticBody3D`，`Position=(0,0.9,0)`）+ `CollisionShape3D` `BoxShape3D (0.3,1.8,0.3)` 在 L1256-1259。
  新增：L1261 `var cab = GeometryKit.Textured("CabWood", SurfaceTextures.Wood, new Vector3(2, 2, 1));`；
  **L1266 `group.AddChild(node)` 提前入树**（B3b 踩坑同款：先入树再摘 kit，`AdoptKitMesh` 依赖
  `GlobalTransform`）；L1267 `InstantiateKitAsset(SiteAssetDir, node, "help_source_kit_s61", "HelpSourceKit")`；
  L1270-1272 逐件 `AdoptKitMesh`（`PostMesh → post / postFrame`、`Cab_Skirt → node / cab`、
  `Cab_Cap → node / cab`）；L1273 `ReleaseKitRoot`；缺失时 L1277 `GD.PushError`（不回退代码几何）。
  `ErrandItemSource` 配置、`SetPromptText`、`SetAvailablePeriods`、`SetClosedNotice`、
  `SetHideAfterCompleted(false)`、`BuiltCount++`（L1280）全部原样。
- `BuildRecreationSpots`（L1317）：`postMat`（L1319）保留，新增共享 L1320
  `var postFootMat = GeometryKit.Solid("RecSpotPostFoot", new Color(0.40f, 0.39f, 0.36f));`。
  循环内删除 `new MeshInstance3D { Name="PostMesh", Mesh=new BoxMesh{...}, ... }`；保留 `SpotPost`
  `StaticBody3D`（`Position=(0,1,0)`）+ `PostShape` `BoxShape3D (0.3,2,0.3)`（L1340-1346）、`SpotSign` Label3D
  原样。**L1363 `group.AddChild(spot)` 提前入树**；L1364
  `InstantiateKitAsset(SiteAssetDir, spot, "rec_spot_post_s61", "RecSpotPostKit")`；L1367-1368 逐件
  `AdoptKitMesh`（`PostMesh → post / postMat`、`SpotPost_Foot → post / postFootMat`）；L1369 `ReleaseKitRoot`；
  缺失时 L1373 `GD.PushError`。`RecreationSpot.Configure(kind, id)` / 提示 / 坐标 / `BuiltCount++`（L1375）原样。
- 材质仍全部走 `GeometryKit` 共享缓存（AUD-541）：HelpSource `PostMesh` 沿用按名
  `GeometryKit.Solid(name + "Frame", ...)`（5 个源各 1 个共享实例）；`Cab_Skirt`/`Cab_Cap` 共用
  `CabWood`（`GeometryKit.Textured`）；Rec `PostMesh` 共用 `RecSpotPost`；新 `SpotPost_Foot` 共用
  `RecSpotPostFoot`。无逐实例克隆，无新增贴图（images=0）。

## 4. 移除的可见代码几何（构造点 + 旧行 → 处置）

| 函数 | 旧节点名（构造点） | 旧行（B3c 基线） | 实例数 | 处置 / 新行 |
|---|---|---|---:|---|
| `BuildOneHelpSource` | `PostMesh`（`new BoxMesh { Size=(0.3,1.8,0.3) }`） | `src/CampusSpike.cs:1261` | 5 | 删除；GLB `PostMesh` 经 `AdoptKitMesh` 挂回 `Post`（L1270） |
| `BuildOneHelpSource` | `Cab_Skirt`（`new BoxMesh { Size=(0.55,1.0,0.55) }`） | `:1270` | 5 | 删除；GLB `Cab_Skirt` 挂 `HelpSource_*`（L1271） |
| `BuildOneHelpSource` | `Cab_Cap`（`new BoxMesh { Size=(0.6,0.08,0.6) }`） | `:1275` | 5 | 删除；GLB `Cab_Cap` 挂 `HelpSource_*`（L1272） |
| `BuildRecreationSpots` | `PostMesh`（`new BoxMesh { Size=(0.3,2.0,0.3) }`） | `:1349` | 4 | 删除；GLB `PostMesh` 挂回 `SpotPost`（L1367），新增 `SpotPost_Foot`（L1368） |

> 19 个可见 `BoxMesh` 实例全部移除（15 + 4）；旧盒 12 tris/件共 228 tris → 新真模 23 件共 22,484 tris
> （5×3,556 + 4×1,176）。保留未动：5 个 `HelpSource_*` 与 4 个 `Rec_*` 根节点名/坐标/朝向、
> `Post`/`SpotPost`/`PostShape`/`SpotSign`/`ErrandItemSource`/`RecreationSpot` 语义、5 个 `HelpSource` 的
> item/errandId/时段/提示/关闭文案（P1a 5440-5490 与 AUD-212~216 全过）。

## 5. 审计同步

| 文件 | 改动 | 实测 |
|---|---|---|
| `art/tools/audit_code_geometry.py` | 删除 B3c 4 条构造点锚点（旧 L155-163：`HelpSource_*/Post/PostMesh`、`Cab_Skirt`、`Cab_Cap`、`Rec_*/SpotPost/PostMesh`）；文件头补 B3c 变更说明；`CampusSpike.cs` 其后 55 条 CS 锚点整体 **+8 行**重锚（旧 1624→1632 … 8532→8540；分类/批号/锁/描述不变） | `--check` 0 stale / 0 unclassified |
| `art/tools/code_geometry_baseline_v2.json` | `--update-baseline` 重冻：content_sites 74 → **70**；hits 146→**142**（collision_aux 66、non_collision 76、excluded_infra 6）；CampusSpike visible_model 39→**35**（总 41→37） | `CHECK_CODE_GEOM_V2_PASS content_sites=70 baseline=70` |
| `art/tools/code_geom_baseline.json`（旧护栏） | **未改**（B3c 删的是 `new BoxMesh`，不在旧护栏 `GeometryKit.Box(` 口径内，hits 仍 34：CampusSpike 33 + PlayerAvatar 1） | `CHECK_NO_CODE_GEOM_PASS files=2 hits=34 baseline=34` |
| `README.md` | 剩余代码几何段补 B3c（19 个 BoxMesh 不在旧护栏口径，hits 34）；B0 全量基线读数更新为 **142 命中 / 70 内容点 / 可见低质模型 37**；执行记录列表加 `B3c-errand-posts.md` | 与 `--check`/旧护栏一致 |
| `devtools/Audit/SceneWiringAudit.cs` / `devtools/P1aSelfTest.cs` | 本阶段**未改**；AUD-212~216 / AUD-541 / P1a 5440-5490 / 5944 等全部通过 | `--audit 221/0`、`P1A 1332` |

## 6. 运行期探针（`after-probe.log`，临时 `B3cProbe`，清理前最终接线态）

- **5 个 HelpSource**：每个子节点 `[Post, Cab_Skirt, Cab_Cap]`，共 3 个 `MeshInstance3D`，全为 **`ArrayMesh`**
  （无 `BoxMesh/CylinderMesh/SphereMesh/CapsuleMesh/TorusMesh`），`shared=True` 且 `same=True`
  （与 `GeometryKit` 缓存实例引用身份一致）；可见性全 True；根坐标与 5 个预期值误差 <0.01；kit 空根已释放。
- **碰撞**：每个 `Post` 为 `StaticBody3D` + 唯一 `CollisionShape3D` `BoxShape3D (0.30,1.80,0.30)` @ `pos+(0,0.9,0)`；
  无额外碰撞体。
- **射线命中链**：5 处从 `z-2` 沿 +Z 眼高 1.3 m 射向柱心均命中 `Post`（如 LunchBox `(11.2,1.3,-35.15)`、
  DutyRoster `(-4.5,1.3,-24.35)`），从 y=2.6 向下亦命中 `Post` 顶 `y=1.8`；父链上溯到 `HelpSource_*`。
- **4 个活动点**：每个子节点 `[SpotPost, SpotSign]`；`SpotPost` 子节点 `[PostShape, PostMesh, SpotPost_Foot]`；
  2 个 `MeshInstance3D` 均为 `ArrayMesh`、`shared=True`、`same=True`；`PostMesh` AABB y 0.10..2.0、
  `SpotPost_Foot` AABB y 0..0.145；`PostShape` `BoxShape3D (0.30,2.00,0.30)` @ `pos+(0,1,0)`；
  从 y=3 向下射线命中 `SpotPost` @ 柱顶 `y=2.0`；`SpotSign` 文案/世界坐标 `(x,2.2,z+0.4)` 原样。
- 材质身份：HelpSource `PostMesh→HelpSource_<name>Frame`（5 个共享 Solid）、`Cab_Skirt/Cab_Cap→CabWood`
  （共享 Textured）；Rec `PostMesh→RecSpotPost`、`SpotPost_Foot→RecSpotPostFoot`（共享 Solid）。

## 7. 截图对照（归档 `reports/archive/blender-migration/b3c/`）

- `b3c/before/` 与 `b3c/after/` 各 12 张 1564×1021 PNG；`b3c/view/` 为 12 组左右并排
  `*-before-after.jpg`（左 before / 右 after）+ `contact-sheet.jpg`（本地取证，gitignored，未入库）。
- **取证方法**：`--b3c-shot` 为最终接线状态真实渲染；`--b3c-before-shot` 由同一临时工具在**同一场景/时刻/
  机位/光照**下，仅把新 GLB 视觉节点隐藏并在内存换回旧 `BoxMesh` + 原共享材质（等价 B3c 前旧代码几何），
  不改源码/存档；临时工具与 `DevToolsEntry` 分支收口前已删除/还原。日志 `before-shot.log` / `after-shot.log`。

| 视角（相机 → 目标） | before / after | 观察 |
|---|---|---|
| `help-01-lunchbox` `(9.1,1.65,-33.4)→(11.2,1.0,-35)` | `before/help-01-lunchbox.png` / `after/…` | 旧：灰方柱 + 木盒 + 1.81 处悬空薄顶板；新：倒角钢柱/箍环/嵌板、框架木柜（四面凸芯板+正面拉手/锁牌+叠级檐口）、圆角台面围边，方颈箍封住旧 1 cm 缝；整体仍在旧包络内 |
| `help-02-seattag` `(-2.6,1.55,-44.4)→(-4.5,1.05,-46.2)` | 同名 before/after | 教学步道西侧三柱之一，造型与共享材质一致；无悬浮/穿模 |
| `help-03-homework` `(-2.6,1.55,-30.4)→(-4.5,1.05,-32.2)` | 同名 before/after | 同上 |
| `help-04-dutyroster` `(-2.6,1.55,-22.4)→(-4.5,1.05,-24.2)` | 同名 before/after | 同上 |
| `help-05-mailparcel` `(18.2,1.55,-71.7)→(20,1.05,-73.5)` | 同名 before/after | 宿舍广场东侧包裹柱；与电话亭/绿植相对位置不变 |
| `help-06-closeup-dutyroster` `(-2.95,1.35,-22.75)→(-4.5,1.05,-24.2)` | 同名 before/after | 近景可见木柜框架-退芯-凸芯层次、拉手/锁牌、钢柱箍环与四面嵌板、台面围边；无破面/漏光 |
| `rec-01-basketball` `(23,2.5,-28.5)→(23,1.2,-34)` | 同名 before/after | 旧：单根方盒无底座；新：柱身箍环/嵌板/叠级柱帽/攒尖顶 + 混凝土柱礅；招牌「篮球架」位置不变 |
| `rec-02-running` `(6,2.5,-12.5)→(6,1.2,-18)` | 同名 before/after | 跑道起点柱，柱礅落地、无悬浮 |
| `rec-03-reading` `(-22,2.5,-46)→(-22,1.2,-51.5)` | 同名 before/after | 图书馆门前石桌柱，招牌「图书馆门前石桌」可读 |
| `rec-04-store` `(9,2.5,-67.6)→(9,1.2,-73.1)` | 同名 before/after | 小卖部窗口柱，紧邻宿舍广场；与旧位置一致 |
| `rec-05-closeup-basketball` `(21.85,1.65,-31.9)→(23,1.15,-34)` | 同名 before/after | 近景：柱脚箍/石礅/中箍/上箍/柱头承托/攒尖帽与四面嵌板清晰，无破面/穿模 |
| `rec-06-closeup-reading` `(-23.15,1.65,-49.35)→(-22,1.15,-51.5)` | 同名 before/after | 同上 |

**视觉检查结论**：未发现旧 `BoxMesh` 残留、部件跌回原点、悬浮或穿模；5 个 HelpSource 木柜落地（y=0）、
台面方颈箍与柱头/台面衔接；4 个活动点柱礅落地（y=0）、原 `SpotSign` 位置/文案不变；木纹/纯色材质共享
观感与旧一致（CabWood 木纹随几何连续平铺，无拉伸/丢失）。

## 8. 性能

`--p22-perf`（Arc 核显 / Vulkan Forward+ / Medium，21:30 机位 `(-14,1.7,-30)`，预热 60 帧 + 8 段交替
去漂移；原始日志 `p22-perf-after1..3.log`）：

| 运行 | frame_ms | dc | prim | vram_mb | p1_ms | drift slope |
|---|---:|---:|---:|---:|---:|---:|
| B3c #1 | 34.58 | 688 | 1,342,921 | 1755 | 62.52 | +0.268 ms/段（首跑冷态/噪声） |
| B3c #2 | 33.21 | 688 | 1,342,921 | 1755 | 49.62 | −0.140 ms/段 |
| B3c #3 | 28.93 | 688 | 1,344,300 | 1755 | 36.05 | −0.778 ms/段 |
| B3b #3 参照 | 32.44 | 689 | 1,327,143 | 1754 | 34.64 | +0.033 ms/段 |

- `dc 689 → 688`（−1，基本持平；该机位视锥含教学步道/操场侧多根立柱，旧盒经 `VisualMeshBatcher`
  合批、新 ArrayMesh 逐件各 1 dc，但该机位仍以其他批次变化为主）；`prim +15.8k~17.2k`（约 +1.2~1.3%），
  与场景新增 22,484 tris 中落入视锥的部分一致（5×3,556 + 4×1,176 总计 22,484）；`vram_mb +1 MB`（无新贴图，
  `--no-tex` + 共享材质，仅网格缓冲）。帧时落在 28.9–34.6 ms 波动区间（B3b 为 32.4–33.2 ms，桌面集显频率/热态
  噪声）；#3 的 28.93 ms 优于 B3b #3，无几何/dc 回归迹象。最坏情况下 9 处全入视锥为 23 个 ArrayMesh dc
  （旧 19 盒约 7–8 dc），增量约 +15 dc，属 B3b 后预计成本。

## 9. 遗留风险 / 注意

1. **`Cab_Cap` 方颈箍越界 2 cm**：为消除旧代码 `Cab_Cap`（1.81 起）与柱顶（1.8）之间 1 cm 悬空缝，新
   `Cab_Cap` 增加方颈箍 y 1.79..1.825 向下延伸 2 cm；其余 2 件与 `Rec` 柱均落在旧包络内，属有意的真模衔接改动。
2. **`SpotPost_Foot` 为新增件**：0.36×0.145×0.36 比旧立柱 0.3 见方每侧宽 3 cm（仅视觉、零碰撞）；4 处均落地。
3. **`SpotSign` 仍为悬空 Label3D**：坐标 `(0,2.2,0.4)` 未动（在柱顶 2.0 上方 0.2 m / 前 0.4 m），未加宽招牌板，
   避免在无碰撞前提下造成玩家穿过头高招牌的穿模观感；若后续要加招牌板须同时评估碰撞/净空。
4. **gdUnit4 冷打包超时**：见 §1 注记；新增资产后首次打包约 2 分钟，超过默认 120 s，CI 冷缓存可能需调
   `CompileProcessTimeout`（本次未改仓库配置，仅本机临时 runsettings 预热一次后标准命令 4/4）。
5. **性能噪声**：`--p22-perf` 单次 frame_ms 受 Arc 集显冷态/热态影响（34.58 → 33.21 → 28.93）；dc/prim/vram
   为稳定读数。若后续需更严格结论，可复跑 #3 或对比 B3d 同机位。
6. **`HelpSource_LunchBox` 位置未动**：`(11.2,0,-35)` 靠食堂西墙，按红线不调整；截图显示柜体在墙面外完整可见，
   射线/碰撞均正常。
7. **审计锚点易碎**：`audit_code_geometry.py` 按 file+line 锚定；B3c 后任何改动 `CampusSpike.cs` 行数的批次
   必须重锚并跑 `--check`。当前 v2 基线 content_sites=70 / hits=142、旧护栏 hits=34。
8. **工作区状态**：保留 B0/B1/B2/B3a/B3b 未提交改动 + B3c 新增/修改（`src/CampusSpike.cs`、
   `art/tools/audit_code_geometry.py`、`art/tools/code_geometry_baseline_v2.json`、`README.md`、
   `art/tools/build_help_source_kit_s61.py`、`art/tools/build_rec_spot_post_s61.py`、
   `art/src/site/help_source_kit_s61.blend`、`art/src/site/rec_spot_post_s61.blend`、
   `assets/art/models/site/{help_source_kit_s61,rec_spot_post_s61}.{glb,glb.import,colliders.json}`、
   `reports/archive/blender-migration/B3c-errand-posts.md`、`reports/archive/blender-migration/b3c/**`）；
   `devtools/B3cProbe.cs(.uid)` 已删除、`devtools/DevToolsEntry.cs` 已还原；**未 commit / 未 push**。

## 10. 可重现命令（Blender 5.3，仓库根执行）

```powershell
# 建模 + 导出（--no-tex，运行期 GeometryKit 共享材质；不覆盖其他资产）
& blender.exe -b --factory-startup -P art\tools\build_help_source_kit_s61.py -- --out art\src\site\help_source_kit_s61.blend
& blender.exe -b art\src\site\help_source_kit_s61.blend -P art\tools\export_kit.py -- --out assets\art\models\site --only help_source_kit_s61 --no-tex
& blender.exe -b --factory-startup -P art\tools\build_rec_spot_post_s61.py -- --out art\src\site\rec_spot_post_s61.blend
& blender.exe -b art\src\site\rec_spot_post_s61.blend -P art\tools\export_kit.py -- --out assets\art\models\site --only rec_spot_post_s61 --no-tex
godot --headless --path . --import

# 验收
python art\tools\check_glb.py assets\art\models\site\help_source_kit_s61.glb --max-tris 5000 --require-mesh PostMesh --require-mesh Cab_Skirt --require-mesh Cab_Cap
python art\tools\check_glb.py assets\art\models\site\rec_spot_post_s61.glb --max-tris 2000 --require-mesh PostMesh --require-mesh SpotPost_Foot
dotnet build DormitoryNotesGodot.csproj -t:Rebuild
dotnet test tests\DormitoryNotesGodot.Tests.csproj --nologo
dotnet test tests\Integration\DormitoryNotesGodot.Integration.Tests.csproj --nologo   # 需 GODOT_BIN
python art\tools\check_no_code_geom.py
python art\tools\audit_code_geometry.py --check
python tools\check_local_paths.py
godot --headless --path . --quit-after 30000
godot --headless --path . -- --audit
godot --path . -- --p22-perf
```