# 下一轮开工提示词 · DormitoryNotes 收口交接（2026-12-04 终版快照）

> **这份文件怎么用**：新会话开始时，把整份文件交给 AI，或让它先 `Read reports/archive/blender-migration/NEXT-SESSION-PROMPT.md`。
> 然后按 §13 的开工清单走。本文是「当前状态 + 剩余任务 + 验收 + 坑」的自包含交接，
> 不是规范正文；规范以 `README.md`（建模政策）、`docs/agent-contract.md`（治理）和
> `reports/archive/blender-migration/FINAL.md`（口径总账）为准。

---

## 0. 60 秒摘要

截至 **2026-12-04 晚**，`main` **已全部推送**：`origin/main == HEAD`，ahead 0 / behind 0，
工作树 tracked 改动为 0。最后一次大 push 是 `1abcb3b..cd893ca`（153 条）；
随后这条文档提交也一并推送，所以**具体 HEAD 以 `git log -1` 为准，不要背哈希**。

> 计数口径：`bac92cf` / 150 是代码基线快照；`ce5f476`、`6e5c64f`、`cd893ca` 三条交接文档提交
> 使其变为 **153**；本条文档提交再 +1。ahead / behind 一律以
> `git rev-list --count origin/main..HEAD` 为准。

已经完成的部分：

- Godot 迁移 S00–S18 收口：126 件 Blender GLB、显存 5535 → 1922 MB。
- P1-1 移动端阴影收口：Android 统一 **2 splits / 55 m**，用户已接受；
  S34–S38 最终三机位 **60.3 / 60.0 / 60.2 fps**，`>33 ms` 全 0.0%。
- S20–S44 把代码几何从 **238 → 44 处**：`CampusSpike.cs` 43 + `PlayerAvatar.cs` 1，
  `ClassroomPilot.cs` 已清零。
- S42 干净包已从 `67b2dac` 导出，22:18:33 安装到 `dc57ebe3`，随后完成三机位复测：
  **60.2 / 60.0 / 60.1 fps**，`>33 ms` 全 0.0%，DRS 0.90，相对 P1-1 基线无回退。
- 静态/场景五门禁绿：build 0 error、xUnit 605/605、`SPIKE_PASS built=1699 walked=101.3m`、
  `P1A_PASS checks=1102`、`SCENE_AUDIT_PASS checks=219 na=1 failures=0 groups=48/48`、
  `CHECK_NO_CODE_GEOM_PASS hits=44 baseline=44`；**性能门禁已于 2026-12-04 重取基线**
  （30.96 ms / dc 1188 / prim 1,789,424 / vram 1726，复现 30.70 ms `PERF_GATE_PASS`）。

真正剩下的只有一类（推送与性能基线均已完成，2026-12-04）：

1. ~~**P1-2 剩余 44 处的处置**~~ → **已结项（2026-12-05 用户拍板）**：停在 44，不再降。
   剩余件要么被 `SceneWiringAudit` / `P1aSelfTest` 按名钉死，要么属于地面薄板/亮窗玻璃；
   继续降等于改判据重做护栏，不是资产化。**不要自行再开 P1-2 批次。**

主线待办：**无**。真机复测与 P1-1 已在 2026-12-02/03 结项，推送与 perf 基线已在
2026-12-04 结项，P1-2 已在 2026-12-05 结项。新的活请从用户指令起，不要自己找活干。

---

## 1. 你的角色、工作方式与边界

- 你是本仓的工程 agent，目标是把 §7 的任务推进到「有数据、有提交、有文档」。
- **默认自己动手**：本机 PowerShell + Blender + Godot + adb 直做；不派子 agent，不写「方案请示」等空转。
- **按 Goal 模式连续推进**：一条任务做到「门禁绿 + 文档更新 + 提交」再开下一条；
  只有遇到需要用户拍板的范围/风险项才停下来问。
- **分刀提交**：一刀只装一件事（资产 / 代码 / 文档分开），每条提交正文写清
  「改了什么 / 为什么 / 怎么验证 / 没做什么」，带实测数字。
- **只做被要求的事**：没明确要求的重构、改玩法、改数值、加新范围一律不做。
- **不碰并行线**：工作树里未跟踪的 `site_boulder_*`、`site_clue_stake_*`、`_dn_*.json`、
  `_msg_*.md`、`.merge_file_*` 等属于并行线/测试夹具，不 add、不 stash、不删除、不回滚。
- **不生成 release**：正式发布前只出 debug 包，不生成 release keystore / 正式包。

---

## 2. 项目速览

| 项 | 值 |
|---|---|
| 引擎 | Godot **4.7.2 stable mono**（.NET 9） |
| 仓根 | `<repo>`（= 本文件所在仓库；下文相对路径都相对于它） |
| 分支 | `main`，当前 HEAD `bac92cf` |
| 主场景 | `res://src/Main.tscn` |
| 玩法代码 | `src/`（C#，`DormitoryNotes.*` 命名空间） |
| 场景构建 | `src/CampusSpike.cs` 运行期搭校园，约 1699 个 built 节点 |
| 视觉资产 | `assets/art/models/<category>/*.glb`（cls / dorm / hall / npc / teach / lib / cant / gate / veg / site / _sample） |
| 资产源码 | `art/src/<category>/*.blend`（11 个，必须入库） |
| 资产工具 | `art/tools/build_*.py`、`export_kit.py`、`set_tex_import.py`、`check_no_code_geom.py` |
| 架构 | `ARCHITECTURE.md`（组件与依赖方向、变更影响面） |
| 收口总账 | `reports/archive/blender-migration/FINAL.md`（§三 性能、§四 AUD、§九 风险、§十 命令、§十一 提交表） |
| 迁移派工 | `reports/archive/blender-migration/README.md` + `PIPELINE.md` + `S00–S17-report.md` |

**视觉几何硬约束（2026-11-28 起）**：一律 Blender 建模导 GLB；C# 只保留碰撞体、语义区、锚点、合批与灯光。

---

## 3. 当前硬数字（2026-12-04 23:35 口径）

| 项 | 当前值 |
|---|---|
| HEAD | 以 `git log -1` 为准（勿背哈希）；**已推送** |
| 远端 | `origin/main == HEAD`，ahead 0 / behind 0；最后一次大 push `1abcb3b..cd893ca`（153 条） |
| tracked 工作树 | 干净（0 处 `M/A/D`） |
| 未跟踪噪声 | 35 项，属并行线/测试夹具，不碰 |
| 代码几何 | **44** = `CampusSpike.cs` 43 + `PlayerAvatar.cs` 1；`ClassroomPilot.cs` 0 |
| 场景自检 | `SPIKE_PASS built=1699 waypoints=5 walked=101.3m on_floor=True` |
| 行走 | `DORM2F_WALK 4/4`、`ROOM 2/2`、`WATER 2/2` |
| P1A | `P1A_PASS checks=1102` |
| 审计 | `SCENE_AUDIT_PASS checks=219 na=1 failures=0 groups=48/48` |
| 单测 | `605/605` |
| 构建 | 0 error（约 38 警告为基线） |
| PC 性能基线 | `tools/perf_baseline.json` = **30.96 ms** / dc 1188 / prim 1,789,424 / vram 1726 MB，2026-12-04 23:31 干净 HEAD 重取 |
| 当前 APK | `builds/android/DormitoryNotes-debug.apk`，1,082,404,309 B，2026-12-04 22:06:37 |
| APK SHA-256 | `993A8BCE45A0D9FE8CE880189EAA0C7756B4E93811B1B4A731147357920C4FDD` |
| 真机 | `dc57ebe3` / RMX5010 / Android 16 / Adreno 830 / 2780×1264 横屏 |
| 用户存档备份 | `reports/_dn_save_before_s42.json`，1,056 B，`CurrentTime=1410`，SHA-256 `7A0A9D2FDD346A4EF8A05E593BE532D18C7291752A0EE3F6A9692BD224405A80` |

