# V2 视觉升级「V2 总收口」报告（V2a–V2d）

> **后续更新（2026-12-27，V8b）**：本文中 AUD-808「tris trim **4632**」及 `cant_shell_trim` 1644→4632 的读数已被后续回收取代——旧「食堂打饭」背板 `sign_board_outer/inner` 已移除，AUD-808 精确锁更新为 **trim 4,588 tris**、trim 世界 AABB 西界 10.92→**10.913**（`wall` 1,320 / `counter` 1,368 等其余断言不变）；详见 [V8-canteen-sign.md](V8-canteen-sign.md) §12。本文历史读数保持原样，不改写。

> 日期：2026-12-25 ｜ 仓库：C:/Users/<user>/repo/DormitoryNotes ｜ 分支 `main` ｜ HEAD `634a3d8`
> 状态：**DONE（只读复跑全部门禁达线；工作区未 commit / 未 push）**
> 口径提醒：**门禁通过 ≠ 画面完成**。本批只做 V2 收口（只读复跑 + 汇总），未改任何产品代码 / 资产 / 审计断言 / 测试 / 既有报告正文，未新建临时工具；V2 交付的是**四个主视角立面的二次细化**（09 左侧空山墙 / 06 主楼中央白块与入口 / 04·05 食堂西立面与屋顶 / 09·16 宿舍正立面），地面 / 广场 / 湖岸 / 光照 / 英雄资产仍是后续范围。
> 本批改动仅限：新增本报告 + `reports/archive/blender-migration/v2final/` 复跑日志。

---

## 0. 摘要

- **四批一句话**：V2a 把 09 左侧那面「纯灰空山墙」做成 2 列 × 4 层真窗 + 线脚 + 管线 + 宣传板；V2b 把 06 中央「白色补丁」重做为竖向钟塔构图 + 底层入口层次；V2c 给 04 食堂西立面补雨棚/价目牌/背板/管线、给 05 屋顶补太阳能/水箱/排烟/检修口；V2d 给 09·16 宿舍正立面补腰线/壁柱/空调/百叶罩/晾晒杆/公告牌/入口墙裙。
- **做法统一为 A 方案**：四批均**升级并重导出既有 GLB**、细节并入既有 mesh，**不新增任何 MeshInstance / MultiMesh / surface / 材质槽 / 碰撞 / Label3D / 灯光 / 交互**，因此 `SPIKE_BUILT nodes=1818` 全程不变。
- **终态读数**（1564×1021、Medium、GUI 前台空闲、每轮前静置 25 s）：dc **696 / 696 / 696**（最大 696）、prim **889,762 ×3**、vram **1758 MB ×3**、frame_ms **29.70 / 25.35 / 26.76**（中位 **26.76 ms**；第 1 轮偏高为密集构建/审计后的瞬时读数，详见 §3/§10）。
- **审计**：`SCENE_AUDIT_PASS checks=230 na=1 failures=0 groups=48/48 unimplemented=0`；AUD-806 / 807 / 808 / 809 四条新断言均在源码中且已挂载（`SceneWiringAudit.cs` 第 108–111 行调用）。
- **门禁**：build 0 错 / 30 警；xUnit **772 / 772**；gdUnit4Net 热缓存 **4 / 4**（冷缓存沿用 V2d）；静态三项 PASS；spike `SPIKE_BUILT nodes=1818` + `SPIKE_PASS` + `DORM2F_WALK 4/4` + `P1A_PASS checks=1332`。
- **V2 总红线（相对 B6）全过**：dc 696 ≤ 699（+37，余 **3 格**）；prim 889,762 ≤ +180k（+20,089）；vram 1758 ≤ 1800（余 42 MB）；frame 中位 26.76 ≤ 27.5（余 0.74 ms）。
- **主要遗留**：早餐窗口浮空字仍悬空；食堂南/北/东立面与女儿墙压顶未做；宿舍未做窗内窗帘/阳台（MultiMesh 共用 mesh + 遮亮窗风险）；06 窗阵/空调盒节奏未动；V3–V5 未启动；工作区未提交。

---

## 1. 四批总表

