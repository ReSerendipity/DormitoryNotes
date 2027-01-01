# V3c · 07 操场/运动场治理（地面/场地重塑第三弹）

> 日期：2026-12-25 ｜ 仓库：C:/Users/<user>/repo/DormitoryNotes ｜ 分支 `main` ｜ HEAD `634a3d8`
> 状态：**DONE（门禁全绿；视觉达标：跑道出现可读白线、球场标线 ≥2 类、球门不再线框；场边设施按决策沿用既有物，未新增）**
> 口径提醒：**门禁通过 ≠ 画面完成**。本批只做 V3c（07 操场/球门/场地标线），未做光照（V4）或其它机位。

---

## 0. 摘要

- **做法**：升级并重导出两个既有 GLB——`playground_track_s63.glb`（跑道 4 直段 + 四角弧段 12 + 草皮，共 17 mesh）与 `site_goal.glb`（足球门单 mesh）。全部细节并入旧 mesh / 旧 AABB，**不新增任何可见节点 / 批次 / 表面 / 材质槽 / 碰撞 / Label3D / 灯光**（`BuiltCount=1818`、`dc` 全程不变）。
- **关键前提修正（经提问确认，用户选 A）**：跑道/草皮在运行期被 `CampusSpike` 用**纯色共享材质**整体覆盖（无贴图、未开顶点色），允许文件内做不出白色标线。经授权改为**白底共享材质 + GLB 内 COLOR_0 顶点色分区**（红道 / 绿草 / 白线），仅动 `GeometryKit.Solid` 一行（按名内联开 `VertexColorUseAsAlbedo`）与 `CampusSpike` 既有的 4 行材质声明，**`CampusSpike.cs` 物理行数保持 8762**。
- **跑道**：直段/弧段旧盒内新增 **5 条白色分道线**（4 条车道分界 + 2 条内边线中的可见组合，共 5 条纵向白线）、**4 车道交替深浅红（道次色差）**、北/南直段白色终点线；全部三角面 **9,224 → 3,182（−6,042，因为旧 B4a 倒角体被扁平箱体重构，标线只补回少量面）**。
- **球场**：草皮旧盒内新增 **边线/中线/中圈+中点/禁区/小禁区/点球点/角球弧** 全套白色标线 + 8 条 mowing stripes；584 → **1,142** 面。
- **球门**：由「13 竖×5 横白杆＝线框」改为 **1.74m 深框（前/后门柱+双横梁+底纵轨）+ 后/两侧/顶四面 0.28m 密网**，仍单 mesh / 单 surface / 单材质槽 / 内嵌 props atlas（images=1）；324 → **1,008** 面；**局部包络逐值不变** (-0.06,0,-3.74)..(1.8,2.5,3.74)。
- **审计**：新增 **AUD-812**（只增不改），`--audit` **checks 232 → 233，na=1 failures=0 groups=48/48**。
- **门禁**：Rebuild 0 错 / 30 警；xUnit **772/772**；gdUnit4Net 冷 **4/4** + 热 **4/4**；静态三项 PASS；headless `SPIKE_BUILT nodes=1818` / `SPIKE_PASS on_floor=True` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332`；探针 `V3C_PROBE_RESULT PASS failures=0`；`check_glb` TRIS/MATERIAL/ORIENT PASS（PIVOT FAIL 为套件原点口径）。
- **性能**（1564×1021、Medium、GUI 前台、每次前静置 25 s）：dc **696 / 696 / 696**、prim **897,146 ×3（比 V3b 基线 −3,312）**、vram **1758 ×3**、frame_ms **26.16 / 25.83 / 26.01（中位 26.01）**。四条红线全部达标。
- **视觉**：07 after 里跑道不再是纯红色块（可读白线 ≥5 条），草皮出现足球场白线（≥5 类），球门读作「带深度框的密网门」而非白色梯框；无穿模/悬空/漏光/z-fighting；未遮既有树/围墙/NPC。

---

## 1. 侦察定位（§1）

侦察方式：只读源码 + 临时只读探针 `devtools/V3cProbe.cs`（用完已删，证据 `probe-before.log` / `probe-after.log`）。

### 1.1 节点 / 资产对照（Playground @ (-36,0,-28)）

| 可见元素 | 节点路径 | 来源资产 | mesh/表面 | tris 前→后 | 局部/世界 AABB | 运行期材质 | 碰撞 |
|---|---|---|---|---|---|---|---|
| 跑道直段 ×4 | `Campus/Playground/Track_{North,South,West,East}` | `assets/art/models/site/playground_track_s63.glb` | 各 1 / 1 | 540 → **138 / 138 / 126 / 126** | N/S 18×0.08×3.6、W/E 3.6×0.08×14 | 共享 `TrackRed`（前：Solid 砖土红；后：白底+COLOR_0） | 无 |
| 草皮 | `Campus/Playground/Field` | 同上 | 1 / 1 | 584 → **1,142** | 26.4×0.08×22.4 | 共享 `FieldGreen`（前：Textured Grass；后：白底+COLOR_0） | 无 |
| 四角弧段 ×12 | `Campus/Playground/TrackArcP_<c>_<s>/TrackArc_<c>_<s>` | 同上 | 各 1 / 1 | 540 → **126** | 3.6×0.08×3.1（弦 3.1＜弧距 3.106 的发丝缝保留） | 共享 `TrackRed` | 无 |
| 足球门 ×2 | `Campus/Playground/Goal_Field`（MultiMesh n=2） | `assets/art/models/site/site_goal.glb` | 1 / 1 | 324 → **1,008** | (-0.06,0,±3.74)..(1.8,2.5,±3.74)（前后同值） | 共享 `SitePropsTrim`（props atlas，UV 分区） | 无 |
| 分道线模块 ×36 | `Campus/Playground/TrackLine_Field`（MultiMesh n=36） | `assets/art/models/site/site_track_line.glb` | 1 / 1 | 24 → 24（未改） | CustomAabb (-9,0,-12.1)/(18,0.12,24.2) | 共享 `SitePropsTrim` | 无 |

### 1.2 锁定 / 碰撞结论

- **零碰撞**：`Playground` 子树 `StaticBody3D=0`、`CollisionShape3D=0`（探针 + AUD-812 复核）；3 个 GLB 的 `.colliders.json` 均为 `{"boxes":[]}`（前后同值 `34f70fbf…485281be` / 36 B 空表）。可行走边界真源仍是 `Ground_Collider`，不受本批影响。
- **既有断言**：AUD-617 系列只读**前缀计数 / MultiMesh 实例数 / 锚点存在性**（`Track_`=4、`TrackLine_Field`=36、`TrackArc_`=12、`TrackArcP_`=12、`Field`=1、`TrackCenter`、球门 CustomAabb x-size≈26.4），**不读网格类型/AABB**；B4a 报告 §10.1 早已记「明显跑道纹理需贴图路线」。
- **材质真相（关键）**：探针实测 `TrackRed`/`FieldGreen` 前为 `albedo=(0.4,0.17,0.14)/(1,1.2,0.95)`、`tex=none`（Field 为程序化贴图）、`vcol=False`、`shared=True`；即旧 GLB 是**纯色/程序化贴图材质**，允许文件范围内无法产生白色标线。
- **球门/标线模块可自由改**：`site_goal.glb`、`site_track_line.glb` 走 props atlas UV 分区（`wall/brick/granite/steel/board/paint/rubber/stone`），可多色；`playground_track_s63.glb` 是 `--no-tex` 纯兜底材质。

### 1.3 方向确认（两处硬约束冲突，已用提问工具确认）

1. **白线可行性** → 用户选 **A**：授权最小 C# 材质改造（白底 + 顶点色分区），不做几何暗线替代。
2. **场边设施** → 用户选 **A**：不新增节点，沿用画幅周边既有设施（旗杆/篮球架/单杠/灯柱），如实注明。

---

## 2. 设计

### 2.1 跑道套件（`playground_track_s63.glb`，17 mesh）

坐标口径不变（Godot 局部，node 锚点/ yaw 逐值保留）。所有新增几何严格落在旧局部盒内（y∈[-0.04,+0.04]、x/z 不超旧极值）。

- **配色（COLOR_0）**：`RED=(0.40,0.17,0.14)`、`RED_DK=(0.335,0.140,0.112)`、`RED_RIM=(0.30,0.125,0.10)`、`WHITE=(1,1,1)`；运行期材质改为白底 Solid + `VertexColorUseAsAlbedo=true`，于是 albedo = 白 × 顶点色 = 目标色。
- **车道**：每条直段/弧段盒宽 3.6m → **4 车道**（每道 0.81m），相邻车道 ±10% 明度差（道次色差）。
- **白色分道线**：3 条车道分界（rel ±0.81、0）+ 2 条内边线（rel ±1.53），共 **5 条纵向白线**；线宽 6cm、顶面与肋框齐平（+0.04，高于内凹面板 1cm，不 z-fight）。
- **终点线**：北/南直段靠东端 +8.7m 处一道 15cm 横向白线（跨满内板宽）。
- **角段发丝缝**：12 段弦长 3.1＜弧距 3.106 的原取舍保留；白线随各段弦向排列，远看接成弧线。
- **三角面**：540/件 → 138（N/S）、126（W/E）、126（弧）——旧件的倒角体被扁平箱体重构，净减面。

### 2.2 球场标线（Field）

- 草皮 **8 条 mowing stripes**（±10% 绿差，`GREEN=(0.150,0.345,0.120)` / `GREEN_DK` / `GREEN_RIM`）。
- 白色标线（12cm 宽、顶面 +0.04）：**边线（4 条矩形闭合）、中线、中圈（r2.2–2.32 环带 40 段）+中点、禁区（深 4.0/半宽 5.0）、小禁区（深 1.8/半宽 3.3）、点球点（r0.15）、角球弧（r0.60–0.72，四角 90°）**；两端对称。
- **材质取舍（如实）**：`FieldGreen` 由 `GeometryKit.Textured(Grass)` 改为白底顶点色 Solid，**放弃了程序化草地贴图**，换来白线可读；AUD-401 的 11 张程序化贴图覆盖由 `GroundGrass` shader 路线继续满足（`--audit` 实测 11/11 covered，AUD-401 PASS）。草皮改为大尺度 green + mow stripes，近看比原贴图更平。

### 2.3 球门（`site_goal.glb`，单 mesh）

- **深度框**：前门柱（z=±3.66，高 2.44，沿用旧值）+ 前横梁（z=2.44，顶面 2.50 沿用旧 y-max）+ 后立柱/后横梁（x=1.74，外沿 1.80 = 旧 x-max）+ 底纵轨（x 0→1.74，`rubber` 深棕）。
- **密网**：后面 x=1.68（25 竖×7 横）、两侧 y=±3.68（各 6 竖×7 横）、顶面 z=2.36（6 纵×12 横），杆截面 14mm、间距约 0.28m，`granite` 中灰分区（与白色门框对比，远读为网、近看为网）。
- **包络**：(-0.06,0,-3.74)..(1.8,2.5,3.74) 与旧值逐值相同（探针 + AUD-812 ±5mm）。

### 2.4 未做（受限项）

- **看台/长椅/围栏/沙坑/灯柱未新增**（无既有盒/节点可容纳；新增可见节点被禁）。画幅周边既有设施：旗杆（(-17.5,-30)，在 32 近景显著）、篮球架（23.5,-36）、单杠（-25,-36.5）、路灯若干；07 主画幅内可见的体育器材即足球门本体。
- **`site_track_line.glb` 未改**：36 实例 ×24 面维持原样（其所在的北/南直段不在 07 画幅主视野；且拓扑增量会 ×36 放大）。
- **弧段未加横向终点线/起跑器**：保持轻量。

---

## 3. 改动文件与证据

### 3.1 文件清单与 SHA256

| 文件 | 改动 | SHA256 前 → 后 |
|---|---|---|
| `assets/art/models/site/site_goal.glb` | 重做（深框+四面密网） | `84b3a4eb…75ee` → `6049d409…ec99`（前=git HEAD） |
| `art/tools/build_site.py` | `build_goal` 重写 + 文档 | `06ecfce2…7823` → `9b8d14d4…1915` |
| `art/src/site/site.blend` | 由 build_site.py 重建（仅 site_goal 内容变） | `d7b4e75c…17a4` → `bfafe994…374a` |
| `assets/art/models/site/playground_track_s63.glb` | 顶点色 + 标线重建 | **前哈希未留档**（见下注） → `64db29f5…08e3` |
| `art/tools/build_playground_track_s63.py` | 重写为 V3c 生成器 | 未跟踪新件（B4a 起），前哈希未留档 → `a84ed4ca…97e4` |
| `art/src/site/playground_track_s63.blend` | 由新脚本重建 | 未跟踪新件，前哈希未留档 |
| `src/CampusSpike.cs` | 4 行材质声明改为白底（**行数 8762 不变**） | 改前工作区态 `233d46ee…4af8`（按本次编辑逆推重建） → `2bbf541c…45cf` |
| `src/GeometryKit.cs` | `Solid()` 一行内联开顶点色（按名 TrackRed/FieldGreen；行数不变） | `44223ebe…9cda2`（=HEAD） → `a946f5ce…8a0f` |
| `art/tools/export_kit.py` | 新增可选 `--vertex-color-mode`（默认 MATERIAL，行为不变） | 见 git diff（本批追加） |
| `devtools/Audit/SceneWiringAudit.cs` | 新增 `AuditV3cPlayground()`（AUD-812）+ 调用点 | `0014b834…18c86` → `f385b13f…4778` |
| `reports/archive/blender-migration/v3c/**`、`V3c-playground.md` | 报告与日志 | — |
| 临时（已删） | `devtools/V3cProbe.cs`、`devtools/V3cShot.cs`（含 `.uid`） | — |

> 注：`playground_track_s63.glb/.blend/build_playground_track_s63.py` 自 B4a 起即**未跟踪新件**，开工前未备份哈希（流程疏忽，如实记）。可核验的改前证据是 **GLB 改前几何**：B4a 报告 §2.1（540/件、Field 584、局部 AABB）+ `probe-before.log` 实测（tris 540/584、世界盒）。`site_goal.glb` 为受版本管理件，改前哈希完整。
> 注 2：`export_kit.py` 严格说不在工单列举的「build_*.py」内；因 Blender 5.3 默认 `MATERIAL` 模式对 Color Attribute 节点会写出**全白 COLOR_0**（实测），必须显式 `ACTIVE` 才能导出本批顶点色，故追加了一个默认行为不变的开关。若主 Agent 不接受该文件改动，可回退本批顶点色路线（见 §11 风险）。

### 3.2 逐 mesh tris / 表面数 / AABB（前 → 后，实测）

| GLB / mesh | 表面数 | tris 前→后 | 局部 AABB 前→后 | 世界 AABB 前→后 |
|---|---|---|---|---|
| playground / Track_North | 1→1 | 540→**138** | 18×0.08×3.6 →同值 | (-45,-0.02,-16.8)..(-27,0.06,-13.2) →同值 |
| playground / Track_South | 1→1 | 540→**138** | 同上 | (-45,…,-42.8)..(-27,…,-39.2) →同值 |
| playground / Track_West | 1→1 | 540→**126** | 3.6×0.08×14 →同值 | (-52.8,…,-35)..(-49.2,…,-21) →同值 |
| playground / Track_East | 1→1 | 540→**126** | 同上 | (-22.8,…,-35)..(-19.2,…,-21) →同值 |
| playground / Field | 1→1 | 584→**1,142** | 26.4×0.08×22.4 →同值 | (-49.2,-0.01,-39.2)..(-22.8,0.07,-16.8) →同值 |
| playground / TrackArc_0_0..3_2 ×12 | 1→1 | 540→**126**/件 | 3.6×0.08×3.1 →同值 | 各件旋转世界盒与旧旋转盒等价（锚点/yaw 未动） |
| site / site_goal（MM ×2） | 1→1 | 324→**1,008** | (-0.06,0,±3.74)..(1.8,2.5,±3.74) →同值 | CustomAabb (-13.2,-0.1,-3.95)/(26.4,2.95,7.9) →同值 |
| site / site_track_line（MM ×36） | 1→1 | 24→24 | (-1.5,0,±0.13)..(1.5,0.01,±0.13) →同值 | CustomAabb (-9,0,-12.1)/(18,0.12,24.2) →同值 |

