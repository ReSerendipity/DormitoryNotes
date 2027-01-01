# B3d · 被褥卷/麻绳箍 + 旗杆 + 电池（22 个可见基元 → 3 套 Blender 真模 GLB）

> 日期：2026-12-23 ｜ 阶段：B3d（B3 系列第 4 件；三组可独立验收的小件）
> 范围：`BuildDormSuppliesStation` 的 `DormSupplies_Bundle_0..4`（CylinderMesh ×5）+ `DormSupplies_Bundle_*_Rope_*`（TorusMesh ×10）；
> `BuildFlagpole` 的 `Pole` / `FlagBall` / `FlagRope`（`FlagBaseMesh`/`FlagCloth` 已是 prop 资产，未动）；
> `BuildSceneContent` 电池 ×4 的 `Battery_*_Body_Mesh`（CylinderMesh ×4）。共 **22 个可见基元 → 3 套真模 GLB**
> （`dorm_supplies_bundles_s62` 15 mesh / `flagpole_real_s62` 3 mesh / `battery_real_s62` 1 mesh，合计 20,324 tris）。
> 红线遵守：不改根节点名/坐标与既有锚点、拾取交互配置/文案、活动/取物语义、碰撞体（`FlagPoleBody` CylinderShape3D r0.16×h11、
> 电池 `*_Body` BoxShape3D 0.6³、零交互旗杆子树）、`BuiltCount`（1818）、`DormSupplies_Station` 既有桌/腿/签字本（11 mesh）；
> 不碰早餐窗口、HelpSource/活动点立柱、B4+ 场景；未 commit / 未 push。

## 0. 摘要

三组代码基元全部改为 Blender 真模套件（`--no-tex`、images=0、单材质槽、0 碰撞；材质全部走 GeometryKit 共享缓存）：

- `dorm_supplies_bundles_s62`（dorm 分类）：**15 mesh / 13,200 tris**（5 卷各 1,776 + 10 绳箍各 432）/ 3 个兜底材质名
  （`DormSuppliesCotton`、`DormSuppliesSheet`、`DormSuppliesRope`）/ images=0 / 附加碰撞 0。
  5 卷带布褶/压痕与端面三层内凹卷层，10 道绞股麻绳环；节点名/锚点/朝向与原代码一致，世界 AABB 全部收在旧包络内。
- `flagpole_real_s62`（prop 分类）：**3 mesh / 5,124 tris**（`Pole` 1,884、`FlagBall` 1,304、`FlagRope` 1,936）/
  1 个兜底材质名 `FlagPole` / images=0 / 附加碰撞 0。`Pole` 为锥形杆身（基座法兰/节段箍/承托颈帽/顶滑轮组/系绳羊角/检修口），
  本地 AABB 与旧 `CylinderMesh r0.16×h11` **完全等价**（`(-0.16,-5.5,-0.16) size (0.32,11,0.32)`）；`FlagBall` 包络
  `(0.24,0.24,0.24)` 与旧球等价；`FlagRope` 包络 `(0.04,10.9,0.04)` 与旧绳圆柱等价；唯一碰撞 `FlagPoleBody` 原样。
- `battery_real_s62`（site 分类）：**1 mesh / 2,000 tris**（`Body_Mesh`）/ 1 个兜底材质名 `BatteryMetal` / images=0 / 附加碰撞 0。
  带环槽标签套筒、金属箍、正/负极端盖与极柱；锚点 `(0,0.2,0)`、包络 `0.40×0.24×0.24` 与旧横放圆柱等价；
  4 处共享同一 Mesh 资源与同一 `BatteryMetal` 材质实例，节点名仍是 `Battery_*_Body_Mesh`。