| 批次 | 主题 | 机位（时刻） | 治理对象 / 节点 | GLB（mesh 数） | tris 前 → 后（Δ） | AUD | checks | 门禁关键读数（dc / prim / vram / frame 中位） | 报告 |
|---|---|---|---|---|---|---|---|---|---|
| V2a | 09 左侧空山墙 | `(28,2,-63.5)`→`(16,2.2,-71)` yaw 57.99° pitch 0.014（13:00）+ 近景 20/21 | 教学楼右翼东端山墙 `Vis_TeachWingFacade/Vis_WingWall` | `teach_wing_facade.glb`（8） | 4,728 → **5,892（+1,164）** | AUD-806 | 226 → 227 | 697×3 / 884,734×3 / 1757 / **26.26** | [V2a-facade-blankwall.md](V2a-facade-blankwall.md) |
| V2b | 06 主楼中央白块 + 入口 | `(-14,2.3,-34)` yaw 0° pitch 0.12 rad + 近景 22/23 | 中央竖向体块 `Vis_TeachTowerStone` + 底层入口 | `teach_facade_extra.glb`（6） | 192 → **796（+604）** | AUD-807 | 227 → 228 | 698×3 / 886,741×3 / 1757 / **24.14** | [V2b-mainblock-center.md](V2b-mainblock-center.md) |
| V2c | 04·05 食堂立面与屋顶 | 04 `(3,1.65,-33)` yaw −50° pitch 0.07；05 `(18,10,-30)`→`(18,4.2,-45)` | 食堂西立面 + 屋顶设备层（`cant_shell_trim` / `cant_counter`） | `cant_shell.glb`（2 mesh 参与）+ `cant_counter.glb`（2 surface） | 4,068 → **7,320（+3,252）** | AUD-808 | 228 → 229 | 697/698/698（中位 698）/ 888,590/889,993/889,993 / 1757 / **24.36** | [V2c-canteen-roof.md](V2c-canteen-roof.md) |
| V2d | 09·16 宿舍正立面 | 09 `(28,2.0,-63.5)`→`(16,2.2,-71)`；16 `(17,2,-68)`→`(17,6.4,-79)` | 宿舍正立面 `DormDress_Rain` / `DormDress_Step` + 入口层 | `dorm_dressing.glb`（14） | 16,996 → **21,976（+4,980）** | AUD-809 | 229 → 230 | 696×3 / 889,762×3 / 1758 / **26.43** | [V2d-dorm-facade.md](V2d-dorm-facade.md) |

- **V2 tris 增量合计**：1,164 + 604 + 3,252 + 4,980 = **+10,000**（按四份前批报告实测逐批求和，见 §6 改动清单）。
- 四批共升级 **4 个 GLB**（分属 4 个 kit）、新增 **4 条审计断言**，`SPIKE_BUILT nodes=1818` 始终不变；碰撞表全部为空；四批报告中的 `colliders.json` 均**前后同值**。
- 审计链：B6 221 → V1 终态 **226** → V2a **227** → V2b **228** → V2c **229** → V2d/终态 **230**；`na=1`（AUD-582 永久 NA）、`failures=0`、`groups=48/48`、`unimplemented=0`。

---

## 2. 性能轨迹（B6 → V1 → V2 → 本收口终态复跑）

固定口径：`--resolution 1564x1021 --quality=Medium`、GUI 前台空闲；每格为三次读数（V2 各批见其报告）。

| 阶段 | dc | prim | vram_mb | frame_ms（1/2/3） | frame 中位 | 来源 |
|---|---|---|---|---|---|---|
| B6 基线 | 659 / 659 / 658 | 869,673 / 869,673 / 868,270 | 1756 | 24.52 / 24.53 / 25.47 | 24.53 | `b6/final-p22-perf-*.log` |
| V1 终态 | 698 / 697 / 697 | 884,973 / 883,570 / 883,570 | 1757 | 23.91 / 26.41 / 26.51 | 26.41 | `v1final/p22-perf-*.log` |
| V2a | 697 / 697 / 697 | 884,734 ×3 | 1757 | 26.26 / 26.09 / 26.42 | 26.26 | `v2a/p22-perf-*.log` |
| V2b | 698 / 698 / 698 | 886,741 ×3 | 1757 | 24.14 / 24.11 / 25.03 | 24.14 | `v2b/p22-perf-*.log` |
| V2c | 697 / 698 / 698 | 888,590 / 889,993 / 889,993 | 1757 | 25.71 / 24.36 / 23.74 | 24.36 | `v2c/p22-perf-*.log` |
| V2d | 696 / 696 / 696 | 889,762 ×3 | 1758 | 26.14 / 26.56 / 26.43 | 26.43 | `v2d/p22-perf-*.log` |
| **V2 终态复跑（本批）** | **696 / 696 / 696** | **889,762 ×3** | **1758 ×3** | **29.70 / 25.35 / 26.76** | **26.76** | `v2final/p22-perf-1..3.log` |

