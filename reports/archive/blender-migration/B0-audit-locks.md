# B0 · 审计锁清单（改造前必须先改的断言）

> 生成日期：2026-12-22 · 第 0 批（视觉几何审计基线冻结与护栏升级）
> 配套：`B0-visual-geometry-baseline.md` / `B0-visual-geometry-baseline.json` / `art/tools/audit_code_geometry.py`
>
> **用途**：后续 B1–B5 把代码几何迁成 Blender GLB 时，先按本清单改**会变红的断言**，再动几何。
> 纪律沿用 `PIPELINE.md §9`：**按实测值改判据并在文案写实测值，禁止 skip / 放宽 / 注释掉断言**，
> 碰撞、语义区、锚点、灯光节点、交互脚本一律不动。

## 0. 批次与锁等级

| 批次（建议） | 范围 | 主要涉及的可迁项 |
|---|---|---|
| **B1** | 校门 / 围墙外环 / 南缘 / 操场 / 停车场 / 广场 / 湖 / 校门地坪 | `SouthGate_PostL_Lamp`、`Slab`(ParkingPad)、`Pillar`(SouthGate_PostL/NamePylon)、`Path_TB2/TB3`、`Tread_*`、`Apron_*`、`Weed_/Blade_`、`Pebble_*`、`SouthEdge*`、`Outside_*_Mesh`、`Track_*`、`Field`、`TrackArc_*`、`ParkingLot/Surface`、`Vis_GateApron*`、`Plaza*`、`WaterSurface`、`Reed_*`、`Rock_*` |
| **B2** | 建筑外立面与楼壳 | `DrainPipe_*`、`Pillar_<index>_<p>`（教学楼门廊柱）、`Vis_WingGlassPane/SideGlass/TeachLinkGlass`、`WGlowT_W*`、食堂 7 樘旧窗批次（`AddWindowBatch`）、`DormitoryBuilding` 外壳（SurfaceTool）、`Canteen_RoofTrim` / `DormitoryBuilding_RoofTrim`、`WGlowD_*` / `WGlowT_*` / `DuskPane_*`（先改锁） |
| **B3** | 宿舍室内 | `Dorm2F_Slab_*`、`Step_1..11`、`StairRampVis`、`Dorm1F_Floor`、`Teach1F_Floor`、`DormitoryBuilding` 外壳（与 B2 协同）、`DormSupplies_Bundle_*` / `_Rope_*` |
| **B4** | 场景道具 / 交互点 / 室内小件 | 早餐窗口 `FrameMesh/SvcWin_*`、`HelpSource` 的 `PostMesh/Cab_Skirt/Cab_Cap`、`Rec_*` 的 `SpotPost/PostMesh`、`Flagpole` 的 `Pole/FlagBall/FlagRope`、`Battery_*_Body_Mesh`、`Vis_Hydrant_*`、室内门卫四件套、`ClassroomTeacherCup`、`ClassroomUmbrellaShaft` |
| **B5** | 角色 / 兜底 / 遗留清理 | `PlayerAvatar` 程序化替身（Cuff/Limb/Box/Sphere）、`AddPantsStripe` 重建、人群/NPC 缺盘兜底、`UniformVariants.Rebuild`、`Building()` 死分支、`SouthGate_BeamMesh` 隐形贴图载体、`StairRampVis` 隐藏占位；`DelusionSystem` 特效是否资产化另议 |

锁等级：

- **P0 硬锁（先改断言才能迁）**：断言按 **Mesh 类型**（`BoxMesh` / `CylinderMesh` / `ArrayMesh`）或 `BoxMesh.Size` 读尺寸，换 GLB 必红。
- **P1 名称/数量锁**：按节点名、前缀计数、直接路径取值；只要 **保名 / 保数量 / 保父级** 就能过，但迁移方案必须逐条对账。
- **P2 行为/材质锁**：按名找节点（`DayNightLighting` / `P22GateShot`）、共享材质身份（`AUD-541`）、贴图使用账（`AUD-402/552`）、合批跳过规则（`VisualMeshBatcher`）。
- **P3 计数门禁**：`BuiltCount` / P1a checks / audit checks / `check_no_code_geom` 基线。

---

## 1. P0 硬锁：按 Mesh 类型 / 代码几何形态断言

