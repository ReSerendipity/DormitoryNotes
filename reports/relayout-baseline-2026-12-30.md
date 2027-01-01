# 校园重排 · P0-2 基线实测总表（2026-12-30）

- 实测时间：2026-12-30 21:11–21:18（Asia/Shanghai，UTC+8）
- 仓库 / 分支：`main` @ `ba1e8b9`（`fix(ui): 2026-12-29 界面审查收口 + 任务指引/地图导航六阶段修复`）
- 开工 `git status --short`（实测前，原样保留、未清理）：

```text
 M ARCHITECTURE.md
 M README.md
 M docs/scene-wiring-audit.md
?? reports/old-campus-relayout-plan-2026-12-30.md
?? reports/relayout-prompts/
?? reports/relayout-stages/
```

- 口径：本子阶段**只测不改**；未改 `src/` / `tests/` / `devtools/` / `assets/` / `README.md` 等；未 commit / push。
- 前置：`reports/relayout-stages/P0-1.md` 存在（其复验结论为 `P0-1 PASS`）。
- 运行环境：Windows；Godot `v4.7.2.stable.mono.official.ed1daf0bf`；桌面 GPU `Intel(R) Arc(TM) Graphics`（Vulkan 1.3.286 · Forward+，见各 perf 日志 L2）。
- 本表所有日志均保存在 `reports/` 下（`relayout-baseline-*.log`，`.log` 被仓库 `.gitignore` 忽略，不入库）。

---

## 1. 机器读数总表