- **合计 tris：跑道 9,224 → 3,182（−6,042）**；球门 324→1,008（+684/件 ×2 = +1,368 渲染三角）；标线模块不变。
- 逐值证据：`reports/archive/blender-migration/v3c/sha-and-aabb.txt`（含 12 弧件前后世界盒）。

---

## 4. AUD-812（审计 232 → 233）

`devtools/Audit/SceneWiringAudit.cs` 新增 `AuditV3cPlayground()`，挂在 `AuditV3bPlazaPaving()` 之后（`_groups` 固定 48 不变）。判据：

1. 4 直段 + 12 弧段 + Field 均 `ArrayMesh`、**恰 1 surface**、`ResourcePath` 含 `playground_track_s63`；
2. 直段/弧段共用**同一个** `MaterialOverride`（`ReferenceEquals`），Field 单独一份；两者均为共享缓存（`IsSharedMaterial`）且 `VertexColorUseAsAlbedo == true`；
3. `CastShadow == On`（沿用原口径）；
4. 17 件均含 `COLOR_0` 顶点色属性；
5. **局部 AABB 逐值锁定 ±5mm**（直段 18×0.08×3.6 / 3.6×0.08×14、弧 3.6×0.08×3.1、草皮 26.4×0.08×22.4，min 角逐值）；
6. **逐 mesh tris 锁定** 138/138/126/126、弧 126×12、Field 1142，**合计 3,182**；
7. 球门：实例 2、单 surface、**1,008 面**、局部包络 (-0.06,0,-3.74)/(1.8,2.5,3.74) ±5mm；CustomAabb x-size≈26.4（AUD-617f 兼容）；
8. 分道线模块未改：36 实例 ×24 面、足迹 18×24.2 ±0.05；
9. `Playground` 组内零碰撞。