| # | 断言位置（文件:行） | 锁定对象 | 判据摘要 | 影响批次 | 修改风险 | 建议 |
|---|---|---|---|---|---|---|
| 1 | `devtools/Audit/SceneWiringAudit.cs:1569-1575`（AUD-412） | `WGlowT_0`、`WGlowT_1`、`WGlowD_0`、`WGlowD_1` | `glow?.Mesh is not BoxMesh` → 4 件必须都是 `BoxMesh` | B2（WGlow） | **高**：换 GLB 立刻红；`art/tools/build_bulb_s44.py:10-11` 已记录 S44 因此不敢动窗光片 | 保持代码 `BoxMesh`（B0 已归 `audit_locked`）；若必须资产化，须把判据改为「Mesh 为 ArrayMesh 且 `MaterialOverride` 为 `WindowGlowLit/WindowGlowDorm` 共享发光材质、尺寸/位置不变」，并同步 `P1aSelfTest.cs:4140-4142` 路径与 B2 机位 |
| 2 | `devtools/Audit/SceneWiringAudit.cs:1689-1703`（AUD-430） | `Canteen_RoofTrim`、`DormitoryBuilding_RoofTrim`（`Teaching` 已改判 `Teach1F_ShellSlabEdges` 资产在位） | `slab?.Mesh is not BoxMesh slabMesh \|\| slabMesh.Size.Y > 0.7f`；且 `ParapetCap_<tag>_F.Position.Y + 0.03 > 屋脊` | B2（Canteen / Dorm roof） | **高**：读 `BoxMesh` 与 `Size.Y`，GLB 直接红；`art/tools/build_parapets_s34.py:6,32` 也依赖 `ParapetCap_<tag>_F.Position.Y`（节点 translation 保留） | 保留代码薄板（归 `audit_locked`），或在资产化时把判据改为「`Mesh.GetAabb().Size.Y ≤ 0.7` + 压顶节点 translation 保留」，并重跑 `--audit` |
| 3 | `SceneWiringAudit.cs:880-893`（AUD-282） | `Dorm2F_Slab_N/S/W/E` | 4 块楼板 `Mesh is BoxMesh` 且 `BoxMesh.Size` 与 `_Body` 的 `BoxShape3D.Size` 逐块相等、板面 `y=3.0` | B3 | **高**：`BoxMesh.Size` 直读 | 资产化时改读 `vis.Mesh.GetAabb().Size`（与 S43 的 `Mesh.GetAabb()` 先例同口径），保留 `_Body` 碰撞盒不变；同步 `P1aSelfTest.cs:6331-6345` 的 `FloorCovers/FloorTop/IsTerrazzoFloor`（依赖 `BoxMesh` 尺寸与 `MaterialOverride` 共享材质） |
| 4 | `SceneWiringAudit.cs:895-904`（AUD-283） | `Dorm2F_Stair/Step_1..11` | `CountByPrefix(Stair, "Step_") == 11` 且 `Step_1/Step_11` 的 `BoxMesh.Size`（run 0.28 / 宽 1.2）、第 11 级顶 2.75 | B3 | **高**：读 `BoxMesh.Size` + 前缀计数 | 资产化保留 11 个可见节点名 `Step_1..11`，判据改 `Mesh.GetAabb().Size`；同步 `P1aSelfTest.cs:6596-6597`（`CountByPrefix(Step_)=11`） |
| 5 | `SceneWiringAudit.cs:922-930`（AUD-284） | `Dorm2F_StairRamp`（碰撞）与 `Dorm2F_Slab_W/E/N/S` 读 `BoxMesh` 反算楼梯井开口 3.08×1.4 | 读 4 块楼板的 `BoxMesh.Size` 反算开口；`ramp.RotationDegrees.Z ∈ (40,45)` | B3 | 中：若楼板改 GLB，开口反算失效 | 改读 `Mesh.GetAabb()`；碰撞 `Dorm2F_StairRamp` 不动 |
| 6 | `SceneWiringAudit.cs:3312-3324`（AUD-611/612/613） | `PlazaApron`、`PlazaRing`、`PlazaTerrazzoInner` | 3 件均须 `Mesh is CylinderMesh`；`TopRadius*2` 分层直径递增；`Position.Y` 抬升 | B1 | **高**：类型 + `TopRadius` 直读 | 先改判据为「Mesh 为 ArrayMesh 且 `Mesh.GetAabb()` 直径递增 / 顶面抬升」，或保留代码圆柱（归 `audit_locked`）再单独立项 |
| 7 | `SceneWiringAudit.cs:2094-2099`（AUD-526）+ `P1aSelfTest.cs:6191-6196` | `Flagpole/Pole` | `Pole.Mesh as CylinderMesh`，`Height == 11f && TopRadius == 0.16f` | B4 | **高**：P1a 与 AUD 双处同判 | 资产化时把 P1a/AUD 改为 `Mesh.GetAabb()` 高 11 / 直径 0.32 + 节点在 `Flagpole/Pole`；碰撞 `FlagPoleBody` 不动 |
| 8 | `SceneWiringAudit.cs:3340-3347`（AUD-730） | `Lake/WaterSurface` | `water?.Mesh is CylinderMesh wm`，`Height=0.1`、`TopRadius=14`、顶面 `y=0.35` | B1 | **高**：类型 + 半径直读；`P1aSelfTest.cs:4362-4375` 还读 `MaterialOverride` 做 UV 漂移与 tint | 水面 shader/UV 漂移口径不动；若要资产化，改为 AABB 尺寸 + 保留 `MaterialOverride` 共享材质 `LakeWater` |
| 9 | `P1aSelfTest.cs:6295-6304`（复验#6） | `Dorm1F_Floor`、`Teach1F_Floor` | `dormFloor.Mesh is BoxMesh`、`teachFloor.Mesh is BoxMesh` | B3 | **高**：P1a 直接断言类型 | 改判为 `Mesh != null` + `Mesh.GetAabb().Size` 覆盖/板面高度（`FloorTop`/`FloorCovers` 改读 AABB），保留零碰撞/共享 `Dorm1FFloor`/`Teach1FFloor` 材质断言（`P1aSelfTest.cs:6318-6328`） |
| 10 | `P1aSelfTest.cs:4162-4177` | `ExtFog_Ground_Playground/DrawPass1` | 强转 `(PlaneMesh)fogParticles.DrawPass1`，校验 `Orientation == Y`、材质 alpha/sprite | B5/保留 | 中：特效面片若换类型会红 | **保留**代码 PlaneMesh（B0 归 `intentional_effect`），未列为迁移对象 |
| 11 | `SceneWiringAudit.cs:1756-1775`（AUD-433/434） | `GuardRoom_Shell`（`gate_house.glb` 主 mesh，不是代码几何） | `shell?.Mesh is ArrayMesh && shellShape?.Shape is ConcavePolygonShape3D` + 门洞体素净空 | 门卫室（已资产化，参考先例） | 低 | 后续动门卫室时保持 `gate_house.glb` 主 mesh 命名 `GuardRoom_Shell` 与 ConcavePolygon 碰撞 |