---

## 4. 不可违反的约束（违反即回退）

1. **代码几何只许降不许升**：`python art\tools\check_no_code_geom.py` 必须
   `CHECK_NO_CODE_GEOM_PASS files=2 hits=44 baseline=44`。
   分文件基线：`CampusSpike.cs` 56 / `World/ClassroomPilot.cs` 0 / `PlayerAvatar.cs` 1，
   冻结在 `art/tools/code_geom_baseline.json`。
   白名单：`src/P1aSelfTest.cs`、`src/P22GateShot.cs`、`src/World/PropColliders.cs`。
2. **视觉几何一律 Blender**：新增可见几何必须来自 GLB；C# 不新写 `GeometryKit.Box/Cylinder` 顶场面。
   代码只做碰撞/语义/合批/灯光。
3. **贴图口径**：最大边 ≤1.5 m 用 1024²、>1.5 m 用 2048²（`export_kit.py --tex-max`）；
   `assets/art/models/**` 全部 VRAM 压缩（`compress/mode=2`，法线走 BC5）；
   但 **`assets/art/surfaces/AC_*` 六张按 AUD-551 必须无损**，压缩会在整片路面出带状。
4. **资产 kit 范式**：新 kit 一律 `export_kit.py --no-tex`，运行期用共享图集材质覆盖；
   **禁止每件 GLB 内嵌贴图**。参考 prop / cls 两个 kit 的既有做法。
5. **夜景亮窗口径**：每片亮玻璃挂一盏 Spill 点光 `energy 0.55 / range 2.4 / ShadowEnabled=false`；
   亮玻璃材质 **Unshaded**、`Roughness 0.45`（不是 0.03，否则白天出点状高光）。
   宿舍窗 pane `z=-78.9905` 必须排在竖挺 `-78.9825` 之后，否则十字挺被盖。
6. **命名与审计钉死件**：长椅 GLB 铁件名 `LegL/LegR/BenchArm_L/R` 不可改，
   AUD-716 按名取材质；宿舍 2F 楼板/踏步/门套/墙裙留代码几何，AUD-282/283/521 与 P1a
   按名钉 `BoxMesh` 尺寸/路径。改层级必须同步审计。
7. **`GeometryKit` 原语不写节点名时，按名隐藏无效**：必须按实例序号定位。
   这是已经踩过的坑，不要用 `GetNode("...")` 去猜。
8. **只出 debug 包**：不生成 release keystore / 正式包。
9. **git**：不 `git add -A`；不 stash / 删除 / 回滚用户未提交的改动；
   提交用 `git commit -s`（DCO）+ noreply 身份（当前配置
   `Doro <259081123+ReSerendipity@users.noreply.github.com>`）；
   入库文件不得出现本机绝对路径与用户名（用 `%USERPROFILE%`、`<repo>` 代替）；不动 `local/`。
10. **不新建禁入目录**：`docs/plans`、`docs/project`、`docs/agents`、`docs/execution`。
11. **真机量尺**：`atrace` 必须 `-b 65536`；默认 2 MB 缓冲会丢事件，把 16.7 ms 的整数倍缺口
    假报成掉帧。报帧数必须带 `Thermal Status`。
12. **真机测试收尾**：恢复用户存档（`reports/_dn_save_before_s42.json`）、
    `stay_on_while_plugged_in=0`、停止应用、确认屏幕状态；不要用 `keyevent 26` 息屏，
    会重新上锁。

---

## 5. 环境准备（每个 PowerShell 进程重设一次）

```powershell
Set-Location <repo>
$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet9"
$env:PATH="$env:DOTNET_ROOT;$env:PATH"
$env:DOTNET_ROLL_FORWARD="LatestMajor"
$godot=[Environment]::ExpandEnvironmentVariables("%USERPROFILE%\TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe")
$blender="$env:PROGRAMFILES\Blender Foundation\Blender 5.3\blender.exe"
$adb="$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"
```

- **Bash 不可用**（Windows 主机），一律 PowerShell 7；多行文本用 `@'…'@`，没有 heredoc。
- **导出/跑取景/跑性能前必须设 `DOTNET_ROOT`**，否则 .NET9 程序集加载失败、APK 里没 dll、开机崩。
- `tools/perf_regression.ps1` 内部用的是 `$env:USERPROFILE\.dotnet`；该目录和 `.dotnet9` 都存在。
  若脚本报 dotnet 找不到，显式改脚本环境或用 `.dotnet9` 覆盖。
- 单次命令上限 5 min：APK 导出（4–6 min）要用 `run_in_background` 或 `Start-Process` 起后台。
- 已知可忽略的导出噪声：`ERROR: EditorSettings not instantiated yet ...`，只要 `export_exit=0` 即成功。

---

## 6. 六门禁（全绿才算过）

```powershell
# 1) 编译
dotnet build DormitoryNotesGodot.csproj -v q --nologo            # 0 error

# 2) 单测
dotnet test tests\DormitoryNotesGodot.Tests.csproj -v q --nologo # 605/605

# 3) 场景自检 + 行走（headless）
& $godot --path . --headless
#   期望 SPIKE_PASS built=1699 ... walked=101.3m on_floor=True
#   DORM2F_WALK 4/4 / ROOM 2/2 / WATER 2/2 / P1A_PASS checks=1102

# 4) 审计
& $godot --path . --headless -- --audit
#   SCENE_AUDIT_PASS checks=219 na=1 failures=0 groups=48/48

# 5) 代码几何护栏
python art\tools\check_no_code_geom.py
#   CHECK_NO_CODE_GEOM_PASS files=2 hits=44 baseline=44

# 6) 性能回归（GUI，3 次中位数，+8% 判红）
pwsh -NoProfile -File tools\perf_regression.ps1
```

> **注意**：第 6 条基线已于 2026-12-04 在干净 HEAD 重取为 **30.96 ms**
> （dc 1188 / prim 1,789,424 / vram 1726），可当作正常人门禁用。
> `P1A` 的 checks 数会随内容变，以实际输出为准，不要背数字。

---

## 7. 剩余任务（核心）