收口门禁全绿：Rebuild 0 错 / 30 条既有 addon 警告；xUnit 772/772；gdUnit4Net 4/4；
`check_no_code_geom` hits=34 不变；`audit_code_geometry --check` **content_sites 70 → 64**（0 stale / 0 unclassified）；
headless `SPIKE_PASS built=1818` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332`；
`--audit` `checks=221 na=1 failures=0 groups=48/48`。运行期探针 0 失败；截图 before/after 各 12 张归档 `b3d/`。

## 1. 门禁实测（B3d 开工基线 → 收口）

| 门禁 | B3d 基线 | B3d 收口 | 日志（`reports/archive/blender-migration/b3d/`） |
|---|---|---|---|
| `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` | 0 错 / 30 条 addon 警告 | **0 错 / 30 条 addon 警告**（全在 `addons/dialogue_manager`） | `baseline-rebuild.log` / `final-rebuild.log` |
| xUnit `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | 772/772 | **772/772（失败 0）** | `baseline-xunit.log` / `final-xunit.log` |
| gdUnit4Net `dotnet test tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj --nologo` | 4/4 | **4/4**（本次标准命令直接通过，缓存已热；B3c 冷打包注记仍适用） | `baseline-gdunit4.log` / `final-gdunit4.log` |
| `python art\tools\check_no_code_geom.py` | PASS files=2 hits=34 baseline=34 | **PASS files=2 hits=34 baseline=34** | `baseline-check_no_code_geom.log` / `final-check_no_code_geom.log` |
| `python art\tools\audit_code_geometry.py --check` | PASS content_sites=70 baseline=70（扫描 142） | **PASS content_sites=64 baseline=64**（扫描 **136**；0 stale / 0 unclassified） | `baseline-audit_code_geometry.log` / `final-audit_code_geometry.log` |
| `python tools\check_local_paths.py` | PASS files=2665 | **PASS files=2665** | `baseline-check_local_paths.log` / `final-check_local_paths.log` |
| `godot --headless --path . --quit-after 30000` | `SPIKE_BUILT 1818` / `SPIKE_PASS built=1818` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332` | **逐项相同**（`walked=101.4m time=15.7s on_floor=True`，`max_y=3.85 fell=False`） | `baseline-headless.log` / `final-headless.log` |
| `godot --headless --path . -- --audit` | `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0` | **相同** | `baseline-audit.log` / `final-audit.log` |

- 收口 `audit_code_geometry --check` 读数：扫描命中 **136**（基线 142，−6 构造点）= `collision_aux` 66（不变）+ 非碰撞 70
  = 内容/锁定/兜底/特效 **64** + `excluded_infra` 6。64 处分类：`visible_model` **32**（CampusSpike 30 + ClassroomPilot 2）、
  `audit_locked` **10**、`intentional_effect` 8、`fallback` 14。旧护栏口径仍 34 处（CampusSpike 33 + PlayerAvatar 1）。
- 本机 Godot 运行需使用 per-user SDK：`DOTNET_ROOT=%USERPROFILE%\.dotnet`、`PATH` 前置同一目录，并设 `GODOT_BIN`
  指向 `Godot_v4.7.2-stable_mono_win64_console.exe`（系统 `C:\Program Files\dotnet` 只有 .NET 8 运行时，会让 C# 脚本加载失败）。
- 收口前已删除临时取证工具 `devtools/B3dProbe.cs`（含 `.uid`）并 `git checkout -- devtools/DevToolsEntry.cs`；
  `final-*` 门禁为清理后的最终代码实测。`reports/**/*.png`、`*.log` 被 gitignore。

## 2. 资产与 Blender 生成

| 项 | 路径 / 值 |
|---|---|
| Blender 生成脚本（新增） | `art/tools/build_dorm_supplies_bundles_s62.py`、`art/tools/build_flagpole_real_s62.py`、`art/tools/build_battery_real_s62.py` |
| `.blend` 源文件（新增） | `art/src/dorm/dorm_supplies_bundles_s62.blend`（306,264 B）、`art/src/prop/flagpole_real_s62.blend`（208,794 B）、`art/src/site/battery_real_s62.blend`（139,040 B） |
| GLB（新增） | `assets/art/models/dorm/dorm_supplies_bundles_s62.glb`（634,244 B）、`assets/art/models/prop/flagpole_real_s62.glb`（255,732 B）、`assets/art/models/site/battery_real_s62.glb`（119,240 B） |
| 碰撞表（新增） | 同名 `.colliders.json` ×3，均 `{"units":"m","boxes":[]}` |
| 导入旁文件（新增） | 同名 `.glb.import` ×3（1,213 / 1,189 / 1,186 B），Godot headless `--import` 生成（`import-asset.log`） |
| 导出工具小改（新增可选开关） | `art/tools/export_kit.py` 增加 `--keep-single-name`（默认关闭，既有单 mesh 资产仍按 PIPELINE §4 归一成文件 stem）；电池单 mesh 套件用它保留语义节点名 `Body_Mesh`，其余 2 套为多 mesh 不受影响 |

### 2.1 `dorm_supplies_bundles_s62`（15 mesh / 13,200 tris / 3 材质名 / 0 image）

- 实体清单（锚点与原 `CampusSpike.BuildDormSuppliesStation` 的 `bundles[]` 逐值一致；GLB 内已含原 yaw，节点无旋转）：

| 节点名 | tris | 锚点 (x,y,z) / yaw | 旧包络（Godot 世界） | 造型 |
|---|---:|---|---|---|
| `DormSupplies_Bundle_0` | 1,776 | `(20.55,0.93,-75.70)` / 4° / cotton | 半径 0.17、长 0.60（x ±0.30，y 0.76..1.10） | 布褶卷筒（24 边 × 21 径向站）+ 端面三层同心退台（x 收在 ±0.300 内）+ 两道绳位压痕 |
| `DormSupplies_Bundle_1` | 1,776 | `(21.25,0.93,-75.62)` / −3° / sheet | 同上 | 同上 |
| `DormSupplies_Bundle_2` | 1,776 | `(22.05,0.93,-75.68)` / 6° / cotton | 同上 | 同上 |
| `DormSupplies_Bundle_3` | 1,776 | `(22.75,0.93,-75.58)` / −5° / sheet | 同上 | 同上 |
| `DormSupplies_Bundle_4` | 1,776 | `(20.90,1.27,-75.65)` / 2° / cotton | 同上（y 1.10..1.44，叠在下层卷顶 1.10 上） | 同上 |
| `DormSupplies_Bundle_<b>_Rope_0/1`（×10） | 432×10 | `(bd.x + off*cos(yaw), bd.y, bd.z - off*sin(yaw))`，off=∓0.16 | Torus inner 0.172 / outer 0.186（Rmaj 0.179 ± 0.007） | 36×6 段绞股麻绳环（绳股半径随相位 0.006±0.001 起伏 + 截面扭绞） |

> 径向最大 0.170（超限钳制），轴向严格 ±0.300；世界 AABB 全部落在旧包络内（布褶相位使个别轴向覆盖 96%–99%，
> 探针以「⊂ 旧包络 ±2 mm 且每轴覆盖 ≥92%」核对通过）。卷体底部 y=0.76 与桌面顶 0.76 齐平，叠卷底 1.10 与下层顶 1.10 齐平。
> 运行期 `AdoptKitMesh` 逐件覆盖共享材质：cotton 卷 → `DormSuppliesCotton`，sheet 卷 → `DormSuppliesSheet`，绳箍 → `DormSuppliesRope`。

### 2.2 `flagpole_real_s62`（3 mesh / 5,124 tris / 1 材质名 / 0 image）

| Mesh 节点名 | tris | 锚点（Flagpole 局部，m） | 本地 AABB（Godot `GetAabb()`） | 世界 AABB（根 `(-17.5,0,-30)`） | 造型 |
|---|---:|---|---|---|---|
| `Pole` | 1,884 | `(0,5.5,0)` | `min(-0.16,-5.5,-0.16)` `size(0.32,11,0.32)`（与旧 CylinderMesh 等价） | `min(-17.66,0,-30.16)` `size(0.32,11,0.32)` | 20 边：基座法兰/护套 r0.16（y0..0.44，藏于 prop_flag_base 护圈）+ 护圈顶过渡环 + 锥形杆身 r0.150→0.062（y0.44..10.86）+ 3 道节段箍（y 2.75/5.40/8.05）+ 承托颈帽（顶 y=11.00）+ −X 侧顶部滑轮组（吊臂/护板/滑轮/轴销）+ 下部系绳羊角 + 检修口盖板/铰链 |
| `FlagBall` | 1,304 | `(0,11.1,0)` | `min(-0.12,-0.12,-0.12)` `size(0.24,0.24,0.24)`（与旧 SphereMesh r0.12 等价） | `min(-17.62,10.98,-30.12)` `size(0.24,0.24,0.24)` | 主球 r0.108 + 赤道凸带（外 0.12）+ 顶端珠（+0.12）+ 底颈箍/翻环（−0.12） |
| `FlagRope` | 1,936 | `(-0.11,5.45,0)` | `min(-0.02,-5.45,-0.02)` `size(0.04,10.9,0.04)`（与旧 CylinderMesh r0.02×h10.9 等价） | `min(-17.63,0,-30.02)` `size(0.04,10.9,0.04)` | 8 边细管 y −5.45..+5.45，截面半径随螺旋相位 0.013..0.020（钳制 ≤0.020），端头封口 |

> `FlagBaseMesh`（`prop_flag_base`）与 `FlagCloth`（`prop_flag`）未改动；三者共用运行期 `GeometryKit.Solid("FlagPole")` 同一实例。
> `check_glb.py --max-tris 6000 --require-mesh Pole/FlagBall/FlagRope` **RESULT PASS**（含 PIVOT 底面中心，根 y=0 且水平中心 0）。

### 2.3 `battery_real_s62`（1 mesh / 2,000 tris / 1 材质名 / 0 image）

| Mesh 节点名 | tris | 锚点（电池节点局部） | 本地 AABB | 世界 AABB（电池根 y=0.45） | 造型 |
|---|---:|---|---|---|---|
| `Body_Mesh` | 2,000 | `(0,0.2,0)` | `min(-0.20,-0.12,-0.12)` `size(0.40,0.24,0.24)`（与旧横放 CylinderMesh h0.4×d0.24 等价） | 相对根 `x±0.20, y 0.08..0.32, z±0.12` | 20 边轴 X：主钢筒 + 标签套筒（三道环槽槽底 r0.1155）+ 两道金属箍（r0.120）+ 正极端盖/台阶/极柱（x +0.200）+ 负极端盖/凹环/中心触点（x −0.200） |

> 单材质槽 `BatteryMetal`；运行期 4 个电池各实例化一次 kit，`AdoptKitMesh("Body_Mesh")` 后改回原节点名
> `Battery_<Name>_Body_Mesh`，材质覆盖为共享 `BatteryMetal`，4 件共用同一 Mesh 资源（探针 `sameSharedMesh=True`）。

### 2.4 `check_glb.py` 实测（日志 `check_glb-*.log`）

| 资产 | 命令上限 | 结果 |
|---|---|---|
| `flagpole_real_s62.glb` | `--max-tris 6000 --require-mesh Pole/FlagBall/FlagRope` | **RESULT PASS**（ROOT 单根 / 无相机灯光 / MESH 齐 / TRIS 5124 / 材质槽 1 / PIVOT 0,0,0 / ORIENT 根无旋转） |
| `dorm_supplies_bundles_s62.glb` | `--max-tris 14000 --require-mesh DormSupplies_Bundle_0/4/4_Rope_1` | 6 项 PASS；**PIVOT FAIL 为预期**（多件套件按原世界锚点摆放在桌位，无单一底面中心 pivot，B3b/B3c 同口径） |
| `battery_real_s62.glb` | `--max-tris 3000 --require-mesh Body_Mesh` | 6 项 PASS（含 MESH `Body_Mesh` / TRIS 2000 / 材质槽 1 / ORIENT）；**PIVOT FAIL 为预期**（锚点为电池节点局部 `(0,0.2,0)`，ymin=0.08 不是落地 pivot） |

## 3. 运行期探针（`after-probe.log`，临时 `B3dProbe`，清理前最终接线态）

- **被褥卷/绳箍**：`DormSuppliesStation` 下 26 个 `MeshInstance3D`（既有桌/腿/签字本 11 + 被褥卷 5 + 绳箍 10）、
  2 个 `StaticBody3D`（桌面碰撞）；`DormSupplies_Desk_0_Top` 与 `DormSupplies_SignSheet` 在位；无重复节点、无 kit 空根。
  15 件全为 `ArrayMesh`、`shared=True`/`same=True`（与 `GeometryKit.Solid` 缓存引用一致）、可见；锚点与 `bundles[]` 误差 <0.01；
  世界 AABB 全部落在旧包络内（覆盖 ≥92%）。例：bundle 0 `pos=(20.55,0.93,-75.70) wmin=(20.241,0.764,-75.884) wsize=(0.619,0.336,0.367)`；
  rope 0 `wmin=(20.371,0.745,-75.874) wsize=(0.038,0.371,0.371)`。
- **旗杆**：`Flagpole` 位于 `(-17.5,0,-30)`；子节点 `[FlagPoleBody, FlagBaseMesh, FlagCloth, Pole, FlagBall, FlagRope]`。
  `Pole/FlagBall/FlagRope` 全为 `ArrayMesh`、`shared=True/same=True`、无旋转、本地/世界 AABB 与上表逐值一致
  （`Pole localMin=(-0.16,-5.5,-0.16) localSize=(0.32,11,0.32)`、`FlagBall ±0.12`、`FlagRope ±0.02,±5.45`）；
  `FlagBaseMesh`/`FlagCloth` 仍在位（2 个 prop mesh）。碰撞：`FlagPoleBody` `StaticBody3D @ (0,5.5,0)` + 唯一 `CollisionShape3D`
  `CylinderShape3D radius=0.160 height=11.00`；子树 `StaticBody3D=1`、`CollisionShape3D=1`、`Interactable=0`。
  射线：从 `(-17.5,12.5,-30)` 向下命中 `FlagPoleBody @ y=11.000`；从 `(-19,1.3,-30)` 向 +X 命中 `FlagPoleBody @ x=-17.660`。
- **电池 ×4**：`Battery_Parking (52,0.45,-32)` / `Battery_Playground (-52,0.45,-14)` / `Battery_Plaza (14,0.45,-66)` /
  `Battery_OutsideWest (-63,0.45,-38)` 均为 `PickupBatteryNode`，`Position` 误差 <0.01，`PromptText="捡起电池"`、`IsEnabled=True`、
  可见；每件子节点恰 2 个：`*_Body`（`StaticBody3D`，唯一 `CollisionShape3D` `BoxShape3D 0.6×0.6×0.6`）+ `*_Body_Mesh`
  （`ArrayMesh`，本地 `(0,0.2,0)`、本地 AABB `min(-0.20,-0.12,-0.12) size(0.40,0.24,0.24)`、世界 AABB 相对根 `y 0.53..0.77`、
  `MaterialOverride=BatteryMetal same=True`）。4 件共用同一 Mesh 实例（`sameSharedMesh=True`）；无 kit 残留。
  射线自 `y+0.34` 向下均命中 `Battery_*_Body @ y=0.750`（4/4）。
- **收尾**：`kits_leftover=False`；`B3D_PROBE_DONE ok=True failures=0`。

## 4. C# 接入（`src/CampusSpike.cs`，B3d 收口行号）

- **`BuildFlagpole`（L1625）**：`group.AddChild(pole)` 提到创建 `Flagpole` 之后（L1631，先入树再摘 kit）；
  `FlagPoleBody`/`FlagPoleShape`（CylinderShape3D r0.16×h11，L1634-1639）原样；`FlagBaseMesh`（L1642）/`FlagCloth`（L1646）prop 资产原样；
  L1652 `InstantiateKitAsset(PropAssetDir, pole, "flagpole_real_s62", "FlagpoleKit")`，L1655-1657 逐件
  `AdoptKitMesh("Pole"/"FlagBall"/"FlagRope", pole, poleMat)`，L1658 `ReleaseKitRoot(flagKit)`；缺失时 L1662 `GD.PushError`。
  `BuiltCount++`（L1665）不变。
- **`BuildDormSuppliesStation`（L1730）**：既有 `dorm_supplies_station` 桌面/桌腿/签字本实例化（L1747）与 2 个桌面
  `StaticBox`（L1756）未动、未重复造；`bundles[]` 锚点数据保留（L1761-1768）；删除两个 `MeshInstance3D` + `CylinderMesh`/`TorusMesh` 构造循环，
  改 L1773 `InstantiateKitAsset(DormAssetDir, group, "dorm_supplies_bundles_s62", "DormSuppliesBundlesKit")`，
  L1777-1788 按 `bundles` 逐卷 `AdoptKitMesh` 5 卷 + 10 绳箍（材质按 `sheet` 选 `DormSuppliesSheet`/`DormSuppliesCotton`，绳用 `DormSuppliesRope`），
  L1790 `ReleaseKitRoot(bundlesKit)`；缺失时 L1791 `GD.PushError`；`BuiltCount += 28`（L1799）不变。
- **`BuildSceneContent` 电池段（L1810，电池循环 L1910-1937）**：`PickupBatteryNode.Configure(...)` 与 `*_Body` StaticBox 碰撞原样；
  删除 `GeometryKit.Cylinder(battery.Name + "_Body_Mesh", ...)` 与 `RotationDegrees=(0,0,90)`，改 L1924
  `InstantiateKitAsset(SiteAssetDir, node, "battery_real_s62", "BatteryKit")`，L1927 `AdoptKitMesh("Body_Mesh", node, batteryMetal)`
  后改名回 `battery.Name + "_Body_Mesh"`，L1930 `ReleaseKitRoot(batteryKit)`；缺失时 L1934 `GD.PushError`；`BuiltCount += 3`（L1936）不变。
- 三处均复用既有 `InstantiateKitAsset/AdoptKitMesh/ReleaseKitRoot` 与 `GeometryKit.Solid` 共享实例；未新增/克隆材质、无贴图。

## 5. 移除的可见代码几何（构造点 + 旧行 → 处置）

| 函数 | 旧节点名（构造点） | 旧行（B3d 基线） | 实例数 | 处置 / 新行 |
|---|---|---|---:|---|
| `BuildFlagpole` | `Pole`（`GeometryKit.Cylinder("Pole", 11f, 0.32f, ...)`，CylinderMesh） | `src/CampusSpike.cs:1632` | 1 | 删除；GLB `Pole` 经 `AdoptKitMesh` 挂回 `Flagpole`（L1655） |
| `BuildFlagpole` | `FlagBall`（`new SphereMesh { Radius=0.12f, Height=0.24f }`） | `:1648-1655`（构造 `:1651`） | 1 | 删除；GLB `FlagBall` 挂 `Flagpole`（L1656） |
| `BuildFlagpole` | `FlagRope`（`GeometryKit.Cylinder("FlagRope", 10.9f, 0.04f, ...)`） | `:1656-1657` | 1 | 删除；GLB `FlagRope` 挂 `Flagpole`（L1657） |
| `BuildDormSuppliesStation` | `DormSupplies_Bundle_0..4`（`new CylinderMesh { 0.17×0.60, RadialSegments=14 }`） | `:1767-1779`（构造 `:1770`） | 5 | 删除；GLB `DormSupplies_Bundle_b` 挂 `DormSuppliesStation`（L1780） |
| `BuildDormSuppliesStation` | `DormSupplies_Bundle_b_Rope_0/1`（`new TorusMesh { inner 0.172 / outer 0.186, Rings=14, RingSegments=6 }`） | `:1785-1797`（构造 `:1788`） | 10 | 删除；GLB 同名绳箍节点挂 `DormSuppliesStation`（L1786） |
| `BuildSceneContent` | `Battery_<Name>_Body_Mesh`（`GeometryKit.Cylinder(..., 0.4f, 0.24f, (0,0.2,0))` + z 90°） | `:1928-1931`（构造 `:1928`） | 4 | 删除；GLB `Body_Mesh` 挂各电池节点并改名回原语义名（L1927-1928） |

> 22 个可见基元实例全部移除（1 + 1 + 1 + 5 + 10 + 4）；旧护栏 `GeometryKit.Box(` 口径不变（34）。

## 6. AUD-526 / P1a 旗杆断言改动证据（先改锁，后删锚点）

- **改动前**（B3d 基线）：
  - `devtools/Audit/SceneWiringAudit.cs:2121-2126`：`pole?.GetNodeOrNull<MeshInstance3D>("Pole")?.Mesh as CylinderMesh`，断言 `Height == 11f && TopRadius == 0.16f`。
  - `devtools/P1aSelfTest.cs:6191-6196`：同款 `CylinderMesh` + `Height == 11f && TopRadius == 0.16f`。
  - `audit_code_geometry.py` SITES 中 `src/CampusSpike.cs:1632` 的 `Pole` 为 `audit_locked`（locks 写明 AUD-526/AUD-527/P1a 6192）。
- **改动后**（`CampusSpike.cs` 改为 ArrayMesh GLB 后）：
  - `SceneWiringAudit.cs:2121-2132`（AUD-526）：`Pole` `Mesh is ArrayMesh`、节点局部位置 `(0,5.5,0)`、
    `GetAabb()` 局部 `min(-0.16,-5.5,-0.16)` / `size(0.32,11,0.32)`（等价旧 r0.16×h11），且 `Flagpole` 仍在 `(-17.5,0,-30)`。
    标签改为「Pole 真模 ArrayMesh 等价包络 0.32×11×0.32（源仓 r0.16×h11）」。
  - `P1aSelfTest.cs:6191-6202`：同款断言（节点路径 `../Campus/SceneProps/Flagpole` 不变）。
  - 未改：AUD-527（`SceneWiringAudit.cs:2128-2131`，`FlagPoleBody` 碰撞计数 ==1）、AUD-527b、P1a `HitsBody(... "FlagPoleBody")`（L6205）、
    P1a 纯摆件零交互计数（L6210-6223，含 `"Flagpole"`）。
- **实测**：`SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48`；`P1A_PASS checks=1332`（总数与基线一致，断言未减少）；
  探针确认 `FlagPoleBody` 唯一碰撞 r0.16×h11、射线命中、零 `Interactable`。

## 7. 审计同步

| 文件 | 改动 | 实测 |
|---|---|---|
| `art/tools/audit_code_geometry.py` | 文件头补 B3d 说明；删除 6 条构造点锚点（`Pole` audit_locked L159-161、`FlagBall` L162-163、`FlagRope` L164-165、`DormSupplies_Bundle_*` L166-167、`_Rope_*` L168-169、`Battery_*/Body_Mesh` L170-171，旧行号）；`CampusSpike.cs` 其后 53 条 CS 锚点整体 **+4 行**重锚（旧 2038→2042 … 8540→8544；分类/批号/锁/描述不变） | `--check` 0 stale / 0 unclassified |
| `art/tools/code_geometry_baseline_v2.json` | `--update-baseline` 重冻：content_sites 70 → **64**；扫描命中 142 → **136**（collision_aux 66、non_collision 70、excluded_infra 6）；CampusSpike visible_model 35→**30**、audit_locked 11→**10**（总计 37→32 / 11→10） | `CHECK_CODE_GEOM_V2_PASS content_sites=64 baseline=64` |
| `art/tools/code_geom_baseline.json`（旧护栏） | **未改**（本次删的 Cylinder/Sphere/Torus 基元不在旧护栏 `GeometryKit.Box(` 口径内，hits 仍 34：CampusSpike 33 + PlayerAvatar 1） | `CHECK_NO_CODE_GEOM_PASS files=2 hits=34 baseline=34` |
| `README.md` | 「剩余代码几何 34 处」段补 B3d（22 个 Cylinder/Sphere/Torus 基元不在旧护栏口径）；B0 全量基线读数更新为 **136 命中 / 64 内容点 / 可见低质 32 / 锁定 10**；执行记录列表加 `B3d-supplies-flagpole-battery.md` | 与 `--check`/旧护栏一致 |
| `devtools/Audit/SceneWiringAudit.cs` / `devtools/P1aSelfTest.cs` | 仅改 AUD-526 与 P1a 6191-6202 旗杆断言（见 §6）；其余断言未动 | `--audit 221/0`、`P1A 1332` |

## 8. 截图对照（归档 `reports/archive/blender-migration/b3d/`）

`b3d/before/` 与 `b3d/after/` 各 12 张 1564×1021 PNG；`b3d/view/` 为 12 组左右并排 `*-before-after.jpg`
（左 before / 右 after）+ `contact-sheet.jpg`（本地取证，gitignored，未入库）。`b3d/after-shot.log` / `b3d/before-shot.log` 记录出图。

- **取证方法**：`--b3d-shot` 为最终接线状态真实渲染；`--b3d-before-shot` 由同一临时工具在同一场景/时刻/机位/光照下，
  仅隐藏新 GLB 视觉节点并在内存换回旧 `CylinderMesh/SphereMesh/TorusMesh` + 原共享材质（等价 B3d 前旧代码几何），不改源码/存档。
  `battery-01-parking` 旧布局电池落在 `Car_6` 车体包络内，before/after 均仅该张临时隐藏 `Car_6` 露出电池（`B3D_SHOT_NOTE` 记录，拍后还原）。
  临时工具 `B3dProbe.cs(.uid)` 与 `DevToolsEntry` 分支收口前已删除/还原。

| 视角（相机 → 目标） | before / after | 观察 |
|---|---|---|
| `supplies-01-overview` `(22.0,1.65,-74.55)→(21.65,0.90,-75.62)` | 同名 before/after | 旧：5 个光滑白/浅蓝圆柱 + 细黑环；新：卷面有布褶/压痕，卷端三层同心卷层，麻绳环有绞股起伏；叠卷坐落关系不变 |
| `supplies-02-east-end` `(23.95,1.30,-75.15)→(21.80,0.95,-75.62)` | 同名 before/after | 从 +X 端看：旧平端面 → 新三层内凹卷层端面 + 绳箍侧影；无破面/漏底 |
| `supplies-03-west-end` `(19.45,1.25,-76.05)→(21.10,0.95,-75.65)` | 同名 before/after | 从 −X 端看同上；桌上桌布/桌腿与签字本未受影响 |
| `supplies-04-stack` `(20.10,1.55,-74.85)→(20.90,1.10,-75.65)` | 同名 before/after | 近景：叠卷底 y1.10 与下层卷顶接触，麻绳压痕/卷层清晰；无悬浮/穿模 |
| `flag-01-full` `(-10.8,1.7,-22.8)→(-17.1,5.6,-30.0)` | 同名 before/after | 全景：旗台/旗面（既有 prop）不变；杆身由等径圆筒改为收分锥杆 + 节段箍，顶球/滑轮组轮廓可读 |
| `flag-02-upper` `(-18.9,8.0,-27.8)→(-17.55,9.2,-30.0)` | 同名 before/after | −X 侧近景：节段箍、顶部滑轮组/吊臂、绞股旗绳（上段自杆身露出）、顶球赤道箍与坠颈；旧为光滑直筒+素球 |
| `flag-03-top` `(-16.15,10.65,-27.75)→(-17.45,10.78,-30.0)` | 同名 before/after | 顶球/杆顶近景：球体+赤道凸带+底颈箍+顶端珠，杆顶承托/颈帽衔接无悬空 |
| `flag-04-base` `(-19.55,1.65,-27.35)→(-17.55,0.85,-29.95)` | 同名 before/after | −X 侧近景：旧直筒插进基座 → 新护圈顶过渡环 + 收分杆身（r0.150 起）+ 检修口盖板/铰链/系绳羊角；基座台阶未动 |
| `battery-01-parking` `(52.42,0.92,-31.58)→(52.0,0.65,-32.0)`（临时隐藏 Car_6） | 同名 before/after | 旧素白横圆柱 → 新环槽套筒 + 双金属箍 + 端盖/正极极柱；位置包络与旧一致 |
| `battery-02-playground` `(-51.58,0.92,-13.58)→(-52.0,0.65,-14.0)` | 同名 before/after | 同上；草地上与旧同锚点，无悬浮/穿地 |
| `battery-03-plaza` `(14.42,0.92,-65.58)→(14.0,0.65,-66.0)` | 同名 before/after | 靠宿舍墙侧放置；环槽与端盖在环境光下清晰，无 z-fighting |
| `battery-04-outsidewest` `(-62.58,0.92,-37.58)→(-63.0,0.65,-38.0)` | 同名 before/after | 墙外窄道处机位；旧素白圆柱 vs 新细节电池，包络/落位不变 |

**视觉检查结论**：未发现旧基元残留、部件跌回原点、悬浮或穿模；被褥卷贴桌/叠放关系、旗杆基座/顶球/旗面位置、电池包络与旧一致；
`FlagBaseMesh`/`FlagCloth` 既有 prop 外观未受影响。

## 9. 性能

`--p22-perf`（Arc 核显 / Vulkan Forward+ / Medium，21:30 机位 `(-14,1.7,-30)`，预热 60 帧 + 8 段交替去漂移；原始日志 `p22-perf-after1..3.log`）：

| 运行 | frame_ms | dc | prim | vram_mb | p1_ms | drift slope |
|---|---:|---:|---:|---:|---:|---:|
| B3d #1 | 25.48 | 688 | 1,346,356 | 1755 | 35.05 | −0.658 ms/段 |
| B3d #2 | 26.43 | 688 | 1,346,356 | 1755 | 55.90 | +0.324 ms/段 |
| B3d #3 | 29.05 | 688 | 1,346,356 | 1755 | 34.16 | +0.644 ms/段 |
| B3c #3 参照 | 28.93 | 688 | 1,344,300 | 1755 | 36.05 | −0.778 ms/段 |

- **dc 持平 688**；显存持平 **1755 MB**（无新贴图，images=0，仅网格缓冲）；三角面 +2,056（+0.15%，1,346,356 vs 1,344,300，
  与新增 20,324 tris 中落入该机位视锥的部分一致）；帧时 25.48–29.05 ms 落在既有波动区间，无回归迹象。
- 这些 ArrayMesh 不经 `VisualMeshBatcher` 合批；最坏情况三组 22 个 ArrayMesh 全部进入视锥时理论上限 +22 dc
  （旧 22 个基元在旧路径下部分可合批），属 B3b/B3c 后同口径成本；p22 机位读数无可见影响。

## 10. 遗留风险 / 注意

1. **`Battery_Parking` 落在 `Car_6` 车体内（旧布局，未改红线）**：`Battery_Parking (52,0.45,-32)` 与 `Car_6 (51.6,0,-32.5)`
   车体包络重叠；旧代码几何同样在此处。下向射线从车顶外会先命中 `Body_Body`（车碰撞），从 `y+0.34`（0.79）起测才命中
   `Battery_Parking_Body`；`battery-01-parking` 截图因此对 before/after 均临时隐藏 `Car_6` 取证。若后续批次允许挪电池位置
   （如 B4 场景整理），需同步更新坐标与审计/截图；本批按「保留根坐标」未动。
2. **`FlagRope` 下段埋入锥杆**：保留旧锚点 `(-0.11,5.45,0)` / r0.02 / h10.9；新锥杆底部 r0.150 → 顶部 r0.062，绳下段在
   粗杆段内部、约 y≳5 起从 −X 侧露出（`flag-02-upper` 可读绞股绳），不改锚点。若需整根外露旗绳，需调整旗绳锚点或改杆型，超出本阶段红线。
3. **被褥卷 AABB 收在旧包络内但非逐轴等大**：布褶相位使最大半径 0.170 只出现在部分方位，局部轴覆盖约 96%–99%（探针按
   「⊂ 旧包络 ±2mm 且每轴 ≥92%」通过）；卷长/叠放接触高度与旧一致，无穿桌/悬空。
4. **`export_kit.py` 新增 `--keep-single-name`**：仅 `battery_real_s62` 使用（单 mesh 套件保留 `Body_Mesh` 节点名）；默认行为不变，
   既有资产不受影响；`check_glb` 对 bundles/battery 的 PIVOT 预期 FAIL 属多件/锚点套件口径（B3b/B3c 同例），报告不写作全绿。
5. **临时取证工具已清、DevToolsEntry 已还原**：`B3dProbe.cs(.uid)` 删除、`git diff -- devtools/DevToolsEntry.cs` 为空；
   `after-probe.log`/`before-shot.log`/`after-shot.log` 为清理前最终接线态的本地归档（gitignored）。
6. **gdUnit4 打包**：本次标准命令直接 4/4（热缓存），新增 3 个 GLB 后冷缓存环境仍可能超过默认 `CompileProcessTimeout=120000ms`
   （B3c 注记/临时 runsettings 预热方案仍适用）。
7. **审计锚点易碎**：`audit_code_geometry.py` 按 file+line 精确锚定；当前 v2 基线 content_sites=64 / hits=136、旧护栏 hits=34；
   B3d 后任何改动 `CampusSpike.cs` 行数的批次必须重锚并跑 `--check`。
8. **工作区状态**：保留 B0/B1/B2/B3a/B3b/B3c 未提交改动 + B3d 新增/修改：`src/CampusSpike.cs`、`art/tools/audit_code_geometry.py`、
   `art/tools/code_geometry_baseline_v2.json`、`art/tools/export_kit.py`、`README.md`、
   `art/tools/build_{dorm_supplies_bundles,flagpole_real,battery_real}_s62.py`、
   `art/src/{dorm/dorm_supplies_bundles_s62,prop/flagpole_real_s62,site/battery_real_s62}.blend`、
   `assets/art/models/{dorm/dorm_supplies_bundles_s62,prop/flagpole_real_s62,site/battery_real_s62}.{glb,glb.import,colliders.json}`、
   `reports/archive/blender-migration/B3d-supplies-flagpole-battery.md`、`reports/archive/blender-migration/b3d/**`；
   `devtools/Audit/SceneWiringAudit.cs`、`devtools/P1aSelfTest.cs` 仅含本批旗杆断言改动（连同此前批次未提交改动）；**未 commit / 未 push**。

## 11. 可重现命令（Blender 5.3 / Godot 4.7.2 mono，仓库根执行）

```powershell
# 建模 + 导出（--no-tex，运行期 GeometryKit 共享材质；电池单 mesh 保留 Body_Mesh 节点名）
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P art\tools\build_dorm_supplies_bundles_s62.py -- --out art\src\dorm\dorm_supplies_bundles_s62.blend
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b art\src\dorm\dorm_supplies_bundles_s62.blend -P art\tools\export_kit.py -- --out assets\art\models\dorm --only dorm_supplies_bundles_s62 --no-tex
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P art\tools\build_flagpole_real_s62.py -- --out art\src\prop\flagpole_real_s62.blend
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b art\src\prop\flagpole_real_s62.blend -P art\tools\export_kit.py -- --out assets\art\models\prop --only flagpole_real_s62 --no-tex
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P art\tools\build_battery_real_s62.py -- --out art\src\site\battery_real_s62.blend
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b art\src\site\battery_real_s62.blend -P art\tools\export_kit.py -- --out assets\art\models\site --only battery_real_s62 --no-tex --keep-single-name
$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"; $env:PATH = "$env:DOTNET_ROOT;$env:PATH"
godot --headless --path . --import

# 验收
python art\tools\check_glb.py assets\art\models\prop\flagpole_real_s62.glb --max-tris 6000 --require-mesh Pole --require-mesh FlagBall --require-mesh FlagRope
python art\tools\check_glb.py assets\art\models\site\battery_real_s62.glb --max-tris 3000 --require-mesh Body_Mesh
python art\tools\check_glb.py assets\art\models\dorm\dorm_supplies_bundles_s62.glb --max-tris 14000 --require-mesh DormSupplies_Bundle_0 --require-mesh DormSupplies_Bundle_4 --require-mesh DormSupplies_Bundle_4_Rope_1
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