> 另有 `SceneWiringAudit.cs:1328`（AUD-726）「S15 四视觉节点无 BoxMesh 残留」只在
> S15 场地节点上判；`SceneWiringAudit.cs:3220-3250`（AUD-727 围墙 Box 残留=0）针对围墙，
> 均已是资产化后的判据，B1 改场地/围墙时不要回退成代码盒。

---

## 2. P1 名称 / 前缀计数 / 数值锁（逐项）

> 计数助手：`SceneWiringAudit.cs:3474 CountByPrefix`、`:3432 CountMatching`、`:3410 CountCollidersUnderPrefixes`、
> `:3512 FindNodeByName`；`P1aSelfTest.cs:6265 CountByPrefix`、`:6142 HitsBody`。

| 断言（文件:行） | 锁定对象 / 计数 | 判据 | 影响批次 | 风险与建议 |
|---|---|---|---|---|
| `SceneWiringAudit.cs:1566-1567`（AUD-411） | `WGlow` 全树按名包含计数 = 25 | 宿舍 2 + 主楼 14 + 两翼 9 | B2 | 资产化必须保 25 个带 `WGlow` 名称的节点；`WGlowT_W*`（9 片）与 `WGlowD/T` 同批 |
| `SceneWiringAudit.cs:1585-1590`（AUD-421/422） | `Parapet_`=8、`ParapetCap_`=8 | 食堂 4 + 宿舍 4；教学楼由 `teach_slab_edges` 承担 | B2 | 已资产化（挂 `ParapetCap_<tag>_F` 的 translation 被 AUD-430 读），改楼壳时保留节点名/translation |
| `SceneWiringAudit.cs:1591-1595`（AUD-423/424） | `PlinthBand_` 前缀（教学楼资产在位）；`DrainPipe_`=6 | 3 栋×2 根雨水管 | B2 | 雨水管资产化须保 6 个 `DrainPipe_<tag>_L/R` 节点名与 3 栋位置 |
| `SceneWiringAudit.cs:1597-1605`（AUD-425/426/427） | `RoofTank`=9、`RoofAntenna_`=0、`DoorCanopy_`=3、`PorchLintel_`=2 | 屋顶/雨棚/压梁（均资产） | B2/B3 | 保持前缀与数量 |
| `SceneWiringAudit.cs:1708-1710`（AUD-431） | `SouthGate_PostL`、`SouthGate_PostR`、`SouthGate_Beam` 节点在树 | 只查节点存在（PostR/Beam 是空 `Node3D`，另有 `SouthGate_PostR_Collider` / `SouthGate_Beam_Collider` StaticBox） | B1 | `SouthGate_PostL` 由 `Pillar()` 代码盒生成（B0 记录为 visible_model ×2 含 NamePylon）；资产化保留同名节点即可。`SouthGate_BeamMesh`（Visible=false，GateConcrete 贴图载体）不要误删 |
| `SceneWiringAudit.cs:1713-1721`（AUD-432/615） | `CountMatching(Lamp_, _Head)`=21；`PostBody`=21 | 路灯 21 盏（P17 已资产化，灯头/玻璃 `Lamp_*_Glass`） | 非本批 | 勿动路灯命名；`Lamp_<NN>_Pool`（19 片光斑）由 `DayNightLighting` 按 `_Pool` 收集（见 §3） |
| `SceneWiringAudit.cs:3281-3293`（AUD-601~606） | `Tread_`=4、`Apron_`=4、`Weed_`=120、`Blade_`=360、`Pebble_`=60；且 `Tread_/Apron_/Weed_/Blade_/Pebble_` 零碰撞 | 墙外环土路/散水/杂草/碎石 | B1 | **高**：`Weed_`/`Blade_` 是 120×3 个 UnitSphere 实例（B0 新发现）；资产化可改 MultiMesh，但必须保 `Weed_*`（簇）120 / `Blade_*` 360 / `Pebble_*` 60 的名称与数量 |
| `SceneWiringAudit.cs:3295-3303`（AUD-607） | `Outside_S/N/W/E` 必须是 `StaticBody3D` 且 `CollisionShape3D.Shape is BoxShape3D` | 碰撞土带（视觉 `Outside_*_Mesh` 是兄弟节点） | B1 | `AddBand` 的 `GeometryKit.Box(name+"_Mesh")` 可资产化；`Outside_X` 碰撞体与 `BoxShape3D` 尺寸不动 |
| `SceneWiringAudit.cs:3141-3153`（AUD-617/617c/617d） | `Playground` 子树：`Track_`=4、`TrackArc_`=12、`TrackArcP_`=12、`Field`=1 | 操场直段/弧段/草皮；分道线 `TrackLine_Field` 36 实例；球门 `Goal_Field` 2 实例 | B1 | `Track_*` 4 条、`TrackArc_*` 12 段 + 12 个 `TrackArcP_*` 旋转组、`Field` 唯一；资产化保持前缀/数量/父子关系（`TrackArc` 依赖 pivot 旋转） |
| `SceneWiringAudit.cs:3169-3181`（AUD-618/618b/618c） | `ParkingLot` + `ParkingStall_Field` 12 实例 + 足迹 31.4×22.2 + `ParkGate_`=4 | 车位/挡车器/道闸已资产化 | B1 | `ParkingLot/Surface` 是代码盒（B0 visible_model），改资产后保持 `ParkingLot` 节点与车位/道闸子树不动 |
| `SceneWiringAudit.cs:3325`（AUD-614） | `Plaza*` 子树零碰撞 | 广场铺装纯视觉 | B1 | 改广场环盘时不要挂碰撞 |
| `SceneWiringAudit.cs:3335-3367`（AUD-729/731） | `Lake` 位置 `(-6,0,-102)`；`DormitoryBuilding.GetAabb()` 算驳岸净空 ≥0.3m | `DormitoryBuilding` 必须是 `MeshInstance3D` 且从局部 mesh AABB + 全局平移得足迹 x∈[6,26]、z∈[-91,-79] | B2/B3 | 宿舍楼壳资产化可过：保留节点名 `DormitoryBuilding`、原点/平移不变、网格 AABB 覆盖同尺寸（注意 `GetAabb()` 取 mesh 局部 AABB，若 GLB 带额外子节点需确认） |
| `SceneWiringAudit.cs:1658-1661`（AUD-710） | `Vis_Tree_`=10 | 10 棵校园树（B0 中树干 `TrunkBody` 已是 StaticBox 碰撞、树本体 veg 资产） | B1 注意 | 不要新增/删除 `Vis_Tree_*` 节点 |
| `SceneWiringAudit.cs:1668-1670`（AUD-712） | `Vis_Hydrant_`=2 零碰撞 | 2 个消防栓（B0：`Vis_Hydrant_*/Body`+`/Cap` 是 4 个代码圆柱） | B4 | 资产化保持 `Vis_Hydrant_00/01` 两个根名、零碰撞 |
| `SceneWiringAudit.cs:1649-1654`（AUD-707） | `Vis_WinGlassBatch` 7 / `Vis_WinFrameBatch` 42 / `Vis_WinSillBatch` 7（食堂旧三批）；教学窗 84（框）/76+8（玻璃）；宿舍 20+20 | 食堂 7 樘仍走 `AddWindowBatch` 的 `BoxMesh(1³)` MultiMesh 模板 | B2 | 食堂窗资产化必须同步改 `AUD-707` 的 7/42/7 实例数口径（改为新 MultiMesh 实例数），`AUD-708` 零碰撞不变 |
| `SceneWiringAudit.cs:1655-1656`（AUD-708） | `Vis_Win*`、`Vis_TeachWin*` 零碰撞 | 立面开窗纯视觉 | B2 | 两翼玻璃 BoxMesh 换资产时保持零碰撞/前缀 `Vis_Win*`（或改判据覆盖新前缀） |
| `SceneWiringAudit.cs:1728-1751`（AUD-616） | `Lamp_06_Glass`、`Lamp_17_Glass` 坏灯白名单 | 19 亮 / 2 坏 | 非本批 | 勿动路灯玻璃命名 |
| `SceneWiringAudit.cs:2079-2092`（AUD-522/523/524/525） | `Bench_`=6、`TrashCan_`=5 及首件坐标 | 长椅/垃圾桶（已资产化） | B4 注意 | 改动场景道具别影响这些根名 |
| `SceneWiringAudit.cs:2101-2110`（AUD-527/527b） | `SeatBody`=6、`TrashBody`=5、`FlagPoleBody`=1；`SitSpot_`=2 | 唯一碰撞体口径 | B4 | 旗杆资产化时 `FlagPoleBody` 碰撞（CylinderShape3D r0.16 h11）原位保留 |
| `SceneWiringAudit.cs:3208-3230`（AUD-620~620f/727/728） | 围墙：`WallCollider_`=9、`WallBreach_`=4、`Pillar_*_Field` 16/16/17/17、`Wall_*` 视觉 glb 无 Box 残留 | 围墙/缺口已资产化 | B1 注意 | 勿把 `Pillar_<index>_<p>`（教学楼门廊柱，B2）与围墙 `Pillar_S_Field` 混淆；两套命名空间不同 |
| `SceneWiringAudit.cs:1838-1840`（AUD-452/453） | 教学楼前步道 `Path_Teaching`（Asset/SiteTiles 铺装）+ `Path_` 前缀零碰撞 | `Path_` 前缀同时命中 `Path_TB2`/`Path_TB3`（B1 可见盒） | B1 | 改 `Path_TB2/TB3` 时保持 `Path_*` 零碰撞 |
| `P1aSelfTest.cs:5903-5946` | `Rec_Basketball/Running/Reading/Store`、`SpotPost`、`PostShape` 射线命中 0.3×2.0×0.3 | 活动点 4 处：节点位置/kind/id/文案 + 立柱射线命中 | B4 | 立柱视觉盒（`SpotPost/PostMesh`）可资产化，但 `SpotPost` StaticBody3D、`PostShape` BoxShape3D 尺寸/位置不动（P1a 5944 用 `HitsBody(..., "SpotPost")`） |
| `P1aSelfTest.cs:2038-2043` | `NPC_Logistics`、`DormSupplies_Desk_0_Top` | 领被褥摊桌节点（已资产化 `dorm_supplies_station.glb`） | B4 | 被褥卷/绳箍（B0 visible_model）资产化时勿动 `DormSupplies_Desk_0_Top` 节点 |
| `P1aSelfTest.cs:6295-6346`（复验#6/#7） | `Dorm1F_Floor`、`Teach1F_Floor`、`Dorm2F_Slab_*` 在树 + 覆盖点 + 材质 `Dorm1FFloor`/`Dorm2F_Slab_*_Mat` 为 Terrazzo 共享材质 | 见 §1 #9；`IsTerrazzoFloor` 还断言 `AlbedoColor (0.92,0.90,0.86)` | B3 | 改资产后共享材质身份/颜色不能变（`GeometryKit.Textured` 缓存） |
| `P1aSelfTest.cs:6591-6635`（DORM2F_WALK） | `Dorm2F_Slab_E_Body`、`Dorm2F_StairRamp`、`Step_`=11、4 段真实物理走点 | 行走路线依赖楼板碰撞（`_Body`）与斜面碰撞 | B3 | 视觉资产化不动 `_Body` / `Dorm2F_StairRamp`；`DORM2F_WALK ... waypoints=4/4` 必须保持 |
| `P1aSelfTest.cs:4362-4375` | `Lake/WaterSurface` 的 `MaterialOverride` `StandardMaterial3D`：`Uv1Offset` 漂移（x/y=0.35）与 tint `(0.95,0.98,1)` | 直接路径 `../Campus/Lake/WaterSurface` | B1 | 水面节点名/路径/共享材质不动；B0 已列为 `audit_locked` |
| `P1aSelfTest.cs:4226-4229` | `../Campus/SouthGate_PostL_Lamp` 的 `MaterialOverride` 为 `StandardMaterial3D` 且 `EmissionEnabled` | 门柱灯常亮（防被路灯收集劫持） | B1 | 资产化时保留节点名 + 自发光共享材质（`GatePostLampGlow`） |
| `P1aSelfTest.cs:6191-6196` + `SceneWiringAudit.cs:2094-2099` | `Flagpole/Pole` CylinderMesh r0.16 h11；位置 `(-17.5,0,-30)` | 见 §1 #7 | B4 | 先改两处断言再资产化 |
| `P1aSelfTest.cs:2042-2043` | `DormSupplies_Desk_0_Top`（资产） | 已资产 | B4 | 见上 |