- **dc 轨迹**：B6 659 → V1 终态 698（+39）→ V2a 697 → V2b 698 → V2c 697/698/698 → V2d 696 → V2 终态 696。V2 四批**均未新增独立可见批次**，dc 相对 V1 终态最大值为 **−2**（V2d 修正错位腰带使 `DormDress_Step` 世界盒 z 上限由 +0.075 收回到 −78.016，盒收缩、dc 未升反降）。
- **prim 轨迹**：B6 869,673 → V1 终态 884,973 → V2a 884,734（视锥波动 −239）→ V2b 886,741 → V2c 889,993（最大）→ V2d 889,762 → 终态 889,762。相对 B6 **+20,089**；相对 V1 终态最大 884,973 约 **+4,789**。
- **vram 轨迹**：1756（B6）→ 1757（V1、V2a、V2b、V2c）→ **1758**（V2d、V2 终态）。
- **frame 中位轨迹**：24.53 → 26.41 → 26.26 → 24.14 → 24.36 → 26.43 → **26.76**（本批复跑）。第 1 轮 29.70 为密集构建/审计后瞬时偏高；第 2/3 轮 25.35 / 26.76 回落到 V2d 邻近档，故取**中位 26.76**。红线对账一律以中位为准，同时如实保留三轮原值。
- 读数波动（如实）：dc 有 ±1 抖动史（V1d 曾 692/693/694）；prim 同代码可有 ±1.4k 视锥波动（V1c 882,537 vs 881,134）；perf 必须固定 1564×1021 + Medium + GUI 前台，跨批对比前先统一分辨率。

---

## 3. 本收口只读复跑 · 逐命令实际读数

环境：PowerShell 7，仓库根；每条 Godot / GdUnit 命令均已前置 `$env:DOTNET_ROOT="$env:USERPROFILE/.dotnet"`、`$env:PATH="$env:DOTNET_ROOT;$env:PATH"`，Godot 另设 `$env:GODOT_BIN`。日志全部在 `reports/archive/blender-migration/v2final/`。

| # | 命令 | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild --nologo` | **0 错 / 30 警**（6.40 s） | `rebuild.log`（首跑留档 `rebuild-initial.log`） |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | **已通过 772 / 总计 772，失败 0**（253 ms） | `xunit.log` |
| 3 | gdUnit4Net **热缓存重跑**（未清缓存） | **4 / 4，失败 0**（886 ms） | `gdunit4.log` |
| 4 | `python art/tools/check_no_code_geom.py` | **CHECK_NO_CODE_GEOM_PASS files=1 hits=1 baseline=1** | `check_no_code_geom.log` |
| 5 | `python art/tools/audit_code_geometry.py --check` | **CHECK_CODE_GEOM_V2_PASS content_sites=8 baseline=8**（扫描 79 = collision_aux 66 + 内容 8 + excluded_infra 5；0 stale / 0 unclassified） | `audit_code_geometry.log` |
| 6 | `python tools/check_local_paths.py` | **CHECK_LOCAL_PATHS_PASS files=2665** | `check_local_paths.log` |
| 7 | `godot --headless --path . --quit-after 30000` | `SPIKE_BUILT nodes=1818`；`SPIKE_PASS built=1818 waypoints=5 walked=101.4m time=15.7s on_floor=True`；`DORM2F_WALK waypoints=4/4 fell=False`；`P1A_PASS checks=1332`；既有噪声 2 条 ERROR：`Node not found: "Camera3D"`（P1fStepWalker）与 `FirstPersonController._Ready()` NRE（各批 spike 均存在，非本批引入；P1A 仍 PASS） | `spike.log` |
| 8 | `godot --headless --path . -- --audit` | **SCENE_AUDIT_PASS checks=230 na=1 failures=0 groups=48/48 unimplemented=0**；另有 1 条 `SCENE_AUDIT_NA AUD-582`（永久 NA，既有） | `audit.log` |
| 9 | `--p22-perf --resolution 1564x1021 --quality=Medium` ×3（每次前静置 25 s） | frame 29.70 / 25.35 / 26.76（中位 26.76）；dc 696 / 696 / 696；prim 889,762 ×3；vram 1758 ×3 | `p22-perf-1.log`、`p22-perf-2.log`、`p22-perf-3.log` |
| 10 | gdUnit4Net **冷缓存首跑** | **本批未重做**（工单允许沿用 V2d 冷缓存记录：移走 zip/lock 后 4/4、失败 0，见 `v2d/gdunit4-cold.log`） | — |
| 11 | `check_glb.py` 只读复核 | **本批未重复执行**；沿用 V2a–V2d 各自 `check_glb.log`（V2a/V2b/V2d 为 PIVOT FAIL、V2c 两件的 PIVOT FAIL，均为套件原点设计预期，非回归） | `v2a..v2d/check_glb.log` |

