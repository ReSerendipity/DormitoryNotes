# V5e · 标牌收尾（板底色相校准 + 第一中学 + 早餐窗口 + 食堂打饭评估）

> **后续更新（2026-12-27，V8b）**：本文中 D「食堂打饭真实背板被 AUD-808 精确锁 `trimTris == 4632` 判受阻」的表述已被后续落地取代——V8 以独立凹刻字牌 `cant_shell_sign` 落地，V8b 又经授权回收旧 `sign_board_outer/inner`；AUD-808 精确锁现为 **trim 4,588 tris**、trim 世界 AABB 西界 **10.913**（`wall` 1,320 / `counter` 1,368 等其余断言不变）；详见 [V8-canteen-sign.md](V8-canteen-sign.md) §12。本文历史读数保持原样，不改写。

> 日期：2026-12-26 ｜ 仓库：`C:/Users/<user>/repo/DormitoryNotes` ｜ 分支 `main` ｜ 开工 HEAD `97624f7`
> 状态：**DONE（A/B/C 三项落地、证据齐全；门禁全绿。perf 首测 41.05 > 27.5 曾触线，经主 Agent 在机器空闲、负载 3% 时同口径复测通过（中位 26.15 ≤ 27.5），与 V5d 先例一致——触线为负载环境读数，非本批改动引入；D 评估受阻未动）**
> 口径提醒：按工单「红线触线即停、不绕过」，本批**未反复重拍 perf、未换口径、未重启机器**；首测触线与空闲复测两组读数如实并存。未 commit / 未 push。
> 本批改动仅限：4 个既有 GLB + 4 个 `.blend` + 4 个生成脚本 + `src/CampusSpike.cs`（3 处 Label3D `Visible=false` + 两处材质切换，零净增行）+ `src/GeometryKit.cs`（VC 名册 +2 名，1 行替换）+ `devtools/Audit/SceneWiringAudit.cs`（仅 AUD-816 上限与汇总文案）+ 本报告与 `v5e/` 证据。未动树 / 街道家具 / cant_shell / cant_counter / 其它资产；未新增贴图、材质槽、节点；临时 devtools 脚本与探针已删，`DevToolsEntry.cs` 已还原（`git diff` 0 行）。

---

## 0. 摘要

- **A 板底色相校准（落地）**：先做同机位 A/B 实测，定位到根因——Godot 对 glTF `COLOR_0` 按**线性**解释，而共享材质 `AlbedoColor` 路径等效按 sRGB 解释，导致白底 VC 还原出的板色明显偏亮偏冷。把电话牌 / 宿舍匾的板色与墨色改为**设计 sRGB 色的线性化值**后重导出；决定性验证：运行时把整块顶点色改写为线性化值，渲染与非 VC 参考**逐值吻合（相对差 <5%）**。after 实拍中电话牌变为深绿（与亭体一致）、宿舍匾变为深棕（与教学/食堂匾一致）。
- **B 第一中学（落地）**：竖排「第一中学」4 字凹刻进 `SouthGate_NamePylon` 的 **+Z 主视面**（装配前只对中段主块跑布尔，避免组合体布尔碎裂）；1,472 → **2,426 tris**（≤2,600），AABB 逐值不变；整件白底 VC（花岗岩线性化底 + 浅墨线性化）；Label3D `SouthGate_VerticalName` 保留节点/文案、`Visible=false`。
- **C 早餐窗口（落地）**：在批准 AABB 内做出「早餐窗口」字牌——并入既有 `SvcWin_Menu_Board` mesh（BoardFrame 材质、单 surface、单材质槽不变），世界 x 前脸 10.50、y 顶 2.40、z 不落出旧包络；4 字凹刻 + 线性化底/墨；Label3D `WindowSign` 保留节点/文案、`Visible=false`。after 近景字牌清晰可读。
- **D 食堂打饭（受阻，未动）**：真实背板仍是 `cant_shell.glb` 的 `cant_shell_trim`（4,632 tris、`images=3` 图集、无 `COLOR_0`），被 **AUD-808 精确锁** `trimTris == 4632` / `counterTris == 1368`；加字形必破旧断言，且 atlas 材质无法在不丢贴图的前提下做逐字对比。**未改 AUD-808、未动该 GLB。**
- **门禁**：Rebuild 0 错 / 30 警；xUnit 784/784；gdUnit4Net 4/4（前两次 Godot 导入超时，补 `--import` 后第 3 次通过）；三静态 PASS；spike `SPIKE_BUILT nodes=1818` / `SPIKE_PASS` / `DORM2F_WALK 4/4` / `P1A_PASS 1332`；`--audit` **checks=239 na=1 failures=0**（清理后复跑仍 239）。
- **perf ×3**：首测 frame_ms **40.99 / 41.05 / 41.53（中位 41.05 > 27.5 ❌，CPU 恒 1,044 MHz 降频）**；主 Agent 于妙手空闲、负载 3% 时同口径复测 **26.99 / 26.15 / 23.99（中位 26.15 ≤ 27.5 ✅）**，dc 691/691/692、prim 914,316/914,316/915,719、vram 1759。结论：触线属负载环境读数，四条红线全部通过（详见 §6.1）。

