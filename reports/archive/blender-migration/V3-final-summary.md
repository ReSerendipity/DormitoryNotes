# V3 视觉升级「V3 总收口」报告（V3a–V3c）

> 日期：2026-12-25 ｜ 仓库：C:/Users/<user>/repo/DormitoryNotes ｜ 分支 `main` ｜ HEAD `634a3d8`
> 状态：**DONE（只读复跑全部门禁达线；工作区未 commit / 未 push）**
> 口径提醒：**门禁通过 ≠ 画面完成**。本批只做 V3 收口（只读复跑 + 汇总），未改任何产品代码 / 资产 / 审计断言 / 测试 / 既有报告正文，未新建临时工具。V3 交付的是**地面 / 广场 / 湖岸 / 操场**四件大面积观感治理（对应 visual-review §4「V3 · 地面/广场/湖岸重塑」），光照 / 后期 / 英雄资产仍是后续范围；三批视觉均为「部分达标」，未达项见 §7，不美化。
> 本批改动仅限：新增本报告 + `reports/archive/blender-migration/v3final/` 复跑日志。

---

## 0. 摘要

- **三批一句话**：V3a 把 10/11 湖岸由「完美圆环 + 等宽石边」改为波浪水线 + 浅滩泥滩 + 石岬/栈道/台阶/芦苇/系船桩/排水口；V3b 把 09 广场三层水磨石圆盘由正圆改为 16 瓣扇贝轮廓 + 放射分格/收边/medallion，并把湿前庭铺地由 2m 粗黑方格改为窄缝（16mm→5mm）+ 分色/修补分区；V3c 把 07 操场跑道由纯红块改为 4 车道道次色差 + 5 条白色分道线 + 终点线，草皮补全套足球标线，球门由「白杆线框」改为 1.74m 深框 + 四面密网。
- **做法统一为 A 方案**：三批均**升级并重导出既有 GLB**、细节并入旧 mesh / 旧 AABB，**不新增任何 MeshInstance / MultiMesh / surface / 材质槽 / 碰撞 / Label3D / 灯光 / 交互**，因此 `SPIKE_BUILT nodes=1818` 全程不变。V3c 是经主 Agent 在线授权的唯一一批受控 C# 材质改动（详见 §5）。
- **终态读数**（1564×1021、Medium、GUI 前台空闲、每轮前静置 25 s）：dc **697 / 696 / 696**（最大 697）、prim **898,549 / 897,146 / 897,146**、vram **1758 MB ×3**、frame_ms **25.30 / 26.95 / 25.78**（中位 **25.78 ms**）。
- **审计**：`SCENE_AUDIT_PASS checks=233 na=1 failures=0 groups=48/48 unimplemented=0`；AUD-810 / 811 / 812 三条新断言均在源码中且已挂载（`SceneWiringAudit.cs` 第 112–114 行调用）。
- **门禁**：build 0 错 / 30 警；xUnit **772 / 772**；gdUnit4Net 热缓存 **4 / 4**（冷缓存沿用 V3c）；静态三项 PASS；spike `SPIKE_BUILT nodes=1818` + `SPIKE_PASS on_floor=True` + `DORM2F_WALK 4/4 fell=False` + `P1A_PASS checks=1332`。
- **V3 总红线（相对 B6）全过**：dc 697 ≤ 699（+38，余 **2 格**）；prim 898,549 ≤ 1,049,673（+28,876，余 ≈151,124）；vram 1758 ≤ 1800（余 42 MB）；frame 中位 25.78 ≤ 27.5（余 **1.72 ms**）。
- **主要遗留**：湖岸宽机位仍偏椭圆、栏杆/倒影未做；广场周边树池/花坛/座凳/地灯/铺装收边全部受阻未做；操场看台/围栏/长椅/沙坑未做；`site_pave_walk` / `site_track_line` 未改；改前哈希留档不全（un-tracked 件）；工作区未提交。

---

## 1. 三批总表