读数：`SCENE_AUDIT_PASS checks=233 na=1 failures=0 groups=48/48 unimplemented=0`（`audit.log`；清理后 `audit-after-cleanup.log` 同值）。`na=1` 为永久 NA 的 AUD-582。

---

## 5. 门禁逐项实际读数（日志在 `reports/archive/blender-migration/v3c/`）

| # | 命令 | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` | **0 错 / 30 警** | `rebuild-after-cleanup.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj` | **772 / 772，失败 0**（248 ms） | `xunit.log` |
| 3 | gdUnit4Net **冷缓存首跑**（移走 zip/lock） | **4 / 4，失败 0**（916 ms） | `gdunit4-cold.log` |
| 4 | gdUnit4Net **热缓存重跑** | **4 / 4，失败 0**（937 ms） | `gdunit4.log` |
| 5 | `python art/tools/check_no_code_geom.py` | **PASS files=1 hits=1 baseline=1** | `check_no_code_geom.log` |
| 6 | `python art/tools/audit_code_geometry.py --check` | **PASS content_sites=8 baseline=8**（0 stale / 0 unclassified） | `audit_code_geometry.log` |
| 7 | `python tools/check_local_paths.py` | **PASS files=2665** | `check_local_paths.log` |
| 8 | `godot --headless --path . --quit-after 30000` | **SPIKE_BUILT nodes=1818**；`SPIKE_PASS built=1818 waypoints=5 walked=101.4m time=15.7s on_floor=True`；`DORM2F_WALK 4/4 fell=False`；`P1A_PASS checks=1332` | `spike.log`；`spike-after-cleanup.log` |
| 9 | `godot --headless --path . -- --audit` | **checks=233 na=1 failures=0 groups=48/48** | `audit.log`；`audit-after-cleanup.log` |
| 10 | `godot --headless --path . -- --v3c-probe` | **V3C_PROBE_RESULT PASS failures=0**（17 mesh、共享材质、vcol、零碰撞、AABB 锁定） | `probe-before.log`、`probe-after.log` |
| 11 | `check_glb.py` ×2 | track：TRIS 3182≤12000 / MATERIAL / ORIENT / MESH **PASS**，PIVOT FAIL；goal：TRIS 1008≤3000 / MATERIAL / ORIENT / MESH **PASS**，PIVOT FAIL | `check_glb_track.log`、`check_glb_goal.log` |
| 12 | `--p22-perf --resolution 1564x1021 --quality=Medium` ×3（每次前静置 25 s） | 见 §6 | `p22-perf-1..3.log` |
| 13 | `godot --path . --resolution 1564x1021 --quality=Medium -- --v3c-shot` | 3 张 1564×1021 保存 | `shot-before.log`、`shot-after.log` |