| # | 项 | 命令原文 | 读数（本机实测） | 读数出处 | 对照 2026-12-29 记录 | 差异 |
|---|---|---|---|---|---|---|
| 1 | 编译（Rebuild） | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild`（per-user SDK：`%USERPROFILE%\.dotnet\dotnet.exe`，与 verify.ps1 同口径） | exit 0；**0 error / 30 warning**（MSBuild 编译段与汇总段各打印一遍，共 60 行；去重后 30 条，全部为 `addons/dialogue_manager` 第三方可空性：`example_balloon` 14 条 + `nodes` 16 条；**`src` 0 条 / `devtools` 0 条**） | `reports/relayout-baseline-build.log` L70（`30 个警告`）、L71（`0 个错误`）；警告行 L3–L32（编译段）/ L40–L69（汇总段） | 12-29 记录未含 build 数字；README 当前读数（12-19）为 0 错 / 30 条 addon 警告 | 0（与 README 既有口径一致） |
| 2 | xUnit | `dotnet test tests\DormitoryNotesGodot.Tests.csproj --nologo` | exit 0；**通过 878 / 失败 0 / 跳过 0 / 总计 878** | `reports/relayout-baseline-xunit.log` L11：`已通过! - 失败: 0，通过: 878，已跳过: 0，总计: 878，持续时间: 411 ms` | xUnit **878** | **0** |
| 3 | adb（verify 前置） | `& "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" start-server`；`adb devices -l` | `* daemon not running; starting now at tcp:5037` → `* daemon started successfully`；`List of devices attached` 为空（无设备连接） | 命令回显（本报告 §2 有抄录）；`adb devices -l` 两次复核均为空 | — | — |
| 4 | 全量链 | `powershell -File tools\verify.ps1`（先 `adb start-server`） | **exit 0；末行 `[verify] ALL PASS`**；分项：Rebuild 30 警告 / 0 错误（L72–73）；xUnit 878（L88）；代码几何 `CHECK_NO_CODE_GEOM_PASS files=1 hits=1 baseline=1`（L91）；本地路径 `CHECK_LOCAL_PATHS_PASS files=3164`（L94）；Release 边界 OK：无 DevTools.dll、主 DLL 无工具类型（L167）；`[verify] import OK`（L170）；headless 三行（L173–175）；`[verify] headless 警告数：6`（L176）；`SCENE_AUDIT_PASS checks=250 na=1 failures=0 groups=48/48 unimplemented=0`（L177）；`[verify] ALL PASS`（L179） | `reports/relayout-baseline-verify.log` | `tools/verify.ps1` ALL PASS | **0（仍 ALL PASS）** |
| 5 | headless · SPIKE | verify.ps1 内：`godot --headless --path . --quit-after 30000`（tools/verify.ps1 L122–125；README「自检与运行」同款） | `SPIKE_BUILT nodes=1819`；**`SPIKE_PASS built=1819 waypoints=5 walked=101.4m time=15.7s final_pos=(15.328723, 0.8508412, -77.07094) on_floor=True`** | `reports/relayout-baseline-headless.log` L32（BUILT）、L63（PASS）；`reports/relayout-baseline-verify.log` L173 | 12-29 记录未列 SPIKE 行；README 当前读数（12-19）为 `built=1818 waypoints=5 walked=101.4m on_floor=True`；`hud-icons-2026-12-28.md` 为 `built=1819` | 较 README 12-19 的 built=1818 **+1**（12-28 报告中已是 1819，非今日新增）；waypoints=5 / walked=101.4m / on_floor=True 均一致 |
| 6 | headless · DORM2F_WALK | 同上（verify.ps1 headless 日志） | **`DORM2F_WALK start=(8.00,0.90,-80.80) end=(20.28,3.85,-83.15) max_y=3.85 waypoints=4/4 fell=False`** | `reports/relayout-baseline-headless.log` L94；`reports/relayout-baseline-verify.log` L174 | **4/4** | **0** |
| 7 | headless · P1A | 同上（verify.ps1 headless 日志） | **`P1A_PASS checks=1384`** | `reports/relayout-baseline-headless.log` L154；`reports/relayout-baseline-verify.log` L175 | `P1A_PASS checks=1381` | **+3**（见 §3 差异说明：同机 12-29 21:31 的 verify 临时日志已是 `checks=1384`，与今日 stdout 逐字节同哈希） |
| 8 | 场景审计 | verify.ps1 内：`godot --headless --path . -- --audit`（tools/verify.ps1 L141–144） | exit 0；**`SCENE_AUDIT_PASS checks=250 na=1 failures=0 groups=48/48 unimplemented=0`**（另 1 条显式 NA：`AUD-582` 三档后处理 Profile，永久 NA，不计失败） | `reports/relayout-baseline-audit.log` L28（NA）、L29（PASS）；`reports/relayout-baseline-verify.log` L177 | `SCENE_AUDIT_PASS checks=250 failures=0` | **0**（checks 250、failures 0 均一致；na=1 同口径） |
| 9 | 代码几何门控 | `python art\tools\check_no_code_geom.py` | exit 0；**`CHECK_NO_CODE_GEOM_PASS files=1 hits=1 baseline=1`**（仅剩基线 1 处 `SouthGate_BeamMesh`，`src/CampusSpike.cs`） | 单独运行回显；`reports/relayout-baseline-verify.log` L91 | 不升（基线 1 处）；12-28 报告为 `PASS files=1 hits=1 baseline=1` | **0（未升）** |
| 10 | 本地路径门控 | `python tools\check_local_paths.py` | exit 0；**`CHECK_LOCAL_PATHS_PASS files=3164`** | 单独运行回显；`reports/relayout-baseline-verify.log` L94 | 12-29 记录未列；12-28 报告为 `PASS files=3119` | 文件数随新增文本变化（+45），**0 命中、PASS** |
| 11 | 桌面性能 · `--p22-perf` · Medium | `godot --path . -- --p22-perf --quality=Medium` | **frame_ms=24.06（≈41.6 fps）**；lows `avg=24.06ms p1=25.62ms p1_fps=39.0 worst=25.62ms worst_fps=39.0`；**dc=692 / prim=918,955 / vram_mb=1758**；spills=25；gpu_ms 8 段 `off=19.56 on=19.91 off=21.86 on=22.17 off=21.80 on=22.21 off=21.69 on=22.47`；去漂移 `delta=+0.11`（resid_on=0.05 / resid_off=−0.05，slope=+0.357ms/段） | `reports/relayout-baseline-p22perf-medium.log` L43–L47（L47 为 frame_ms/dc/prim/vram 行） | 12-29 记录未含性能读数（见 §3 附注：与 12-28 报告 Medium 表 dc 692 / prim 917,180 / vram 1758 / 中位 26.71ms 同探针口径对照） | dc 0 / prim **+1,775（+0.19%）** / vram **0** / frame_ms −2.65（单次读数，仅供对照） |
| 12 | 桌面性能 · `--p22-perf` · High | `godot --path . -- --p22-perf --quality=High` | **frame_ms=29.38（≈34.0 fps）**；lows `avg=29.38ms p1=29.63ms p1_fps=33.8 worst=29.63ms worst_fps=33.8`；**dc=1493 / prim=1,648,338 / vram_mb=1770**；spills=25；gpu_ms `off=26.60 on=27.73 off=27.05 on=27.56 off=27.23 on=27.15 off=27.66 on=27.60`；去漂移 `delta=+0.30`（resid_on=0.15 / resid_off=−0.15，slope=+0.079ms/段） | `reports/relayout-baseline-p22perf-high.log` L43–L47 | 无历史 High 同口径记录 | N/A（首记） |
| 13 | 桌面性能 · `--p1perf`（S18 统一口径）· Medium | `godot --path . -- --p1perf --quality=Medium` | **frame_ms=27.77（≈36.0 fps）**；**dc=696 / prim=1,060,143 / vram_mb=1759**；tex_mb=1547 / buf_mb=74；samples=240；vsync_was=1；maxfps=0 | `reports/relayout-baseline-perf-medium.log` L4（`[HQ-10] quality=Medium source=cli`）、L44（P1PERF） | 无 12-29 同口径记录 | N/A（见 §1.1 说明） |
| 14 | 桌面性能 · `--p1perf`（S18 统一口径）· High | `godot --path . -- --p1perf --quality=High` | **frame_ms=30.49（≈32.8 fps）**；**dc=1495 / prim=1,732,117 / vram_mb=1771**；tex_mb=1559 / buf_mb=74；samples=240；vsync_was=1；maxfps=0 | `reports/relayout-baseline-perf-high.log` L4、L44 | 无 12-29 同口径记录 | N/A（首记） |
| 15 | 安卓真机 RMX5010（日 / 夜 FPS、Thermal） | 仓库真机流程（adb） | **N/A（设备未连接）**：`adb devices -l` 为空（见 #3） | 命令回显 | 12-29 记录未列；12-28 报告有真机记录 | N/A（设备未连接） |

### 1.1 性能读数口径备注（不混为一谈）

- 两个探针都在 GUI 窗口、同一机位（21:30 夜景主楼前，坐标 `(-14, 1.7, -30)`，yaw 0、pitch 0.09；P22 先 `AdvanceMinutes` 到 1290 再等 1.2 s，ready 行 `clock=1291`）、同一台桌面机（Intel Arc Graphics / Vulkan 1.3.286 / Forward+）上实测。
- `--p22-perf`（`devtools/P22GateShot.cs` `RunSpillPerfProbe`）：预热 60 帧 → 8 段 GPU 交替（每段 20 帧，去漂移）→ 整帧稳态 90 帧墙钟均值 → 读 `RenderTotalDrawCallsInFrame` / `RenderTotalPrimitivesInFrame` / `RenderVideoMemUsed`。日志 L47 的 `frame_ms=24.06` 即 90 帧均值（≈1000/24.06=41.6 fps），`lows` 的 `avg` 与其相同。
- `--p1perf`（`devtools/P1SiteShot.cs` `PerfMode`，S18 起统一性能口径）：同机位先拍照 → 预热 60 帧 → 240 帧墙钟均值（`samples=240`，`vsync_was=1`）→ 读同样三个监视器，并打印 `tex_mb` / `buf_mb`。
- 两个探针的 `dc / prim` 读数不同（`--p22-perf` Medium 692 / 918,955；`--p1perf` Medium 696 / 1,060,143），属探针测量时刻 / 采样窗口不同（P22 含灯光交替段之后、P1 为连续 240 帧）；两档均**原样抄录**，不做取舍或平均。
- 未按 `--perf-vsync-off` 口径改探针；`maxfps=0`、`vsync_was=1` 为默认设置下的读数。
- 与 12-28 `hud-icons-2026-12-28.md` 的「Medium perf ×3 中位 26.71 ms / dc 692 / prim 917,180 / vram 1758」对照：本机 `--p22-perf --quality=Medium` 的 dc=692、vram=1758 与其逐值一致，prim=918,955（+1,775，+0.19%），frame_ms=24.06（低于其三次读数 25.45–28.41 区间，单次热读）。该对照仅作旁证——12-29 记录未含性能数字。
- 桌面端两次 GUI 探针以自动方式启动（未强制置前台）；探针均正常自行退出（exit 0，单次 23–27 s），各自 stderr 仅退出期 1 条 `WARNING: 7 RIDs of type "Texture" were leaked.`（111 B），无 ERROR。

---

## 2. 命令原文与关键回显（抄录）

### 2.1 构建

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" build DormitoryNotesGodot.csproj -t:Rebuild
# exit 0
# 30 个警告
# 0 个错误
# 已用时间 00:00:22.37
```

