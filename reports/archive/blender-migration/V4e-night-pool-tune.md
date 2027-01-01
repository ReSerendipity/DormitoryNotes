# V4e 夜补光再平衡（B 方案：路灯池距离地板 0.22 → 0.30）

> 日期：2026-12-26 ｜ 仓库：C:/Users/<user>/repo/DormitoryNotes ｜ 分支 `main` ｜ HEAD `634a3d8`
> 状态：**DONE（全门禁绿；验收硬指标未达：15 = 41.0%、17 = 44.3%，仍 >40%；按主 Agent 指示保持本改动、不回滚、不反复调）**
> 范围：只改 1 个常量（`LampPoolFloor` 0.22→0.30）+ 新增 AUD-815；未改编译产物参数、节点、资产、材质。
> 本批未 commit / 未 push；工作区 B0–B6、V1–V4d 既有未提交改动全部原样保留。
> 临时工具 `devtools/V4eShot.cs` 已删除（未生成 .uid）；`devtools/DevToolsEntry.cs` 已用改前备份还原，`git diff` = **0 行**；无残留 Godot 进程。

---

## 0. 摘要

- **改动**：`src/World/DayNightLighting.cs` L167 `private const float LampPoolFloor = 0.22f` → **`0.30f`**（唯一产品代码改动，逐行 diff 仅 1 行）。
- **AUD-815**：`devtools/Audit/SceneWiringAudit.cs` 新增 1 条断言，锁定 `LampPoolFloor ∈ [0.28, 0.34]`；`--audit` 实测 **checks=236 na=1 failures=0 groups=48/48 unimplemented=0**（旧 235 + 新增 1），读值走反射读 private const 字面量，稳定可读。
- **门禁**：build **0 错 / 30 警**；xUnit **784 / 784**；gdUnit4Net 热缓存 **4 / 4**；三静态全 **PASS**；spike `SPIKE_BUILT nodes=1818` + `SPIKE_PASS` + `DORM2F_WALK 4/4` + `P1A_PASS checks=1332`。
- **性能 ×3**：frame_ms **23.46 / 23.40 / 25.48（中位 23.46）**；dc **697 / 697 / 696**；prim **898,549 / 898,549 / 897,146**；vram **1758 MB ×3**；四条红线全过。
- **量化（同 V4a/V4c/V4d 口径）**：夜 15 地面 dark<32 **46.5% → 41.0%**、17 **47.1% → 44.3%**（均改善但仍 >40%）；16 **6.5% → 6.4%**；14 天空 dark<32 **0.0% 保持**；06/09 白天 mean 120.6 / 111.3 与 V4d 逐值一致；bright≥200 全程 ≤0.4%，无过曝。
- **判定**：**<40% 未达**（15 差 1.0 pct、17 差 4.3 pct）；方向正确、幅度不足。**按主 Agent 指示接受现状：保持 0.30 不回转、不继续调参。**

---

## 1. 改动清单（文件:行；常量前 → 后）

### 1.1 `src/World/DayNightLighting.cs`

| 位置 | 量 | 前 | 后 |
|---|---|---|---|
| L167 | `LampPoolFloor` | 0.22f | **0.30f** |

- 分层系数仍为 `factor = LampPoolFloor + (1 − LampPoolFloor) × tier`（L802），即远灯地板贡献由 0.22 抬到 0.30；近灯（tier≈1）强度不变。
- 除此之外**未动任何量**：`_nightAmbientColor=(0.26,0.30,0.40)`、`_nightSkyExposure=0.28`、四个夜段曝光关键帧（1.38/1.26/1.32/1.38）、背景能量月光系数 `1+0.30×nightFade`、月光色叠加、`LampPoolBaseStrength=0.45`、Spill 三档、WindowLightRules、V4c 黄昏三峰值（0.45/0.45/0.85）与 `Sky.gdshader` 两处 smoothstep 全部保持。
- `LampPool.gdshader` 一字未改（双环结构、`pool_tint` 不动）。
- `src/CampusSpike.cs` 物理行数 **8786 保持不变**（未触碰）。

### 1.2 `devtools/Audit/SceneWiringAudit.cs`（只增不改）

- L2006–2032 之后新增 **AUD-815**（约 L2034–2054）：`AuditLighting()` 内、AUD-814 之后挂载。
- 另加 1 行 `using System.Reflection;`（仅为该断言服务）。

---