---

## 1. 审批记录（本轮 4 条批准原文）

> 授权：用户 2026-12-26「处理剩余的问题，继续派遣」。

1. **AUD-816 上限放宽**：`AuditV5bHeroAssets()` 里 `SouthGate_NamePylon` 的 `HeroCheck(..., 1300, 1600, ...)` 的**上限 1600 → 2600**（下限 1300 不动）；只改这一个数字与该行/汇总文案里的期望值说明（如汇总句写「pylon 1472」请按实测改）。同断言其它 mesh 区间、总 tris 下限 7000 不动。
2. **AUD-808**：**仅当确认食堂打饭能合规落地时**才可把 `trimTris == 4632` 改为 `trimTris >= 4632 && trimTris <= 7000`（`counterTris == 1368` 不动，其余条件不动）；若食堂打饭评审判受阻，则**不要动 AUD-808**。
3. **`errand_breakfast_window_s60.glb` 受控 AABB 扩展**：允许为「早餐窗口」字牌**向上、向前**扩展该 GLB 的 AABB——世界 y 上界 ≤ **2.42**、世界 x 前伸 ≤ 0.20（即 x 下界 ≈ 10.47–10.50 一带，原套件前脸 ~10.65）、z 不变；只可并入既有 mesh / 既有 surface、不新增节点 / mesh / 材质槽；套件其它部件与外观不动。
4. **板色校准**：允许改 V5d 已落地的两处（`PhoneBooth_Sign` / `NamePlaque_Dorm`）的顶点色板色值，或 `PhoneBoothSignMat` / `DormPlaqueBoard` 的白底 VC 材质参数，把板底色相校准到接近原色（电话牌原深绿约 (0.20,0.32,0.28)，宿舍匾原深棕约 (0.30,0.25,0.18)）；可做一次同机位 A/B 对照。

**执行对照**：批准 1 已改（上限 2600、汇总 2426）；批准 2 **未触发**（D 判受阻，AUD-808 一字未动）；批准 3 在范围内使用（x 前脸 10.50、y 顶 2.40、z 未越旧包络）；批准 4 以「顶点色线性化」方式落地（改的是板色/墨色数值，未改材质参数）。

---

## 2. 逐项判定

| 项 | 判定 | 关键结果 |
|---|---|---|
| A 板底色相校准 | **落地** | 根因实证 + 线性化修正；同机位 A/B 决定性吻合；after 目视电话牌深绿、宿舍匾深棕 |
| B 第一中学 | **落地** | 竖排 4 字凹刻入名碑 +Z 面；1,472→2,426 tris；AABB 不变；Label3D 隐藏 |
| C 早餐窗口 | **落地** | 字牌并入 `SvcWin_Menu_Board`；批准 AABB 内；4 字凹刻可读；Label3D 隐藏 |
| D 食堂打饭 | **受阻** | `cant_shell_trim` 被 AUD-808 精确锁 + atlas 贴图，无合规落点；未动 GLB / 未改 AUD-808 |

---

## 3. 改前 / 改后只读探针（`v5e/probe-before.log` / `probe-after.log`）

一次性只读解析脚本（`%TEMP%` 临时，收尾已删）：逐 GLB 读 nodes/meshes/materials/images 与逐 mesh 表面数、tris、材质名、局部 AABB、`COLOR_0` 统计。

### 3.1 落地 GLB 逐 mesh 对照