- 警告分布（`reports/relayout-baseline-build.log`）：去重后 30 条全部为 `addons\dialogue_manager\*`（`example_balloon` 14、`nodes` 16）；`src\` 0 条、`devtools\` 0 条。`DormitoryNotesGodot ->` 与 `DormitoryNotesDevTools ->` 两个 Debug 产物均生成成功。

### 2.2 xUnit

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" test tests\DormitoryNotesGodot.Tests.csproj --nologo
# exit 0
# 已通过! - 失败:     0，通过:   878，已跳过:     0，总计:   878，持续时间: 411 ms - DormitoryNotesGodot.Tests.dll (net9.0)
```

### 2.3 adb 与 verify.ps1

```powershell
& "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" start-server
# * daemon not running; starting now at tcp:5037
# * daemon started successfully
& "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" devices -l
# List of devices attached          ← 无设备
powershell -File tools\verify.ps1
# ……（Rebuild / xUnit / 两门控 / Release 边界 / import 全部 OK）
# SPIKE_PASS built=1819 waypoints=5 walked=101.4m time=15.7s final_pos=(15.328723, 0.8508412, -77.07094) on_floor=True
# DORM2F_WALK start=(8.00,0.90,-80.80) end=(20.28,3.85,-83.15) max_y=3.85 waypoints=4/4 fell=False
# P1A_PASS checks=1384
# [verify] headless 警告数：6
# SCENE_AUDIT_PASS checks=250 na=1 failures=0 groups=48/48 unimplemented=0
# [verify] ALL PASS
# VERIFY_EXIT=0
```

