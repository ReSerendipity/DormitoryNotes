# V4b 夜晚光照实施（夜景死黑补光 + 窗光 Spill 分级 + 窗光分波次亮灭 + 路灯光斑层次）

> 日期：2026-12-25 ｜ 仓库：C:/Users/<user>/repo/DormitoryNotes ｜ 分支 `main` ｜ HEAD `634a3d8`
> 状态：**DONE（门禁全绿；验收硬指标部分未达：15/17 机位「地面 dark<32」未落到 <40%，如实记录，未擅自升档）**
> 范围：B1a + B1c + B3a + B3b + B4；未做 B2（备选）、B5（禁止）、V4c 黄昏、High 档对照。
> 本批未 commit / 未 push；工作区 B0–B6、V1、V2、V3a–V3c、V3 收口、V4a 既有未提交改动全部原样保留。
> 临时工具 `devtools/V4bShot.cs` 已删除；`devtools/DevToolsEntry.cs` `git diff` = **0 行**；无残留 Godot 进程。

---

## 0. 口径与取证方法

- 运行栈：真实 `Main.tscn`（CampusSpike）+ 完整 `MountRuntimeSystems`；默认 **Medium**；`--resolution 1564x1021`；GUI 前台。
- 自由机位：临时脚本新建独立 `Camera3D`（FOV/近远裁剪取玩家相机同值），隐藏 PlayerAvatar 与全部 UI CanvasLayer（**保留 PostGradeOverlay**），并把玩家传送到机位以驱动路灯距离分层。
- 开局修正：`MarkHookDone(dlg_prologue)` + 停 `PrologueDirector` + `ChangeState(Playing)`（否则序章把状态切成 Dialogue，EnvironmentManager 早退，雾/环境光不生效）。
- 时钟单调推进 09:00 → 18:00 → 21:30；每次推到位静置 1.5 s（EnvironmentManager 按 `delta*2` 平滑收敛）。
- 机位与 V4a 逐值一致：06 `(-14,2.3,-34)` yaw0 pitch0.12 @09:00；09 `(28,2.0,-63.5)`→`(16,2.2,-71)` @09:00；14 `(-2,1.7,9)`→`(-14,5.5,-54)` @18:00；15 `(-8,2.2,-25)`→`(-14,7,-54)` @21:30；16 `(17,2,-68)`→`(17,6.4,-79)` @21:30；17 `(0,1.65,13)` yaw0 pitch0.03 @21:30。
- 量化口径与 V4a `quant.txt` 同：PIL 转灰度，`dark<16`/`dark<32` 为像素占比，ground=下 1/3、sky=上 1/3；用 V4a before 复算可逐值对上（±0.1 舍入）。

---

## 1. 改动清单（文件:行；常量前 → 后）

### B1a 夜环境补光（`src/World/DayNightLighting.cs`）

| 位置 | 量 | 前 | 后 |
|---|---|---|---|
| L81 | `_nightAmbientColor` | (0.17, 0.20, 0.27) | **(0.26, 0.30, 0.40)** |
| L91 | `_nightSkyExposure` | 0.15 | **0.28** |
| L108 | `_gradingExposure[0]`（0:00） | 1.32 | 1.38 |
| L108 | `_gradingExposure[1]`（05:00） | 1.20 | 1.26 |
| L108 | `_gradingExposure[7]`（21:00） | 1.25 | 1.32 |
| L108 | `_gradingExposure[8]`（24:00） | 1.32 | 1.38 |

- 只取「温和档」一档；未叠加 EnvironmentManager 的 ambient ×1.2–1.4（B1b 不做）。
- 曝光关键帧全部留在 AUD-702 的 `(0.5, 2.0)` 内；24:00 与 0:00 连续（同为 1.38），21:30 实际曝光 ≈ **1.33**（原 1.2617）。

### B1c 夜空月光感（同文件，`ApplySkybox`）