| GLB | mesh | surface | tris 前→后 | 材质（不变） | 局部 AABB 前→后 (m) |
|---|---|---:|---|---|---|
| `site/phone_booth.glb` | `PhoneBooth_Frame` / `_Glass` / `_Phone` | 1→1 | 3,688 / 24 / 1,316 → 同值 | `DormRealS51` | 同值 |
| 同上 | `PhoneBooth_Sign` | 1→1 | **2,690 → 2,690** | `DormRealS51` | (−0.37..0.37, 1.88..2.08, 0.4025..0.4475) → **同值** |
| 同上 | 合计 | — | 7,718 → 7,718 | 1 种 | nodes=5 / meshes=4 / images=0 不变 |
| `site/facade_name_plaques.glb` | `NamePlaque_Canteen` / `_Teach` | 1→1 | 12 / 12 → 同值 | `BoardFrame` | 同值 |
| 同上 | `NamePlaque_Dorm` | 1→1 | **3,092 → 3,092** | `BoardFrame` | (14.97..17.03, 4.675..5.525, −78.99..−78.93) → **同值** |
| 同上 | 合计 | — | 3,116 → 3,116 | 1 种 | nodes=4 / meshes=3 / images=0 不变 |
| `site/south_gate_real_s66.glb` | **`SouthGate_NamePylon`** | 1→1 | **1,472 → 2,426（+954）** | `SouthGateGraniteSmooth` | (±0.85, ±2.45, ±0.85) → **同值** |
| 同上 | `SouthGate_PostL` / `_Lamp` | 1→1 | 1,404 / 628 → 同值 | 各自材质 | 同值 |
| 同上 | 合计 | — | 3,504 → 4,458 | 3 种 | nodes=4 / meshes=3 / images=0；`COLOR_0` 仅 pylon |
| `site/errand_breakfast_window_s60.glb` | `Counter`/`FrameMesh`/`SvcWin_Jamb_*`/`SvcWin_Open_A` | 1→1 | 768/1,816/808×2/500 → 同值 | 各自材质 | 同值 |
| 同上 | **`SvcWin_Menu_Board`** | 1→1 | **680 → 3,144（+2,464）** | `BoardFrame` | (−0.01..0.01, −0.275..0.275, −0.275..0.275) → **(−0.475..0.010, −0.275..0.800, −2.700..0.275)** |
| 同上 | 合计 | — | 7,052 → 9,516 | 4 种 | nodes=10 / meshes=9 / images=0；`COLOR_0` 仅 Menu_Board |

- **mesh 名 / 节点名 / 层级**：逐值保持；**表面数**：逐件 1 surface；**材质槽数**：逐 GLB 不变；**images=0** 全程不变。
- **AABB**：A/B/D 三件逐值不变（±0.01）；仅 C 按批准 3 扩展，且落在批准范围（见 §3.2）。
- **顶点色**：`PhoneBooth_Sign` / `NamePlaque_Dorm` / `SouthGate_NamePylon` / `SvcWin_Menu_Board` 带 `COLOR_0`；同 GLB 其它 mesh 均**无** `COLOR_0`（未被写脏）。

### 3.2 C 的 AABB 扩展核对（批准 3）

`SvcWin_Menu_Board` 节点锚点 `(0.175, 1.6, 1.7)`（窗口局部），新增字牌盒取窗口局部 `x −0.30..−0.15 / y 1.80..2.40 / z ±1.00`，折算世界：

| 轴 | 新世界范围 | 批准边界 | 判定 |
|---|---|---|---|
| x | 前脸 **10.50**（盒后 10.65） | 下界 ≥ ~10.47–10.50 | ✅ 贴边但不越线 |
| y | 顶 **2.40** | ≤ 2.42 | ✅ |
| z | −42.0 .. −40.0 | 旧包络 z ∈ [−42.2, −39.025] 内 | ✅ 未越 |

### 3.3 字形来源与参数

| 牌 | 字体 | 字号(em) | 字距 | 凹深 | 排列 | 承接面 |
|---|---|---:|---:|---:|---|---|
| 公共电话（A） | simhei.ttf | 0.15 | 0.165 | 0.030 | 横排 | 招牌板 +Z 前面（Blender −Y） |
| 宿舍楼（A） | simhei.ttf | 0.44 | 0.50 | 0.030 | 横排 | 匾板 +Z 前面 |
| 第一中学（B） | simhei.ttf | 0.23 | 0.275 | 0.030 | **竖排**（第→学自上而下） | 名碑中段主块 +Z 前面（Blender −Y） |
| 早餐窗口（C） | simhei.ttf | 0.42 | 0.47 | 0.030 | 横排（面朝 −X，沿 +Z 阅读） | 字牌背板 −X 前面 |