| 优先级 | 任务 | 当前状态 | 是否需用户拍板 | 验收 |
|---|---|---|---|---|
| P0 | 推送 150+ 个本地提交 | **已完成 2026-12-04**（`1abcb3b..cd893ca`，153 条） | 已拍板 | `origin/main == HEAD`，无 ahead ✅ |
| P1 | 干净 HEAD 重取性能基线 | **已完成 2026-12-04**：30.96 ms / dc 1188 / prim 1,789,424 / vram 1726 | 否（纯测量） | 新 `perf_baseline.json` + `PERF_GATE_PASS` ✅ |
| P1-2 | 剩余 44 处继续降 | **已结项 2026-12-05：停在 44**（S43 墙壳 57 → 47、S44 灯泡 47 → 44） | 已拍板（结项） | 不再开批次；再降＝改审计判据 |
| P2 | 验证 `--p22-crowdperf` | 未验 | 否（可选） | 能退出，记录结果 |
| P2 | 同步 `teach_glass` 粗糙度 | 源 0.03 / 运行期 0.45 | 否（小刀） | 源与运行期一致，白天无点状高光 |
| P3 | 文档清理 | 已基本完成 | 否 | 无 142/包落后旧口径；远端状态已补（`cd893ca`） |
| 可选 | S41/S42 设备近景复核 | 未做 | 否 | 空调/校门近景无浮空、无缺失 |
| 暂不做 | P2-4 设置 UI / P3-3 8GB / release | 用户明确暂缓 | — | 不重复开工 |

### 7.1 P0：推送 150+ 个本地提交（**2026-12-04 已完成**）

**结果（保留步骤供下次复用）**

- 用户点头后执行：`git fetch` → ahead **153** / behind **0** → `git push origin main` →
  `1abcb3b..cd893ca  main -> main`，退出码 0。
- 验收：`git rev-parse HEAD` 与 `git rev-parse origin/main` 同为 `cd893ca`；
  `git status -sb` 只剩 `## main...origin/main`，无 `[ahead]`。
- 远端警告（不阻塞）：`assets/art/raw/ai_hero_v4_*.fbx` 中 5 个文件超过 GitHub 50 MB 建议线，
  最大 `ai_hero_v4_sprint.fbx` 70.24 MB；均未触 100 MB 硬限，推送成功。
  **后续再入库 raw FBX 先看体积**，单文件 >100 MB 会被远端拒收（届时才需要 LFS）。

**背景**

- 本地 `main` 曾领先 `origin/main` **153 个提交**（代码基线 `bac92cf` 为 150，
  三条交接文档提交另加）。
- 这些提交包含 S20–S42 的资产化、P1-1 阴影、S42 校门清理、S42 真机复测报告，
  以及并行 WO 线已入库的提交。

**前置**

- 用户明确说「推送」或「push」；没有这句话不要执行。
- `git status --short` 的 tracked 改动必须为 0；未跟踪噪声不参与 push。
- 不要 `git push --force`，不要改写历史。

**步骤**

```powershell
git fetch origin
git rev-list --count origin/main..HEAD          # 2026-12-04 实测 153；下次以实际为准
git log --oneline origin/main..HEAD | Select-Object -First 10
git push origin main
git status -sb                                  # 期望 ## main...origin/main（无 ahead）
```

**验收**

- `git rev-parse HEAD` 与 `git rev-parse origin/main` 相同。
- `git status -sb` 不再显示 `[ahead N]`。
- 若远端有新增提交导致非快进：停下来报告，不要自行 rebase/merge/force。

**不要做**

- 不把未跟踪的 `_dn_*.json`、`site_boulder_*`、`_msg_*.md` 等一起提交。
- 不为了 push 去清理工作树或删除并行线文件。

---

### 7.2 P1：在干净 HEAD 重取 PC 性能基线（**2026-12-04 已完成**）

**结果**

`tools/perf_baseline.json` 现为：

```json
{
  "frame_ms": 30.96,
  "dc": 1188,
  "prim": 1789424,
  "vram_mb": 1726,
  "tolerance_pct": 8.0,
  "taken_at": "2026-12-04 23:31:41"
}
```

- 干净 HEAD（tracked 0 改动）下 `--p1perf` 九次采样：
  31.09 / 31.52 / 31.08 / 31.43 / 30.29 / 30.96 / 32.02 / 30.70 / 30.57 ms，离散 ±2%，
  全部 `samples=240` 的完整场景读数。
- `-UpdateBaseline` 写 median 30.96；随后普通门禁复现 **30.70 ms（−0.8%）→ `PERF_GATE_PASS`**。
- 相对旧 33.68 ms 低 7.7%：dc 1329→1188、vram 1946→1726、prim 1,767,846→1,789,424，
  方向一致，属内容演进（合批 + 共享图集）而非回归。
- 已并入常规六门禁，不再需要「基线待重取」的警告。

以下保留原步骤与坑，供下次内容大改后重取复用。

**旧状态（2026-12-03，仅存档）**

`tools/perf_baseline.json` 曾是：

```json
{
  "frame_ms": 33.68,
  "dc": 1329,
  "prim": 1767846,
  "vram_mb": 1946,
  "tolerance_pct": 8.0,
  "taken_at": "2026-12-03 10:19:50"
}
```

这组数是 **工作树含未入库 WO 内容**时取的；之后 S20–S42 又进了大量资产，
所以它不能代表 HEAD 的真实门线。

**前置**

- tracked 工作树干净（`git status` 只有未跟踪噪声）。
- 关闭浏览器、录屏、其他 GPU 应用；本机是 Intel Arc 集显，爬频/掉频会抖。
- 必须在 GUI 下跑，不能 headless；`--p1perf` 走 21:30 night-mainblock 机位，240 帧墙钟均值。
- 设置 `DOTNET_ROOT`。

**步骤**

```powershell
# 先跑 3 次看稳定性，不写基线
pwsh -NoProfile -File tools\perf_regression.ps1 -Runs 3

# 看每次输出：reports\_perf_gate_1.out.txt 等
# 期望 P1PERF frame_ms=... dc=... prim=... vram_mb=...
# 三次中位数波动应在 ±1–2%；若某次出现 6.87 ms 这种未建完场景读数，丢弃重跑。

# 稳定后才写基线
pwsh -NoProfile -File tools\perf_regression.ps1 -UpdateBaseline

# 再跑一次普通门禁，确认新基线可复现
pwsh -NoProfile -File tools\perf_regression.ps1
```

**验收**

- `tools/perf_baseline.json` 的 `taken_at` 更新为当天，`frame_ms/dc/prim/vram_mb` 来自干净 HEAD。
- 新基线三次采样中位数一致，`PERF_GATE_PASS`。
- 提交 `tools/perf_baseline.json` + `FINAL.md` §九·4 的口径说明（`git commit -s`）。

**坑**

- 不要因为「新数比 33.68 高」就直接 `-UpdateBaseline`；先判断是否是真实回归/机器漂移。
  如果中位数比旧基线高 >8%，先排查再决定是否接受。
- `--p1perf` 的 `frame_ms` 是墙钟均值，不是 GPU timestamp；不要拿它和 atrace 的 16.7 ms 直接比。
- 不要用 `--p22-perf` 替代；它虽然已能跑完，但块序斜率会跳，不能当稳定基线。
- 基线是「内容大改后重取」，不是每次小改都重取；本次是因为旧基线取数环境不干净。

---