### 3.1 AUD-806–809 齐全性核验

源码 `devtools/Audit/SceneWiringAudit.cs`（只读 grep）：

- 调用点：第 **108–111** 行依次为 `AuditV2aWingGable();` / `AuditV2bFacadeCenter();` / `AuditV2cCanteenRoof();` / `AuditV2dDormFacade();`
- 定义与断言 ID：`AUD-806`（L3843/3849/3893）、`AUD-807`（L3900/3910/3964）、`AUD-808`（L3993/4003/4072）、`AUD-809`（L4082/4090/4141）
- 结论：**四条新断言全部在位且已挂载**，`checks=230` 与之相符。

### 3.2 本收口开局两次失败的根因（如实记录）

首次 spike 与 gdUnit 分别报 `Cannot instantiate C# script ... CampusSpike.cs`（实为 `FileNotFoundException: System.Runtime, Version=9.0.0.0`）与 `GODOT_BIN is not set`。根因是**只读复跑命令未把 .NET / Godot 运行环境注入子进程**，非代码或资产回归：修正后同一 HEAD、同一工作区复跑即全绿。两次失败日志分别留档 `spike.log`（已被成功日志覆盖，失败堆栈见本节文字）与 `gdunit4-initial.log`（GdUnit 缺 GODOT_BIN 的 4 条 not-executed 记录）。本收口未因此改动任何文件。

---

## 4. V2 总红线对账（相对 B6：659 / 869,673 / 1756 / 帧中位 24.53）

| 指标 | 红线 | V2 终态实测 | 相对 B6 增量 | 余量 | 结论 |
|---|---:|---|---:|---:|---|
| dc | 总 ≤ 699（+40） | **696**（三轮全 696） | **+37** | **3 格** | 通过：因四批均并入旧盒、无新增可见批次，且 V2d 盒收缩，较 V1 终态 698 还低 2 |
| prim | ≤ +180k（总 ≤ 1,049,673） | 最大 **889,762** | **+20,089** | ≈159,911 | 通过：约为红线的 11%；同代码 prim 有 ±1.4k 视锥波动 |
| vram | ≤ 1800 MB | **1758 MB** | **+2** | **42 MB** | 通过：稳定在 1757–1758 |
| frame_ms 中位 | ≤ 27.5 ms | **26.76 ms** | **+2.23 ms** | **0.74 ms** | 通过：三轮 29.70 / 25.35 / 26.76，中位达标；第 1 轮瞬时偏高已如实注明 |

> 结论：四条红线全部满足，dc 余量由 V1 收口的「贴线 1 格」恢复到 **3 格**（得益于 V2 四批全部「并入旧盒、不新增批次」+V2d 盒收缩）；frame 余量偏薄（0.74 ms），高负载下 worst 可达 32–34 ms，工单口径为中位。

---

## 5. 审计链（AUD-806 → AUD-809，checks 226 → 230）