- B 为把 tris 压进 2,600，`resolution_u=2`；字形仍可读（见 after 01）。
- C 的字形**法线朝 −X**，装配前对独立字牌盒单独布尔，再并入既有 mesh。

---

## 4. A 板色校准证据（同机位 A/B）

### 4.1 方法

临时 devtools 取证脚本（用后已删）在同一运行栈 / 同一机位 / 同一时刻下，对 `PhoneBooth_Sign`：

1. 拍运行期白底 VC 现状（`phone-vc.png`）；
2. 换成**同 albedo 的非 VC 参考材质**（`phone-ref.png`）；
3. 诊断帧：关 VC（`phone-novc`）、涂黑（`phone-black`）、无阴影（`phone-unshaded`）；
4. **决定性验证**：运行时把该 mesh 全部顶点色改写为「设计色线性化值」，再拍（`phone-recolor-lin.png`）。

### 4.2 采样数据（board_mid 区域，线性 RGB）

| 帧 | lin (r,g,b) | 说明 |
|---|---|---|
| `phone-vc`（现状） | (0.1309, 0.2208, 0.2388) | 偏亮偏冷 |
| `phone-ref`（非 VC，albedo 0.20/0.32/0.28） | (0.0058, 0.0361, 0.0374) | 「原共享材质」等价目标 |
| `phone-recolor-lin`（顶点色改为线性化 0.0331/0.0840/0.0649） | **(0.0054, 0.0356, 0.0368)** | 与目标相对差 <5%，**逐值吻合** |

结论（实证）：**Godot 把 glTF `COLOR_0` 当作线性 albedo；而 `StandardMaterial3D.AlbedoColor` 路径等效走 sRGB→线性**。V5d 直接把 sRGB 设计色写进顶点色，故板色偏亮、且红通道压缩最狠 → 偏冷。修正即「写线性化值」。

### 4.3 应用与目视 A/B

- 电话牌板色 (0.20,0.32,0.28) → **(0.0331,0.0840,0.0649)**；宿舍匾 (0.30,0.25,0.18) → **(0.0732,0.0508,0.0279)**；两处墨 (0.94,0.92,0.86) → **(0.8705,0.8290,0.7154)**（B/C 新件同规则）。
- after 目视（`v5e/after/03`、`04`）：电话牌底板由「亮蓝灰」变为**深绿**、与亭体一致；宿舍匾由「橄榄浅褐」变为**深棕**、与教学/食堂匾一致；字形仍为浅色墨、清晰可读。
- **跨批采样不可直接相减**：V5d 与 V5e 两个 after 会话的整体曝光不同（同机位墙面 lin 0.380→0.488、亭体 0.012→0.035），故「校准前」以 V5d 同机位归档、「目标」以本批同光照 calib 为准，二者不混算。

---

## 5. AUD 变更与审计读数

- **AUD-816**：`SouthGate_NamePylon` 区间 `[1300,1600]` → **`[1300,2600]`**（下限不动）；汇总文案 `pylon 1472` → **`pylon 2426`**（实测）。其它 mesh 区间、总 tris 下限 7000 不动。
- **AUD-808**：**未改**（D 判受阻，按批准 2 不动）。
- **`--audit`**：`SCENE_AUDIT_PASS checks=239 na=1 failures=0 groups=48/48 unimplemented=0`（`audit.log`；清理后 `audit-after-cleanup.log` 仍 239）。未新增 AUD 编号。

---

## 6. 门禁逐项读数（日志 `reports/archive/blender-migration/v5e/`）

| # | 命令 | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild --nologo` | **0 错 / 30 警** | `build.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | **784 / 784，失败 0** | `xunit.log` |
| 3 | gdUnit4Net（`tests/Integration`，`GODOT_BIN` 已设） | **4 / 4，失败 0**（run1/run2 报 Godot 导入 120 s 超时，补 `--import` 后 run3 通过） | `gdunit4.log` / `gdunit4-run2.log` / `gdunit4-run3.log` |
| 4 | `python art/tools/check_no_code_geom.py` | **PASS files=1 hits=1 baseline=1** | `check_no_code_geom.log` |
| 5 | `python art/tools/audit_code_geometry.py --check` | **PASS content_sites=8 baseline=8（0 stale / 0 unclassified）** | `audit_code_geometry.log` |
| 6 | `python tools/check_local_paths.py` | **PASS files=2841** | `check_local_paths.log` |
| 7 | `godot --headless --path . --quit-after 30000` | **SPIKE_BUILT nodes=1818**；`SPIKE_PASS built=1818 waypoints=5 walked=101.4m on_floor=True`；`DORM2F_WALK 4/4 fell=False`；`P1A_PASS checks=1332` | `spike.log` |
| 8 | `godot --headless --path . -- --audit` | **checks=239 na=1 failures=0 groups=48/48** | `audit.log` |
| 9 | `--p22-perf` ×3（1564×1021 / Medium / GUI 前台 / 每轮前静置 25 s） | 见 §6.1 | `p22-perf-1..3.log` |
| 10 | `--v5e-shot`（临时脚本，拍完已删） | 4 机位 `V5E_SHOT_SAVED size=1564x1021` | `shot.log` |
| 11 | 清理后重编译 | 主工程 **0 错 / 30 警**；devtools **0 错 / 0 警** | `build-after-cleanup.log` / `build-devtools-after-cleanup.log` |
| 12 | 清理后 `--audit` | **checks=239 na=1 failures=0** | `audit-after-cleanup.log` |

