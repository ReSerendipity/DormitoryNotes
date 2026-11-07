# Dormitory Notes · Godot 迁移仓

> 治理规范：[ReSerendipity/.github/governance](https://github.com/ReSerendipity/.github/tree/main/governance)

《住校手记》Godot 引擎迁移线。立项依据与长线计划见 Unity 仓 `docs/GodotMigration-Plan.md`（拍板结果 §8：P0 先行 / 全量后冻结 Unity 线 / 不要求旧档兼容 / 独立仓库）。
- docs 索引：[agent-contract.md](docs/agent-contract.md) · [scene-wiring-audit.md](docs/scene-wiring-audit.md)。

## 当前阶段：P0 spike 收口（P5 视觉批完成，2026-11-07）

**P0 目标**：验证唯一结构性赌注——"校园 100% 程序化构建在 Godot 运行时成立"。验收口径：第一人称能从南门走到宿舍楼走一圈。
当前已收口：迁移系统清单见 [交付前验收报告](reports/acceptance-2026-11-07.md)，四条基线全绿（D16 落地后读数见下）。

**P0 范围（spike 级，非还原级）**：

- `src/GeometryKit.cs` —— Unity 仓同名基元的 Godot 移植（Solid 纯色盒/柱，`GeometryKit.Solid(name,color)` 按名复用语义保留）
- `src/CampusSpike.cs` —— 简化校园布局（南门→主干道→教学楼→宿舍楼），坐标为 spike 自定，**不**对应 Unity 场景真实坐标
- `src/FirstPersonController.cs` —— CharacterBody3D 第一人称（WASD/鼠标/跳跃），手感候选 P1b 正式校准
- headless 自检 —— 程序化建校 + 脚本化走点 + 退出码判定，`godot --headless` 可跑

**依赖（本机 per-user，不入库）**：

- .NET SDK（dotnet-install 脚本装在 `~/.dotnet`）
- Godot .NET 版（mono zip 解压在 `TODO/tools/godot-<版本>/`，版本锁定后回写计划 §3）

**迁移进度（截至 2026-11-08）**：

- 已落地系统：P1a 核心骨架 → P1b 玩家层 → P1c 世界层 → P1d NPC 层 → P1e UI 层 → P1f 呈现/生产摆放
  → P2 内容管线 + 场景接线 → P4 测试移植/阻塞补齐（先于 P3 落地）→ P3 审计链 42/42 组。
- 宿舍 2F 室内五阶段：楼体与通行 → 203 房/床位 → 水房/盥洗台 → 走廊语义区/走廊灯 → AUD-501 文案修正。
- P5 视觉批：雾、主干道路灯 10 盏、其余 11 盏可见件、水面、建筑内部置景、南端边界收边（六项均已单条提交并推送）。
- P5 坏灯态（2026-11-08）：源仓 21 盏中 2 盏坏灯（`Lamp_06`/`Lamp_17`）只挂 `LightOff`、灯头无自发光，
  亮/坏态由 AUD-616 精确到盏（见验收报告 §十七）。
- 当前读数（P5 坏灯补齐后）：Rebuild 0 警 0 错、`dotnet test` 529/529、headless
  `SPIKE_PASS built=933 waypoints=5/5 walked=101.4m on_floor=True` + `DORM2F_WALK 4/4` + `P1A_PASS checks=983`、
  `--audit checks=157 na=2 failures=0 groups=43/43`。
- AUD-402（D16）与 AUD-551（本轮）均已转真：前者判磁盘哈希/尺寸/材质指向/实际使用，
  后者判 6 张 `.import` 规格账 + 导入材质账（AUD-552），判据均做过注入负向验证；
  D17/D18 已决定不做并归档，NA 仅剩 AUD-501/582 两条。
- 逐项收口读数与剩余 2 条 NA（已定案不做）见 [交付前验收报告](reports/acceptance-2026-11-07.md)。

## 运行

### 构建口径（D11，2026-11-05 实测钉死）

本机环境事实：

- 系统级 `C:\Program Files\dotnet` 只有 8.0.28 运行时、**没有 SDK**；裸跑 `dotnet` 报
  `No .NET SDKs were found`。
- per-user SDK **10.0.403** 在 `%USERPROFILE%\.dotnet`（dotnet-install 脚本安装），必须设
  `DOTNET_ROOT` 才会被 MSBuild 与 GodotTools 发现。
- **SDK 8 未安装且按用户决定不下载**；本仓不宣称「已支持 SDK 8」。

正式构建路径（唯一验证口径，实测 0 警告 0 错误）：

```powershell
$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
dotnet build DormitoryNotesGodot.csproj -t:Rebuild
```

为什么用 csproj 而不是 slnx：`DormitoryNotesGodot.slnx` 当前是空 `<Solution>`（未登记任何项目），
`dotnet build DormitoryNotesGodot.slnx` 会报 warning `找不到可还原的项目!` 并只做空构建；
项目真源是 `DormitoryNotesGodot.csproj`。

单元测试必须显式指定 tests 项目（同一原因：裸跑 `dotnet test` 会走空 slnx，只打印
`找不到可还原的项目!` 后以退出码 0 结束，0 个测试也会「看起来通过」）：

```powershell
dotnet test tests/DormitoryNotesGodot.Tests.csproj
```

备选路径（原 Godot 驱动构建，保留为「需 SDK 8 环境」的兼容备选，不作为本机验证口径）：

```powershell
godot --headless --path . --import
godot --headless --path . --build-solutions
```

本机未设 `DOTNET_ROOT` 时跑 `--build-solutions` 会先报
`ERROR: .NET Sdk not found. The required version is '8.0.28'.`，随后报
`ERROR: System.IO.FileNotFoundException: Could not load file or assembly 'Microsoft.Build, Version=15.1.0.0'`
（实测退出码 1；系统只有 8.0.28 运行时、没有 SDK）。
设好 `DOTNET_ROOT` 后可执行，但 headless 编辑器会驻留，需追加 `--quit` 才退出。

### 自检与运行

```
# headless 自检（判定口径：必须看到 SPIKE_PASS 且 waypoints=5/5 才算通过；
# 退出码 0 不足以判定——配额被引擎掐断时退出码同样是 0）
# P1a 起自检还含 P1A_PASS（Core 纯逻辑断言：EventBus/TimeRules），同样必须出现
godot --headless --path . --quit-after 30000
# 配额依据：自检 DeadlineSec=45s，实测 headless 物理 ~235fps，30000 帧 ≈ 128s ≈ 2.8×deadline；
# 配额必须大于 deadline 对应帧数，保证退出由自检自决（PASS=0 / FAIL=1）而非引擎掐断
#
# P1a 等待上限（SpikeSelfTest.P1aWaitLimitSec=120s）：实测 SPIKE_PASS → P1A_PASS 约 31.9s
# （2026-11-07，checks=906；轮询 stdout 打时间戳测得，见 reports/_p1a_timing.log），取 3.76 倍
# 留整 120s。旧值 30s 曾截断链尾（实测 50.67s > 18.76s+30s）。它是夹具保险，不是判据阈值：
# 通过/失败仍由 SPIKE_PASS、P1A_PASS 与 checks 决定；超时只会缺 P1A_PASS 由验证链判失败，
# 不会把失败变成通过。

# Play（GUI）
godot --path .
```

### 导出 Windows 可执行版本（D19，2026-11-07）

前置：安装与编辑器**同版本同渠道**的导出模板 `4.7.2.stable.mono`。模板到手前，导出会报：
`Cannot export project ... export_templates/4.7.2.stable.mono/windows_release_x86_64.exe`（本机当前即是此状态）。

安装方式（二选一）：

- 编辑器菜单 `Editor → Manage Export Templates → Download and Install`（推荐，自动落到 `%APPDATA%\Godot\export_templates\4.7.2.stable.mono\`）。
- 手动安装：把 `Godot_v4.7.2-stable_mono_export_templates.tpz` 解压出的 `templates/` 内文件放进
  `%APPDATA%\Godot\export_templates\4.7.2.stable.mono\`（须含 `windows_debug_x86_64.exe`、`windows_release_x86_64.exe`）。

模板就位后，一条命令导出（预设已入库：`export_presets.cfg`，Windows Desktop / x86_64 / .NET）：

```powershell
$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
godot --headless --path . --import
godot --headless --path . --export-release "Windows Desktop" "builds/windows/DormitoryNotes.exe"
```

产物位置 `builds/windows/`（`.gitignore` 已忽略，不入库）：

- `DormitoryNotes.exe`（启用 `binary_format/embed_pck=true`，主包内嵌，单文件可双击）；
- `data_DormitoryNotes_windows_x86_64/`（.NET 程序集与依赖，必须与 exe 同目录存放）。

验收口径：双击 exe 应起窗口并进主菜单；新开局后至少能移动一步。若 exe 缺失 data 目录会启动失败，属正常 .NET 导出结构。

### 轻量分发：PCK + 本机编辑器（D20，2026-11-08，无需导出模板）

`--export-pack` 不需要平台导出模板，只产出资源包；再用本机已有的 Godot 4.7.2 .NET 编辑器以
`--main-pack` 加载即可运行。适合「本机已有编辑器、只想双击开玩」的场景。

```powershell
$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
godot --headless --path . --export-pack "Windows Desktop" "builds/windows/DormitoryNotes.pck"
```

.NET 项目单独 pck 会因找不到程序集而启动失败；实测需把本机编译产物按下列结构放在 pck 旁（`builds/` 已被忽略）：

```text
builds/windows/
  DormitoryNotes.pck                 # 33,854,876 字节 ≈ 32.3MB
  .godot/mono/temp/bin/Debug/        # 复制自仓库同名目录，8,134,792 字节 ≈ 7.8MB
    DormitoryNotesGodot.dll
    DormitoryNotesGodot.deps.json
    DormitoryNotesGodot.runtimeconfig.json
    GodotSharp.dll
    GodotSharpEditor.dll
    DormitoryNotesGodot.pdb
  启动游戏.bat                        # 双击入口，约 1KB
```

`启动游戏.bat` 以相对路径找本机编辑器，缺省回落到本机安装路径；可用 `GODOT_EXE` 覆盖。产物合计约 40MB，
相比 1.12GB 的导出模板包小得多。已实测：主菜单（新开局/继续/读档/设置/退出）→ 新开局 → 按 W 走动，
时间由 05:33 推进到 06:25。

局限：**目标机器必须已装同版本 Godot 4.7.2 .NET 编辑器**（当前窗口标题带 `(DEBUG)`，不是独立发行版）；
要真正做到「换机器双击即玩」，仍需安装与编辑器同版本的导出模板后走上一节的 `--export-release`。



### 交付前验收（2026-11-07）

- 试玩：`C:\Users\user\TODO\reports\playtest-2026-11-07\report.md`（首轮）与
  `report-retest.md`（复测），截图目录 `shots/`、`shots-retest/`（本机产物不入库）。
- 基线（P5 坏灯补齐后）：Rebuild 0 警 0 错；`dotnet test` 529/529；headless
  `SPIKE_PASS built=933 waypoints=5/5 walked=101.4m on_floor=True` + `DORM2F_WALK 4/4` + `P1A_PASS checks=983`；
  `--audit checks=157 na=2 failures=0 groups=43/43`。
- P5 视觉批已落地：雾（`b6f11a2`）、主干道路灯 10 盏（`ae18760`）、其余 11 盏可见件（`33fdce9`）、
  水面 UV 漂移 + tint（`fa69898`）、水房晾衣绳/门牌（`b6dc54b`）、南端中性土坎收边（`6f17101`）。
- 缺陷：首轮 8 条 + 复测 6 条已按严重度处理；7（贴墙纯色）复核为源仓语义一致、不修；
  旧档槽 3 偶发极远坐标登记 D15 待观察。决策记录见 [D12/D13](reports/open-decisions-2026-11-04.md)。
- 明细与未验证项：[acceptance-2026-11-07.md](reports/acceptance-2026-11-07.md)。
- D16：源仓 6 张 CC0 贴图只复制落地（[docs/cc0-surfaces.md](docs/cc0-surfaces.md)），AUD-402 转真；
  D17/D18 已决定不做并归档（[open-decisions-2026-11-04.md](reports/open-decisions-2026-11-04.md)）。
- 下一步：D11（SDK 8 网络受阻）、D15 旧档观察、AUD-501/582 已定案不做；AUD-551 已于本轮转真（判据见验收报告 §十六），
  P5 坏灯态已补齐（判据见验收报告 §十七）。

## 纪律

- 只搬语义不改设计（计划 §2 非目标 3）；命名/注释沿用 Unity 仓 `docs/Conventions.md`
- 每收口 = headless 自检绿 + 用户 Play 对照；不做静默取舍，改动回写 Unity 仓计划 §10