| AUD | 归属 | 一句话说明 |
|---|---|---|
| AUD-806 | V2a | `Vis_TeachWingFacade` 组在树；8 mesh 齐备；每 mesh 恰 1 surface、名后缀 `<名>_mesh`、共享材质、`CastShadow=On`、零碰撞；**8 mesh 总三角面 == 5892** 且 `Vis_WingWall == 24` |
| AUD-807 | V2b | `Vis_TeachFacadeExtra` 组在树；6 mesh 齐备；1 surface、共享材质、`CastShadow=On`、零碰撞；逐 mesh 三角面锁定 TowerStone 676 / BrickBase 48 / Parapet 12 / ParapetShadow 12 / Concrete 12 / AntennaIron 36，总和 **796** |
| AUD-808 | V2c | `CanteenShellRoot/CanteenKit_Shell/cant_shell` 在树；trim/wall 两 mesh 1 surface、共享材质、`CastShadow=On`、零碰撞；**世界 AABB 逐值锁定**（±1cm）；tris trim **4632** / wall **1320**；打饭窗口雨棚并入 `cant_counter`：surf==2、tris **1368**、AABB 未胀 |
| AUD-809 | V2d | `Vis_DormDressing/dorm_dressing` 组在树；14 mesh 齐备；1 surface、共享材质 override、`CastShadow=On`、零碰撞；**世界 AABB 逐值锁定**；逐 mesh tris Rain **6264** / Step **5060** / 合计 **21976** |

- checks 链：B6 221 → V1 226 → V2a 227 → V2b 228 → V2c 229 → V2d/终态 **230**。
- 静态：`content_sites=8 baseline=8`（扫描 79，0 stale / 0 unclassified）；`check_no_code_geom files=1 hits=1 baseline=1`；`check_local_paths files=2665`。
- `src/CampusSpike.cs` 物理行数 **8762**（交付复核 `(Get-Content).Count = 8762`，非空行 8062）；`devtools/DevToolsEntry.cs` diff **0 行**（干净）。

---

## 6. 改动文件总清单（V2a–V2d，全部本地未提交）

| 批次 | GLB（升级重导出） | .blend | 生成脚本 | 审计 | 报告与证据目录 |
|---|---|---|---|---|---|
| V2a | `assets/art/models/teach/teach_wing_facade.glb` | `art/src/teach/teach_wings.blend` | `art/tools/build_teach_wings.py` | `devtools/Audit/SceneWiringAudit.cs`（AUD-806） | `V2a-facade-blankwall.md` + `v2a/` |
| V2b | `assets/art/models/teach/teach_facade_extra.glb` | `art/src/teach/teach_extra.blend` | `art/tools/build_teach_extra.py` | 同上（AUD-807） | `V2b-mainblock-center.md` + `v2b/` |
| V2c | `assets/art/models/cant/cant_shell.glb`、`assets/art/models/cant/cant_counter.glb` | `art/src/cant/cant.blend` | `art/tools/build_cant.py` | 同上（AUD-808） | `V2c-canteen-roof.md` + `v2c/` |
| V2d | `assets/art/models/site/dorm_dressing.glb` | `art/src/site/dorm_real_s51.blend` | `art/tools/build_dorm_real_s51.py` | 同上（AUD-809） | `V2d-dorm-facade.md` + `v2d/` |

**逐批 tris 前 → 后（实测求和）**

| 批次 | mesh 明细 | 前 → 后 | Δ |
|---|---|---|---|
| V2a | WingBand 132→204、WingFrame 2892→3408、WingAc 96→276、WingSeam 696→936、WingSill 672→768、WingPier 168→228（WingWall/LinkDeck 不变） | 4,728 → 5,892 | **+1,164** |
| V2b | TowerStone 96→676、BrickBase 24→48（其余 4 mesh 不变） | 192 → 796 | **+604** |
| V2c | `cant_shell_trim` 1644→4632（+2988）、`cant_counter` 1104→1368（+264）、wall 1320 不变 | 4,068 → 7,320 | **+3,252** |
| V2d | `DormDress_Rain` 2472→6264（+3792）、`DormDress_Step` 3872→5060（+1188）（其余 12 mesh 不变） | 16,996 → 21,976 | **+4,980** |
| **合计** | — | — | **+10,000** |

**未动（如实）**