| 批次 | 主题 | 机位（时刻） | 治理对象 | GLB | tris 前 → 后（Δ） | AUD | checks | 门禁关键读数（dc / prim / vram / frame 中位） | 报告 |
|---|---|---|---|---|---|---|---|---|---|
| V3a | 10/11 湖岸与可见岸线 | 10 `(-14,1.65,-84)` yaw −24° pitch 0.08；11 `(-18.7,1.65,-89.3)` yaw −50° pitch −0.12（13:00）+ 近景 28/29 | 湖岸 22 件 `ShoreBank_00..21` | `site_lake_bank_a/b/c.glb` | 各 96 → **508 / 372 / 644**（22 件合计 2,112 → **11,176**，**+9,064**） | AUD-810 | 230 → 231 | 696×3 / 898,826×3 / 1758 / **27.14** | [V3a-lakeshore.md](V3a-lakeshore.md) |
| V3b | 09 广场与铺地 | 09 `(28,2.0,-63.5)` yaw 57.99° pitch 0.014（13:00）+ 近景 30/31 | 圆盘三件 + 湿前庭铺地模块 | `plaza_terrazzo_s64.glb` + `site_plaza_slab.glb` | 圆盘 6,400 → **8,960（+2,560）**；铺地 80 → 80（拓扑不变） | AUD-811 | 231 → 232 | 696×3 / 900,458×3 / 1758 / **26.27** | [V3b-plaza-paving.md](V3b-plaza-paving.md) |
| V3c | 07 操场 / 球门 / 场地标线 | 07 `(-18,1.65,-31.5)` yaw 122° pitch 0.02（09:00）+ 近景 32/33 | 跑道 4 直段 + 12 弧段 + 草皮 + 球门 | `playground_track_s63.glb` + `site_goal.glb` | 跑道 9,224 → **3,182（−6,042）**；球门 324 → **1,008**（每件 +684 ×2 = **+1,368 渲染三角**）；净 −4,674 资产三角 | AUD-812 | 232 → 233 | 696×3 / 897,146×3 / 1758 / **26.01** | [V3c-playground.md](V3c-playground.md) |

- **审计链**：B6 221 → V1 终态 226 → V2a 227 → V2b 228 → V2c 229 → V2d/终态 230 → V3a **231** → V3b **232** → V3c/终态 **233**；`na=1`（AUD-582 永久 NA）、`failures=0`、`groups=48/48`、`unimplemented=0`。
- 三批共升级 **7 个 GLB**（V3a 3 + V3b 2 + V3c 2），新增 **3 条审计断言**，`SPIKE_BUILT nodes=1818` 始终不变；三批 `.colliders.json` 均前后同值（空盒），零新增碰撞。
- **tris 汇总（按各批报告实测逐项）**：V3a **+9,064**；V3b **+2,560**；V3c **−6,042**（跑道扁平箱体重构净减面）**+ 1,368 渲染三角**（球门 ×2）。资产三角净变化 ≈ **+6,950**，但经视锥/合批后的实测 prim 轨迹为 +9,064 → +1,632 → −3,312（见 §2）。

---

## 2. 性能轨迹（V2 终态 → V3a → V3b → V3c → 本收口终态）

固定口径：`--resolution 1564x1021 --quality=Medium`（须置于 `--` 之后）、GUI 前台空闲；每格为三次读数。

| 阶段 | dc | prim | vram_mb | frame_ms（1/2/3） | frame 中位 | 来源 |
|---|---|---|---|---|---|---|
| V2 终态复跑 | 696 / 696 / 696 | 889,762 ×3 | 1758 | 29.70 / 25.35 / 26.76 | 26.76 | `v2final/p22-perf-*.log` |
| V3a | 696 / 696 / 696 | 898,826 ×3 | 1758 | 27.14 / 27.34 / 26.05 | 27.14 | `v3a/p22-perf-*.log` |
| V3b | 696 / 696 / 696 | 900,458 ×3 | 1758 | 27.29 / 26.27 / 26.10 | 26.27 | `v3b/p22-perf-*.log` |
| V3c | 696 / 696 / 696 | 897,146 ×3 | 1758 | 26.16 / 25.83 / 26.01 | 26.01 | `v3c/p22-perf-*.log` |
| **V3 终态复跑（本批）** | **697 / 696 / 696** | **898,549 / 897,146 / 897,146** | **1758 ×3** | **25.30 / 26.95 / 25.78** | **25.78** | `v3final/p22-perf-1..3.log` |