### 6.1 性能 ×3

| 次 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| 1 | 40.99 | 693 | 913,297 | 1759 |
| 2 | 41.05 | 693 | 913,297 | 1759 |
| 3 | 41.53 | 693 | 913,297 | 1759 |

**中位 frame_ms = 41.05 ms > 27.5 ❌（触红线）**；dc 693 ≤699 ✅；prim 913,297 ≤1,049,673 ✅；vram 1759 ≤1800 ✅。

**对比上次复跑**（V5-final：中位 25.84 / dc 692 / prim 915,719 / vram 1758）：frame **+15.21 ms**、dc +1、prim **−2,422**、vram +1。**prim 不升反降**，且新增几何集中在两个低实例件，无法解释 +15.21 ms。

**环境读数（如实）**：同轮 `Win32_Processor` 恒 **CurrentClockSpeed=1,044 MHz**（MaxClockSpeed=4,500）、负载 51–59%；可用内存约 5.9 GB。与 V5d 首次触线时的环境一致（当时 1,044 MHz / 93%），该批机器重启后同口径回到 25.56 ms。本批**未重启、未重跑掩盖**；该次触线已由主 Agent 空闲同口径复测闭环（下段）。

### 6.1b 主 Agent 空闲复测（负载 3%，日志 `p22-perf-recheck-1..3.log`）

| 次 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| 1 | 26.99 | 691 | 914,316 | 1759 |
| 2 | 26.15 | 691 | 914,316 | 1759 |
| 3 | 23.99 | 692 | 915,719 | 1759 |

**中位 frame_ms = 26.15 ≤ 27.5**，dc ≤699、prim ≤1,049,673、vram ≤1800 —— **四条红线全过**。首次 41.05 与本次 26.15 两组读数并存，判定与 V5d 先例一致（负载降频 → 空闲复测通过），非本批几何/代码引入的性能劣化（复测 prim 较 V5-final 基线 915,719 亦无增长）。

---

## 7. after 实拍清单（只拍一次）

| 机位 | 坐标 / 目标 | 文件 |
|---|---|---|
| 01 名碑 | cam `(4.80,1.70,7.00)` → `(6.20,2.45,0.85)` | `v5e/after/01-pylon-name-0900.png` |
| 02 早餐窗口 | cam `(8.00,2.20,-41.00)` → `(10.55,2.10,-41.00)` | `v5e/after/02-breakfast-window-0900.png` |
| 03 电话牌（校准后） | 同 V5d 机位 | `v5e/after/03-phone-sign-0900.png` |
| 04 宿舍匾（校准后） | 同 V5d 机位 | `v5e/after/04-dorm-plaque-0900.png` |

- 运行日志 `v5e/shot.log`：4 机位均 `V5E_SHOT_SAVED size=1564x1021`，`V5E_DONE mode=after`。
- 目视核对（不夸大）：01「第一中学」竖排 4 字为浅墨凹刻、可读；02「早餐窗口」深棕底浅字、清晰可读；03 电话牌底板深绿、与亭体一致，「公共电话」可读；04 宿舍匾深棕、与教学/食堂匾一致，「宿舍楼」可读。
- 校准诊断（非正式 after）留档 `v5e/calib/*.png`（9 张，含决定性 recolor-lin 验证）。

---

## 8. 未达 / 偏差 / 风险（如实）