- `*.colliders.json`：V2a/V2b/V2c/V2d 四批涉及 GLB 的碰撞表**全部未变**（`34f70fbf…485281be` 前后同值；均为空盒）。
- 其它既有 GLB / `.blend` 未动：含 V1 系列、共用件 `facade_parapets.glb`、`facade_residual_s72.glb`、`facade_drainpipes_s59.glb`、`facade_name_plaques.glb`、`errand_breakfast_window_s60.glb`、`dorm_window_real.glb`、`dorm_shell_real_s57.glb`、`site_dorm_door_canopy.glb`、`site_dorm_roof_tank.glb` 等。
- `src/CampusSpike.cs` 行数保持 **8762**；`src/World/V1Environment.cs` 未动。
- 8 个冻结 content_sites 未动；B5d / 雾 / 天空 / 光照 / DayNight 未动；`final-tour/` 原图 mtime 未变。
- 版本状态：HEAD **634a3d8**、分支 `main`，**未 commit / 未 push**；B0–B6 + V1a–V1e + V2a–V2d 全部改动原样保留。

---

## 7. V2 未做 / 降级 / 已知遗留清单（按各报告 §9/§10 如实汇总，不美化）

**V2a**

1. 只治 09 视野内的**右翼东山墙**；**右翼北立面（z=−66.4）仍是大空面**，不在本批范围。
2. 新窗扇为**深色实板**而非玻璃（受「玻璃留代码、BoxMesh UV 依赖」约束），无天光渐变。
3. CastShadow 保持既有口径 **On**（改 Off 需动 `CampusSpike.cs`，工单禁止）。
4. `check_glb` 为 TRIS>1500 + PIVOT FAIL（套件世界原点设计预期，非回归）。

**V2b**

1. **色彩层次受限**：为把 dc 压回 ≤698，新件全部并入 `TowerStone`/`BrickBase` 旧 AABB，无法引入第二种材质颜色，立体感靠凹凸与投影。
2. **台阶滴水线脚、雨棚托架、悬挂吊牌/吊灯未做**（会撑大 AABB 触发 +1 dc，主动撤掉）。
3. 本批未触及**窗阵主体 / 空调盒机械重复**（属其它批次范围）。
4. 入口造型未达到「门斗 + 挑檐 + 支撑件」的理想口径。

**V2c**

1. **「早餐窗口」浮空字未加背板**：字面 x=10.50 距墙盒西界 10.92 有 0.42 m，加背板要么显悬空、要么胀盒 +1 dc，按预案放弃。
2. **食堂南 / 北 / 东三面立面未做**（外墙皮在 trim 旧盒之外，外挑必胀盒）。
3. **女儿墙压顶线脚未做**（压顶在共用 `facade_parapets.glb`，动它会改宿舍屋面）。
4. **「左附房」不存在**：04 左侧白块经核验就是早餐窗口套件本身，「附房加小窗/门/围栏」无落地对象。
5. **东侧屋面与南立面仍偏空**；受旧盒所限，雨棚只能贴面外挑 8 cm，体积感弱于理想挑檐。
6. **有意偏离**：`cant_shell`/`cant_counter` 保留内嵌 `cant_kit` 图集 **images=3**（非通用写法 images=0）；实测按 `--no-tex` 重导出会丢图集、运行期整体刷白，故保留，理由见 V2c §9.5b。
7. 建议清单里的遮阳篷 / 气瓶 / 货箱 / 拖把池等生活小件**未做**（旧盒无外挑余量、不得新增独立可见节点，未硬凑）。

**V2d**

1. **未做窗内窗帘 / 百叶**：20 樘窗共用同一子 mesh（MultiMesh），逐窗变化需新增批次，且夜间 WGlowD 亮窗（x=11/23）有被遮挡风险。
2. **未做阳台 / 外廊 / 栏杆**：栏杆需横穿 1F/2F 窗洞才能成立，会遮挡窗阵主体，超出「不遮窗」口径；改用窗间晾晒杆承担生活层。
3. **女儿墙压顶线脚未做**（共用 `facade_parapets.glb`）。
4. **未做任何灯光 / 招牌照明**（属 V4）；16 夜景新件靠窗光溢射才可读。
5. 上段大墙仍以「分区条带」（线脚/壁柱/分格缝）为主，未做强体量节奏变化（窗洞/阳台类）。
6. **超出「纯加细节」的既有缺陷修正（如实）**：E 批正面腰带剖面 z 被当世界 z 使用，导致腰带漂浮在离墙 79 m 的 z≈0；V2d 改为贴面，`DormDress_Step` 盒 z 上限由 +0.075 收到 −78.016（收缩，非胀盒），已写入 AUD-809。

**四批通用**