## 2. AUD-815 判据（headless 可判）

- 判据：`LampPoolFloor ∈ [0.28, 0.34]`（读不到常量即报红，不伪造 PASS）。
- 读值方式（与 AUD-813/814 的「读常量/导出、不依赖渲染」同精神）：`LampPoolFloor` 是 `private const`，使用点在编译期内联，既非 `[Export]` 也拿不到实例值，故用反射 `typeof(World.DayNightLighting).GetField("LampPoolFloor", NonPublic|Static)` 读字面量；`FieldInfo`/`GetValue` 包在 try/catch 里，异常时落到 -1 → FAIL。
- 该断言把参数回退到 0.22（或人为抬过 0.34）都会报红；实测输出标签 `LampPoolFloor=0.30`。
- `--audit` 读数：**checks=236 na=1 failures=0 groups=48/48 unimplemented=0**（期望 236 达成，`na=1` 恒为 AUD-582）。

---

## 3. 全门禁读数

> 环境：PowerShell 7，仓库根；dotnet / Godot 前置 `$env:DOTNET_ROOT="$env:USERPROFILE/.dotnet"`；Godot 4.7.2 mono。日志全部在 `reports/archive/blender-migration/v4e/`。

| # | 命令 | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild --nologo` | **0 错 / 30 警**，EXIT=0 | `build.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | **已通过 784 / 总计 784，失败 0**（232 ms） | `xunit.log` |
| 3 | gdUnit4Net 热缓存（`GODOT_BIN` 已注入） | **4 / 4，失败 0**（925 ms） | `gdunit4.log` |
| 4 | `python art/tools/check_no_code_geom.py` | **CHECK_NO_CODE_GEOM_PASS files=1 hits=1 baseline=1** | `check_no_code_geom.log` |
| 5 | `python art/tools/audit_code_geometry.py --check` | **CHECK_CODE_GEOM_V2_PASS content_sites=8 baseline=8**；0 stale / 0 unclassified | `audit_code_geometry.log` |
| 6 | `python tools/check_local_paths.py` | **CHECK_LOCAL_PATHS_PASS files=2665** | `check_local_paths.log` |
| 7 | `godot --headless --path . --quit-after 30000` | **SPIKE_BUILT nodes=1818**；**SPIKE_PASS built=1818 waypoints=5 walked=101.4m time=15.7s on_floor=True**；**DORM2F_WALK waypoints=4/4 fell=False**；**P1A_PASS checks=1332**；EXIT=0 | `spike.log` |
| 8 | `godot --headless --path . -- --audit` | **SCENE_AUDIT_PASS checks=236 na=1 failures=0 groups=48/48 unimplemented=0**；EXIT=0 | `audit.log` |

---

## 4. 性能 ×3（`--p22-perf --quality=Medium`，1564×1021，GUI 前台，每轮前静置 25 s）

| 轮 | frame_ms | dc | prim | vram |
|---|---:|---:|---:|---:|
| 1 | 23.46 | 697 | 898,549 | 1758 |
| 2 | 23.40 | 697 | 898,549 | 1758 |
| 3 | 25.48 | 696 | 897,146 | 1758 |

- 三轮中位 **23.46 ms**；红线 frame ≤27.5 / dc ≤699 / prim ≤1,049,673 / vram ≤1800 **全部通过**。
- 与 V4d 复跑（25.77 / 24.75 / 24.31，中位 24.75；dc 最大 697；prim 最大 898,549；vram 1758）同档或更优；dc 余量仍仅 2 格。
- 日志：`p22-perf-1.log`、`p22-perf-2.log`、`p22-perf-3.log`。

---

## 5. after 实拍与量化

### 5.1 取证口径（同 V4c §8.1 / V4d §4.1）

- 真实 `Main.tscn` + 完整 `MountRuntimeSystems`；`--resolution 1564x1021`；`--quality=Medium`；GUI 前台。
- 开局修正：`game.StartNewGame()` → `MarkHookDone(dlg_prologue)` → 停并释放 `PrologueDirector` → 确认 `ChangeState(Playing)`（否则序章把状态切 Dialogue，EnvironmentManager 早退、对话相机会接管画面）。
- 独立 `Camera3D`，**FOV = 50**；隐藏 PlayerAvatar 与全部 UI CanvasLayer，**保留 PostGradeOverlay**；`BootSplash` 移除。
- **时钟冻结**：`clock.SetProcess(false)` 后手动 `AdvanceMinutes`；单调 09:00 → 18:00 → 21:30，每步静置 1.5 s。
- 玩家 `ProbeTeleport` 到各机位驱动路灯距离分层（物理冻结）；机位逐值用工单给定坐标，箭头端为 look-at 目标点。
- 输出 `v4e/after/*.png`、`shot.log`、`quant-after.txt`（PIL 口径同 V4a/V4c：mean / dark<16 / dark<32 / bright≥200 / sky·ground 分区 / skydark32）。