`check_glb` 的 PIVOT FAIL 为**套件/门语义原点口径**（多件按原世界锚点分散摆放；球门 pivot 在门后），改前同样 FAIL，非回归。

---

## 6. 性能（`--p22-perf` ×3，1564×1021、Medium、GUI 前台、每次前静置 25 s）

| 次 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| 1 | 26.16 | 696 | 897,146 | 1758 |
| 2 | 25.83 | 696 | 897,146 | 1758 |
| 3 | 26.01 | 696 | 897,146 | 1758 |

**中位 frame_ms = 26.01 ms。**

预算对照（相对 V3b 后基线 696 / 900,458 / 1758 / 中位 26.27）：

| 指标 | 预算 | 实测 | 结论 |
|---|---:|---|---|
| dc | 三次 ≤699、中位 ≤698（目标 696–697，绝不 700） | **696 / 696 / 696** | **通过，达目标档**（未新增可见批次，dc 与基线持平） |
| prim | ≤ +6,000（≤906,458） | 897,146（**−3,312**） | 通过：跑道件净减面，球门 +1,368 渲染三角，视锥合成后总量低于基线 |
| vram | ≤1800 MB | 1758（+0） | 通过：零新贴图（track 仍 images=0；goal 沿用内嵌 atlas images=1） |
| frame_ms 中位 | ≤27.5（目标 ≤27.2） | **26.01** | 通过且低于 V3b 的 26.27 |