- **静态摆放账依赖**：headless 无法回读 MMI 实例变换，摆放类断言/探针依赖装配期账（与既有批次同口径）。
- **门禁通过 ≠ 画面完成**：V2 只完成四个主视角立面细化。
- **工作区未提交**：是否提交需主 Agent 决策。

---

## 8. V2 验收口径核对表（对照 visual-review §4 / §5）

| # | visual-review 对 V2 的要求 | 落实 | 状态与证据 |
|---|---|---|---|
| 1 | 主楼：中央白块重做成完整入口 / 竖向体块 | V2b | ✅ 已做：通高壁柱 + 4 道阶挑檐 + 时钟围框 + 竖向韵律条；4 条大白板取消（`v2b/after/06-...png`、`22-...png`） |
| 2 | 主楼：窗洞真实进退、窗台、百叶 / 窗帘 / 开窗变化 | — | ⚠️ **未做**（受「不胀盒」约束，未动窗阵主体与窗洞进退） |
| 3 | 主楼：底层入口 / 雨棚 / 台阶 / 校名牌 / 公告栏层次 | V2b | ✅ 已做：门洞壁柱（浅石+砖石）、校名牌底边框、导视牌、壁灯、电缆槽电箱、落水管（`23-...png`）；⚠️ 台阶滴水线脚未做 |
| 4 | 09 左侧空山墙：开窗 / 挂管道 / 贴海报 / 爬藤 / 楼梯间 | V2a | ✅ 部分：2×4 真窗 + 雨水管 + 通风百叶 + 配电箱/空调位 + 宣传板/标识牌；❌ 爬藤、楼梯间未做 |
| 5 | 宿舍立面：补阳台 / 晾晒 / 空调 / 管线 / 标识 | V2d | ✅ 晾晒杆 + 空调外机 + 排气百叶罩 + 公告牌 + 腰线/壁柱/分格缝；❌ 阳台/外廊未做（会横穿窗洞） |
| 6 | 食堂西立面：菜单板、雨棚、货箱、排烟细节 | V2c | ✅ 雨棚 + 木框价目牌 + 「食堂打饭」真实背板 + 排烟（屋面）+ 管线；❌ 货箱等生活小件未做 |
| 7 | 屋顶：太阳能 / 水箱 / 检修口 / 管线 / 女儿墙层次 | V2c | ✅ 太阳能组 ×2 + 不锈钢水箱 + 厨房排烟 + 检修口 + 雨水口 + 检修爬梯 + 分格缝；❌ 女儿墙压顶线脚未做（共用件） |
| 8 | 标牌系统统一：真实底板 / 边框 / 支架 / 夜间照明替代浮空大字 | V2c 等 | ⚠️ 部分：「食堂打饭」已加真实背板；❌「早餐窗口」仍悬空；夜间照明属 V4 |
| 9 | 验收三条硬指标：无空墙（2m 内有信息）/ 三层细节 / 边界密度 | V2a–V2d | ✅ 四个主视角近景均达「2m 内有信息」且建筑/功能/生活三层可读；⚠️ 仅覆盖各自主视角，非全场景普查 |

> 注：V2 的验收范围就是 visual-review §4「V2 · 立面二次细化」列举的主楼 / 09 山墙 / 宿舍 / 食堂四类对象；V3（地面/广场/湖岸）、V4（光照/后期）、V5（英雄资产）**未启动**，故 §4 中「标牌系统统一」的夜间照明与「边界/密度」的全场景项不在 V2 范围内。

---

## 9. 截图证据索引（before / after 均未改动 before 原图）

| 批次 | after 目录 | 张数 | 覆盖机位 |
|---|---|---:|---|
| V2a | `reports/archive/blender-migration/v2a/after/` | 3 | 09 复拍 + 东山墙近景 ×2 |
| V2b | `reports/archive/blender-migration/v2b/after/` | 3 | 06 复拍 + 中央体块近景 + 入口近景 |
| V2c | `reports/archive/blender-migration/v2c/after/` | 4 | 04 / 05 复拍 + 屋顶设备近景 + 打饭窗口近景 |
| V2d | `reports/archive/blender-migration/v2d/after/` | 4 | 09 / 16 复拍 + 正立面中段近景 + 入口底层近景 |

before 对照图：`reports/archive/blender-migration/final-tour/` 原图（mtime 未变）与 V1 各批 after。各批 after 的具体限制（如 V2a 山墙仅覆盖视野内一段、V2c 04 东侧仍素）见各批报告 §7。