### 7.3 P1-2：剩余 44 处的处置（**已结项，2026-12-05 停在 44**）

> 结项说明：下面的「选项 B / 选项 C」只作背景保留。未获得**新一轮**用户指令，
> 不要执行 B/C，也不要把「再降一处」当成待办。

**进度**

- **S43 已做「203/水房墙体」一组**：10 处源码盒 → `dorm_room203_shell.glb`（6 mesh）+
  `dorm_water_shell.glb`（4 mesh），`BoxMesh.Size` 判据改成 `Mesh.GetAabb().Size`
  （判据本身不放宽），**57 → 47**，见 `S43-report.md`。
- **S44 已做「灯泡发光体」一组**：3 处 `BulbGlobe`（运行时 9 盏）→ `prop_bulb_globe.glb`，
  **47 → 44**，见 `S44-report.md`。同一批试过亮窗片 `WGlowD_0/1`，**AUD-412 要求
  `Mesh is BoxMesh`**，整组撤回——`WGlowD` 这一簇从此按「判据钉死」处理，不要再试。
- 剩下的 44 处仍是「按名钉死 / 地面薄板 / 亮窗玻璃 / 灯头片」四类。

**背景**

代码几何从 238 降到 44，具体构成（`python art\tools\check_no_code_geom.py --list`）：

```
src/CampusSpike.cs  43 处
  聚簇：(无名)×7, Vis×6, Tread×4, Apron×4, Track×4, SouthGate×2, Path×2, WGlowD×2

src/PlayerAvatar.cs  1 处
  聚簇：(无名)×1
```

**为什么停在这里**

剩余件不是「忘了资产化」，而是被以下东西钉住：

- `SceneWiringAudit` 的 **AUD-282**：2F 楼板 4 块要视觉盒与碰撞盒同尺寸、板面 y=3.0；
- **AUD-283**：`Step_1`/`Step_11` 必须是 `BoxMesh` 0.28×1.2；
- **AUD-521**：203 门套 4 件/间、水房墙裙 5 段、踢脚 3 件等按名前缀计数；
- 地面薄板（`Tread_*`/`Apron_*`/`Track_*`/`Field`/`Surface`/`Path_TB*`/`SouthEdge*`/
  `Vis_GateApronRoad`/`Vis_GateOuterGround`/`Dorm1F_Floor`/`Teach1F_Floor`）GLB 化只多 dc，
  颜色/UV 反而容易失准；
- 亮窗玻璃（`WGlowD_*`/`WGlowT_*`/`DuskPane_*`/`Vis_WingGlass*`/`Vis_TeachLinkGlass`）
  依赖 `WindowGlass` shader 的 BoxMesh 面 UV，且与夜间 Spill 绑定；
- `BulbGlobe` 3 处是灯头发光片；
- `PlayerAvatar.cs` 的 1 处是 `Box()` 辅助函数，实际被大量角色衣饰调用，
  不是「一处盒子」，不能按 1 个件处理。

> 203/水房墙壳那组已经做完，所以 `TestDorm2FRoom203Bed` 不再读 `BoxMesh.Size`，
> 改成 `Mesh.GetAabb().Size`；但门洞净宽 1.0 / 净高 2.1 的判据仍在。下次若要动
> 楼板/踏步，同样先改取值方式再资产化。

**选项 A（已采纳，2026-12-05 用户拍板）：停在 44，不再降**

理由：

- P1-1 三机位已经 60 fps 量级，代码几何护栏的目的已经达到；
- 剩余 44 处基本不贡献主性能机位的 dc/帧时，继续资产化收益极低；
- 改审计/测试判据的风险高于收益，容易把「护栏」改成「装饰」。

**选项 B：先重做审计/测试，再资产化钉死件**

如果用户明确要求继续降，按这个顺序做：

1. 先完整读 `.trae/skills/p1-2-geom-batch/SKILL.md`，不要凭记忆调用导出/门禁语法。
2. 用 `check_no_code_geom.py --list` + 精确扫描列出 46 行，按「楼板/踏步 →
   地面薄板 → 窗玻璃」分组，不要一次性全动（墙壳一组已由 S43 完成）。
3. **先改判据，后改资产**：
   - `src/Audit/SceneWiringAudit.cs`：把 AUD-282/283/521 从 `BoxMesh.Size`/节点名改为
     GLB 子 mesh 的 AABB/全局变换/语义计数；
   - `src/P1aSelfTest.cs`：`TestDorm2FRoom203Bed`、`TestDorm2FWaterRoomWash`、
     `TestInteriorFloorCoverage` 改为按 GLB 节点/材质/AABB 取值；
   - 保留门洞净宽 1.0×2.1、水房门套 1.8×2.4、踏步 0.28×1.2 这些玩法/结构判据。
4. 每改一个判据，先跑六门禁，确认 `failures=0`；再资产化一组，`--update` 只下调基线。
5. 每组出 09:00 + 21:00 机位图；`dc` 不得上升；新件夜景不得有点状高光。
6. 如果任何一步需要把审计改成「只看名字/不看几何」，停下来问用户——那已经不是资产化。

**选项 C：动地面薄板/亮窗玻璃**

不建议作为下一刀。只有用户明确接受以下代价才做：

- 地面 GLB 可能增加 dc，且薄板颜色/接缝容易漂移；
- 亮窗玻璃要重做 BoxMesh 面 UV 或改 shader，夜景 Spill 也要同步验证；
- 可能破坏 AUD-412「窗光片均为 BoxMesh」等既有判据。

**不要做**

- 不要为了把 44 降到 43 去删 `PlayerAvatar` 的 `Box()` 辅助函数；它背后是整套角色衣饰。
- 不要在没有用户同意的情况下改 `SceneWiringAudit`/`P1aSelfTest` 的判据。
- 不要把 `GeometryKit` 原语改名后按名隐藏；按名找不到时用实例序号/子级遍历。

---

### 7.4 P2：验证 `--p22-crowdperf`（可选，低优先级）

**背景**

`--p22-perf` 在 2026-12-03 已复跑两次，确认不再卡死，并保留 `P22_PERF ready` 就绪日志。
同族的 `--p22-crowdperf` 仍未验；它不是当前门禁，只是遗留探针。

**步骤**

```powershell
& $godot --path . -- --p22-crowdperf
```

- 观察是否在 `SPIKE_BUILT` 后继续输出 `P22_...`，进程能否自行退出。
- 记录 `frame_ms/dc/prim/vram` 与退出码；不要拿单次块序斜率当结论。

**验收**

- 能跑完、`exit=0`；若仍卡死，记录卡在哪一行日志，不要花时间硬修。
- 结果写进 `FINAL.md` §九·4 或对应报告；不属于发布阻塞项。

---

### 7.5 P2：同步 `teach_glass` 源/运行期粗糙度（小技术债）

**背景**

`teach_window_module.glb` 里的 `teach_glass` 仍是 `Roughness = 0.03`；
运行期 `CampusSpike` 的 `TeachWindowGlass` 已覆盖为 `0.45`，所以画面正常，但源与实现漂移。
下次重跑 `build_teach.py` 前应把源材质同步到 0.45，避免重新导出后又出现白天点状高光。