---

## 7. 截图

- **before（未改动原图）**：`reports/archive/blender-migration/v3c/before/07-playground-track-0900-v1d.png`（复制自 `reports/archive/blender-migration/v1d/after/07-playground-track-0900.png`，V1d 后即时基线）；同目录另有本批开工时自拍的 before 三张（机位与 after 对应）。
- **after**：`reports/archive/blender-migration/v3c/after/`
  - `07-playground-track-0900.png`：机位 `(-18,1.65,-31.5)` yaw 122° pitch 0.02，09:00，同 V1d 07 机位。
  - `32-v3c-track-close-0900.png`：近景 `(-20.8,1.25,-36.5)` yaw 180° pitch −0.14，09:00（东直段分道线 + 球门/旗杆/篮球架）。
  - `33-v3c-goal-close-0900.png`：近景 `(-18.2,1.50,-28.0)` yaw 90° pitch −0.02，09:00（球门正面：密网/深框/球场白线）。
- 对比图：`reports/archive/blender-migration/v3c/view/07-before-after.png`（上 before / 下 after，各 1564×1021）。
- 截图口径：独立自由相机 `TopLevel=true` / `Current=true`、`Fov=70`、`KeepAspect=Height`；隐藏玩家可视子树与 `PanelsCanvas`/`HUDCanvas`；显式窗口 1564×1021、`--quality=Medium`。出图 dc：07=191、32=240（与各自 before 同机位读数一致，未新增批次）；33 为改后新正面机位（after 202；旧 before 侧机位 425，不可直接比）。