- **dc 轨迹**：V2 终态 696 → V3a/V3b/V3c 696 → 终态复跑 697/696/696。三批均「并入旧盒、不新增批次」，dc 全程守住 699 红线；终态出现 697（±1 抖动史与 V1d/V2 各批一致）。
- **prim 轨迹**：889,762（V2）→ 898,826（V3a，+9,064，与 tris +9,064 对应）→ 900,458（V3b，+1,632）→ 897,146（V3c，−3,312）→ 终态最大 898,549。相对 B6 869,673 **+28,876**，约为红线（+180k）的 16%。
- **vram 轨迹**：1758 全段持平（三批 atlas 均未变；V3c track 仍 images=0、goal 沿用内嵌 atlas images=1）。
- **frame 中位轨迹**：26.76 → 27.14 → 26.27 → 26.01 → **25.78**（本批复跑）。本批三轮在 25–27 ms 档，与 V3c 中位邻近；红线判定取中位 25.78 ms，同时如实保留三轮原值。
- 读数波动（如实）：dc 有 ±1 抖动史；prim 同代码可有 ±1.4k 视锥波动（V3b 基线 900,458 vs 本批 898,549/897,146）；perf 必须固定 1564×1021 + Medium + GUI 前台，跨批对比前先统一分辨率。

### 2.1 V3 总红线对账（相对 B6：659 / 869,673 / 1756 / 帧中位 24.53）

| 指标 | 红线 | V3 终态实测 | 相对 B6 增量 | 余量 | 结论 |
|---|---:|---|---:|---:|---|
| dc | 总 ≤ 699（+40） | **697**（最大） | **+38** | **2 格** | 通过：三批均并入旧盒、无新增可见批次 |
| prim | ≤ +180k（总 ≤ 1,049,673） | 最大 **898,549** | **+28,876** | ≈151,124 | 通过：约为红线的 16% |
| vram | ≤ 1800 MB | **1758 MB** | **+2** | **42 MB** | 通过：稳定 1758 |
| frame_ms 中位 | ≤ 27.5 ms | **25.78 ms** | **+1.25 ms** | **1.72 ms** | 通过：三轮 25.30 / 26.95 / 25.78 均达标 |

> 结论：四条红线全部满足。dc 余量 2 格（贴线偏薄，后续任何新增可见批次都会立即消耗）；frame 余量 1.72 ms（较 V3a 的 0.36 ms 明显改善，但薄于首版收口记录）。

---

## 3. 本收口只读复跑 · 逐命令实际读数

环境：PowerShell 7，仓库根；每条 dotnet / Godot / gdUnit 命令均已前置 `$env:DOTNET_ROOT="$env:USERPROFILE/.dotnet"`、`$env:PATH="$env:DOTNET_ROOT;$env:PATH"`，Godot 另设 `$env:GODOT_BIN`。构建与测试严格串行（未并行 dotnet）。日志全部在 `reports/archive/blender-migration/v3final/`。