| 位置 | 量 | 说明 |
|---|---|---|
| L599 | `BackgroundEnergyMultiplier *= 1 + 0.30 × nightFade` | 夜段天球背景能量 ×1.30（满夜 0.28→**0.364**） |
| L648–653 | 月光色按 `nightFade×0.60` 叠进 zenith/horizon/horizonAway | 天顶 (0.045,0.070,0.150)、地平线 (0.110,0.140,0.240)、背光 (0.070,0.095,0.170) |

- 满夜（21:30）实际：zenith ≈ (0.033,0.054,0.126)、horizon ≈ (0.086,0.116,0.208)；星点仍走 `night_factor`，未被洗掉。
- 不新增 DirectionalLight（AUD-491/492/493 不动）；AUD-701/703 需要的 `sun_dir`/`zenith_color`/`sun_energy` 仍逐帧写回。

### B3a 窗光 Spill 三档分级（`src/CampusSpike.cs`）

| 位置 | 改动 |
|---|---|
| L6437–6462 | `AttachWindowSpill(pane)` 去掉固定 0.55，改按档赋值 |
| L6465–6475 | 新增 `SpillTierFor(pane)`：按节点名尾部序号确定性取模（与 `DayNightLighting.WindowPieceIndex` 同口径，两翼 `W{n}`→14+n） |

| 档位 | energy | OmniRange | LightColor | 分布（25 片） |
|---|---|---|---|---|
| 0 | 0.35 | 1.8 | (1.00,0.70,0.42) 暖 | 9 |
| 1 | 0.55 | 2.4 | (1.00,0.78,0.52) 中性 | 8 |
| 2 | 0.80 | 3.0 | (1.00,0.88,0.68) 偏冷 | 8 |

- **不改**材质身份（AUD-412）、WGlow 片数（AUD-411）、节点结构、灯总数（AUD-531 仅要求 ≥6）；`OmniAttenuation` 1.4、`ShadowEnabled=false`、`LightSpecular=0` 全部不变。

### B3b 窗光分波次亮灭（`src/Core/WindowLightRules.cs` + `DayNightLighting` 接线）

| 位置 | 改动 |
|---|---|
| WindowLightRules L90–107 | 新增 `OffMinuteForPiece(group, pieceIndex)` |
| WindowLightRules L115–122 | 新增 `IsPieceLit(group, pieceIndex, minute, staggerMinutes)` |
| DayNightLighting L851 | `SetWindowGlow` 逐格改用 `IsPieceLit` |

- 起亮沿用既有 `OnMinuteForPiece`（错峰窗口语义不变）；熄灭改分波：
  - 教学楼三波：**22:00 / 22:15 / 22:30**（序号 %3；最后一波＝组灭点，22:30 晚自习结束信号保留）。
  - 宿舍两片：**23:25 / 23:30**（第二片随整栋熄灯同刻，23:30 整栋黑信号保留）。
  - 门房单格：仍随组灭点 22:00。
- 纯确定性（取模，不用 Random）；既有 `IsGroupLit`/`OffMinuteFor` 语义与期望值一字未改。

### B4 路灯光斑层次（`src/Shaders/LampPool.gdshader` + `DayNightLighting`）

| 位置 | 改动 |
|---|---|
| LampPool L6 | 新增 `instance uniform vec3 pool_tint`（per-lamp 色温，默认不偏色） |
| LampPool L26–31 | 单层径向渐隐 → **同心双环**：窄亮核 `smoothstep(0.42,0,d)²×0.66` + 宽晕 `smoothstep(1.0,0.28,d)²×0.34`，权重和 =1.0（中心峰值不超过原口径，防加色叠加过曝） |
| DNL L159 | 新增常数地板 `LampPoolFloor = 0.22` |
| DNL L249–251 | 收集时按灯序号写 `pool_strength` 抖动与 `pool_tint` |
| DNL L257–262 | `LampPoolJitter(index)` = 0.85 + 0.075×((index×7)%5) → 0.85/0.925/1.00/1.075/1.15 |
| DNL L264–272 | `LampPoolTintFor(index)` 四档色温（暖→冷，±6% 以内） |
| DNL L788 | 分层系数 `factor = 0.22 + 0.78×tier`（远灯不再归零；近灯强度不变） |