**步骤**

1. 找到 `art/tools/build_teach.py` 或 Blender 源里 `teach_glass` 的 roughness 设置；
2. 改为 0.45，重导 `teach_window_module.glb`；
3. 跑六门禁；09:00 教学楼立面窗口区复核：
   `min(r,g,b) > 235` 的纯白像素应为 0（历史修法见 FINAL §九·5）。
4. 如果不重导资产，至少在 `build_teach.py` 里加注释/断言，防止下次忘记。

**验收**

- 源 GLB 与运行期材质一致；白天窗口无点状高光；`dc/prim/vram` 不上升。
- 这是小刀，可并入下一次 teach 资产批次，不必单独开工。

---

### 7.6 P3：文档清理（已基本完成，push 后补状态）

- `FINAL.md` §八 的「包落后于 S40」已改为「当前包已含 S42」；
- 「领先 142 个提交」与「未推送 142 个」已改为 **153**（截至 `cd893ca`）；
- **push 已执行**，`FINAL.md` §八 与 §3 表已同步为「已推送、远端 HEAD `cd893ca`、ahead 0」。

**验收**

- `grep` 不再出现「包落后于 S40」「142 个提交」这类过期表述；
- 提交只含文档，`git commit -s`。

---

### 7.7 可选：S41/S42 设备视觉复核

三机位（主路/正立面/图书馆）已覆盖整体画面，但：

- S41 空调外机的近景没有单独设备截图；
- S42 校门本体只有桌面 `--p1site-shot` 的 `s42-gate-front-0900.png`，三机位不含校门正面。

如果用户要求补，按以下原则做：

- 不要用临时玩家坐标硬闯校门区域；使用 `--p1site-shot` 的 G1 机位（桌面）或已有取景工具。
- 校门验收看门柱、横梁、柱帽、柱础、牌匾、刻字、折叠门是否都在位，`SchoolSign` 不悬浮。
- 空调外机看 6 台 `Vis_AC_*` 是否贴墙、风扇/支架无浮空、夜景无点状高光。
- 这是可选视觉复核，不是发布阻塞项。

---

### 7.8 已明确暂不做（不要重复开工）

| 项 | 结论 |
|---|---|
| P2-4 设置面板「画质/分辨率」开关 | 用户 2026-12-03 明确「暂不做」，DRS 保持全自动无 UI |
| P3-3 8 GB 中端机实测 / 2048→1024 | 用户 2026-12-03 明确「暂不做」，等借到 8 GB 设备再按三机位流程跑 |
| release keystore / 正式包 | 发布前只出 debug 包；不要生成 release |
| DRS 调参（13.5 ms / 0.85 / 15 帧 / 45 帧） | 已 A/B 全否，别再重复 |
| 整圈 `Blade_`+`Pebble_` MultiMesh | 已试，dc 1223 / prim 8.90M，更差 |
| 单独关小件阴影 | 已试，dc 1220 / prim 1.745M，收益不足 |
| 贴墙光卡替代 Spill | 更慢、观感更差，否决 |
| 移动端直接关 Spill | 破坏美术口径，用户明确拒绝 |

---

## 8. 真机调试手册（RMX5010 / `dc57ebe3`）

| 项 | 值 |
|---|---|
| 设备 | realme RMX5010 / Android 16 / Adreno 830 / arm64-v8a / 2780×1264 横屏 |
| 包名 | `com.reserendipity.dormitorynotes` |
| Activity | `com.godot.game.GodotApp`（**未导出**，`am start` 报 not exported） |
| 启动 | `adb shell monkey -p com.reserendipity.dormitorynotes -c android.intent.category.LAUNCHER 1` |
| 日志 | `adb logcat -d -s godot:V`（DRS 每 5 s 一行 `[DRS] state …`） |
| 当前包 | `builds/android/DormitoryNotes-debug.apk`，1,082,404,309 B / SHA `993A8BCE...C4FDD` |
| 安装 | `adb install --no-incremental -r -d builds\android\DormitoryNotes-debug.apk`（同 debug keystore，数据保留） |

### 8.1 改游戏内时间

```powershell
adb push reports\_dn_road_day_1900.json /data/local/tmp/s.json
adb shell chmod 644 /data/local/tmp/s.json
adb shell run-as com.reserendipity.dormitorynotes cp /data/local/tmp/s.json files/save_auto.json
adb shell am force-stop com.reserendipity.dormitorynotes
adb shell monkey -p com.reserendipity.dormitorynotes -c android.intent.category.LAUNCHER 1
# 等 ~6 s 到标题页，点「继续」：物理坐标 (1400, 620)
```

- `CurrentTime` 是**分钟制**：`540=09:00 / 1110=18:30 / 1140=19:00 / 1260=21:00 / 1410=23:30`。
- **游戏内 1 分钟/秒**（`TimeManager` 只在 `GameState.Playing` 走表）：
  15 s trace 只覆盖 15 分钟游戏时间，报帧数必须标游戏内时段。
- 「日景」窗口只有读档后约 40 s；`1110` 读档后约 34 s 跨 19:00。
- HUD 时钟 **8 s 无输入自动淡出**；要读时间就在读档后 7–8 s 内截图。
- 用户原始档：`reports/_dn_save_before_s42.json`（1,056 B / `CurrentTime=1410` /
  SHA `7A0A9D2F...40A8`）；测完必须恢复它。

### 8.2 测试 fixture

| 文件 | 时间 | 用途 |
|---|---|---|
| `reports/_dn_road_day_1900.json` | 1110（18:30） | 19:00 主路，读档后预热约 34 s |
| `reports/_dn_save_night.json` | 1260（21:00） | 21:00 教学楼正立面 |
| `reports/_dn_save_lib_night.json` | 1260（21:00） | 图书馆贴墙，位置 `(-24.152117, 0.8509404, -52.334568)` |

设备 `/data/local/tmp/` 已有同名 `dn_road_day_1900.json` / `dn_night.json` / `dn_lib_night.json`，
也可以直接重新 push。

### 8.3 量帧与截图

```powershell
# 必须带 64 MB trace 缓冲；默认 2 MB 会丢事件，假报 59.x
adb shell atrace -b 65536 -t 15 gfx > reports\_dn_trace_xxx.txt
python tools\atrace_fps.py reports\_dn_trace_xxx.txt "label"

# 热状态必须同次记录
adb shell dumpsys thermalservice | Select-String "Thermal Status"

# 截图：稳妥用 screencap + pull；若用 exec-out，必须 cmd /c 且验 PNG 头
adb shell screencap -p /sdcard/x.png
adb pull /sdcard/x.png reports\x.png
```

**两条硬规矩**

1. **热状态**：连跑约 2 h 会到 `Thermal Status=3`（SEVERE），任何分辨率都换不回 60；
   只有 `status=0/1` 的数可信。停应用 + 息屏 9–15 分钟可回 0。
2. **锁屏**：`keyevent 26` 息屏会让设备重新上锁，之后 `monkey` 只把游戏拉后台、
   点屏幕只亮锁屏，`wm dismiss-keyguard` / 上滑 / `keyevent 82` 都解不开——
   复测前先人工解锁并保持亮屏。`adb shell input keyevent` 到不了 Godot，只有触摸有效。