| # | 命令 | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild --nologo` | **0 错 / 30 警**（18.29 s），EXIT=0 | `rebuild.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | **已通过 772 / 总计 772，失败 0**（311 ms），EXIT=0 | `xunit.log` |
| 3 | gdUnit4Net **热缓存重跑**（未清缓存，`GODOT_BIN` 已注入） | **4 / 4，失败 0**（930 ms），EXIT=0 | `gdunit4.log` |
| 4 | `python art/tools/check_no_code_geom.py` | **CHECK_NO_CODE_GEOM_PASS files=1 hits=1 baseline=1**，EXIT=0 | `check_no_code_geom.log` |
| 5 | `python art/tools/audit_code_geometry.py --check` | **CHECK_CODE_GEOM_V2_PASS content_sites=8 baseline=8**（扫描 79 = collision_aux 66 + 内容 8 + excluded_infra 5；0 stale / 0 unclassified） | `audit_code_geometry.log` |
| 6 | `python tools/check_local_paths.py` | **CHECK_LOCAL_PATHS_PASS files=2665**，EXIT=0 | `check_local_paths.log` |
| 7 | `godot --headless --path . --quit-after 30000` | **SPIKE_BUILT nodes=1818**；**SPIKE_PASS built=1818 waypoints=5 walked=101.4m time=15.7s on_floor=True**；**DORM2F_WALK waypoints=4/4 fell=False**；**P1A_PASS checks=1332**；EXIT=0。既有噪声 2 条 ERROR（`Node not found: "Camera3D"` / `FirstPersonController._Ready()` NRE，各批 spike 均存在，非本批引入） | `spike.log` |
| 8 | `godot --headless --path . -- --audit` | **SCENE_AUDIT_PASS checks=233 na=1 failures=0 groups=48/48 unimplemented=0**，EXIT=0；另有 1 条 `SCENE_AUDIT_NA AUD-582`（永久 NA，既有） | `audit.log` |
| 9 | `godot --path . --resolution 1564x1021 -- --p22-perf --quality=Medium` ×3（每轮前静置 25 s；`--resolution` 为引擎参数置 `--` 前，用户参数全在 `--` 后） | frame 25.30 / 26.95 / 25.78（中位 25.78）；dc 697 / 696 / 696；prim 898,549 / 897,146 / 897,146；vram 1758 ×3；三条日志均含 `P22_PERF frame_ms=`，EXIT=0 | `p22-perf-1.log`、`p22-perf-2.log`、`p22-perf-3.log` |
| 10 | gdUnit4Net **冷缓存首跑** | **本批未重做**（工单允许沿用 V3c 冷缓存记录：移走 zip/lock 后 4/4、失败 0，见 `v3c/gdunit4-cold.log`，916 ms） | — |
| 11 | `check_glb.py` 只读复核 | **本批未重复执行**；沿用 V3a–V3c 各自 `check_glb*.log`（TRIS/MATERIAL/ORIENT/SIZE PASS，PIVOT FAIL 为套件原点设计预期，非回归） | `v3a..v3c/check_glb*.log` |

### 3.1 AUD-810–812 齐全性核验

源码 `devtools/Audit/SceneWiringAudit.cs`（只读 grep）：

- 调用点：第 **112–114** 行依次为 `AuditV3aLakeshore();` / `AuditV3bPlazaPaving();` / `AuditV3cPlayground();`
- 定义与断言 ID：`AUD-810`（L4160 起，判定行 L4251）、`AUD-811`（L4268 起，判定行 L4368）、`AUD-812`（L4380 起，判定行 L4508）
- 结论：**三条新断言全部在位且已挂载**，`checks=233` 与之相符；`groups=48/48` 固定。

### 3.2 本收口开局 perf 两次失败的根因（如实记录）

首次 perf 循环与第二次单轮尝试均**漏写 `--` 分隔符**（写成 `godot --path . --p22-perf ...`）。经主 Agent 排查确认：`--p22-perf` / `--quality` 由 `OS.GetCmdlineUserArgs()` 读取（仅 `--` 之后才算用户参数），漏 `--` 时探针根本不挂载，游戏只是普通启动、不退出也不打印 `P22_PERF`，于是一直挂到工具超时（孤儿进程已由主 Agent 终止）。按主 Agent 指定的规范命令 **`& $godot --path . --resolution 1564x1021 -- --p22-perf --quality=Medium`**（`--resolution` 为 Godot 引擎参数置 `--` 前，`--p22-perf` / `--quality=Medium` 全在 `--` 后）重跑 ×3，三条日志均出现 `P22_GATE ready tag=shot args=--p22-perf --quality=Medium` 与 `P22_PERF frame_ms=`（读数见 §3 第 9 行）；本报告数值以此次规范重跑为准。两次失败诊断日志留档 `p22-perf-headless-probe.log`、`gui-plain-probe.log`（证据而非垃圾）。本收口未因此改动任何文件。