- verify.ps1 生成的临时日志已原样复制到：`reports/relayout-baseline-headless.log`（stdout，11,068 B）、`reports/relayout-baseline-headless.err.log`（stderr，43,522 B）、`reports/relayout-baseline-audit.log`（2,936 B）。
- headless stderr（`reports/relayout-baseline-headless.err.log`）计数：`^WARNING:` **6** 条、`^ERROR:` **2** 条：
  - 6 条 WARNING：`[Save]` 3 条（损坏存档另存 / 主档损坏从 `.bak` 自动恢复 ×2，自检夹具）、`[Errand]` 锚点 key 接管 1 条、`[Spawn]` 锚点 key 接管 2 条；
  - 2 条 ERROR：`Node not found: "Camera3D"`（`P1fStepWalker`）与随后的 `System.NullReferenceException`（自检夹具 P1f 段）；verify 判定只看 `SPIKE_PASS` / `P1A_PASS` / `DORM2F_WALK 4/4` 与 `SCENE_AUDIT_PASS failures=0`，本项如实记录、不修数（见 §3）。

### 2.4 门控（单跑复核）

```powershell
python art\tools\check_no_code_geom.py
# CHECK_NO_CODE_GEOM_PASS files=1 hits=1 baseline=1
# GEOM_EXIT=0
python tools\check_local_paths.py
# CHECK_LOCAL_PATHS_PASS files=3164
# PATHS_EXIT=0
```

### 2.5 桌面性能探针

```powershell
godot --path . -- --p22-perf --quality=Medium
# [HQ-10] quality=Medium source=cli
# P22_PERF ready state=Playing clock=1291 spills=25
# P22_PERF gpu_ms off=19.56 on=19.91 off=21.86 on=22.17 off=21.80 on=22.21 off=21.69 on=22.47
# P22_PERF drift slope=+0.357ms/段 resid_on=0.05 resid_off=-0.05 delta=+0.11
# P22_PERF lows avg=24.06ms p1=25.62ms p1_fps=39.0 worst=25.62ms worst_fps=39.0
# P22_PERF frame_ms=24.06 dc=692 prim=918955 vram_mb=1758

godot --path . -- --p22-perf --quality=High
# [HQ-10] quality=High source=cli
# P22_PERF ready state=Playing clock=1291 spills=25
# P22_PERF gpu_ms off=26.60 on=27.73 off=27.05 on=27.56 off=27.23 on=27.15 off=27.66 on=27.60
# P22_PERF drift slope=+0.079ms/段 resid_on=0.15 resid_off=-0.15 delta=+0.30
# P22_PERF lows avg=29.38ms p1=29.63ms p1_fps=33.8 worst=29.63ms worst_fps=33.8
# P22_PERF frame_ms=29.38 dc=1493 prim=1648338 vram_mb=1770

godot --path . -- --p1perf --quality=Medium
# [HQ-10] quality=Medium source=cli
# P1PERF frame_ms=27.77 dc=696 prim=1060143 vram_mb=1759 tex_mb=1547 buf_mb=74 samples=240 vsync_was=1 maxfps=0

godot --path . -- --p1perf --quality=High
# [HQ-10] quality=High source=cli
# P1PERF frame_ms=30.49 dc=1495 prim=1732117 vram_mb=1771 tex_mb=1559 buf_mb=74 samples=240 vsync_was=1 maxfps=0
```