---

## 3. P2 行为 / 材质 / 贴图账锁

| 锁（文件:行） | 锁定对象 | 说明 | 影响批次 | 建议 |
|---|---|---|---|---|
| `src/CampusSpike.cs:2967,2971,6105` + `SceneWiringAudit.cs:1566,1569-1575`（AUD-411/412） | `WGlowD_0/1`、`WGlowT_0..13` | 名称前缀 `WGlowD`/`WGlowT` 是昼夜分组凭证；`SceneWiringAudit.cs:1580` 附近注释与 `CampusSpike.cs:2842-2844` 写明「WGlow 是分组凭证」 | B2 | 保名、保 25 件总数；`WGlowT_0` 必须是 `TeachingScaleRoot` 直接子节点（`P1aSelfTest.cs:4140-4141`） |
| `src/World/DayNightLighting.cs:66-68,344-370` | 按名包含 `WGlowD` / `WGlowT` / `WGlowG` 收集窗光 | `CollectWindowGlowRecursive` 遍历全树；改节点名/移出树会导致夜景窗光不亮（P1a 4232/4262 会红） | B2 | 资产化/重命名时保持名字包含 `WGlowD`/`WGlowT` 且节点在树可见切换逻辑不变 |
| `src/World/DayNightLighting.cs:556-565` + `devtools/P22GateShot.cs:1370,1774` + `src/Core/WindowLightRules.cs:59` | `DuskLitWindows` 组（含 `DuskPane_*` 5 片） | 17:50 前后黄昏亮窗，按名查找 `DuskLitWindows` 切 `Visible`；P22 `--p22-duskpair` 取证依赖 17:59/18:00 严格重合（组名 `DuskLitWindows` 被 `FindChild`） | B2 | 组名、与 `WGlowT` 同坐标同尺寸、18:00 切换点不能变；与 WGlow 同批迁移 |
| `src/VisualMeshBatcher.cs:39-46` | `WGlow*` 前缀跳过合批；只合 `PrimitiveMesh` | `WGlow*` 必须保持「父节点直接子节点、单 surface、非 GLB（PrimitiveMesh）」才不会丢灯；GLB（ArrayMesh）一律不合批 | B2 | 若把两翼玻璃/亮窗换 GLB：玻璃会脱离合批（dc 上升），亮窗 GLB 也不会被合批；须在方案里记 dc 影响并改本注释/口径 |
| `SceneWiringAudit.cs:2190-2222`（AUD-541 / AUD-706） | 应合批集合全部 `GeometryKit` 共享材质；`TeachingBuilding`/`Canteen`/`DormitoryBuilding` 三栋楼壳 `MeshInstance3D` 且 `MaterialOverride is ShaderMaterial` | 新资产必须走 `GeometryKit.SharedClone/AtlasAsset/PngAsset/SharedShader` 等共享缓存；楼壳节点名 + 共享 `BuildingWall` ShaderMaterial 必须保留（`CampusSpike.cs:930,943,950`） | B2/B3 | 资产材质统一 `SharedClone/AtlasAsset`；`DormitoryBuilding` 外壳换 GLB 后仍挂 `dormWall` 共享 ShaderMaterial |
| `SceneWiringAudit.cs:1182-1253`（AUD-401/402）+ `:2354-2358`（AUD-551/552） | 11 张程序化贴图 + 6 张 CC0 贴图必须实际被 Mesh 使用；`GateConcrete`（`Cc0SurfaceTextures.Concrete030`）由 `SouthGate_BeamMesh`（Visible=false）承载 | `CampusSpike.cs:853-858` 明写「用不可见梁体承载材质，可见网格保持为空」 | B1/B5 | `SouthGate_BeamMesh` 不可删；若资产化 `Vis_GateApron*` 等使用一次性材质，核对 `AUD-402/552` 使用账 |
| `src/CampusSpike.cs:6859-6897` + `SceneWiringAudit.cs:3353` | `DormitoryBuilding` 外壳（`BuildingWithDoor` 的 SurfaceTool 输出 ArrayMesh + `ConcavePolygonShape3D` 碰撞） | 碰撞三角面红线不动（`PIPELINE.md §8`：只换视觉）；`AUD-706` 要节点名+共享材质；`AUD-731` 读 `dormShell.GetAabb()` | B2/B3 | 视觉外壳资产化保留节点名 `DormitoryBuilding`、共享 `BuildingWall` 材质、局部 AABB 等于 20×12×12（x∈[6,26], z∈[-91,-79]）；碰撞体 `DormitoryBuilding_Collider` 三角面不动 |
| `src/CampusSpike.cs:6169-6182` | `DuskLitWindows` 组不进 `WGlow` 计数；名 `DuskPane_<i>` | 见上 | B2 | 保名/保组 |
| `src/Pressure/DelusionSystem.cs:304-320,357-375` | 臆想黑影/假门临时节点（`DelusionFigure`/`DelusionDoor`） | 运行时随机生成、带 `Area3D` 凝视判定、`DelusionFade` 自动销毁；无审计按名断言 | B5/保留 | B0 归 `intentional_effect`：建议保留代码基元（临时特效），不排入资产批次 |