### 8.4 当前真机验收结果（S42 包）

| 机位 | fps | p95 | max | >33 ms | Thermal | 截图 |
|---|---:|---:|---:|---:|---:|---|
| 19:00 主路 | 60.2 | 16.82 ms | 21.83 ms | 0.0% | 1 | `reports/s42-device-1900-road.png` |
| 21:00 正立面 | 60.0 | 18.25 ms | 30.30 ms | 0.0% | 1 | `reports/s42-device-2100-nightface.png` |
| 21:00 图书馆 | 60.1 | 16.84 ms | 27.49 ms | 0.0% | 0 | `reports/s42-device-2100-lib.png` |

DRS 均为 0.90；相对 P1-1 基线 60.3 / 60.0 / 60.2 在噪声内。
报告：`reports/archive/blender-migration/S42-device-verify.md`。

### 8.5 测完恢复

```powershell
adb shell am force-stop com.reserendipity.dormitorynotes
adb push reports\_dn_save_before_s42.json /data/local/tmp/s_restore.json
adb shell chmod 644 /data/local/tmp/s_restore.json
adb shell run-as com.reserendipity.dormitorynotes cp /data/local/tmp/s_restore.json files/save_auto.json
adb shell settings put global stay_on_while_plugged_in 0
# 必须核对回 1,056 B / CurrentTime=1410 / SHA 7A0A9D2F...40A8
adb shell run-as com.reserendipity.dormitorynotes sha256sum files/save_auto.json
```

恢复后保持应用停止、屏幕 Awake；不要用 `keyevent 26` 息屏。

---

## 9. 已完成的关键背景（新会话需要知道的来龙去脉）

### 9.1 迁移与性能收口

- S00–S18：126 件 Blender GLB、190.4 MB、11 个 `.blend`、33 张图集；
  显存 5535 → 1922 MB（tex 1768 / buf 54）。
- 六条视觉遗留全部收口：窗玻璃点状高光、屋顶天线细斜线（有意剪影）、湖岸黑竖块、
  半沉混凝土管、悬空黑牌、散石低模。
- 移动端 DRS：`src/Core/DynamicResolution.cs`，只调 `Viewport.Scaling3DScale`（0.90 ↔ 0.60），
  HUD/UI 不受影响；信号优先 Vulkan GPU 帧时，取不到退回帧距。
- P1-1 阴影：Android 2 splits / 55 m，PC 高档 4 / 70；S34–S38 最终三机位
  60.3 / 60.0 / 60.2 fps，用户已确认接受该档位。
- P1-3：PC 侧约 +10.5 ms 已归因到 Opaque +5.04、DoF +2.65、透明 +2.16；
  DoF 与玻璃都是美术口径，不是 bug。
- P2-1/P2-2：DRS 0.60 下限够用；阈值已进 AUD-592/593。
- P2-3：`--p22-perf` 已能跑完，保留 `P22_PERF ready` 日志；`--p22-crowdperf` 未验。

### 9.2 P1-2 二十五批资产化（238 → 44）

| 批次 | 结果 | 关键内容 |
|---|---|---|
| S20 | 238 → 217 | 教室陈设 10 件 cls 资产替 21 处盒体 + 2 根指针；`ClassroomPilot 32→11` |
| S21 | 217 → 198 | 长椅 6 / 垃圾桶 5 / 旗杆基座+旗面 / 道闸 4 → 5 件 prop GLB；dc 1329→1226 |
| S22 | 198 → 194 | 洗衣盆 1 + 晾衣绳 4 + 值日角 4 → 3 件 GLB；修盆埋墙/相交/晾衣布悬空 |
| S23 | 194（只换贴图） | cls kit `--no-tex` + 共享图集；vram 2284→1933 |
| S24 | 194 → 182 | teach kit 去内嵌图集 + `teach_facade_extra.glb`；vram 1933→1753 |
| S25 | 182 → 163 | 轿车 7 / 公告栏 / 单杠 19 处 → 3 件 GLB；停车场 dc 1463→1167 |
| S26 | 163 → 142 | 教学楼两翼 394 个静态盒 → `teach_wing_facade.glb`；69 块玻璃留代码合批 |
| S27 | 142 → 133 | 宿舍屋顶水箱 9 件 + 门头雨棚 3 件 → 2 件 GLB |
| S28 | 133 → 130 | 南门铁栅 13 盒 → `site_south_gate_iron.glb`（1 mesh） |
| S29 | 130 → 122 | 南门石作 4 件 + 二/三号门廊 16 mesh → 2 件 GLB |
| S30 | 122 → 115 | 宿舍门厅/走廊踢脚/203 床覆层 → 2 件 GLB |
| S31 | 115 → 103 | 203 踢脚 3 段 + 水房墙裙 5 + 门套/把手 4 → 2 件 GLB |
| S32 | 103 → 99 | 删教学楼重复勒脚 4 段 `PlinthBand_Teach_*` |
| S33 | 99 → 97 | 四块楼名匾背板 → 2 件 GLB；Label3D 保留 |
| S34 | 97 → 89 | 食堂/宿舍女儿墙 + 压顶 16 mesh → `facade_parapets.glb` |
| S35 | 89 → 84 | 教室吊顶/横梁/墙裙 5 处 → `classroom_shell_trim.glb` 2 mesh |
| S36 | 84 → 78 | 宿舍勒脚 5 段 + 门头压梁 6 处 → `dorm_plinth_lintel.glb` |
| S37 | 78 → 76 | 教室教案本 + 粉笔灰带 → `classroom_props.glb` |
| S38 | 76 → 74 | 教室壁灯 `Body`/`Glow` → `classroom_wall_trim.glb`；`Light` 仍留代码灯根 |
| S40 | 74 → 72 | 教室南墙内衬 4 盒并入 `classroom_shell_trim.glb` 第 3 mesh；`ClassroomPilot 2→0` |
| S39 | 72 → 69 | 删 `BuildFacadeTrim` 不可达 `RoofAntenna_*` 死分支及形参 |
| S41 | 69 → 67 | 空调外机 `Body`/`Bracket`/`Fan` → `ac_unit.glb`；修 facade 子节点重挂 |
| S42 | 67 → 57 | 删校门 10 处程序化盒 fallback；`gate_campus.glb` 成唯一视觉 |
| S43 | 57 → 47 | 203 六段 + 水房四段墙壳 → 2 件 GLB；`BoxMesh.Size` 判据改 `Mesh.GetAabb().Size`，门洞 1.0×2.1 不放宽；perf 门禁当轮红属机器漂移 |
| S44 | 47 → 44 | 灯泡发光体 3 处（9 盏）→ `prop_bulb_globe.glb`；亮窗片 `WGlowD` 因 **AUD-412 要求 `Mesh is BoxMesh`** 撤回；`AdoptDormShell` 改递归取件；同机对照 dc 1189 → 1174、帧时在噪声内 |