1. **perf 首测触线已闭环**：首测 frame 中位 41.05 > 27.5（CPU 1,044 MHz / 负载 51–59%）；主 Agent 于空闲（负载 3%）同口径复测中位 **26.15 ≤ 27.5**，四条红线全过（§6.1/§6.1b）。两组读数并存，判定为环境读数，非回归。
2. **gdUnit4 前两次导入超时**：与 V5b 同类的环境时序问题；补 `--import` 后第 3 次 4/4 通过，非代码回归。
3. **跨批 after 曝光漂移**：V5d↔V5e 同机位整图亮度不同，板色前后对比以「同会话 calib A/B」为准，跨批仅目视。
4. **B 字号偏小**：为把 tris 压进 2,600 且避开名碑内沿线脚，字高取 0.23 m（小于原 Label3D 0.41 m）；after 01 可读但不如原浮字醒目。
5. **B 字形分辨率**：`resolution_u=2` 有轻微折面感；为面数预算取舍。
6. **C 语义归属**：字牌几何并入 `SvcWin_Menu_Board` mesh（既有 mesh / surface / 材质槽不变），故该 mesh 局部 AABB 变大、含远离菜单牌的孤岛几何；视觉无异常。
7. **D 仍悬空**：食堂打饭真实背板被 AUD-808 精确锁 + atlas 贴图，需另批解锁或改悬挂方案。
8. **工作区未提交**：未 commit / 未 push。

---

## 9. 清理确认

- 临时 devtools 截图/校准脚本 `devtools/V5eShot.cs`（含 `.uid`）与探针 `tools/_v5e_vc_probe.gd`（含 `.uid`）**已删除**，残留匹配 = 0。
- `devtools/DevToolsEntry.cs` 已从 `%TEMP%\v5e-backup\` 还原，**`git diff` = 0 行**（不在改动列表）。
- 一次性只读/预览脚本（`v5e_probe.py` / `v5e_sample.py` / `v5e_locate.py` / `v5e_colors.py` / `v5e_tris.py` / `v5e_depth.py` / `v5e_area.py` / `v5e_hist.py` / `v5e_diag.py` / `v5e_render_*.py`）及全部预览 PNG 已从 `%TEMP%` 删除；`%TEMP%\v5e-backup\`（16 件改前备份）保留。`%TEMP%\v5e_monitor.*` 非本批创建，未触碰。
- **无残留 Godot 进程**（计数 0）。
- 清理后重编译：主工程 **0 错 / 30 警**；devtools **0 错 / 0 警**。
- 清理后 `--audit`：**checks=239 na=1 failures=0 groups=48/48**。
- `git status --porcelain`：**16 行** = 15 个已跟踪修改（4 GLB + 4 `.blend` + 4 生成脚本 + `CampusSpike.cs` + `GeometryKit.cs` + `SceneWiringAudit.cs`）+ 新增未跟踪 `reports/archive/blender-migration/v5e/`。`.log` 被 `.gitignore` 覆盖。

---

## 10. 回滚说明（回退到开工基线 HEAD `97624f7`）

- 4 个 GLB：`assets/art/models/site/{phone_booth, facade_name_plaques, south_gate_real_s66, errand_breakfast_window_s60}.glb`；
- 4 个 `.blend`：`art/src/site/{dorm_real_s51, site_s33_name_plaques, south_gate_real_s66, errand_breakfast_window_s60}.blend`；
- 4 个脚本：`art/tools/{build_dorm_real_s51, build_name_plaques_s33, build_south_gate_real_s66, build_errand_breakfast_window_s60}.py`；
- C#：`src/CampusSpike.cs` 去掉 3 处 `Visible=false` 与 2 处内联 VC 材质（改回 `granite` / `board`），`src/GeometryKit.cs` 移除 `SouthGatePylonBoard` / `CanteenWindowBoard`；
- 审计：`devtools/Audit/SceneWiringAudit.cs` 把 AUD-816 上限改回 1600、汇总改回 `pylon 1472`（`--audit` 回 239 不变）；
- 报告/证据：删除 `reports/archive/blender-migration/v5e/`；
- Godot 侧：重跑 `godot --headless --path . --import` 重新导入 4 个旧 GLB；
- 也可直接从 `%TEMP%\v5e-backup\`（16 件，SHA256 见 `v5e/sha256-before.txt`）逐件还原。

---

*本报表述均以归档日志 / 探针 / 门禁实测为依据；凡「未达」「FAIL」「触线」「受阻」等判定均为如实记录，不修饰为全绿。A/B/C 已落地并取证，D 受阻未动；perf 首测触线经空闲同口径复测通过，整体判 DONE；未 commit / 未 push。*