- 灯头能量仍 `1.6×tier`（灯头自发光材质由昼夜开关统一控制，远灯不会出现「有光斑无灯源」）。
- 坏灯/灯数/名/材质均不动（AUD-432/615/616 不触发）。

---

## 2. AUD-813（新增 1 条，headless 可判）

- 位置：`devtools/Audit/SceneWiringAudit.cs` L1972–2004（`AuditLighting()` 内，AUD-495 之后）。
- 判据（三者同时成立）：
  1. `DayNightLighting._nightAmbientColor` 三分量 ≥ 0.26 / 0.30 / 0.40；
  2. `_nightSkyExposure == 0.28`（±0.001）；
  3. 分波熄灯锚点：Teaching 序号 0/1/2 = 1320/1335/1350，Dormitory 序号 0/1 = 1405/1410。
- 读值走 `Node.Get(...)` 导出属性 + `WindowLightRules` 纯逻辑，不依赖渲染结果；B1a/B3b 被误改回旧档即报红。
- `--audit` 实测：**checks=234 na=1 failures=0 groups=48/48 unimplemented=0**（旧 233 + 新增 1）。

---

## 3. 既有断言/单测变更（逐条说明）

### 3.1 `devtools/P1aSelfTest.cs`（3 条旧期望随本批新基线重钉，非放宽）

| 行 | 原期望 | 现期望 | 原因 |
|---|---|---|---|
| L2578–2581 | 22:01 两组窗都亮（`teachWindow.Visible && dormWindow.Visible`） | 22:01 首波（序号0）已灭、次波（序号1）仍亮、宿舍仍亮；追加 `WGlowT_01` 夹具（L2541–2543） | B3b 三波熄灯后 22:00 起序号 0 已灭，属**预期行为变化** |
| L4244–4255 | 深夜背景能量 `< 0.3`（标签 0.18） | 深夜背景能量 `∈(0.25, 0.5)`，标签 ≈0.36 | B1a/B1c：0.15→0.28 再 ×1.30 |
| L4256–4258 | 深夜环境光 R≈0.17（伸手不见五指） | 深夜环境光 R/G/B > 0.24/0.28/0.38 | B1a 温和档 (0.26,0.30,0.40) |

- P1A 复跑：**checks=1332 failures=0（P1A_PASS）**，检查总数不变（改的是判据值，不是条数）。
- 无任何 AUD 旧断言被修改；唯一新增是 AUD-813。

### 3.2 新增 xUnit 用例（`tests/WindowLightRulesTests.cs` L80–160）

- `TeachingGoesDarkInThreeWaves`（Theory 6 例）、`TeachingLastWaveEndsAtGroupOffMinute`、`DormitoryWholeBuildingDarkAtLightsOut`、`PieceLitFollowsStaggeredOnAndWaveOff`、`EveryPieceDarkByGroupOffMinute`、`NoneGroupPieceNeverLit`、`OffWavesAreDeterministic`，共 **12 个用例**。
- 既有 WindowLightRules 用例（含 PhoneRulesTests 内同名类）全部保持原期望，未改一条。

---

## 4. 全门禁读数