> S40 的代码工作先于 S39 提交，但 S39 的计数是 72 → 69；因此叙事顺序按 S40 → S39 排，
> 提交顺序以 FINAL §十一 为准。
> S42 的 10 个旧节点名（`GatePillar*`、`GateBeam*`、`GatePlaque`）运行时已不存在；
> `SchoolSign` 保留为 `Visible=false` 的 `Label3D`，只服务 AUD-620d 文本判据。

### 9.3 S42 包与真机复测

- 包从 `67b2dac` 导出，1,082,404,309 B，SHA `993A8BCE...C4FDD`，v2/v3 签名通过；
  22:18:33 安装到 `dc57ebe3`。
- 三机位 `atrace -b 65536`：60.2 / 60.0 / 60.1 fps，`>33 ms` 全 0.0%，DRS 0.90，
  Thermal 1 / 1 / 0；详见 `S42-device-verify.md`。
- 首轮默认 2 MB atrace 缓冲测到 59.5 / 58.6 fps，异常间隔恰为 16.7 ms 整数倍，
  判定为丢事件；这条坑已写入 `FINAL.md` 和本文件。
- 用户存档已恢复：SHA 回到 `7A0A9D2F...40A8`，1,056 B，`CurrentTime=1410`；
  `stay_on_while_plugged_in=0`，应用已停止；测试结束 Thermal 1（电池 35.9 °C），无 SEVERE。

### 9.4 当前提交链（最近 8 条）

```
bac92cf docs(android): 回填 S42 真机复测结果与 atrace 缓冲口径
0a9ef6f docs(android): S42 干净包三机位复测 60.2/60.0/60.1
7aa96e7 docs(asset): 回填 S42 哈希、57 处口径与 S42 包状态
67b2dac feat(spike): S42 删除校门 10 处程序化盒体 fallback
b615509 docs(android): 记录 S41 干净包的构建与校验状态
f10d49c docs(asset): 回填 S41 哈希与 P1-2 67 处口径
d94f199 feat(asset): S41 空调外机收进 ac_unit.glb，修 facade 子节点重挂
d39c79a docs(p3-4): 记录 rebase 结论（线性领先 142，无需重放）
```

---

## 10. 已知死路（别重试，会浪费时间）

- `--p22-perf` / `--p22-crowdperf` 卡在场景构建后：`--p22-perf` 已于 2026-12-03 解除，
  两次复跑 `exit=0`；`--p22-crowdperf` 仍未验，但不要假设它一定卡死。
- `--p1diag-shot`：子树隐藏 + 像素统计不可信。
- `RenderingServer.ForceDraw()`：消不掉黑块。
- Godot headless 不触发取景；截图类任务必须 GUI。
- 临时 `.cs` 放 `reports/`：会被 csproj 通配编译进去。
- `git show | Set-Content`：会把整文件压成一行。
- `adb shell input keyevent` 控制游戏：到不了 Godot；`--fixed-fps` 也证明不了什么。
- `adb exec-out screencap -p > file` 在 PowerShell 下可能写坏 PNG；用 `screencap + pull`，
  或 `cmd /c` 包一层并验 PNG 头。
- `--spill-cards`（贴墙光卡替代 Spill）：更慢、观感更差，已否决。
- 移动端直接关 Spill：破坏美术口径，用户明确拒绝。
- `--only-lakebank` 做像素 A/B：会改取景。
- `monkey --es args` 传参给引擎：到不了 Godot。
- 默认 2 MB atrace 缓冲：会丢事件，把 16.7 ms 整数倍缺口假报成掉帧；必须 `-b 65536`。
- `--p1civic-shot`：会覆盖 S17 五张取证图，先备份再跑。
- 妙手 / catpaw 派工通道：已废弃，别再用。

---

## 11. 代码地图（要改哪里）

| 文件 | 说明 |
|---|---|
| `src/Core/DynamicResolution.cs` | DRS 全部逻辑；常量在类顶部，`_Process` 在 57 行起 |
| `src/Core/GameManager.cs:76` | 移动端挂载 DRS 的两行（`OS.HasFeature("mobile")`） |
| `src/Core/TimeManager.cs:41-53` | 只在 `Playing` 走表，`_realSecondsPerGameMinute = 1f` |
| `src/CampusSpike.cs` | 校园构建；`BuildSchoolGate` 约 4825 起，`BuildFacadeEquipment` 约 5660 起 |
| `src/Audit/SceneWiringAudit.cs` | AUD-282/283/521 等结构判据；资产化前先读 |
| `src/P1aSelfTest.cs` | `TestDorm2FRoom203Bed` / `TestDorm2FWaterRoomWash` / `TestInteriorFloorCoverage` |
| `src/P1SiteShot.cs` | `--p1perf` 性能口径与归因开关；`--gpu-profile` 出 pass 表 |
| `src/Shaders/Sky.gdshader` | 云层 `cloud_amount=0` 时仍算 7 个 fbm，潜在 ALU 开销（未验证） |
| `src/World/PropColliders.cs` | 读 `.colliders.json`，不做 trimesh |
| `tools/atrace_fps.py` | 解析 atrace，数 `QueuePresentKHR` |
| `tools/perf_regression.ps1` | 性能门禁（`-UpdateBaseline` 重取） |
| `art/tools/check_no_code_geom.py` | 代码几何护栏（`--update` 下调基线） |
| `art/tools/set_tex_import.py` | 贴图导入口径（`--apply` 后必须 `--import`） |
| `art/tools/export_kit.py` | GLB 导出（`--tex-max` 控边长，`--no-tex` 不带图） |
| `.trae/skills/p1-2-geom-batch/SKILL.md` | 资产化选件/直接路径/提交纪律；开工前完整读 |

---

## 12. 文档与产物索引

| 路径 | 内容 |
|---|---|
| `reports/archive/blender-migration/FINAL.md` | 口径总账：§三 性能、§四 AUD、§九 风险、§十 命令、§十一 提交表 |
| `reports/archive/blender-migration/NEXT-SESSION-PROMPT.md` | 本文件（新会话入口） |
| `reports/archive/blender-migration/S42-report.md` | 删校门 fallback 的代码/资产/门禁/截图 |
| `reports/archive/blender-migration/S42-device-verify.md` | S42 包三机位真机复测 |
| `reports/archive/blender-migration/S41-report.md` | 空调外机 GLB 与 facade 子节点重挂 |
| `reports/archive/blender-migration/S40-report.md` | 教室南墙内衬合并 |
| `reports/s42-gate-front-0900.png` | S42 校门桌面 G1 实拍 |
| `reports/s42-device-1900-road.png` | S42 19:00 主路真机截图 |
| `reports/s42-device-2100-nightface.png` | S42 21:00 正立面真机截图 |
| `reports/s42-device-2100-lib.png` | S42 21:00 图书馆真机截图 |
| `reports/archive/legacy/s19-p11-shadow-final-acceptance.md` | P1-1 最终验收报告 |
| `reports/s19-p11shadow-final-{1900-road,2100-nightface,2100-lib}.png` | P1-1 三机位实拍 |
| `reports/_dn_save_before_s42.json` | 用户原始存档（1410），测完恢复 |
| `reports/_dn_road_day_1900.json` / `_dn_save_night.json` / `_dn_save_lib_night.json` | 三机位测试 fixture |
| `builds/android/DormitoryNotes-debug.apk` | 当前 S42 debug 包 |
| `tools/perf_baseline.json` | 当前性能基线（30.96 ms / dc 1188 / vram 1726，2026-12-04 重取） |