- 四次探针均 exit 0（耗时 23.2 s / 24.3 s / 26.9 s / 26.8 s），日志分别见 `reports/relayout-baseline-p22perf-medium.log`、`-p22perf-high.log`、`-perf-medium.log`、`-perf-high.log`（对应 `.err.log` 均为 111 B 的 Texture RID 泄漏退出告警）。
- 换算 FPS：Medium `--p22-perf` 1000/24.06≈41.6；High `--p22-perf` 1000/29.38≈34.0；Medium `--p1perf` 1000/27.77≈36.0；High `--p1perf` 1000/30.49≈32.8。

### 2.6 真机（RMX5010）

- `adb devices -l` 无设备 → **N/A（设备未连接）**。日 / 夜 FPS、Thermal 均未测，不编造。

---

## 3. 与 2026-12-29 记录对照（增 / 减 / 新增失败）

| 项 | 2026-12-29 记录 | 2026-12-30 实测 | 差异 |
|---|---|---|---|
| xUnit | 878 | 878（通过 878 / 失败 0 / 跳过 0） | 0 |
| `P1A_PASS checks` | 1381 | **1384** | **+3**（无失败；详见下） |
| `SCENE_AUDIT_PASS` | `checks=250 failures=0` | `checks=250 na=1 failures=0 groups=48/48 unimplemented=0` | 0 / 0 |
| `tools/verify.ps1` | ALL PASS | ALL PASS（exit 0） | 0 |
| `SPIKE_PASS` | （记录未列） | `built=1819 waypoints=5 walked=101.4m time=15.7s on_floor=True` | 较 README 12-19 的 `built=1818` +1（12-28 已是 1819）；较 12-29 同机日志逐值一致 |
| `DORM2F_WALK` | 4/4 | 4/4（`fell=False`） | 0 |
| 代码几何 | 不升（基线 1） | `PASS files=1 hits=1 baseline=1` | 0 |
| 本地路径 | （记录未列） | `PASS files=3164` | 0 命中；文件数 3119（12-28 报告）→ 3164（+45） |
| build | （记录未列） | 0 error / 30 addon warning（`src` 0、`devtools` 0） | 与 README 既有口径一致 |
| 性能 | （记录未列） | 见 §1 #11–#14、§1.1 | 首记，无 12-29 同口径对照 |
| RMX5010 真机 | （记录未列） | N/A（设备未连接） | — |

**关于 `P1A_PASS 1381 → 1384（+3）` 的核对（未改任何代码修数）：**

- 本机 `%TEMP%` 中仍保留 2026-12-29 21:31 的 verify 临时日志 `dn-verify-fcf6c45c508543cdade30041ce0a53e2.log` 与审计日志 `dn-audit-56bc9d972f8f4241b4ed9e0b1f1f4d16.log`：
  - 该 12-29 日志的三行关键输出为 `SPIKE_PASS built=1819 …`、`DORM2F_WALK … waypoints=4/4`、**`P1A_PASS checks=1384`**，`SCENE_AUDIT_PASS checks=250 na=1 failures=0 groups=48/48 unimplemented=0`；
  - 今日 headless stdout 与 12-29 stdout 的 SHA-256 完全相同（均为 `AD4FC7B30668BD83…`），审计 stdout 亦完全相同（`B73C3818600EF955…`）；
  - 今日与 12-29 的 stderr 均为 6 条 `^WARNING:` + 2 条 `^ERROR:`（同上 P1 自检夹具告警，哈希差异仅来自日志时间戳）。
- 因此：**1381 是旧记录值；1384 在 2026-12-29 本机同一次 verify 链里已经成立**，今日实测与之逐值一致，+3 不是今日新增，也非回归；无任何失败项。按本子阶段纪律只登记、不改代码、不改历史记录。

**新增失败：无。红项：无。**

---

## 4. 结论

- 本机实测全部通过：Rebuild 0 error / 30 addon warnings；xUnit 878/878；`tools/verify.ps1` ALL PASS（exit 0）；`SPIKE_PASS built=1819 waypoints=5 walked=101.4m on_floor=True`、`DORM2F_WALK 4/4`、`P1A_PASS checks=1384`；`SCENE_AUDIT_PASS checks=250 na=1 failures=0`；`check_no_code_geom` hits=1（不升）；`check_local_paths` PASS；桌面 Medium/High 性能读数已抄录；RMX5010 真机 `N/A（设备未连接）`。
- 对照 2026-12-29：xUnit 0 差、审计 0 差、verify 仍 ALL PASS；唯一数字差为 `P1A_PASS 1381 → 1384`（+3，且 12-29 本机日志已是 1384，非新增、无失败）。
- 判定：**`P0-2 DONE`**（未进入 P0-3；未 commit / push；未清理任何既有未提交改动）。