| # | 命令 | 实测 |
|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` | **0 错 / 30 警** |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | **784 / 784，失败 0**（原 772 + 新增 12） |
| 3 | gdUnit4Net 热缓存 `dotnet test tests/Integration/... --nologo` | **4 / 4，失败 0**（911 ms） |
| 4 | `python art/tools/check_no_code_geom.py` | **CHECK_NO_CODE_GEOM_PASS files=1 hits=1 baseline=1** |
| 5 | `python art/tools/audit_code_geometry.py --check` | **CHECK_CODE_GEOM_V2_PASS content_sites=8 baseline=8**；0 stale / 0 unclassified（注：本批在 CampusSpike 插入 +24 行，按其自身先例对 3 条行号锚点重锚，分类/语义不变，见 §7） |
| 6 | `python tools/check_local_paths.py` | **CHECK_LOCAL_PATHS_PASS files=2665** |
| 7 | `godot --headless --path . --quit-after 30000` | **SPIKE_BUILT nodes=1818**；**SPIKE_PASS built=1818 waypoints=5 walked=101.4m time=15.7s on_floor=True**；**DORM2F_WALK waypoints=4/4 fell=False**；**P1A_PASS checks=1332**；EXIT=0 |
| 8 | `godot --headless --path . -- --audit` | **SCENE_AUDIT_PASS checks=234 na=1 failures=0 groups=48/48 unimplemented=0**；EXIT=0 |

> 环境注记：Godot 侧必须注入 `DOTNET_ROOT=$env:USERPROFILE\.dotnet`（仅 PATH 不够，否则 `System.Runtime, Version=9.0.0.0` 缺失，与代码无关，见 V2 收口同因）。

---

## 5. perf ×3（`--p22-perf --quality=Medium`，1564×1021，每轮前静置 25 s）

| 轮 | frame_ms（avg/中位口径） | p1 / worst | dc | prim | vram |
|---|---:|---:|---:|---:|---:|
| 1 | 25.10 | 29.00 / 29.00 | 696 | 897,146 | 1758 |
| 2 | 26.39 | 29.63 / 29.63 | 696 | 897,146 | 1758 |
| 3 | 22.53 | 29.80 / 29.80 | 697 | 898,549 | 1758 |

- 三轮中位 **25.10 ms**；红线 frame ≤27.5 / dc ≤699 / prim ≤1,049,673 / vram ≤1800 **全部通过**。
- 与 V3 终态（frame 中位 25.78、dc 697、prim 最大 898,549、vram 1758）相比无回归；dc 最大 697 贴线余量 2 格（与 V3 同）。
- 日志：`reports/archive/blender-migration/v4b/p22-perf-1..3.log`。

---

## 6. before → after 量化对比（PIL，与 V4a 同口径）

| 图 | 全图均值 前→后 | 地面均值 前→后 | **地面 dark<32 前→后** | 天空 dark<16 前→后 | bright≥200 前→后 |
|---|---:|---:|---:|---:|---:|
| 06 白天 09:00 | 120.4 → 120.6 | 100.8 → 100.9 | 0.2% → 0.1% | 0.0% → 0.0% | 0.1% → 0.1% |
| 09 白天 09:00 | 111.3 → 111.9 | 105.5 → 107.3 | 0.0% → 0.0% | 0.0% → 0.0% | 0.0% → 0.0% |
| 14 黄昏 18:00 | 86.8 → 86.7 | 74.6 → 74.4 | 1.3% → 1.3% | 0.0% → 0.0% | 0.5% → 0.5% |
| **15 夜 21:30** | 24.7 → **38.0** | 31.8 → **41.6** | **64.3% → 44.6%** | 78.0% → 26.1% | 0.1% → 0.2% |
| **16 夜 21:30** | 37.4 → **54.2** | 42.0 → **58.0** | **38.7% → 6.4%** | 49.5% → 2.9% | 0.3% → 0.3% |
| **17 夜 21:30** | 24.9 → **37.2** | 24.6 → **29.3** | **75.1% → 57.7%** | 61.0% → 5.9% | 0.0% → 0.0% |

- 白天 06/09 全图均值变化 +0.2% / +0.5%（≤±8%），视觉不泛灰；黄昏 14 基本不动（本批没碰 meteor/storm/cloud）。
- 无过曝：`bright>=200` 三轮夜间 0.0–0.3%，未上升。
- 直观：15/16/17 暗部明显抬头；15 可见窗光斑明暗/冷暖差异；17 天空与地面可读性大幅提升（但仍未达 <40%）。

---

## 7. 验收目标对照（V4b）

| 目标 | 结果 | 判定 |
|---|---|---|
| 15/17 地面 dark<32 < 40% | 15 = **44.6%**、17 = **57.7%** | **未达**（较 before 64.3%/75.1% 大幅改善，但未过线） |
| 16 不退化 | 38.7% → 6.4%（改善） | 达 |
| 白天 06/09 不偏色（mean ≤±8%，不泛灰） | +0.2% / +0.5%，目视正常 | 达 |
| 窗光可见明暗/冷暖分级 | 15/16 after 可见不同亮度/色温的窗周光晕（Spill 三档） | 达（目视 + 参数可查） |
| 路灯池有核+晕层次、远机位保留基础光斑 | shader 双环 + 距离系数地板 0.22；17 after 远处路面可见基础光斑 | 达（目视） |
| 无过曝（bright≥200 不大幅上升） | 0.0–0.3%，无上升 | 达 |

**未达项处置（按要求不擅自升档）**：温和档已把 15/17 地面 dark<32 从 64.3%/75.1% 压到 44.6%/57.7%，方向正确但幅度不足。17 剩余暗部主要来自前景大片树冠/遮挡投影与远离灯源的路面，单靠环境光抬升边际递减。建议（供决策，不在本批执行）：
- 方案 A：`_nightAmbientColor` 再抬一档到约 (0.32,0.36,0.47)，并同步 AUD-813 下限；
- 方案 B：保持环境光，把 `LampPoolFloor` 0.22→0.30、`LampPoolBaseStrength` 0.45→0.50，让远灯池贡献更多地面光；
- 方案 C：把 B1c 的背景能量月光系数 1.30 微降（当前 17 天空 dark<16 已从 61% 降到 5.9%，天空提亮有余量，可把一部分「天空增量」换成「地面/灯池增量」）。

---

## 8. 风险与回滚

1. **氛围基调**：夜色从「死黑压抑」转为「可读暗蓝」，恐怖/压抑表达有所减弱；`GetDarknessFactor` 按时间判定，玩法不受影响。若需保留压抑感，优先采用 §7 方案 C（天空增量和地面增量再平衡）。
2. **AUD-702**：所有曝光关键帧仍在 (0.5,2.0)，对比 >1.0、饱和 >1.15 未动。
3. **AUD-412 未破**：窗芯共享材质身份未动，仅改 Spill 运行期参数；AUD-411 片数 25 不变。
4. **性能**：dc/prim 与 V3 终态持平（最大 dc 697、prim 898,549），frame 中位 25.10 ms 优于 V3 的 25.78；光斑双环为 fill 级，未见回归。
5. **回滚**：全部为参数/曲线/纯逻辑/着色器分支级，无资产与节点结构变更。逐项还原常量或恢复 shader 旧分支即可；`git diff` 仅涉及本报告 §1 列出的 8 个文件（含 1 个未跟踪静态脚本的行号重锚）。

---

## 9. 未做项（如实）

- **B2 地面湿反射**：本批备选，未做。
- **B5 新增 DirectionalLight 月光**：明令禁止，未做（AUD-492 保持 DirectionalLight3D==1）。
- **V4c 黄昏流星烟带（C1）**：未做，未动 meteor/storm/cloud 参数（14 机位读数与 before 基本一致，佐证未触碰）。
- **High 档对照**：未做（沿用工单口径，仅在 Medium 验收）。
- **B1b**：按决策不与 B1a 叠加，未做。

---

## 10. 产物与清理确认

- `reports/archive/blender-migration/v4b/after/`：06/09/14/15/16/17 共 6 张 after（1564×1021）。
- `reports/archive/blender-migration/v4b/shot.log`：每张机位/时刻/dc/prim/err + `V4B_DONE state=Playing`。
- `reports/archive/blender-migration/v4b/quant-after.txt`：与 V4a 同口径量化。
- `reports/archive/blender-migration/v4b/p22-perf-1..3.log`：perf 三轮原始日志。
- 临时工具 `devtools/V4bShot.cs`（未生成 .uid）已删除；`devtools/DevToolsEntry.cs` `git diff` = **0 行**。
- 删除后重编译：**0 错 / 30 警**；`--audit` 复跑 = **checks=234 na=1 failures=0 groups=48/48 unimplemented=0**。
- Godot 进程计数 **0**。
- `git status --porcelain`：**233 行**（工单开始时 228 行；增量来自本批新改文件与新增 `reports/archive/blender-migration/v4b/` 未跟踪目录，既有 B0–B6/V1–V4a 改动原样保留）。未 commit / 未 push。
- 备份：改动前 7 个待改文件已复制到 `%TEMP%\v4b-backup\`（保留备查）。