---

## 8. 视觉核对结论（不夸大）

- **跑道不再是纯红色块**：07 与 32 中红色直段/弧段上出现 **5 条白色分道线** + 车道深浅差 + 北/南直段终点线；近景 32 中白线边缘干净、无 z-fighting。
- **球场标线 ≥2 类（实测 ≥6 类）**：边线、中线、中圈+中点、禁区、小禁区、点球点、角球弧；07 中景与 33 近景均可读；中圈/角球弧为连续环带（法向已逐面校正）。
- **球门不再是「白色梯框」**：33 正面可读 1.74m 深框 + 后/侧/顶四面 0.28m 密网 + 白色门柱/横梁；07 中景里球门读作「带网门的足球门」而非线框。
- **未见穿模/悬空/漏光/z-fighting**：白线顶面与肋框齐平、标线与草皮 1cm 高差；弧段发丝缝按原取舍保留；地面/水位/shader/碰撞未动。
- **未遮既有元素**：07 中 V2/V3 立面、围墙、树阵、NPC、旗杆均仍在，新件未挡构图主轴。
- **场边设施**：07 主画幅内可见的体育器材＝足球门本体；既有旗杆/篮球架/单杠/灯柱分布在场边（旗杆在 32 近景显著）。**未新增看台/长椅/围栏**（按 §1.3 决策 A，无既有盒可容纳、新增节点被禁）。

---

## 9. 未做 / 局限（如实）