---

## 4. P3 计数与门禁锁

### 4.1 `BuiltCount` 与 `SPIKE_PASS built=`

- 字段：`src/CampusSpike.cs:22` `public int BuiltCount { get; private set; }`；打印：`devtools/SpikeSelfTest.cs:117` `SPIKE_PASS built={_main.BuiltCount} ...`；`CampusSpike.cs:442` `SPIKE_BUILT nodes=...`。
- 当前基线（2026-12-22 实测）：**`SPIKE_PASS built=1818 waypoints=5 walked=101.4m ... on_floor=True`** + `DORM2F_WALK 4/4` + `P1A_PASS checks=1331`（`README.md:13` 同值；`PIPELINE.md §9` 的 `built=1979 / checks=1091 / 596` 为旧值，已过时）。
- **没有 xUnit/P1a 硬断言 `BuiltCount == 1818`**：`verify.ps1:128` 只正则检查 `SPIKE_PASS built=\d+`，但 `README` 与各批报告以 `built=` 数值对账，且 `--p1a`/`--audit` 的 `checks` 数值也在 `verify.ps1`/CI 里只查 PASS 行（`verify.ps1:129,147`）。
- 风险与建议：
  - 迁移时**保持每个 `BuiltCount += N` 的计件语义不变**（资产化通常仍加同一数值；`CampusSpike.cs` 里大量 `BuiltCount += 4 + 2 + 2 + 2`、`+= 28`、`+= 120 + 360` 等与代码件数绑定）。若必须改（如 120 簇+360 叶改 MultiMesh 计 2），在批次报告写明新实测值并更新 `README.md:13`，但**不降低断言**；
  - 每个含集成批次跑 `--headless --quit-after 30000` 记录新的 `built=` 与 `P1A_PASS checks=`。