> `.gitignore` 把 `reports/**/*.png|jpg|log` 全部忽略；收口图/性能日志按仓库既定做法
> 用 `git add -f` 逐条指定入库，不要 `git add -A`。

---

## 13. 提交与交接规范

- 提交消息：`type(scope): 中文摘要`；正文写「改了什么 / 为什么 / 怎么验证 / 没做什么」，带关键数字。
- 必须 `git commit -s`（DCO），身份用 noreply；**只 `git add` 本刀文件**。
- 每次代码或口径改动，同步更新 `FINAL.md` 对应小节与 §十一 提交表。
- 收工前：`git status` 只剩本刀改动；`git diff` 每行能解释；门禁输出贴进提交正文或 `reports/_*.txt`。
- 推送是显式动作：没有用户明确点头，不要 `git push`。
- 真机测完：恢复 `reports/_dn_save_before_s42.json`、停应用、`stay_on_while_plugged_in=0`、
  记录 `Thermal Status` 与屏幕状态。

---

## 14. 新会话开工清单

1. [ ] `Read` 本文件，再读 `README.md` 建模政策、`docs/agent-contract.md`、`FINAL.md` §九/§十一。
2. [ ] `git status --short`：确认 tracked 干净；未跟踪噪声不动。
3. [ ] `git log --oneline -8` 与 `git rev-list --count origin/main..HEAD`：确认 HEAD/领先数。
4. [ ] 设 `DOTNET_ROOT` / `PATH` / `DOTNET_ROLL_FORWARD`；确认 `$godot`、`$blender`、`$adb` 存在。
5. [ ] 跑 §6 六门禁，记下当前基线（build / tests / SPIKE / P1A / audit / codegeom / perf）。
6. [ ] 选任务：
   - 用户点头 push → 按 §7.1；
   - 否则 → 按 §7.2 重取性能基线；
   - P1-2 只有用户明确要求才按 §7.3 做，先改审计再资产化。
7. [ ] 做完：门禁绿 → 真机/取景验证 → 更新 FINAL/报告 → 分刀提交（`-s`）。
8. [ ] 真机测完：恢复存档、停应用、恢复 `stay_on`、记热状态。
9. [ ] 交接：更新本文件 §3/§7/§9 的状态与新的坑。

---

## 15. 一页速查

```
HEAD：以 git log -1 为准；已推送，origin/main == HEAD，ahead 0 / behind 0
门禁：build 0err / tests 605 / SPIKE built=1699 walked=101.3m / P1A 1102 /
      audit 219·na1·0fail·48组 / codegeom 44 / perf 30.96ms·dc1188·vram1726（已重取）
真机：monkey -p com.reserendipity.dormitorynotes -c LAUNCHER 1；标题「继续」(1400,620)
改时间：推 reports\_dn_road_day_1900.json → run-as cp → force-stop → monkey → 继续
量帧：atrace -b 65536 -t 15 gfx + tools\atrace_fps.py；必须带 Thermal Status
截图：screencap -p /sdcard/x.png + pull（exec-out 要 cmd /c 且验 PNG 头）
DRS：0.90↔0.60，GPU 17.5/13.0ms，帧距 20.5/17.2ms，降 0.05/0.35s，升 0.10/4s
夜景：P1-1 三机位 60.3 / 60.0 / 60.2；S42 包 60.2 / 60.0 / 60.1
红线：Blender-only 几何 / codegeom 只降 / AC_* 无损 / 只出 debug 包 / 不 add -A / 提交 -s
下一步：push 与 perf 基线均已结项；P1-2 已做到 44，再降需用户点头
```

---

## 附录 A：剩余 44 处的精确清单（S44 之后）

> 行号会随代码移动，以 `python art\tools\check_no_code_geom.py --list` 为准。
> 这份清单用于判断「哪些能资产化、哪些必须留代码」，不是让你逐行删。

### A.1 `src/CampusSpike.cs`（43 处）

```
621: SouthGate_PostL_Lamp
650: SouthGate_BeamMesh
816: Path_TB2
820: Path_TB3
2472: WGlowD_0      ← AUD-412 要求 BoxMesh，不能资产化
2476: WGlowD_1      ← 同上
2800: Tread_S
2802: Tread_N
2804: Tread_W
2806: Tread_E
2810: Apron_S
2812: Apron_N
2814: Apron_W
2816: Apron_E
2878: Pebble_ + i
2918: SouthEdgeShelf
2920: SouthEdgeBerm
2933: 参数化 name + "_Mesh"
3940: Track_North
3942: Track_South
3944: Track_West
3946: Track_East
3949: Field
4002: TrackArc_ + c + "_" + s
4025: Surface
4930: Vis_GateApronRoad
4938: Vis_GateOuterGround
5225: 参数化 name（Slab）
5232: 参数化 name（Pillar）
5485: WGlowT_ + litSeq   ← AUD-411/412
5535: DuskPane_ + i
5865: Vis_WingGlassPane
5868: Vis_WingGlassPane
5871: Vis_WingSideGlass
5874: Vis_TeachLinkGlass
6060: 参数化 name
6068: 参数化 name + "_RoofTrim"   ← AUD-430
6227: 参数化 name + "_RoofTrim"
6390: 参数化 name（楼板）        ← AUD-282
6431: Step_ + i                 ← AUD-283
6448: StairRampVis
6517: Dorm1F_Floor
6524: Teach1F_Floor
```

> S43 已把原来的 10 段 `Dorm2F_RoomL0_*` / `Dorm2F_Water_*` 墙盒移出本清单，
> 改由 `dorm_room203_shell.glb` / `dorm_water_shell.glb` 承担。

### A.2 `src/PlayerAvatar.cs`（1 处）

```
682: private static MeshInstance3D Box(...) => GeometryKit.Box(name, size, pos, mat);
```

> 这个 `Box()` 被角色鞋、胸、肩、侧片、领、下摆、书包、发片等大量调用；
> 它不是「一个盒子」，不要按 1 个件资产化。真要动，属于主角资产批次，不是 P1-2 收尾。

---

## 附录 B：关键约束的出处

| 约束 | 出处 |
|---|---|
| 视觉几何一律 Blender | `README.md` 建模政策；2026-11-28 用户明确 |
| 代码几何 44 基线 | `art/tools/code_geom_baseline.json`；`check_no_code_geom.py` |
| AC_* 六张无损 | AUD-551；FINAL §九·5 |
| 宿舍 2F 留代码 | AUD-282/283/521；`S22-report.md` §七；`P1aSelfTest` |
| 长椅铁件名 | AUD-716；`S21-report.md` |
| 只出 debug 包 | 用户 2026-12-04 明确；FINAL §八 |
| 真机 atrace `-b 65536` | 2026-12-04 S42 复测实测；FINAL §九·7 |
| 用户存档恢复 | `S42-device-verify.md`；`reports/_dn_save_before_s42.json` |