---

## 4. V3 总变化

- **审计链**：226（V1 终态）→ 230（V2 终态）→ 231（V3a）→ 232（V3b）→ **233（V3c/终态）**；新增 AUD-810/811/812，只增不改，`na=1 failures=0 groups=48/48 unimplemented=0` 自 V2 起不变。
- **tris**：V3a +9,064（96→508/372/644，22 件 2,112→11,176）；V3b +2,560（圆盘 6,400→8,960，铺地 80→80 不变）；V3c −6,042（跑道 9,224→3,182）+ 1,368 渲染三角（球门 324→1,008 ×2 实例）。
- **性能轨迹**：prim 889,762 → 898,826 → 900,458 → 897,146 → 终态 898,549（最大）；dc 696（终态最大 697）；vram 1758 全程；frame 中位 26.76 → 27.14 → 26.27 → 26.01 → **25.78**。
- **红线余量（相对 B6）**：dc 余 2 格、prim 余 ≈151,124、vram 余 42 MB、frame 中位余 1.72 ms。
- **结构红线**：`SPIKE_BUILT nodes=1818`、BuiltCount、`_groups=48`、碰撞表、8 个冻结 content_sites 全程未动。

---

## 5. V3c 的受控 C# 改动专节（如实）

V3c 是唯一一批经**主 Agent 在线授权**的最小 C# 改动，目的是让跑道/草皮在运行期能呈现白色标线与道次色差。改动前先确认：旧 `TrackRed`/`FieldGreen` 为**纯色/程序化贴图共享材质且未开顶点色**，文件内做不出白色标线；用户选 A（授权最小材质改造，不做几何暗线替代）。

| 文件 | 改动 | 量 |
|---|---|---|
| `src/GeometryKit.cs` | `Solid()` 内联按名对 `TrackRed` / `FieldGreen` 开 `VertexColorUseAsAlbedo`（其余材质行为不变） | **1 行** |
| `src/CampusSpike.cs` | 4 行材质声明由纯色/贴图改为**白底**（配合顶点色 = 目标色） | **4 行**，物理行数保持 **8762** |
| `art/tools/export_kit.py` | 新增可选 `--vertex-color-mode`（默认 `MATERIAL`，**默认行为不变**） | 追加开关 |

- **后续重导出硬要求**：重导出 `playground_track_s63.glb` **必须带 `--vertex-color-mode ACTIVE`**。Blender 5.3 默认 `MATERIAL` 模式对 Color Attribute 节点会写出**全白 COLOR_0**（实测），漏带该参数会导致顶点色失效、跑道/草皮整体变白（材质已改白底）。
- **材质取舍**：`FieldGreen` 由 `GeometryKit.Textured(Grass)` 改为白底顶点色 Solid，**放弃了程序化草地贴图**，换来白线可读与 mowing stripes 层次；AUD-401 的 11 张程序化贴图覆盖由 `GroundGrass` shader 路线继续满足（`--audit` 实测 11/11 covered，AUD-401 PASS）。草皮近看比原贴图更平（已知代价）。
- **风险**：`Solid()` 按名字判定，若他处复用同名材质会一并开顶点色（当前仅操场用，实测 shared ids=1/1）；是否把 `--vertex-color-mode` 固化进构建脚本/导出器默认需主 Agent 决策。

---

## 6. 改动文件总清单（V3a–V3c，全部本地未提交）