---

## 10. 本收口未做 / 降级说明

1. **本批为只读复跑 + 汇总**：未修改任何资产 / 代码 / 测试 / 审计断言 / 既有报告正文；唯一新增是本报告与 `v2final/` 日志。
2. **perf 第 1 轮 29.70 ms 为瞬时偏高**：出现在连续 build/test/audit/spike 之后，虽已静置 25 s，仍高于后两轮；按工单「以稳定读数为准并如实注明」，红线判定取三轮**中位 26.76 ms**，同时保留三轮原值。第 2/3 轮 25.35 / 26.76 与 V2d 中位 26.43 同档。
3. **gdUnit 冷缓存未重做**：工单允许沿用 V2d 冷缓存记录（`v2d/gdunit4-cold.log`，4/4）；本批只做热缓存重跑。
4. **`check_glb` 未在本收口重复**：各批归档已覆盖（预期 PIVOT FAIL，非回归），避免无意义的重复读取。
5. **未重拍任何截图**：V2 视觉证据沿用 V2a–V2d 各批 after，本批未新增图像（符合「只读」）。

---

## 11. 终态清洁核对

- HEAD `634a3d8`、分支 `main`（未变）；未 commit / 未 push。
- `devtools/DevToolsEntry.cs` diff = **0 行**；`devtools` 下 `V2*` 残留 = **0**。
- `src/CampusSpike.cs` 物理行数 = **8762**（保持）；`src/World/V1Environment.cs` 未动。
- 无残留 Godot 进程（`Get-Process *odot*` 计数 0）。
- git status porcelain：开工 **210 行** → 交付 **211 行**（+1 为本报告 `V2-final-summary.md` 未跟踪条目；`v2final/*.log` 被 `.gitignore` 的 `reports/**/*.log` 覆盖，不改变计数）。
- 受保护范围未动：`src/**`（除既有未提交改动）、`devtools/Audit/SceneWiringAudit.cs`、`assets/**`、`art/**` 保持原样；`final-tour/` 原图未改；V2a–V2d 四份报告与既有日志/截图未改。
- 本批新增临时件：仅本报告与 `v2final/` 日志（其中 `rebuild-initial.log` / `gdunit4-initial.log` 为开局失败留档，属证据而非垃圾）；无新建探针 / 截图工具；中间备份沿用各批 `%TEMP%` 目录。

---

## 12. 本批新增文件清单

- 报告：`reports/archive/blender-migration/V2-final-summary.md`（本文件）
- 日志目录：`reports/archive/blender-migration/v2final/`
  - `rebuild.log`（另 `rebuild-initial.log` 为首跑留档）
  - `xunit.log`
  - `gdunit4.log`（另 `gdunit4-initial.log` 为缺 `GODOT_BIN` 的失败留档）
  - `check_no_code_geom.log`、`audit_code_geometry.log`、`check_local_paths.log`
  - `spike.log`、`audit.log`
  - `p22-perf-1.log`、`p22-perf-2.log`、`p22-perf-3.log`

---

## 13. 交叉核对结论与口径说明

- 四份前批报告的 tris 增量（1,164 / 604 / 3,252 / 4,980）、审计 checks（227/228/229/230）、perf 三读数与本报告 §1/§2 逐项一致，**合计 +10,000** 为实测求和。
- 工单所述「V1 终态 697/698」与 V1 收口报告的三次顺序（698/697/697）为**同一组读数的排序差异**，不影响结论；本报告统一按 V1 收口报告记法。
- 工单所述 dc 轨迹「V1 终态 697/698 → V2a 697×3 → V2b 698×3 → V2c 697/698/698 → V2d 696×3」与各批报告一致；终态复跑 696×3 与 V2d 持平。
- `images` 口径注意：V2a/V2b/V2d 为 `--no-tex`、images=0；V2c 两件保留内嵌图集 **images=3**（V2c §9.5b 有意偏离），四批报告均已各自说明，本批不回改。
- 本报表述均以归档日志 / 前批报告为依据；凡「未做」「放弃」「不足」「FAIL」「贴顶」等判定均为如实记录，不修饰为全绿。

---

*本收口为只读复跑 + 汇总，未改动任何仓库既有文件（除新增本报告与 v2final/ 日志）；工作区保持未提交状态，是否提交需主 Agent 决策。*
