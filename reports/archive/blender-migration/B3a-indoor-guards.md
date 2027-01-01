# B3a · 室内门卫（6 名保安）真模化报告

> 日期：2026-12-23 · 批次：B3a（B3 室内系列第 1 刀，只做 6 名室内门卫）
> 范围：`Guard_TB1_F1/F2`、`Guard_TB2_F1/F2`、`Guard_TB3_F1/F2` 的可见视觉由代码基元换成真模；
> 不顺带做早餐窗口 / 跑腿立柱 / 被褥卷 / 旗杆 / 电池 / 场地补件。
> 红线遵守：碰撞 `BodyCollider`（CapsuleShape3D r0.18/h1.7）、巡逻路径、`groundY`、`indoorGuard`
> 显隐逻辑、房间/灯具/语义区/剧情/存档全部未改；节点名、BuiltCount 口径保持；未 commit / 未 push。

## 0. 结论

6 名室内门卫全部改为 `npc_lod_v1.glb` 真模（30,152 tris / 67 骨 / 7 动作 / 1.70m）+ Blender 大檐帽 /
手持夜光警棍小件 GLB（合计 1,880 tris）；制服外观走 `NpcGuardVisual` 的**共享缓存 ShaderMaterial**
（藏青制服 + 浅蓝衬衣领 + 深色领带 + 金色肩章 / 两列四颗金扣 / 左胸徽章 + 黑皮带金扣 + 黑皮鞋），
不改 `NpcRiggedVisual` 的具名 NPC 学生制服路径。`BuildIndoorGuard` 已无任何
`CapsuleMesh/SphereMesh/CylinderMesh/BoxMesh` 可见基元；`SecurityGuardNPC` 新增安全驱动：
在岗播循环 `guard_idle`，不在岗隐藏时暂停（2F 不可见门卫不耗骨骼动画更新）。
全部门禁全绿（`SPIKE_PASS built=1818` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332` /
`SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48`），新审计
`content_sites 84 → 80`（0 stale / 0 unclassified），旧护栏 `hits=34` 不变。

## 1. 门禁实测（B3a 开工基线 → B3a 收口）

| 门禁 | B3a 开工基线（B2 后） | B3a 收口实测 | 日志 |
|---|---|---|---|
| `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` | 0 错 / 30 警 | **0 错 / 30 警**（全在 `addons/dialogue_manager`） | `b3a/baseline-rebuild.log` → `b3a/final-rebuild.log` |
| `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | 772/772 | **772/772（失败 0）** | `b3a/baseline-xunit.log` → `b3a/final-xunit.log` |
| gdUnit4Net（`GODOT_BIN`）`dotnet test tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj --nologo` | 4/4 | **4/4** | `b3a/baseline-gdunit4.log` → `b3a/final-gdunit4.log` |
| `python art\tools\check_no_code_geom.py` | PASS hits=34 baseline=34 | **PASS hits=34 baseline=34**（files=2；门卫四件套不是 `GeometryKit.Box`，旧护栏不命中） | `b3a/baseline-check_no_code_geom.log` → `b3a/final-check_no_code_geom.log` |
| `python art\tools\audit_code_geometry.py --check` | PASS content_sites=84 baseline=84（0 stale / 0 unclassified） | **PASS content_sites=80 baseline=80**（0 stale / 0 unclassified；扫描 156→152、非碰撞 90→86、visible_model 49→45） | `b3a/baseline-audit_code_geometry.log` → `b3a/final-audit_code_geometry.log` |
| `python tools\check_local_paths.py` | PASS files=2665 | **PASS files=2665** | `b3a/baseline-check_local_paths.log` → `b3a/final-check_local_paths.log` |
| `--headless --quit-after 30000` | `SPIKE_PASS built=1818` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332` | **`SPIKE_PASS built=1818 waypoints=5 walked=101.4m on_floor=True` / `DORM2F_WALK 4/4 fell=False max_y=3.85` / `P1A_PASS checks=1332`** | `b3a/baseline-headless.log` → `b3a/final-headless.log` |
| `--audit` | `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48` | **`SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0`** | `b3a/baseline-audit.log` → `b3a/final-audit.log` |

- 开工基线实测与 B0/B2 文档口径完全一致（`built=1818` / `P1A=1332` / `checks=221` /
  `hits=34` / `content_sites=84` / `files=2665` / 772 / 4），无停手项。
- 收口前已删除临时取证工具 `devtools/B3aShot.cs`（含 `.uid`）并 `git checkout -- devtools/DevToolsEntry.cs`，
  随后重新 Rebuild 并复跑上表所有门禁（即 `final-*` 结果）。
- 未修改 `devtools/Audit/SceneWiringAudit.cs` 与 `devtools/P1aSelfTest.cs` 的任何断言（本轮无 C# 判据变更）：
  AUD-501a/b/501（6 名室内门卫 + 走廊体积）、AUD-541（共享材质）、AUD-261（具名 NPC）等全部通过。

## 2. 方案选择与理由

**采用首选方案：复用 `assets/art/models/npc/npc_lod_v1.glb` + 保安专属共享材质变体 + Blender 小件 GLB 骨骼挂件。**
不新建 `guard_lod_s60.glb`。理由：

1. `npc_lod_v1.glb` 本就是已验收的主角 v4 减面真模（2 mesh / **30,152 tris**（body 23,112 + head 7,040）/
   67 骨 / 7 动作（`idle/walk/run/crouch_idle/look_back/sit/sit_bench`）/ 1.70m / 0 内嵌贴图），
   复用可白得 67 骨 idle 动画与真人比例，且 6 名门卫共享同一份 PackedScene 资源与贴图
   （`ai_hero_v4_basecolor.jpg`、`ai_hero_v4_head_basecolor.png`），无需再造一套高面数人体或简化无骨人体。
2. 保安辨识度足够清晰且**不靠纯换色**：
   - 身体 shader 按实测骨架空间分区（见 §4）：藏青制服外套 / 深藏青长裤 / 黑皮鞋 / 黑皮带+金色带扣 /
     浅蓝衬衣 V 领 + 深色领带 / 金色肩章 / 两列四颗金色纽扣 / 左胸金环暗红芯徽章 / 背部装备包深色；
     明暗只取原贴图亮度的小幅细节（`0.88 + 0.22*lum`），把校服拼色压成整体藏青。
   - Blender 真模配件：**大檐帽**（藏青帽顶 + 深藏青帽墙 + 黑亮帽舌 + 金色帽带 + 金圈暗红芯帽徽）
     绑 `Head` 骨；**手持夜光警棍**（黑棍身 + 藏青握把 + 金箍 + 琥珀自发光下段，`GlowWithBase energy=1.6`）
     绑 `Right_Hand` 骨，随 idle / 巡逻转向一起动。
3. 不改 `NpcRiggedVisual` / 6 名具名 NPC 学生制服（`NpcUniform/NpcHead`）与既有 `UniformVariants`；
   新增独立 `src/NPC/NpcGuardVisual.cs`，学生与保安外观互不影响。
4. 2F 三名为不可见件：隐藏时网格不渲染 + `AnimationPlayer` 暂停，不新增无谓渲染/更新成本（见 §8）。
5. 若外观仍不够保安，可后续在 `NpcGuardVisual` 调色/加件，不影响巡逻/碰撞/审计结构。

## 3. 新增 / 修改资产与脚本

| 项 | 路径 | 说明 |
|---|---|---|
| Blender 源文件（新增） | `art/src/npc/npc_guard_s60.blend`（117,129 B） | 2 个 collection：`npc_guard_cap_s60`（6 mesh）、`npc_guard_baton_s60`（4 mesh）；顶点直接建在 npc_lod_v1 bind 模型空间（米制，脚底 y=0、头顶 y=1.709、面朝 +Z） |
| 生成脚本（新增） | `art/tools/build_npc_guard_s60.py` | bmesh 大檐帽（椭圆旋转体帽墙/帽顶/帽带 + 帽舌曲面板 + 帽徽圆盘）与警棍（圆杆分段）；`export_kit.py --no-tex` 导出 |
| GLB（新增） | `assets/art/models/npc/npc_guard_cap_s60.glb`（37,400 B）+ `.colliders.json`（boxes=[]）+ `.import` | 6 mesh / **1,412 tris**：`GuardCap_Crown` 476、`GuardCap_Band` 284、`GuardCap_Visor` 336、`GuardCap_Braid` 188、`GuardCap_Badge` 68、`GuardCap_BadgeCore` 60；images=0，材质槽=1（运行期按 mesh 名覆盖共享材质） |
| GLB（新增） | `assets/art/models/npc/npc_guard_baton_s60.glb`（18,076 B）+ `.colliders.json`（boxes=[]）+ `.import` | 4 mesh / **468 tris**：`GuardBaton_Shaft` 104、`GuardBaton_Grip` 208、`GuardBaton_Collar` 52、`GuardBaton_Glow` 104；images=0，材质槽=1 |
| 复用真模（未改） | `assets/art/models/npc/npc_lod_v1.glb` | 2 mesh / **30,152 tris** / 67 骨 / 7 动作 / 1.70m；images=0（贴图走既有 avatar basecolor/head 资源，不复制） |

- `check_glb.py`：两件均为 `ROOT 单根 / 无相机 / 无灯光 / MATERIAL 1 槽 / ORIENT 根无旋转` PASS；
  `PIVOT 底面中心` FAIL 为预期（骨骼挂件建在 bind 模型空间坐标上，不是独立落地件，不按 pivot 判）。
- 每个门卫运行期合计 12 个 `MeshInstance3D`（均为 `ArrayMesh`）：`hero_body` 23,112 + `hero_head` 7,040
  + 6 个帽 mesh + 4 个警棍 mesh = **32,032 tris/名**（旧 4 基元约 <400 tris/名）。
- 配件总计 1,880 tris（帽 1,412 + 棍 468），不复制 10 万 tri 主角。

## 4. C# 与材质改动点

### 4.1 `src/NPC/NpcGuardVisual.cs`（新增，B3a 保安专属外观）

- `CreateModel()`（L186）：加载 `npc_lod_v1.glb` → `ApplyUniform` → `AttachAccessories` → `ConfigureIdleLoop`；
  返回未入树的 `Node3D`（`GuardModel`）。
- `ApplyUniform(model)`（L208）：
  - 身体 `hero_body` → `GeometryKit.SharedShader("NpcGuardBodyUniform", shader)`（L239，进 `ShaderCache`）；
  - 头部 `hero_head` → `GeometryKit.SharedShader("NpcGuardHead", shader)`（L253）；6 名门卫共用同一实例；
  - 表面覆写 `SetSurfaceOverrideMaterial`；阴影 On；`VisibilityRangeEnd=28m / Margin=2m / Self`（与
    `NpcRiggedVisual` 同口径，室内走廊 11–12m 不受影响）。
  - Body shader 按实测轴的材质分区（**B3a 实测：蒙皮后骨架空间脚底 0 → 头顶≈1.0，−X 正面、+X 背面、
    ±Z 左右（+Z 角色左）、Y 高度**）：鞋 `<0.05` 黑皮鞋；长裤 `0.05..0.47` 深藏青；
    皮带 `0.47..0.505` 黑 + 正面 `|z|<0.036` 金扣；上衣 `>=0.505` 藏青：
    V 领浅蓝衬衣 + 深色领带、两列四颗金扣（`|z|−0.032`，`y=0.562+0.055i`）、
    肩顶朝上表面（`NORMAL.y>0.45`, `y 0.766..0.822`, `|z| 0.058..0.158`）金肩章、
    左胸（`z=+0.058, y=0.695, r=0.024`）金环+暗红芯徽章、背面 `x>0.115` 深色装备包。
- `ConfigureIdleLoop(anim)`（L271）：复制 glb 共享 `idle` 为 `guard_idle`（`LoopMode.Linear`）追加进
  AnimationLibrary，不改共享原 idle 资源；6 名门卫库只追加一次。
- `AttachAccessories(model)`（L282）/ `AttachAccessory`（L303）：
  - 找到现有 `Skeleton3D`；`Head` → 大檐帽、`Right_Hand` → 夜光警棍；
  - 用 `BoneAttachment3D` + 子 holder，holder 变换 = `skeleton.GetBoneGlobalRest(bone).AffineInverse() *
    Scale(1/1.700085)`（模型根→骨架累计缩放），rest/bind 空间配件顶点随骨骼 pose 刚体跟随；
  - 把 GLB 的 10 个 `MeshInstance3D` 摘到 holder 下，`Transform=Identity`，逐 mesh 设
    `MaterialOverride`（共享材质）、CastShadow On、同款 28m 可见距离（防远处只剩帽/棍悬浮）。
- `AccessoryMaterial(meshName)`（L371）：全部走 `GeometryKit` 共享缓存（`SolidCache`）：
  `GuardCapCrown`（藏青 Glossy）、`GuardCapBand`、`GuardCapVisor`（黑亮）、`GuardGoldTrim`（金：帽带/帽徽外圈/警棍箍）、
  `GuardBadgeCore`（暗红）、`GuardBatonShaft`（黑）、`GuardBatonGrip`（藏青）、
  `GuardBatonGlow`（`GlowWithBase` 琥珀自发光 energy 1.6）。
  → 鞋/帽/棍等配件虽为 BoneAttachment 下的非蒙皮 `MeshInstance3D`（落入 AUD-541 应合批集合扫描范围），
  因全部为 `GeometryKit` 缓存实例，**AUD-541 通过**；body/head 为蒙皮件（原有规则排除），且同样走
  `ShaderCache` 共享实例，**6 名门卫不逐实例克隆材质**。

### 4.2 `src/NPC/SecurityGuardNPC.cs`（小改：只加 AnimationPlayer 收集与播放/暂停）

- L68：`_animators` 列表；`CollectVisualParts` L117-118 收集 `AnimationPlayer`。
- `SetVisualsVisible(bool visible)` L254-272：
  - `visible=true`：若未播放，优先 `Play("guard_idle")`，否则 `Play("idle")`；
  - `visible=false`：正在播则 `Pause()`；
  - `_Ready` 仍先 `CollectVisualParts(this)` 再 `SetVisualsVisible(false)`（构建顺序未变，S10b 隐藏语义保持）。
- 未改：巡逻路径 / `FollowPath` / `groundY` / `indoorGuard` / `TryDetect` / `HasLineOfSight` /
  `SetOnDuty` 状态机 / `BodyCollider` CapsuleShape。

### 4.3 `src/CampusSpike.cs`

- 调用点 L5704-5715：6 次 `BuildIndoorGuard(campus, "Guard_TB*", path, groundY, floorY)`，
  仅追加 `floorY`（F1=0f、F2=3f）用于真模脚底对齐楼层地坪；`path` 与 `groundY` 逐值原样不动。
- `BuildIndoorGuard` L5883-5918（旧 5880-5929）：
  - 删除 4 个代码基元及其 4 个节点（`Body`/`Head`/`Cap`/`Nightstick`）与 3 个旧共享纯色材质；
  - `Node3D? model = NPC.NpcGuardVisual.CreateModel()`（L5897）；`RotationDegrees=(0,270,0)`（与具名 NPC
    同口径对齐根前向 −Z）；`Position = (0, floorY − path[0].Y, 0)`（真模 1.70m 脚底落在楼层地坪；
    TB1_F1 即 root−0.85=0；TB2/3 的 `groundY=0.1` 是历史值，只用于 root/碰撞/巡逻，视觉按地坪站立）；
  - `root.AddChild(model)` 在 `root` 入树前完成；随后 `BodyCollider`（r0.18/h1.7）原样；
  - `root.Setup(path, groundY, indoorGuard: true)`；`group.AddChild(root)` 仍是最后一步（`_Ready` 收集
    12 个网格 + 碰撞 + AnimationPlayer 并隐藏非在岗）；`BuiltCount += 6` 原样（11 处调用口径不变）。
  - 注意：`model` 为 null（资产缺失）时只 `PushError`，不再回退代码基元（不新增可见代码几何）。

## 5. 移除的可见代码几何（函数 + 节点名 + 旧行 → 新行）

| 函数 | 旧节点名（构造点） | 旧行（B2 后基线） | 处置 / 新行 |
|---|---|---|---|
| `BuildIndoorGuard` | `Body`（`new CapsuleMesh { Radius=0.18, Height=1.7 }`） | `src/CampusSpike.cs:5897` | **删除**；改 `NpcGuardVisual.CreateModel()`（L5897）挂 `GuardModel` 真模（root 入树前） |
| `BuildIndoorGuard` | `Head`（`new SphereMesh { Radius=0.16, Height=0.32 }`） | `:5902` | **删除**；真模 `hero_head`（共享 `NpcGuardHead` shader）+ 大檐帽（`Head` 骨） |
| `BuildIndoorGuard` | `Cap`（`new CylinderMesh { TopRadius=0.17, BottomRadius=0.17, Height=0.12 }`） | `:5908` | **删除**；`npc_guard_cap_s60.glb` 6 mesh 绑 `Head` 骨 |
| `BuildIndoorGuard` | `Nightstick`（`new BoxMesh { Size=(0.05,0.45,0.05) }`） | `:5914` | **删除**；`npc_guard_baton_s60.glb` 4 mesh 绑 `Right_Hand` 骨 |

运行时实测（`b3a/after-shot.log`）：6 名门卫均为 `meshes=12 [ArrayMesh=12]`（旧为
`[CapsuleMesh=1 SphereMesh=1 CylinderMesh=1 BoxMesh=1]`），无任何可见 `CapsuleMesh/SphereMesh/CylinderMesh/BoxMesh`。
保留未动：`BodyCollider`（`StaticBody3D` + `CollisionShape3D` `CapsuleShape3D` r0.18/h1.7）、6 个
`Guard_TB*` 节点名、`IndoorGuards` 分组、`Setup(... indoorGuard:true)`、`BuiltCount += 6`。

## 6. 同步的审计断言 / 基线（文件:行、旧 → 新）

| 文件:行 | 旧 | 新 | 实测 |
|---|---|---|---|
| `art/tools/audit_code_geometry.py` SITES（原 L260-264） | 4 条门卫构造点锚点：`5897 CapsuleMesh Guard_TB*/Body`、`5902 SphereMesh Guard_TB*/Head`、`5908 CylinderMesh Guard_TB*/Cap`、`5914 BoxMesh Guard_TB*/Nightstick`（各 runtime=6） | **删除 4 条**（对应代码构造点已删；文件头注释补 B3a 变更说明） | — |
| `art/tools/audit_code_geometry.py` SITES（`src/CampusSpike.cs` 其余 11 条） | `5966 UnitSphere`、`5970 Slab`、`5977 Pillar`、`6195 WGlowT_`、`6292 DuskPane_`、`6692 WGlowT_W`、`6860 Building`、`6868 RoofTrim`、`7004 SurfaceTool`、`8151 QuadMesh(Poster)`、`8560 QuadMesh(LampPool)` | 整体上移 11 行：`5955`、`5959`、`5966`、`6184`、`6281`、`6681`、`6849`、`6857`、`6993`、`8140`、`8549`（分类/批号/锁/must 全不变） | `--check` 0 stale / 0 unclassified |
| `art/tools/code_geometry_baseline_v2.json` | content_sites=84；CampusSpike visible_model=49 | **content_sites=80；CampusSpike visible_model=45**（`--update-baseline` 重写） | `CHECK_CODE_GEOM_V2_PASS content_sites=80 baseline=80` |
| `art/tools/code_geom_baseline.json`（旧护栏） | hits=34 baseline=34（CampusSpike 33 + PlayerAvatar 1） | **未改**（四件套不是 `GeometryKit.Box(`，旧护栏零变化） | `CHECK_NO_CODE_GEOM_PASS files=2 hits=34 baseline=34` |
| `README.md`（剩余代码几何 / B0 全量基线两段） | 39 处 / 168 命中 / 96 内容点（B1 后） | **34 处 / 152 命中 / 80 内容点**（B2+B3a 后实测；注明 B3a 四条不命中旧护栏口径） | 与 `--check`/旧护栏一致 |
| `devtools/Audit/SceneWiringAudit.cs` / `devtools/P1aSelfTest.cs` | — | **未改**（无判据需放宽；AUD-501/541 等按实测通过） | `--audit 221/0`、`P1A 1332` |

## 7. 截图对比（before / after 归档）

归档根：`reports/archive/blender-migration/b3a/`（本地取证归档，`.gitignore` 忽略 reports png 原口径）。
临时取证入口 `devtools/B3aShot.cs` 已在收口前删除、`DevToolsEntry.cs` 已还原；只移动相机/临时
`SetOnDuty(true)` + `SetProcess(false)` 定格，不改场景内容。TB2/TB3 1F 门卫位于门厅隔墙背面无地板/无灯
的既有楼壳空腔内（见 §9），近景同 before/after 统一加了一盏 dev-only 相机补光 `B3aPhotoFill`（Omni energy=1.5，
仅打光，不作为游戏运行时内容）。出口尺寸 1564×1021。

| 对象 | 视角 | before（旧代码基元） | after（B3a 真模） | 结论 |
|---|---|---|---|---|
| `Guard_TB1_F1`（TB1 1F 走廊） | 正面 3/4 | `b3a/before/before-Guard_TB1_F1-front.png` | `b3a/after/after-Guard_TB1_F1-front.png` | 旧：胶囊 + 头球 + 圆柱帽 + 悬浮橙盒；新：真模人体 + 藏青保安制服 + 金肩章/双排金扣/胸徽/领带/腰带金扣 + 大檐帽（金帽带/帽徽/帽舌）+ 手持发光警棍 |
| `Guard_TB1_F1` | 侧面 | `b3a/before/before-Guard_TB1_F1-side.png` | `b3a/after/after-Guard_TB1_F1-side.png` | 帽舌/帽顶/警棍/背包侧视贴合，警棍琥珀自发光下段可见；无悬浮 |
| `Guard_TB1_F1` | 背面（斜后） | —（旧机位被 B2a 隔墙挡住，作废已删） | `b3a/after/after-Guard_TB1_F1-back.png` | 背面：白衬衣领 + 金色肩章 + 深色装备包 + 警棍；无皮肤/拼色穿帮 |
| `Guard_TB2_F1`（TB2 1F） | 正面 3/4 | `b3a/before/before-Guard_TB2_F1-front.png` | `b3a/after/after-Guard_TB2_F1-front.png` | 旧胶囊半沉地面；新真模 1.70m 立于地坪（脚底对齐 `floorY=0`），全身可见 |
| `Guard_TB2_F1` | 侧前 3/4 | `b3a/before/before-Guard_TB2_F1-side.png` | `b3a/after/after-Guard_TB2_F1-threequarter.png` | 侧前：帽/制服/警棍层次清晰 |
| `Guard_TB3_F1`（TB3 1F） | 正面 3/4 | `b3a/before/before-Guard_TB3_F1-front.png` | `b3a/after/after-Guard_TB3_F1-front.png` | 同 TB2，全身真模站立 |
| `Guard_TB3_F1` | 侧前 3/4 | `b3a/before/before-Guard_TB3_F1-side.png` | `b3a/after/after-Guard_TB3_F1-threequarter.png` | 同上 |
| `Guard_TB1_F2`（2F 非在岗） | 走廊同理机位 | `b3a/before/before-Guard_TB1_F2-offduty-empty.png` | `b3a/after/after-Guard_TB1_F2-offduty-empty.png` | 默认 OffDuty：画面空走廊，无门卫；运行时 `visibleState=False`、`anim playing=False` |
| `Guard_TB2_F2`（2F 非在岗） | 壳内同机位 | `b3a/before/before-Guard_TB2_F2-offduty-empty.png` | `b3a/after/after-Guard_TB2_F2-offduty-empty.png` | 实心壳/墙内，画面无门卫；`visibleState=False`、`anim playing=False` |
| `Guard_TB3_F2`（2F 非在岗） | 壳内同机位 | `b3a/before/before-Guard_TB3_F2-offduty-empty.png` | `b3a/after/after-Guard_TB3_F2-offduty-empty.png` | 同上；`visibleState=False`、`anim playing=False` |
| 动画姿态对照（TB1_F1） | 正面同机位，`AnimationPlayer` 定格 | — | `b3a/after/after-Guard_TB1_F1-idle-t000.png` / `after-Guard_TB1_F1-idle-t075.png` | `guard_idle` 在岗循环播放（`after-shot.log`：`playing=True clip=guard_idle`）；t=0 与 t=0.75s 像素差 >20 共 1,863 px，变化包围盒 (651,145)-(938,983) 全部落在门卫身上，证明 idle 真在驱动且帽/棍随骨骼动 |

**检查结论**：未发现旧基元残留、门卫悬浮/穿模（TB2/TB3 脚底按地坪对齐后落地；TB1 脚底在 terrazzo 地面 0）、
2F 泄漏可见或材质丢失。正面/侧面/背面近景可见保安辨识度要素（大檐帽+帽徽+金帽带、藏青制服+金肩章+
两排四颗金扣+左胸徽章+衬衣领/领带、黑皮带金扣、黑皮鞋、手持琥珀夜光警棍）。

## 8. 性能与运行时成本

- `--p22-perf`（同机同口径，`b3a/p22-perf-after.log`）：
  - `P22_PERF frame_ms=29.31 dc=689 prim=1,328,522 vram_mb=1754`（`lows avg=29.31 p1=38.13 worst=38.13`；
    8 段去漂移 `slope=+2.326ms/段 delta=+0.49`，预热 60 帧后稳态 90 帧）。
  - 对 B2 收口参照（28.97 / 28.33 ms，dc 689，prim 1,328,522，vram 1752）：**dc 0 变化、prim 0 变化、
    vram +2 MB**（仅加载 2 个小件 GLB 网格缓冲，无新增贴图；npc_lod_v1 与贴图本就随具名 NPC 常驻）。
    `--p22-perf` 机位在主楼外正对主楼，视锥里不含室内门卫（且 2F 隐藏），帧时差在单次桌面噪声内。
- 门卫实际成本（仅 1F 3 名可能进入视锥）：每名 12 mesh / 32,032 tris；按旧 4 dc/名 → 新 12 dc/名计算，
  3 名同时可见最多 **+24 dc / +约 96k tris**（场景 1.33M prim 的约 +7%），2F 3 名完全不渲染。
- 2F 隐藏确认（`b3a/after-shot.log`）：3 个 `*_F2` 均 `visibleState=False`、`anim playing=False clip= t=0.00`；
  `_Ready` 收齐 12 网格后统一 `Visible=false`，`AnimationPlayer.Pause()` 避免不可见门卫的骨骼动画每帧更新；
  `Skeleton3D` 无动画活动不产生蒙皮更新。1F 在岗实测 `visibleState=True`、`anim playing=True clip=guard_idle`。
- 材质共享：`NpcGuardBodyUniform` / `NpcGuardHead` 在 `GeometryKit.ShaderCache` 各 1 实例（6 名共用）；
  配件 7 个材质在 `GeometryKit.SolidCache` 各 1 实例（6 名共用）；**无逐实例克隆**（AUD-541 通过）。

## 9. 遗留风险与备注

1. **TB2/TB3 1F 门卫的既有位置问题（未改红线）**：`Guard_TB2_F1/TB3_F1` 的 waypoint z=-72 落在 B2a 真模
   门厅隔墙（z −72.0..−71.7）的北侧空腔，不在门厅前室可达区内；从门厅侧看被隔墙完全遮挡，只能从
   北侧空腔（无地板、露出地形草地）看到。B3a 按红线**未改** SecurityGuardNPC 的 path/groundY/碰撞；
   旧胶囊同样在此处且半沉地面（root y=0.1 为历史值）。本批用 `floorY` 只把新真模视觉脚底对齐楼层
   地坪（F1=0 / F2=3.0），使门卫正常站立（视觉 1.70m，root/碰撞仍在 groundY=0.1），不改变巡逻/碰撞逻辑。
   若后续 B4/B5 允许调整室内门卫 waypoint 或门厅隔墙开门，可再让 1F 门卫回到门厅可见区；本批不动。
2. **idle 播放在巡逻移动时仍用站姿 idle**：`SecurityGuardNPC` 原有移动是“滑行”（无走路动画，StudentNPC
   亦有先例）；本批仅按工单要求安全播 idle，未驱动 walk。若后续要按位移切换 `idle/walk`，可在
   `SecurityGuardNPC` 里加 `Speed` 判定并复用同一 `guard_idle/guard_walk`（需另批验证）。
3. **帽型比例**：大檐帽为 `npc_lod_v1` 头部实测包围盒拟合（帽墙 y 1.590..1.672、帽顶 1.763、帽舌伸至
   z≈0.255），近景略偏高但帽墙/帽舌/金帽带/帽徽齐全可读；可在 `build_npc_guard_s60.py` 继续压扁帽顶/收窄帽墙
   重导（只影响小件 GLB）。
4. **底模近景瑕疵非本批引入**：`npc_lod_v1` 主角减面模在前襟/袖口有若干薄片状衣摆几何、背包下沿有空隙，
   极近景（<2m）侧面可见少量碎边；各学生 NPC 同款底模亦然。B3a 用更接近整体藏青的 shader（低对比细节）
   已明显弱化；若需要更干净近景应换源模或做网格修复，不在 B3a 范围。
5. **新增节点/资源量**：每个门卫子树由旧 ~6 节点（root + 4 mesh + 碰撞 + shape）变为 root + GuardModel
   (Armature/Skeleton3D/2 skinned mesh/AnimationPlayer/2 BoneAttachment/2 holder/10 配件 mesh) + 碰撞；
   节点数增加但 2F 隐藏 + 28m 可见距离兜底；`BuiltCount` 仍按 6 名门卫 `+= 6`（合计 built=1818 不变）。
6. **`guard_idle` 副本与原始 idle**：`NpcGuardVisual.ConfigureIdleLoop` 首次调用向 glb 的 `AnimationLibrary`
   追加 `guard_idle`（`Linear` 循环），不改 `idle` 原资源，具名 NPC 的 `idle` 行为不受影响；若未来
   npc_lod_v1 库改为只读，可改成自建 AnimationLibrary 实例。
7. **审计提示**：`audit_code_geometry.py` 为 B0 报告模式（默认不接 CI）；本批已 `--update-baseline` 并
   通过 `--check`（0 stale / 0 unclassified）。`CampusSpike.cs` 锚点行号对 B3a 后源码敏感，后续改该文件
   记得重锚。

## 10. 可重现命令（Blender 5.3，仓库根执行）

```powershell
# 建模 + 导出（--no-tex，运行期共享材质；不覆盖 npc_lod_v1）
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup `
    -P art\tools\build_npc_guard_s60.py -- --out art\src\npc\npc_guard_s60.blend
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b art\src\npc\npc_guard_s60.blend `
    -P art\tools\export_kit.py -- --out assets\art\models\npc `
    --only npc_guard_cap_s60,npc_guard_baton_s60 --no-tex
& $godot --headless --path . --import

# 门禁
dotnet build DormitoryNotesGodot.csproj -t:Rebuild -v q --nologo
dotnet test tests\DormitoryNotesGodot.Tests.csproj --nologo
dotnet test tests\Integration\DormitoryNotesGodot.Integration.Tests.csproj --nologo   # 需 GODOT_BIN
python art\tools\check_no_code_geom.py
python art\tools\audit_code_geometry.py --check
python tools\check_local_paths.py
& $godot --headless --path . --quit-after 30000
& $godot --headless --path . -- --audit
& $godot --path . -- --p22-perf
```

**工作区状态**：保留原 B0/B1/B2 未提交改动（`README.md`、`art/tools/code_geom_baseline.json`、
`devtools/Audit/SceneWiringAudit.cs`、`devtools/P1aSelfTest.cs`、`src/CampusSpike.cs`、`src/World/DormAssetKit.cs`、
`dorm_*`/`b2_*` 等未跟踪资产）+ B3a 新增/修改（`src/NPC/NpcGuardVisual.cs`、`src/NPC/SecurityGuardNPC.cs`、
`src/CampusSpike.cs`、`art/tools/audit_code_geometry.py`、`art/tools/code_geometry_baseline_v2.json`、
`art/src/npc/npc_guard_s60.blend`、`art/tools/build_npc_guard_s60.py`、`assets/art/models/npc/npc_guard_{cap,baton}_s60.*`、
`reports/archive/blender-migration/B3a-indoor-guards.md`、`reports/archive/blender-migration/b3a/**`）；`devtools/B3aShot.cs(.uid)`
已删除、`devtools/DevToolsEntry.cs` 已还原；未 commit / 未 push。