### 5.2 逐机位读数（本批最终一套）

| 机位 | dc | prim | cover(meteor/storm/cloud) | 全图 mean | 地面 mean | 地面 dark<32 | 天空 dark<32 | bright≥200 |
|---|---:|---:|---|---:|---:|---:|---:|---:|
| 06 09:00 | 596 | 1,047,251 | 0.00/0.00/0.44 | 120.6 | 100.9 | 0.1% | 0.0% | 0.1% |
| 09 09:00 | 673 | 1,230,151 | 0.00/0.00/0.44 | 111.3 | 105.4 | 0.0% | 0.0% | 0.0% |
| 14 18:00 | 828 | 1,021,096 | 0.45/0.45/0.85 | 91.5 | 75.9 | 1.2% | **0.0%** | 0.4% |
| 15 21:30 | 608 | 1,048,148 | 0.00/0.00/0.34 | 37.3 | 40.3 | **41.0%** | 56.9% | 0.2% |
| 16 21:30 | 600 | 1,066,240 | 0.00/0.00/0.34 | 54.6 | 57.8 | **6.4%** | 35.2% | 0.3% |
| 17 21:30 | 898 | 1,015,475 | 0.00/0.00/0.34 | 40.0 | 36.6 | **44.3%** | 29.1% | 0.0% |

（完整列含 dark<16 / stddev / skydark32 见 `quant-after.txt`。）

### 5.3 与 V4c / V4d / before(V4a) 对比（地面 dark<32 / 天空 dark<32）

| 图 | before V4a | V4c after | V4d after（采用版） | **V4e after** | Δ(V4e−V4d) |
|---|---:|---:|---:|---:|---:|
| 15 地面 dark<32 | 64.3% | 38.5% | 46.5% | **41.0%** | **−5.5 pct** |
| 16 地面 dark<32 | 38.7% | 6.5% | 6.5% | **6.4%** | −0.1 pct |
| 17 地面 dark<32 | 75.1% | 54.9% | 47.1% | **44.3%** | **−2.8 pct** |
| 14 天空 dark<32 | 2.8% | 0.0% | 0.0% | **0.0%** | 0.0 |
| 06 全图 mean | 120.4 | 120.7 | 120.6 | **120.6** | 0.0 |
| 09 全图 mean | 111.3 | 111.2 | 111.3 | **111.3** | 0.0 |

- 全图 mean 15/16/17：V4d 37.5 / 54.6 / 39.4 → V4e **37.3 / 54.6 / 40.0**（夜间整体亮度基本持平，地面暗部下降来自灯池地板抬高）。
- bright≥200：06–17 = 0.0–0.4%，与 V4d（0.0–0.4%）同档，**未上升**。
- dc / prim 与 V4d 采用版逐值接近（06 596/1,047,251、09 673/1,230,151、17 898/1,015,475 完全一致；14/15/16 因取证态差异有 ±1–3% 抖动），cover 三值逐机位一致。

### 5.4 验收判定（如实）

| 目标 | 结果 | 判定 |
|---|---|---|
| 夜 15 地面 dark<32 < 40% | **41.0%**（V4d 46.5%，−5.5 pct） | **未达**（贴线偏上 1.0 pct） |
| 夜 17 地面 dark<32 < 40% | **44.3%**（V4d 47.1%，−2.8 pct） | **未达** |
| 夜 16 不明显变差 | 6.5% → **6.4%** | **达**（基本不变） |
| 14 天空 dark<32 仍 ≤1.0% | **0.0%** | **达**（与 V4c/V4d 一致，未变差） |
| 白天 06/09 不偏色 | mean 120.6 / 111.3，与 V4d 逐值一致 | **达** |
| 无过曝（bright≥200 不大幅上升） | 0.0–0.4%，未上升 | **达** |