### 4.2 P1a / 场景审计 checks 基线

| 门禁 | 当前基线（B0 实测） | 命令 | CI/verify 判定方式 |
|---|---|---|---|
| build | 0 error / 30 warnings（全为 `addons/dialogue_manager`） | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` | 退出码 0（`verify.ps1:46-49`） |
| xUnit | **772/772** | `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | 退出码 0 |
| gdUnit4Net | **4/4**（1 纯逻辑 + 3 运行时冒烟） | 设 `GODOT_BIN` 后 `dotnet test tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj` | 退出码 0 |
| 代码几何（旧） | `CHECK_NO_CODE_GEOM_PASS files=2 hits=44 baseline=44` | `python art\tools\check_no_code_geom.py` | 退出码 0（CI `.github/workflows/ci.yml:105`、`verify.ps1:61-63`） |
| 本地路径 | `CHECK_LOCAL_PATHS_PASS files=2665` | `python tools\check_local_paths.py` | 退出码 0 |
| headless 自检 | `SPIKE_PASS built=1818 waypoints=5 walked=101.4m`、`DORM2F_WALK 4/4`、`P1A_PASS checks=1331` | `& $godot --headless --path . --quit-after 30000` | `verify.ps1:128-131` 查三条正则 + 退出码 |
| 场景审计 | `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0` | `& $godot --headless --path . -- --audit` | `verify.ps1:147`：exit 0 且 `SCENE_AUDIT_PASS .*failures=0`；CI 只靠退出码+pipefail |
| B0 新审计（报告模式） | 173 扫描 / 107 非碰撞 / 101 内容构造点；分类 16/63/8/14 | `python art\tools\audit_code_geometry.py` | **默认 exit 0，不接 CI**；`--check` 才按新基线 `art/tools/code_geometry_baseline_v2.json` 判红 |