| 批次 | GLB（升级重导出） | .blend | 生成脚本 | 代码 | 审计 | 报告与证据目录 |
|---|---|---|---|---|---|---|
| V3a | `assets/art/models/site/site_lake_bank_a/b/c.glb` | `art/src/site/site.blend` | `art/tools/build_site.py` | — | `devtools/Audit/SceneWiringAudit.cs`（AUD-810） | `V3a-lakeshore.md` + `v3a/` |
| V3b | `assets/art/models/site/plaza_terrazzo_s64.glb`、`assets/art/models/site/site_plaza_slab.glb` | `art/src/site/plaza_terrazzo_s64.blend`、`art/src/site/site.blend` | `art/tools/build_plaza_terrazzo_s64.py`、`art/tools/build_site.py`（`build_plaza_slab` 重写） | — | 同上（AUD-811） | `V3b-plaza-paving.md` + `v3b/` |
| V3c | `assets/art/models/site/playground_track_s63.glb`、`assets/art/models/site/site_goal.glb` | `art/src/site/playground_track_s63.blend`、`art/src/site/site.blend` | `art/tools/build_playground_track_s63.py`、`art/tools/build_site.py`（`build_goal` 重写）、`art/tools/export_kit.py` | `src/CampusSpike.cs`（4 行，8762 保持）、`src/GeometryKit.cs`（1 行） | 同上（AUD-812） | `V3c-playground.md` + `v3c/` |

**未动（如实）**

- `src/CampusSpike.cs` 物理行数保持 **8762**；`src/World/V1Environment.cs` **未动**（git diff 为空）。
- 三批涉及 GLB 的 `*.colliders.json` 前后同值（空盒）；零新增碰撞/节点/批次/表面/材质槽。
- 8 个冻结 content_sites 未动；B5d / 雾 / 天空 / 光照 / DayNight 未动；`final-tour/` 原图未改；V1/V2 既有 GLB 与报告未改。
- 版本状态：HEAD **634a3d8**、分支 `main`，**未 commit / 未 push**；B0–B6 + V1a–V1e + V2a–V2d + V3a–V3c 全部改动原样保留（未 reset / 未 checkout / 未 clean / 未 stash）。

---

## 7. V3 未做 / 降级 / 已知遗留清单（按三份报告 §9/§10 如实汇总，不美化）

**V3a**

1. **宽机位仍偏椭圆（主要未达项）**：22 件复用 3 个 mesh 决定细节周期 49.09°；旧盒径向振幅限 ±0.8 m、高度限 0.52/0.56/0.60。10 全景远看仍读作「椭圆水池」，未完全达成「不再一眼读作规整圆池」。
2. **栏杆未做**：c 旧盒高仅 0.60 m、栈道面 0.53 m，栏杆会撑出旧盒，主动放弃，以系船桩承担垂直构件。
3. **12/13 鸟瞰未核验**：固定机位画幅内无湖，无法直接检查航拍穿帮。
4. **headless 无法回读 MMI 实例变换**：摆放类断言依赖装配期账（与既有批次同口径）。
5. `check_glb` PIVOT FAIL：套件 pivot 为湖心（S17 设计），改前同样 FAIL，非回归。
6. frame 余量曾偏薄（V3a 中位 27.14，距红线 0.36 ms）。

**V3b**

1. **圆盘周边树池 / 花坛 / 座凳 / 地灯 / 铺装收边（垂直构件）未做——受阻项**：圆盘旧盒 y 向仅 0.04/0.045/0.04，周边无可容纳 0.3–0.5 m 构件的既有盒；放入即胀盒，违反「不胀盒」与 AUD-811 判据；新增独立可见节点/批次被禁。可行方案（新增 MultiMeshInstance3D / 放宽外扩盒 / 拆分 V1d 街具）均需另立批次决策。
2. **井盖 / 排水篦 / 路缘草边未做**：放进 2m 模块会每 2m 重复成密集母题；广场周边无实体路缘。
3. **09 画幅看不到铺地**：铺地收益只在 04/06（教学楼前湿前庭），09 圆盘周边仍是草地。
4. **`site_pave_walk`（06 步道）未改**：已有 0.25m 分格，粗缝问题不如 `site_plaza_slab` 突出，为控 prim 未纳入。
5. **放射分格 / medallion 可读性弱**：13:00 顶光 + 15–20m 视距下浅浮雕（1.8–4.0mm）基本不可辨，主要服务近景与未来斜射光照（V4）。
6. **改前哈希留档不全**：`plaza_terrazzo_s64.blend` / `build_plaza_terrazzo_s64.py` 为 B4b 起未跟踪件，重建时覆盖且未备份（流程疏忽，GLB 级改前哈希完整）。
7. `check_glb` PIVOT FAIL（套件原点口径，非回归）。