**结论**：把 `LampPoolFloor` 抬到 0.30 方向正确、读数确实改善（15 −5.5 pct、17 −2.8 pct），但幅度不足以把 15/17 压到 40% 以下。**未达 <40% 目标；按主 Agent 指示接受现状：保持 0.30，不回转、不再调参。**

---

## 6. 取证脚本缺陷与重跑说明（如实记录）

- 首次实拍（日志 `shot-invalid.log`、图 `after-invalid/`）**作废**：脚本最初把 `MarkHookDone` 放在 `StartNewGame()` 之前，被新开局重置，序章随即起播 → 收尾 `state=Dialogue`，对话相机接管画面，21:30 机位呈白昼亮度（16 全图 mean 143.2、17 67.1，明显无效）。
- 修正为 `StartNewGame()` 后再 `MarkHookDone` 并 `QueueFree(PrologueDirector)`，重跑一次得到全部有效数据（`shot.log` / `after/` / `quant-after.txt`，收尾 `state=Playing`）。除此次缺陷修正外**未重拍、未做像素级追平**。
- 两次运行的原始日志与图片均留档（`shot-invalid.log`、`after-invalid/`），以备核查。

---

## 7. 风险与回滚

- **改动性质**：单常量 + 单审计断言，无节点/资产/材质/碰撞变更；`SPIKE_BUILT nodes=1818` 不变。
- **回滚**：`DayNightLighting.cs` L167 回 `0.22f`、删除 AUD-815（含 `using System.Reflection;`）即可，行为回到 V4d 终态。
- **已知取舍**：远灯池基础光斑增强，画面远处路面/地面的基础亮度略升（这是既定 B 方案取舍）；近灯强度与灯头能量不变，无新增过曝。
- **性能**：dc/prim/vram 与 V3/V4b/V4c/V4d 同档，frame 中位优于 V4d；dc 余量仍仅 2 格。
- **AUD-702**：未改任何曝光曲线（本批不触碰 `_gradingExposure` 等）。

---

## 8. 清理确认

- 临时脚本 `devtools/V4eShot.cs` **已删除**；`ls devtools/V4eShot*` 为空（未生成 `.uid`）。
- `devtools/DevToolsEntry.cs` 已用改前备份（`%TEMP%\v4e-backup\DevToolsEntry.cs`）还原，`git diff` = **0 行**，`git status --porcelain` 对该文件无条目。
- 删除后重编译：**0 错 / 30 警**（`build-after-cleanup.log`）。
- 删除后 `--audit` 复跑：**checks=236 na=1 failures=0 groups=48/48 unimplemented=0**（`audit-after-cleanup.log`）。
- **无残留 Godot 进程**（`Get-Process *odot*` 计数 0）。
- `git status --porcelain`：工单开始 **239 行** → 交付 **240 行**（唯一增量是新增未跟踪目录 `reports/archive/blender-migration/v4e/`；png/log 按既有 `.gitignore` 覆盖）。既有 B0–B6 / V1–V4d 改动原样保留，未 reset / checkout / clean / stash，未 commit / 未 push。
- 改动文件与改前备份逐行 diff：`DayNightLighting.cs` 仅 1 行（0.22→0.30）；`SceneWiringAudit.cs` 仅 +23 行（AUD-815 与 using）。
- 备份：`%TEMP%\v4e-backup\`（`DayNightLighting.cs`、`SceneWiringAudit.cs`、`DevToolsEntry.cs`）。

---

## 9. 产物（`reports/archive/blender-migration/v4e/`）

- `after/`：6 张 1564×1021 PNG（06/09/14/15/16/17）。
- `quant-after.txt`：6 机位 PIL 量化。
- `shot.log`：6 机位 dc/prim/cover/err + `V4E_DONE state=Playing minute=1290`。
- `shot-invalid.log` + `after-invalid/`：作废的首轮取证（缺陷记录，见 §6）。
- 日志：`build.log`、`build-v4eshot.log`、`xunit.log`、`gdunit4.log`、`check_no_code_geom.log`、`audit_code_geometry.log`、`check_local_paths.log`、`spike.log`、`audit.log`、`p22-perf-1..3.log`、`build-after-cleanup.log`、`audit-after-cleanup.log`。

---

*V4e 为单常量再平衡批次；15/17 地面暗部有改善但未达 <40%，按主 Agent 指示保持现状、接受未达，未回滚、未反复调参。工作区保持未提交状态。*