### 4.3 `check_no_code_geom` 兼容性

- `art/tools/check_no_code_geom.py:35` 只匹配 `GeometryKit.Box(`；白名单 `ALLOW_FILES = devtools/P1aSelfTest.cs, devtools/P22GateShot.cs, src/World/PropColliders.cs`（`:39-43`，扫描仅 `src/`，前两项已随工具拆出）；基线 `art/tools/code_geom_baseline.json`（`CampusSpike.cs:43`、`PlayerAvatar.cs:1`，合计 44）。
- **B0 未改旧脚本、未改旧基线**：CI（`.github/workflows/ci.yml:105`）和 `tools/verify.ps1:62` 行为原样。
- 后续批次迁移会**减少**旧计数，跑 `python art\tools\check_no_code_geom.py --update` 收口（只许降）；`PlayerAvatar.cs` 的 1 处是 `Build()` 兜底 `Box` 包装（B5 若清掉会降到 0）。
- 新脚本 `art/tools/audit_code_geometry.py` 默认报告模式；若要接 CI，仅需在 `verify.ps1`/`ci.yml` 加 `--check`，但按 B0 约定**本批不接**，待各批迁移完成后再切换。

---

## 5. 改造前检查顺序（每批通用）

1. **先查本清单**：本批要动的节点 → 找出 §1/§2/§3 对应行；能保名保结构的先记「不需改断言」，硬锁的列出待改条目。
2. **改断言（如需要）**：按实测值改，改完先跑一次 `--audit` + headless + `dotnet test` 确认全绿（此时未动几何，属于纯判据升级）。
3. **再迁几何**：Blender 建模/导出 GLB（按 `PIPELINE.md`：`export_kit.py --no-tex` + 运行期共享图集/材质；`check_glb.py` 校验）。
4. **收口门禁**：Rebuild 0 错 → xUnit → headless（`SPIKE_PASS/P1A_PASS/DORM2F_WALK`）→ `--audit failures=0` → `check_no_code_geom.py`（必要时 `--update` 下调）→ `audit_code_geometry.py --check`（新基线只降不升）→ 截图/性能记录。
5. **记录**：在批次报告写「旧判据 → 新判据 → 实测值 → 原因」，同步更新 `README.md:37` 旧 44 处与新 101 内容构造点口径。

---

## 6. 关键字检索索引（可复现）

```powershell
# 硬锁 / 关键锁
git grep -n "AUD-412" -- src devtools art/tools reports/archive/blender-migration/PIPELINE.md README.md
git grep -n "AUD-430" -- src devtools art/tools
git grep -n "WGlow" -- src devtools
git grep -n "DuskPane\|DuskLitWindows" -- src devtools
git grep -n "Canteen_RoofTrim\|_RoofTrim" -- src devtools
git grep -n "BuiltCount" -- src devtools tests
git grep -n "CountByPrefix\|CountMatching\|CountCollidersUnderPrefixes" -- devtools/Audit/SceneWiringAudit.cs devtools/P1aSelfTest.cs
git grep -nE "is (not )?(BoxMesh|CylinderMesh|SphereMesh|QuadMesh|PlaneMesh|ArrayMesh|PrimitiveMesh)" -- src devtools
git grep -n "check_no_code_geom\|code_geom_baseline" -- .github tools README.md art/tools
```

> 说明：本清单按 2026-12-22 HEAD 的代码生成；行号可能随后续批次移动，检索时以 `git grep` 关键字定位为准。