**V3c**

1. **看台 / 长椅 / 铁丝网围栏 / 沙坑 / 场地灯柱未做**：场边无可容纳 0.3–1 m 构件的既有盒/节点，新增可见节点被禁；画幅内体育器材＝足球门本体，沿用既有旗杆/篮球架/单杠/灯柱。
2. **草皮丢失程序化草地贴图**：近看比原贴图平（换来白线可读）。
3. **跑道件倒角被移除**：旧 B4a 两段倒角轮廓改为扁平箱体 + 标线，轮廓较 B4a 略硬（因此净减面）。
4. **球门网为 0.28 m 方格网**，非真实菱形编织；1,008 面/件为「远读为网」的折中。
5. **`site_track_line.glb` 未改**：36 实例 ×24 面维持原样（位于 07 画幅外，拓扑增量会 ×36 放大）。
6. **改前哈希留档不全**：`playground_track_s63.glb/.blend/build_playground_track_s63.py` 为 B4a 起未跟踪件，开工前未备份（以 B4a 报告 + `probe-before.log` 改前几何佐证）。
7. **顶点色导出链路脆弱**：`export_kit.py` 的 `--vertex-color-mode ACTIVE` 是重导出必带参数（见 §5）；是否固化进默认需决策。

**三批通用**

- **门禁通过 ≠ 画面完成**：V3 只完成地面/广场/湖岸/操场四类大面积治理；V4（光照/后期）、V5（英雄资产）未启动。
- **工作区未提交**：是否提交需主 Agent 决策。

---

## 8. V3 验收口径核对表（对照 visual-review §4「V3 · 地面/广场/湖岸重塑」逐项）

| # | visual-review 对 V3 的要求 | 落实 | 状态与证据 |
|---|---|---|---|
| 1 | 铺地：降低/打散粗黑网格缝；路径/路缘与草地自然交界（土带/碎石/草边）；污渍、修补、积水/雨后高光 | V3b | ✅ 板缝 16mm→5mm、UV 分色/修补/嵌块分区；❌ **路径/路缘与草地交界（土带/碎石/草边）未做**，积水/雨后高光未做（属 V4） |
| 2 | 湖：保留碰撞、只重做可见岸线——不规则浅滩/石块/芦苇/木栈道/栏杆/倒影 | V3a | ✅ 波浪水线、浅滩泥滩、岸石群/石岬、芦苇、木栈道、台阶、系船桩、排水口（碰撞/水位/shader 未动，AUD-730/733/734 通过）；❌ **栏杆、倒影未做**；⚠️ 宽机位仍偏椭圆（§7-V3a-1） |
| 3 | 广场：同心圆盘外加树池、座凳、花坛、地灯、铺装收边，破除「三个圆片」感 | V3b | ✅ **剪影破除**：16 瓣扇贝轮廓 + 放射分格/外缘起拱收边/medallion；❌ **树池/座凳/花坛/地灯/铺装收边全部受阻未做**；⚠️ 拼花浅浮雕正午不可辨 |
| 4 | 操场：清晰跑道分道线/道次色差、球门网真实网格材质、看台/围栏/体育器材 | V3c | ✅ 5 条白色分道线 + 4 车道道次色差 + 北南终点线；球场标线 ≥6 类；球门 1.74m 深框 + 四面 0.28m 密网（非线框）；❌ **看台/围栏/体育器材未新增**（沿用既有）；⚠️ 球门网非真实菱形编织 |