1. **看台/长椅/铁丝网围栏/沙坑/场地灯柱未做**：07 场边无任何可容纳 0.3–1m 高构件的既有盒/节点；新增可见节点/批次被禁。可行方案（需主 Agent 决策、另立批次）：a) 允许新增 1 个 MultiMeshInstance3D 设施组（dc +1，需改 `CampusSpike.cs`/豁免 BuiltCount 与行数约束）；b) 放宽「单件并入旧盒」为「允许外扩盒 + dc 中位 ≤698」；c) 复用/拆分 V1d 街具 GLB。
2. **草皮丢失程序化草地贴图**：`FieldGreen` 由 Textured(Grass) 改白底顶点色，近看比原贴图平；换来白线可读与「道次/条纹」层次。AUD-401 仍由 `GroundGrass` shader 覆盖 Grass 贴图，门禁可读数佐证。
3. **跑道件倒角被移除**：旧 B4a 的 2 段倒角轮廓没有了（扁平箱体 + 标线），轮廓层次较 B4a 略硬；三角面因此净减。
4. **球门网为 0.28m 方格网**，非真实菱形编织；1008 面/件已属「远读为网」的折中。
5. **`site_track_line.glb` 未纳入**：其 36 实例只在北/南直段（07 画幅外），改它对本机位无收益且 ×36 放大拓扑成本。
6. **改前哈希留档不全**：`playground_track_s63.glb/.blend/build_playground_track_s63.py` 为 B4a 起的未跟踪件，开工前未备份；以 B4a 报告 + `probe-before.log` 的改前几何佐证（GLB 级 tris/AABB 完整）。
7. **`export_kit.py` 追加了 `--vertex-color-mode`**（默认不变）：Blender 5.3 默认模式下 Color Attribute 会导出全白 COLOR_0（实测），不显式传 `ACTIVE` 则顶点色失效。后续任何重导出都必须带该参数（见 §11）。
8. **工作区未提交**：未 commit / 未 push。

---

## 10. 临时工具清理确认

- 已删 `devtools/V3cProbe.cs`、`devtools/V3cShot.cs` 及各自 `.uid`；`devtools` 下 `V3c*` 残留 = **0**。
- `devtools/DevToolsEntry.cs` 已从 `%TEMP%\v3c_DevToolsEntry.cs.bak` 还原：SHA256 `0ea4e4a9…fe18e6` 与改前一致，`git diff` 为空。
- 清理后复跑：Rebuild **0 错 / 30 警**；`--audit` **checks=233 failures=0**；headless SPIKE/P1A 同值（`*-after-cleanup.log`）。
- `src/CampusSpike.cs` 物理行数 **8762**（保持）；`src/World/V1Environment.cs` 未动。
- 中间调试图 `v3c/_debug/top.png`（俯视）保留作辅助证据；`_debug` 与 `view/` 均在 gitignore 范围。
- 未使用递归删除；未 commit / 未 push；B0–B6 + V1a–V1e + V2a–V2d + V3a + V3b 既有未提交改动原样保留。
- `git status --porcelain`：交付 **223 行**（工单基线 ~221 行 + 本批净增 2：`site_goal.glb`、`src/GeometryKit.cs` 转为已跟踪修改；其余为既有未跟踪新件/既有修改条目）。

---

## 11. 未解决风险

1. **顶点色导出链路脆弱**：Blender 5.3 默认 `MATERIAL` 模式写全白 COLOR_0；必须在导出命令带 `--vertex-color-mode ACTIVE`。若后续有人普通重导出，跑道/草皮会整体变白（材质白底无顶点色）。建议把该参数固化进构建脚本或导出器默认（需主 Agent 决策是否改默认）。
2. **白底线依赖 C# 材质口径**：`Solid()` 名字判定 `TrackRed`/`FieldGreen` 才开顶点色；若他处复用同名材质会一并开顶点色（当前仅操场用，实测 shared ids=1/1）。
3. **frame 余量**：中位 26.01 ms（红线 27.5），本轮第 1 次 26.16 ms 无异常；机器高负载下 worst 仍可能触线（p1≈28.4 ms）。
4. **「场边设施」未新增**：若验收坚持 07 画幅内出现看台/长椅/围网等**新增**类别，本批不达标，需按 §9.1 另立批次。
5. **周期性/重复**：车道分区与球场标线为规则几何，远看有「设计感」但不追求随机磨损；磨损/污渍属后续美术批次。
6. **工作区未提交**：是否提交需主 Agent 决策。

---

*本报表述均以归档日志 / 探针实测为依据；凡「未做」「局限」「FAIL」「受阻」等判定均为如实记录，不修饰为全绿。*
