# B0–B6 全阶段最终验收摘要与提交前检查清单

> 日期：2026-12-24 ｜ 阶段：B0 审计与基线 → B6 遗留锁定项/有意特效收口（全部已收口）
> 状态：**工作区未 commit / 未 push**；保留 B0–B6 全部改动。
> 硬口径：视觉几何一律 Blender 建模导 GLB，C# 只保留碰撞体、语义区、锚点、交互与灯光；不改碰撞、导航、剧情、存档、`BuiltCount` 统计口径与共享材质身份。

## 1. 结论摘要

- **代码几何清零到合理终态**：旧护栏 `GeometryKit.Box(` 由 B0 的 **44 处**降到 **1 处**（仅 `src/CampusSpike.cs` 的 `SouthGate_BeamMesh`）；新全量审计 `content_sites` 由 **101** 降到 **8**（`audit_locked 1` + `intentional_effect 7`，`visible_model 0`、`fallback 0`）。
- **资产**：B0–B6 共新增 **25 个 GLB / 20 个 `.blend`**（`--no-tex`，全部 `images=0`、`textures=0`、零额外碰撞），新增资产网格合计约 **126,344 tris**；仓库盘点 **223 件 GLB / 187.5 MB / 60 个 `.blend`**。
- **阶段门禁终态**（日志 `reports/archive/blender-migration/b6/final-*`）：
  - Rebuild **0 错 / 30 条既有 addon 警告**
  - xUnit **772/772**；gdUnit4Net **4/4**（首次冷缓存曾 3 条超时，热缓存重跑通过）
  - `check_no_code_geom.py` **PASS files=1 hits=1 baseline=1**
  - `audit_code_geometry.py --check` **PASS content_sites=8 baseline=8**（扫描 79，0 stale / 0 unclassified）
  - `check_local_paths.py` **PASS files=2665**
  - headless：`SPIKE_BUILT nodes=1818` / `SPIKE_PASS built=1818 walked=101.4m on_floor=True` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332`
  - `--audit`：`SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0`
  - `--p22-perf` ×3：**24.52 / 24.53 / 25.47 ms；dc 659/659/658；prim 869,673/869,673/868,270；vram 1756 MB**
- **保留项与行为变更**：8 个剩余 content_sites 均有冻结依据（1 个 CC0 贴图账载体 + 7 个有意特效面片）；B5d 清理 14 个 fallback 后不再有代码替身/校服顶点色回写/裤侧白条，详见 §6。

## 2. 最终盘点与审计读数

### 2.1 资产与代码现状

| 项 | 数值 |
|---|---|
| GLB 总数 / 体积 | **223 件 / 187.5 MB** |
| `.blend` 源文件 | **60 个**（`art/src/<category>/`） |
| 本阶段新增 GLB / `.blend` | **25 个 / 20 个** |
| 本阶段新增资产网格 | 约 **126,344 tris**（资产去重三角数，非运行期实例展开） |
| `check_no_code_geom.py`（旧护栏） | `files=1 hits=1 baseline=1`（`CampusSpike.cs` 1：`SouthGate_BeamMesh`） |
| `audit_code_geometry.py`（全量） | 扫描 **79 命中** = 碰撞辅助 `collision_aux` **66** + 内容 **8** + 排除基建 `excluded_infra` **5** |
| 内容 8 处分类 | `audit_locked` **1**、`intentional_effect` **7**、`visible_model` **0**、`fallback` **0** |
| 冻结的 8 个锚点 | 1 个不可见贴图载体 + 7 个有意特效（详见 §5.2） |

**全量审计最终按文件分布**（`b6/final-audit_code_geometry.log`）：

| 文件 | audit_locked | visible_model | intentional_effect | fallback | collision_aux | excluded_infra |
|---|---:|---:|---:|---:|---:|---:|
| `src/CampusSpike.cs` | 1 | 0 | 3 | 0 | 65 | 1 |
| `src/World/ClassroomPilot.cs` | 0 | 0 | 1 | 0 | 1 | 0 |
| `src/PlayerAvatar.cs` | 0 | 0 | 1 | 0 | 0 | 0 |
| `src/Pressure/DelusionSystem.cs` | 0 | 0 | 2 | 0 | 0 | 0 |
| `src/GeometryKit.cs` | 0 | 0 | 0 | 0 | 0 | 3 |
| `src/VisualMeshBatcher.cs` | 0 | 0 | 0 | 0 | 0 | 1 |
| **合计** | **1** | **0** | **7** | **0** | **66** | **5** |

### 2.2 代码几何读数演进

| 批次 | 旧护栏 `GeometryKit.Box(` | v2 `content_sites` | 全量扫描命中 | 备注 |
|---|---:|---:|---:|---|
| B0（基线） | 44 | 101 | 173 | visible 63 / locked 16 / effect 8 / fallback 14；excluded 6 |
| B1 | 39 | 96 | 168 | 宿舍垂直切片（2 GLB） |
| B2 | 34 | 84 | 156 | 教学二/三 + 立面收口（5 GLB） |
| B3a | 34 | 80 | 152 | 6 名室内门卫（复用 `npc_lod_v1` + 2 新 GLB） |
| B3b | 34 | 74 | 146 | 早餐窗口（1 GLB） |
| B3c | 34 | 70 | 142 | 5 HelpSource + 4 活动点（2 GLB） |
| B3d | 34 | 64 | 136 | 被褥卷/旗杆/电池（3 GLB） |
| B4a | 28 | 58 | 130 | 操场跑道/草皮（1 GLB） |
| B4b | 28 | 55 | 127 | 广场三层圆盘（1 GLB） |
| B4c | 28 | 52 | 124 | 湖面/汀步石/芦苇（1 GLB） |
| B4d | 26 | 50 | 122 | 南门左柱/名碑/灯头（1 GLB） |
| B4e | 20 | 43 | 115 | 铺地/停车坪/校门地坪/垫层（1 GLB；`excluded` 仍 6） |
| B5a | 11 | 33 | 104 | 室外环带（1 GLB）；删 `UnitSphere` 字段，`excluded` 6→5 |
| B5b–B5c | 8 | 28 | 99 | 南缘土台/土带 + 教室小件（2 GLB） |
| B5e | 8 | 27 | 98 | 两翼夜景亮窗（1 GLB） |
| B5d | 6 | 13 | 84 | 清理 14 个 fallback（无新 GLB；`PlayerAvatar` 归零） |
| **B6（终态）** | **1** | **8** | **79** | 已迁 5 处光影/屋面板，冻结 1 锁定 + 7 特效 |

## 3. 分批成果总表

| 批次 | 日期 | 新增 GLB（mesh / tris） | 迁移/清理范围 | 关键判据或行为变化 |
|---|---|---|---|---|
| **B0** | 12-22 | — | 审计基建：全量扫描、基线、审计锁清单、验收计划 | 不改 `src/` 与资产；旧护栏 44、新基线 content 101 |
| **B1** | 12-22 | `dorm_shell_real_s57`（2 / 456）、`dorm_floor_stairs_real_s57`（17 / 15,824） | 宿舍壳+屋顶薄板、2F 楼板×4 + 踏步×11、1F 地板 | AUD-282/283/284/286/430 改 `MeshWorldAabb`；P1a 1331→1332（新增 1F 地板 Terrazzo 检查）；`Dorm2F_StairRamp` 等碰撞保留 |
| **B2** | 12-23 | `teach_tb23_real_s58`（8 / 30,330）、`cant_window_real_s59`（5 / 2,584）、`teach_wing_glass_s59`（1 / 828）、`facade_drainpipes_s59`（6 / 6,432）、`hydrant_real_s59`（2 / 2,296） | TB2/TB3 整栋壳+柱、食堂 7 樘窗、两翼 69 片玻璃、6 根雨水管、2 个消防栓 | AUD-707/708 改为主批+`_Gable` 合计并覆盖 `Vis_TBWin`；新增 TB 窗批检查；`DormAssetKit` 新增通用 kit 摘取/释放辅助 |
| **B3a** | 12-23 | `npc_guard_cap_s60` + `npc_guard_baton_s60`（2 / 1,880；复用 `npc_lod_v1.glb` 30,152 tris/67 骨/7 动作） | 6 名室内门卫（`Guard_TB1/2/3_F1/F2`） | `NpcGuardVisual` 共享缓存 ShaderMaterial 制服；`SecurityGuardNPC` 在岗播 idle、离岗暂停；不改碰撞/路径/`BuiltCount`；无审计改锁 |
| **B3b** | 12-23 | `errand_breakfast_window_s60`（9 / 7,052） | 早餐窗口 8 个代码盒（6 构造点）+ 新 `SvcWin_Menu_Clips` | 保留 `Frame` StaticBody3D+BoxShape3D 与取物/时段/文案/关闭配置；无审计改锁 |
| **B3c** | 12-23 | `help_source_kit_s61`（3 / 3,556）、`rec_spot_post_s61`（2 / 1,176） | 5 个 HelpSource（`PostMesh/Cab_Skirt/Cab_Cap`）+ 4 个活动点（`Rec_*/SpotPost/PostMesh` + 新 `SpotPost_Foot`） | 保留取物/活动点碰撞、配置、提示与 `BuiltCount`；P1a 活动点射线全过；无审计改锁 |
| **B3d** | 12-23 | `dorm_supplies_bundles_s62`（15 / 13,200）、`flagpole_real_s62`（3 / 5,124）、`battery_real_s62`（1 / 2,000） | 5 被褥卷 + 10 麻绳箍、旗杆 `Pole/FlagBall/FlagRope`、4 个电池 | 先改 AUD-526 + P1a 6191–6202：`CylinderMesh`→`ArrayMesh` + 旧包络；`FlagPoleBody` 与电池碰撞原样 |
| **B4a** | 12-23 | `playground_track_s63`（17 / 9,224） | 4 条直段 + 足球场 + 12 段四角弧（17 个可见盒） | 保留 `TrackArcP_*` 旋转组与 AUD-617/前缀计数；无需改锁 |
| **B4b** | 12-23 | `plaza_terrazzo_s64`（3 / 6,400） | 广场三层同心圆盘（3 个 `CylinderMesh`） | 先改 AUD-611/612/613：`ArrayMesh` + AABB/直径/世界顶面标高；AUD-614 零碰撞不变 |
| **B4c** | 12-24 | `lake_real_s65`（22 / 6,552） | 湖面 28×0.1×28、3 块汀步石、18 株芦苇 | 先改 AUD-730/732：`ArrayMesh` + AABB（28×0.1×28、顶面 0.35）；删除 `SpherePart()`；`UnitSphere` 字段暂留；P1a 水面材质断言未改 |
| **B4d** | 12-24 | `south_gate_real_s66`（3 / 1,500） | `SouthGate_PostL`、`SouthGate_NamePylon`、`SouthGate_PostL_Lamp` | `Pillar()` 只保留同名 `StaticBox` 碰撞 + `BuiltCount += 2`；灯头保留 `CastShadow=Off`/`Layers=32`/共享自发光；无审计改锁 |
| **B4e** | 12-24 | `paving_real_s67`（7 / 2,858） | `Path_TB2/TB3`、`ParkingPad`、`ParkingLot/Surface`、`Vis_GateApronRoad/OuterGround`、`Vis_ForecourtSeamUnderlay`（原 PlaneMesh） | `Slab()` 只保留 `ParkingPad_Collider` + `BuiltCount += 2`；前庭垫层由代码面片迁 GLB（intentional_effect 8→7）；同一套件 4 处实例化并逐个释放 kit 根；无审计改锁 |
| **B5a** | 12-24 | `outside_ring_real_s68`（10 / 3,948） | `Tread_*`/`Apron_*` ×8、`Weed_*/Blade_*`（360 UnitSphere 实例→`BladeProto`）、`Pebble_0..59`→`PebbleProto` | 保留旧随机缩放/名字/父级；`UnitSphere` 字段删除，`excluded_infra` 6→5；AUD-601~607 原样通过 |
| **B5b** | 12-24 | `south_edge_real_s69`（6 / 2,796） | `SouthEdgeShelf/Berm` ×2、`Outside_*_Mesh` ×4 | `AddBand` 只保留碰撞本体 + `BuiltCount += 2`；AUD-607 碰撞体/尺寸不变 |
| **B5c** | 12-24 | `classroom_pilot_props_s70`（2 / 152） | `ClassroomTeacherCup`（92）、`ClassroomUmbrellaShaft`（60） | 保留雨伞杆倾斜 `Rotation=(0.12,0,0.10)` 与共享材质；无审计改锁 |
| **B5e** | 12-24 | `wing_glow_pane_s71`（1 / 44） | `WGlowT_W0..8` ×9（两翼亮窗） | 无需改锁：保留 `WGlow` 计数 25/名字含 `WGlowT`/父级/错峰命名/`CastShadow=Off`/Spill；导出用 `--keep-single-name` |
| **B5d** | 12-24 | —（清理） | 14 条 fallback：人群/命名 NPC 三件套、`Building()` 死分支、`PlayerAvatar` 程序化替身 5 件、`AddPantsStripe`、`UniformVariants.Rebuild` | 无审计改锁；`fallback 14→0`；`PlayerAvatar` 旧护栏归零；行为变更见 §6 |
| **B6** | 12-24 | `facade_residual_s72`（3 / 132） | 迁移 5 处：`Canteen_RoofTrim`、`WGlowD_0/1`、`WGlowT_0..13`、`DuskPane_<i>`；冻结 8 处：`SouthGate_BeamMesh` + 7 个 intentional_effect | **先改锁**：AUD-412 由 `BoxMesh` 升级为 `ArrayMesh` + 共享发光材质实例身份 + 等价包络；AUD-430 未动；`--audit` 221/0、`P1A 1332` 原样通过 |

> 合计：25 个新 GLB / 20 个新 `.blend`。B4c/B4d 的 `final-*` 日志是从 B4e 最终清理态复制的同份日志；其阶段读数见各自报告与 `mid-*`。B5a–c 合并收口于 `b5abc/final-*`；B6 收口于 `b6/final-*`。

## 4. 运行期探针与验证摘要

- **B1–B4e**：各批均以运行期探针/审计/headless 复核节点名、ArrayMesh、共享材质 `ReferenceEquals`、旧盒 AABB 等价、碰撞/交互保留与 kit 根释放；收口前均删除临时 `B*Probe/B*Shot` 并还原 `DevToolsEntry.cs`。
- **B4c** `B4C_PROBE_DONE ok=True failures=0`（10 项）：水面/岩石/芦苇材质共享，22 件均 ArrayMesh，湖体碰撞/语义区/零交互不变，kit 根释放。
- **B4d** `B4D_PROBE_DONE ok=True failures=0`（9 项）：3 件 ArrayMesh/材质共享/位置 AABB，灯头 `CastShadow=Off` 与发光，两枚碰撞体保留，kit 根释放。
- **B4e** `B4E_PROBE_DONE ok=True failures=0`（14 项）：7 件 ArrayMesh/父级/位置 AABB，垫层单面 2 三角法线 +Y 不投影，`ParkingPad_Collider` 唯一，4 处 kit 根释放。
- **B5a–B5c**：运行期探针验证 10 mesh/随机缩放/共享原型、6 mesh 南缘、2 件教室小件；`B5` 行为：所有旧构造点被调用时均不再回退。
- **B5e**：两翼 9 片 `WGlowT_W*` 换共享 GLB 原型，`WGlow=25` 计数与 DayNightLighting 收集不变。
- **B6**：`B6_PROBE_DONE ok=True failures=0`（50 项）：`WGlow` 计数 25，四片硬锁件 ArrayMesh + 共享 `WindowGlowLit`/`WindowGlowDorm` 材质 + 精确包络，`WGlowT_0..13` 共享 mesh 且各带 1 个 Spill 子灯，5 片 `DuskPane` 与 `WGlowT` 同网格/同位置/同材质，`Canteen_RoofTrim` AABB 15.6×0.6×11.6、位置 `(18,4.5,-45)`，kit 根已释放、零额外 `StaticBody3D`。

## 5. 审计锁与判据变更总账

### 5.1 已修改的断言（全部先改锁、后迁几何，未放宽/未跳过）

| 批次 | 位置 | 旧判据 → 新判据 |
|---|---|---|
| B1 | `SceneWiringAudit` AUD-282/283/284/286/430 | `BoxMesh.Size` → `MeshWorldAabb`（全局变换×局部 AABB），等效校验楼板/踏步开口/顶面/屋面厚度；`MeshWorldAabb` helper 新增 |
| B1 | `P1aSelfTest` 地板/楼板检查 | `BoxMesh` 类型判据 → `Mesh.GetAabb().Size` AABB 等价（同数量替换）；新增 1 条 1F 地板 Terrazzo 共享材质 + tint 检查，`P1A_PASS 1331→1332` |
| B2 | `SceneWiringAudit` AUD-707/708 + TB 窗批检查 | AUD-707 食堂旧窗模板从「仅主楼批」改成「主批+`_Gable` 批合计」；AUD-708 零碰撞前缀增补 `Vis_TBWin`；新增 TB2/3 五批窗实例数检查 |
| B3d | `SceneWiringAudit` AUD-526、`P1aSelfTest.cs:6191-6202` | 旗杆 `Pole` 从 `CylinderMesh`（h11/r0.16）改为 `ArrayMesh` + 等价包络 AABB；P1a 断言同口径改锁 |
| B4b | `SceneWiringAudit` AUD-611/612/613 | 广场三层圆盘从 `CylinderMesh` 改为 `ArrayMesh` + AABB 直径/高度/世界顶面标高；AUD-614 零碰撞保留 |
| B4c | `SceneWiringAudit` AUD-730/732 | 水面从 `CylinderMesh` 改为 `ArrayMesh` + AABB 28×0.1×28、世界顶面 0.35；湖面南缘按 AABB 半尺寸推导 |
| B6 | `SceneWiringAudit` AUD-412 | 四片硬锁（`WGlowT_0/1`、`WGlowD_0/1`）由「必须 `BoxMesh`」升级为「`ArrayMesh` + 与 `GeometryKit.GetCached("WindowGlowLit"/"WindowGlowDorm")` 引用相等 + 等价包络」；AUD-430 自 B1 起已读 AABB，仅更新过期注释、未改断言 |

未改锁的批次：B0、B3a、B3b、B3c、B4a、B4d、B4e、B5a、B5b、B5c、B5d、B5e（全部在原断言下通过 `--audit 221/na=1/failures=0/48 组`）。`P1aSelfTest` 在 B1 后保持 **1332 项**直到终态。

### 5.2 最终冻结的 8 个 content_sites

| 项 | 类别 | 冻结依据 / 后续约束 |
|---|---|---|
| `SouthGate_BeamMesh` | `audit_locked` | `GateConcrete`（CC0 `Concrete030`）全树唯一实际使用者，承载 AUD-402/552 贴图使用账；`Visible=false`，删/改材质会红且无等效可见网格可替换。任何替换须先为 6 张 CC0 贴图账提供真实 Mesh 使用路径并同步改锁 |
| `ExtFog_Ground_Playground/DrawPass1` | `intentional_effect` | P1a 4162–4177 强转 `PlaneMesh` 并校验 `Orientation==Y`、alpha/sprite；GPUParticles DrawPass 语义；迁移前须先改 P1a 为 ArrayMesh+AABB 并验证粒子朝向/软边 |
| `WallPoster203` | `intentional_effect` | QuadMesh 贴花 + 共享 `PngAsset`；迁移须保持节点名/父级/位置/UV/双面材质身份 |
| `Lamp_<NN>_Pool` ×19 | `intentional_effect` | `DayNightLighting` 按 `*_Pool` 后缀收集并写 `pool_strength`；迁移须保留后缀/共享 shader/白天隐藏口径 |
| `ClassroomBoardArt` | `intentional_effect` | 教室板报贴花 QuadMesh；无独立类型锁，但属有意贴花面片 |
| `DelusionFigure` / `DelusionDoor` | `intentional_effect` | 运行时临时节点 + `Area3D` 凝视判定 + `DelusionFade` 自动销毁；资产化难保生命周期，明确不迁 |
| `PlayerAvatar/BlobShadow` | `intentional_effect` | 64² 程序化 alpha 软阴影贴片，属主角资产批次特殊效果，保留 |

## 6. 已知风险、口径注记与行为变更

1. **B5d 行为变更（既定，不得擅自恢复）**：
   - 资产缺失时不再生成代码替身：人群/命名 NPC 缺资产仅留空并告警；主角 AI+MVP 全缺失时无替身。
   - `UniformVariants.Apply` 保留签名但恒返 0，不再改写顶点色网格；v2 校服配色路径失效，纯函数 `RetintColor`/`DarkTintOf` 与 `UniformVariantsTests` 保留。
   - `AddPantsStripe` 已删除，裤侧白条不再生成；`_procedural` 字段/姿态分支一并删除。
2. **gdUnit4Net 冷缓存超时风险**：B5d/B6 均出现首次冷缓存 3 条超时、热缓存重跑 4/4；清理 `.godot`/mono 缓存后先 `dotnet build` 或延长测试超时再跑，不应误判为业务断言失败。
3. **headless 既存噪声**：`Node not found: "Camera3D" (P1fStepWalker)` + NullReference 为 B4e/B5 前既有（P1a 独立夹具无 Camera3D），不影响 `SPIKE_PASS` / `DORM2F_WALK 4/4` / `P1A_PASS 1332`，非本轮引入。
4. **多件套件 `check_glb` PIVOT 预期 FAIL**：各套件按旧节点局部原点建，无单一底面中心 pivot；报告均未写作全绿。所有 GLB `images=0 / textures=0`，无新增贴图，vram 维持 1756 MB。
5. **B4e 前庭垫层**：`Vis_ForecourtSeamUnderlay` 从代码 `PlaneMesh`（intentional_effect）迁入 `paving_real_s67.glb` 单面 2 三角薄片，保留共享材质/位置/`CastShadow=Off`/零碰撞；因此 `intentional_effect` 由 8 降为 7。
6. **B4c 湖面/芦苇外观升级**：水面顶/底改平面圆 UV（修正旧 CylinderMesh 扇形退化）；芦苇尖叶径向伸出约 0.078m（旧圆柱半径 0.025m），高度/锚点/碰撞/交互不变。
7. **B4d 名碑包络**：整石倒角后对 AABB 做 ±0.01m 补足，精确保持旧盒 1.70×4.90×1.70；灯头保留不投影与 layer 32。
8. **B4e 6 块铺地浅凹与 UV**：统一周边石沿+内凹面板（凹陷 6–20mm、倒角 6–10mm），顶/底 UV 改为 0..1 足迹归一化并沿用各 `Uv1Scale`；P1a/审计不读铺地 UV 数值。
9. **B3a 门卫骨架复用**：复用 `npc_lod_v1.glb`（30,152 tris/67 骨/7 动作），新增的只是帽子/警棍小件与共享 shader 材质变体；服装非独立新模型。
10. **性能读数波动**：Arc 核显桌面机受宿主负载影响，frame_ms 在 20–29 ms 波动；B5a–c 恰逢高占用录得 28.65/29.47/28.88 ms，已如实记为“高负载下读数、不写作全绿”；稳定量 dc 由 691（B4e）→ 659（B6），prim 约 869k，vram 1756 MB。B6 相较 B5 dc −14 无回归。
11. **B5e 导出参数**：单件原型须用 `export_kit.py --keep-single-name` 保留 `WGlowTPane` 网格名，否则 mesh 名会被归一为文件 stem。
12. **B4c/B4d 终态日志复制口径**：其 `final-*` 是 B4e 最终清理态复跑日志的同份副本，阶段专属读数在 `mid-*` / 各自报告 §1。
13. **锚点易碎约束**：`audit_code_geometry.py` 与 `code_geom_baseline.json` 按文件:行精确锚定；任何改动 `src/**/*.cs` 行数的后续批次必须重锚并复跑 `--check`，旧护栏命中只许下降。
14. **运行环境**：Blender 5.3（`C:\Program Files\Blender Foundation\Blender 5.3\blender.exe`）；Godot 4.7.2 mono console（`%USERPROFILE%\TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe`）；dotnet `%USERPROFILE%\.dotnet\dotnet.exe`；运行前设 `DOTNET_ROOT=%USERPROFILE%\.dotnet` 并前置 `PATH`，缺失会报 `System.Runtime 9.0.0.0` 找不到。PowerShell 重定向日志可能为 UTF-16LE，用 `python -X utf8` 解析。

## 7. 交付物索引

- **阶段报告**（均在 `reports/archive/blender-migration/`）：
  - B0：`B0-visual-geometry-baseline.md`、`B0-visual-geometry-baseline.json`、`B0-audit-locks.md`、`B0-acceptance-plan.md`
  - B1–B3d：`B1-dorm-vertical-slice.md`、`B2-teachings-and-facade.md`、`B3a-indoor-guards.md`、`B3b-breakfast-window.md`、`B3c-errand-posts.md`、`B3d-supplies-flagpole-battery.md`
  - B4：`B4a-playground-track.md`、`B4b-plaza-terrazzo.md`、`B4c-lake-water-stones-reeds.md`、`B4d-south-gate.md`、`B4e-paving-forecourt.md`
  - B5：`B5a-outside-ring.md`、`B5b-south-edge-dirt-bands.md`、`B5c-classroom-pilot-props.md`、`B5d-dead-fallback-cleanup.md`、`B5e-wing-glow-panes.md`
  - B6：`B6-legacy-audit-lock.md`
  - 旧 S00–S18 总账：`FINAL.md`（历史口径）
- **门禁日志/截图归档**：`reports/archive/blender-migration/{b1,b2,b3a,b3b,b3c,b3d,b4a,b4b,b4c,b4d,b4e,b5abc,b6}/`（日志与图片均按仓库 `.gitignore` 未跟踪；最后终态见 `b6/final-*`）。
- **本阶段新增工具/资产**：20 个 `art/tools/build_*_s57..s72.py`、20 个 `art/src/**/*.blend`、25 组 `assets/art/models/**/*.glb` + `.glb.import` + `.colliders.json`、`art/tools/audit_code_geometry.py`、`art/tools/code_geometry_baseline_v2.json`。

## 8. 提交前检查清单（尚未执行 commit / push）

- [ ] `git status --short` 复核：预期 **11 个已修改跟踪文件**（`README.md`、`art/tools/code_geom_baseline.json`、`art/tools/export_kit.py`、`devtools/Audit/SceneWiringAudit.cs`、`devtools/P1aSelfTest.cs`、`src/CampusSpike.cs`、`src/NPC/SecurityGuardNPC.cs`、`src/NPC/UniformVariants.cs`、`src/PlayerAvatar.cs`、`src/World/ClassroomPilot.cs`、`src/World/DormAssetKit.cs`）＋全部预期未跟踪新增文件（工具脚本、`.blend`、GLB/import/colliders、报告）。
- [ ] 确认 `devtools/` 下无 `B*Probe.cs` / `B*Shot.cs` 及其 `.uid`；`git diff -- devtools/DevToolsEntry.cs` 为空；`Get-Process godot*` 无残留。
- [ ] 确认没有任何被 Git 跟踪的截图/报告图片被修改（截图均在 gitignored 的 `reports/archive/blender-migration/<batch>/` 下）。
- [ ] 复跑并保存/确认终态门禁（日志 `b6/final-*`）：Rebuild `--no-incremental`、xUnit、gdUnit4Net（冷缓存先 `dotnet build` 或延长超时）、`check_no_code_geom` 1/1、`audit_code_geometry --check` 8/8、`check_local_paths` 2665、headless（`1818` / `101.4m on_floor=True` / `DORM2F 4/4` / `P1A 1332`）、`--audit` 221/na=1/fail=0/48、`--p22-perf` ×3。
- [ ] 确认 `README.md` 读数与盘点一致：223 GLB / 187.5 MB / 60 `.blend`；旧护栏 1 处 / 1 文件；全量 79 命中 / 8 content_sites（locked 1 + effect 7）；本摘要链接已加入。
- [ ] 按需 `git add` 新增报告/工具/资产后提交；建议提交信息：`feat(art): migrate code geometry to Blender GLB (B0-B6)`；**未获明确指示前不要 commit / push**。