> 结论：V3 的「大面积轮廓/剪影/标线」目标已达成（第四章四件事均有可读收益），但**「周边垂直家具」「栏杆/倒影」「场边设施」三类细化受硬约束（不胀盒、不新增可见节点/批次）阻碍未做**，故三批视觉均为「部分达标」，不是全绿。

---

## 9. 截图证据索引（before / after 均未改动 before 原图）

| 批次 | after 目录 | 张数 | 覆盖机位 |
|---|---|---:|---|
| V3a | `reports/archive/blender-migration/v3a/after/` | 4 | 10/11 复拍 + 岸线近景 ×2 |
| V3b | `reports/archive/blender-migration/v3b/after/` | 3 | 09 复拍 + 圆盘近景 + 铺地近景 |
| V3c | `reports/archive/blender-migration/v3c/after/` | 3 | 07 复拍 + 跑道/球门近景 ×2（另有 `view/07-before-after.png`） |

before 对照图沿用 `final-tour/` 原图与 V1/V2 各批 after（mtime 未变）；本收口未重拍任何截图（符合「只读」）。

---

## 10. 本收口未做 / 降级说明 + 清理确认

1. **本批为只读复跑 + 汇总**：未修改任何资产 / 代码 / 测试 / 审计断言 / 既有报告正文；唯一新增是本报告与 `v3final/` 日志。
2. **perf 开局两次失败已如实记录**（§3.2）：漏 `--` 分隔符导致探针未挂载，修正后同 HEAD 正常出数；诊断日志留档。
3. **gdUnit 冷缓存未重做**：工单允许沿用 V3c 冷缓存记录（4/4）；本批只做热缓存重跑。
4. **`check_glb` 未在本收口重复**：各批归档已覆盖（预期 PIVOT FAIL，非回归）。
5. **未重拍任何截图**：V3 视觉证据沿用 V3a–V3c 各批 after。

**终态清洁核对**

- HEAD `634a3d8`、分支 `main`（未变）；未 commit / 未 push。
- `devtools/DevToolsEntry.cs` git diff = **0 行**（干净）；`devtools` 下 `V3*` 残留 = **0**。
- `src/CampusSpike.cs` 物理行数 = **8762**（保持）；`src/World/V1Environment.cs` 未动（diff 空）。
- 无残留 Godot 进程（`Get-Process *odot*` 计数 0）。
- git status porcelain：开工 **225 行** → 交付 **226 行**（+1 为本报告 `V3-final-summary.md` 未跟踪条目；`v3final/*.log` 被 `.gitignore` 的 `reports/**/*.log` 覆盖，不改变计数）。
- 受保护范围未动：8 个冻结 content_sites、`final-tour/` 原图、V3a–V3c 三份报告与既有日志/截图均原样。

---

## 11. 未解决风险

1. **dc 余量仅剩 2 格**（终态 697 / 红线 699）：任何后续新增可见批次（如广场家具、操场设施）都会立即触线，需主 Agent 在「新增批次」与「外扩盒」之间决策。
2. **「圆池感」未根除**：若验收坚持 10/11 全景完全脱离圆形水池观感，需开放逐件 scale/相位或允许新增独立可见批次（消耗 dc 余量）。
3. **顶点色链路脆弱**：重导出 `playground_track_s63.glb` 漏带 `--vertex-color-mode ACTIVE` 会整体变白；建议固化参数（需决策）。
4. **frame 余量**：中位 25.78 ms（红线 27.5），三轮均达标；机器高负载下 worst 仍可能触线（本批 p1 最高 32.52 ms）。
5. **改前哈希留档不全**（V3b/V3c 的 un-tracked 生成件）：后续若需回溯改前状态只能依赖各批报告 + probe 日志。
6. **工作区未提交**：三批 + 本收口报告均处于未提交状态，是否提交需主 Agent 决策。

---

*本收口为只读复跑 + 汇总，未改动任何仓库既有文件（除新增本报告与 v3final/ 日志）；工作区保持未提交状态。*
