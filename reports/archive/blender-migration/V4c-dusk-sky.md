# V4c 黄昏天空暗斑修复（C1）

> 日期：2026-12-25 ｜ 仓库：C:/Users/<user>/repo/DormitoryNotes ｜ 分支 `main` ｜ HEAD `634a3d8`
> 状态：**DONE（门禁全绿；验收硬指标达标：14 机位 18:00 天空 dark<32 = 0.0%、全图 dark<32 1.9%→0.9%）**
> 范围：仅 C1（meteor/storm/cloud 峰值 + 云洞边界柔化）+ AUD-814 + 取证。未做 V4d 收口复核、未做 High 档对照。
> 本批未 commit / 未 push；工作区 B0–B6、V1、V2、V3、V4a、V4b 既有未提交改动全部原样保留。
> 临时工具 `devtools/V4cShot.cs` 已删除；`devtools/DevToolsEntry.cs` `git diff` = **0 行**；无残留 Godot 进程。

---

## 0. 口径与取证方法

- 运行栈：真实 `Main.tscn`（CampusSpike）+ 完整 `MountRuntimeSystems`；默认 **Medium**；`--resolution 1564x1021`；GUI 前台。
- 开局修正：`MarkHookDone(dlg_prologue)` + 停 `PrologueDirector` + `ChangeState(Playing)`（否则雾/环境光不生效）。
- 自由机位：临时脚本新建独立 `Camera3D`，**FOV = 50**（= 运行时玩家相机 FOV；PC 默认越肩第三人称会把玩家相机设为 `PlayerAvatar.CamFov = 50`，V4a/V4b 取证同口径，见 §8.1）；隐藏 PlayerAvatar 与全部 UI CanvasLayer，**保留 PostGradeOverlay**。
- **时钟冻结**：`TimeManager.SetProcess(false)` 后手动 `AdvanceMinutes`，使截图落在标称整点（18:00/21:30），避免静置期间时钟走动导致太阳仰角漂移。
- 机位与 V4a/V4b 逐值一致：06 `(-14,2.3,-34)` yaw0 pitch0.12 @09:00；09 `(28,2.0,-63.5)`→`(16,2.2,-71)` @09:00；14 `(-2,1.7,9)`→`(-14,5.5,-54)` @18:00；15 `(-8,2.2,-25)`→`(-14,7,-54)` @21:30；16 `(17,2,-68)`→`(17,6.4,-79)` @21:30；17 `(0,1.65,13)` yaw0 pitch0.03 @21:30。
- 量化口径与 V4a `quant.txt` / V4b `quant-after.txt` 相同（PIL 转灰度；`dark<16`/`dark<32` 像素占比；ground = 下 1/3、sky = 上 1/3），另补记 `skydark32`（V4a 原始表无此列）。

---

## 1. 改动清单（文件:行；常量前 → 后）

### 1.1 `src/World/DayNightLighting.cs`

| 位置 | 量 | 前 | 后 |
|---|---|---|---|
| L101–104（新增导出组「V4c 黄昏暗斑（C1）」） | `_v4cDuskMeteorPeak` | 无（内联 1.0） | **0.45** |
| 同上 | `_v4cDuskStormPeak` | 无（内联 0.72） | **0.45** |
| 同上 | `_v4cCloudCoverMax` | 无（内联上限 0.97） | **0.85** |
| L682–683 | `cloud_cover` 钳制上限 | `0.97` | `_v4cCloudCoverMax`（0.85） |
| L685–686 | `storm_mix` | `Clamp(warm*0.72, 0, 0.72)` | `Clamp(warm*_v4cDuskStormPeak, 0, _v4cDuskStormPeak)` |
| L690–691 | `meteor_strength` | `Clamp(duskWarm, 0, 1)` | `Clamp(duskWarm*_v4cDuskMeteorPeak, 0, _v4cDuskMeteorPeak)` |

- 三个上限均按「峰值」收口；白昼/夜里 `warm = 0`，三项都不生效，故昼夜链路不动。
- 未触碰 V4b 夜参数（`_nightAmbientColor` / `_nightSkyExposure` / 夜段曝光关键帧 / 月光系数 / 窗光波次全部保持）。

### 1.2 `src/Shaders/Sky.gdshader`（云洞/破口边界柔化，均为 `warm` 门控）

| 位置 | 量 | 前 | 后 |
|---|---|---|---|
| L211–213 | `glow_hole` | `smoothstep(0.935, 0.982, mu_glow)` | **`smoothstep(0.900, 0.995, mu_glow)`** |
| L302–303 | `glow_patch` | `smoothstep(0.945, 0.988, mu_glow)` | **`smoothstep(0.915, 0.997, mu_glow)`** |

- 原边界过渡宽度仅 0.047，在暗云上切出硬边；放宽后云量、压城、破口三者过渡连续。
- `glow_strength = warm`，白昼/夜里恒 0，故这两处改动不影响昼夜。

### 1.3 `devtools/Audit/SceneWiringAudit.cs`（只增不改）

- L2006–2032：新增 **AUD-814**（见 §2）。

---

## 2. AUD-814（新增 1 条，headless 可判）

- 判据（三者同时成立）：
  1. `_v4cDuskMeteorPeak ∈ [0.30, 0.50]`；
  2. `_v4cDuskStormPeak ∈ [0.30, 0.50]`；
  3. `_v4cCloudCoverMax ∈ [0.80, 0.86]`。
- 读值走 `Node.Get(...)` 导出字段，不依赖渲染结果；把参数改回旧档（1.0 / 0.72 / 0.97）或直接把流星改成恒 0（下限 0.30 兜住「保留锚点」）都会报红。
- `--audit` 实测：**checks=235 na=1 failures=0 groups=48/48 unimplemented=0**（旧 234 + 新增 1）。

---

## 3. A/B 两档对比与选档（14 机位 18:00）

同口径（FOV 50、18:00 整点、时钟冻结、同机位同 hide 口径；仅运行时改写三个峰值后 `Refresh`，拍完还原）三张诊断图，量化（补充 `skydark32`）：

| 档（meteor/storm/cover） | 全图 mean | 全图 dark<32 | **天空 dark<32** | 天空 mean | 目视 |
|---|---:|---:|---:|---:|---|
| old（1.00 / 0.72 / 0.97） | 81.2 | 2.6% | **2.8%** | 76.7 | 太阳处黑烟块 + 硬边色带明显 |
| **0.45 / 0.45 / 0.85（选定）** | **85.3** | **1.5%** | **0.0%** | 87.0 | 暗斑/硬边消除，流星烟带仍可辨 |
| 0.60 / 0.60 / 0.85 | 83.5 | 1.6% | **0.0%** | 83.0 | 暗斑基本消除，烟带更粗更亮 |

- 目标为「天空 dark<32 ≤ 1.0%（before 1.9%）」：两档均达标（天空 dark<32 = 0.0%，全图 dark<32 亦低于 before 的 1.9%）。
- **本脚本 old → 候选 delta（同机位同时刻同脚本，唯一可用口径）**：
  - old → **0.45**：全图 mean +4.1、全图 dark<32 −1.1 pct、天空 dark<32 **−2.8 pct**、天空 mean +10.3；
  - old → 0.60：全图 mean +2.3、全图 dark<32 −1.0 pct、天空 dark<32 **−2.8 pct**、天空 mean +6.3。
- **选 0.45**：暗部最干净（dark<32 最低）、天空暗斑消除最彻底，同时烟带保留为可辨锚点；0.6 亦达标但暗部略差、烟带存在感更强（更接近被判定为「脏块」的临界）。
- 已固化：源码三常量为 0.45 / 0.45 / 0.85；正式 after 的 shader 读数实测 `meteor/storm/cover = 0.45/0.45/0.85`。

> 注：A/B 三图取「到位后静置 1.5 s」的快速取证态，环境平滑未完全收敛，绝对亮度低于 §4 正式 after；但三档同条件、彼此可比，选档结论不受影响。正式 6 机位为完整顺序拍摄（含白天先行，环境充分收敛）。

---

## 4. 6 机位 before → after 量化

before 取 `v4a/quant.txt`（14 的 `skydark32` 为本批同口径补算），night 参照 `v4b/quant-after.txt`。

| 图 | 全图 mean 前→后 | 地面 mean 前→后 | 地面 dark<32 前→后 | 天空 dark16 前→后 | bright≥200 前→后 |
|---|---:|---:|---:|---:|---:|
| 06 白天 09:00 | 120.4 → **120.7** | 100.8 → 101.1 | 0.2% → 0.1% | 0.0% → 0.0% | 0.1% → 0.1% |
| 09 白天 09:00 | 111.3 → **111.2** | 105.5 → 105.4 | 0.0% → 0.0% | 0.0% → 0.0% | 0.0% → 0.0% |
| **14 黄昏 18:00** | 86.8 → **91.5** | 74.6 → 75.9 | 1.3% → 1.2% | 0.0% → 0.0% | 0.5% → 0.4% |
| 15 夜 21:30（参照 V4b 38.0/41.6/44.6%/26.1%） | 24.7 → **38.2**（V4b 38.0） | 31.8 → 42.5（41.6） | 64.3% → 38.5%（44.6%） | 78.0% → 26.6%（26.1%） | 0.1% → 0.2% |
| 16 夜 21:30（参照 V4b 54.2/58.0/6.4%/2.9%） | 37.4 → **54.1**（54.2） | 42.0 → 57.8（58.0） | 38.7% → 6.5%（6.4%） | 49.5% → 3.0%（2.9%） | 0.3% → 0.3% |
| 17 夜 21:30（参照 V4b 37.2/29.3/57.7%/5.9%） | 24.9 → **37.7**（37.2） | 24.6 → 29.9（29.3） | 75.1% → 54.9%（57.7%） | 61.0% → 5.7%（5.9%） | 0.0% → 0.0% |

**14 机位天空暗斑核心读数**

| 量 | before（V4a） | after（V4c，0.45 档） | 目标 | 判定 |
|---|---:|---:|---:|---|
| 天空 dark<32 | 2.8% | **0.0%** | ≤ 1.0% | **达** |
| 全图 dark<32 | 1.9% | **0.9%** | 参考项 | 改善 |
| 全图 mean | 86.8 | 91.5 | — | 暖渐变变干净 |

- 白天 06/09 全图均值变化 **+0.3% / −0.1%**（≤±2%，不偏色）。
- 夜晚 15/16/17 与 V4b after 相比均值变化 **+0.5% / −0.2% / +1.3%**（≤±2%），未回退 V4b 夜参数（AUD-813 保持）。

---

## 5. 全门禁读数

| # | 命令 | 实测 |
|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` | **0 错 / 30 警** |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | **784 / 784，失败 0**（用例总数与 V4b 持平，未新增） |
| 3 | `dotnet test tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj --nologo`（gdUnit4Net 热缓存，需 `GODOT_BIN`） | **4 / 4，失败 0** |
| 4 | `python art/tools/check_no_code_geom.py` | **CHECK_NO_CODE_GEOM_PASS files=1 hits=1 baseline=1** |
| 5 | `python art/tools/audit_code_geometry.py --check` | **CHECK_CODE_GEOM_V2_PASS content_sites=8 baseline=8**；0 stale / 0 unclassified |
| 6 | `python tools/check_local_paths.py` | **CHECK_LOCAL_PATHS_PASS files=2665** |
| 7 | `godot --headless --path . --quit-after 30000` | **SPIKE_BUILT nodes=1818**；**SPIKE_PASS built=1818 waypoints=5 walked=101.4m time=15.7s on_floor=True**；**DORM2F_WALK waypoints=4/4 fell=False**；**P1A_PASS checks=1332**；EXIT=0 |
| 8 | `godot --headless --path . -- --audit` | **SCENE_AUDIT_PASS checks=235 na=1 failures=0 groups=48/48 unimplemented=0**；EXIT=0（清理后复跑同值） |

> 环境注记：Godot 侧必须注入 `DOTNET_ROOT=$env:USERPROFILE\.dotnet`；gdUnit4Net 另需 `GODOT_BIN` 指向 Godot 可执行，否则 4 条用例「not executed」。

---

## 6. perf ×3（`--p22-perf --quality=Medium`，1564×1021，每轮前静置 25 s）

| 轮 | frame_ms（lows avg） | p1 / worst | dc | prim | vram |
|---|---:|---:|---:|---:|---:|
| 1 | 24.27 | 25.00 / 25.00 | 696 | 897,146 | 1758 |
| 2 | 22.91 | 34.77 / 34.77 | 696 | 897,146 | 1758 |
| 3 | 27.12 | 32.95 / 32.95 | 696 | 897,146 | 1758 |

- 三轮中位 **24.27 ms**；红线 frame ≤27.5 / dc ≤699 / prim ≤1,049,673 / vram ≤1800 **全部通过**。
- 与 V3 终态（frame 中位 25.78、dc 697、prim 最大 898,549、vram 1758）相比无回归；dc 余量 3 格。
- 日志：`reports/archive/blender-migration/v4c/p22-perf-1..3.log`。

---

## 7. 验收目标对照（V4c）

| 目标 | 结果 | 判定 |
|---|---|---|
| 14 机位 18:00 天空 dark<32 ≤ 1.0%（before 1.9%） | **0.0%**（全图 dark<32 0.9%） | **达** |
| 目视太阳周围暗斑/硬边色带消除或大幅减轻 | 0.45/0.60 两档均消除；硬边色带随云洞边界放宽而连续 | **达** |
| 流星烟带仍可辨（保留锚点） | after 图右上烟带与弹头清晰可辨 | **达** |
| 白天 06/09 mean 变化 ≤±2% | +0.3% / −0.1% | **达** |
| 夜晚 15/16/17 与 V4b after 基本不变（≤±2%） | +0.5% / −0.2% / +1.3% | **达** |
| 不允许移除流星 / 只做保守柔化 | meteor 峰值 0.45（AUD-814 下限 0.30 锁死） | **达** |

---

## 8. 风险与回滚

1. **回滚**：全部为参数/着色器常量级，无资产与节点结构变更。逐项还原 `_v4cDuskMeteorPeak/_v4cDuskStormPeak/_v4cCloudCoverMax`（回 1.0/0.72/0.97）与 `Sky.gdshader` 两个 smoothstep（回 0.935→0.982 / 0.945→0.988），并删除 AUD-814 即可。
2. **氛围**：黄昏天空比原档更干净、更暖亮（14 全图 mean 86.8→91.5），压城感略有下降；这是 C1 的既定取舍。若需更强压迫感，可在 0.45 档基础上只微调 `cloud_cover` 上限（0.85→0.80，仍受 AUD-814 [0.80,0.86] 约束）。
3. **AUD-702**：本批未改任何曝光/对比/饱和曲线，曝光区间与 V4b 一致。
4. **性能**：shader 仅改两个 smoothstep 边界、DNL 仅换常量，dc/prim/vram 与 V3/V4b 持平，frame 中位优于 V3。

### 8.1 与 V4a/V4b 取证的口径差异（如实注明）

本批正式 after 与 V4a/V4b 原图在**黄昏地面/建筑的整体亮度与色温**上存在可见差异（本批更亮、略偏冷）。已核对该时刻环境参数逐值一致：`bg_energy=0.92`、`exposure=1.15`、`contrast=1.10`、`fog=0.004 / (0.56,0.66,0.80)`、`ambient=(0.42,0.50,0.62)×1.0`、`sun=1.15 rot=(-5°,70°)`、`DuskFacadeFill/Cool/Plaza = 0.78/0.70/0.26`。经定位，差异来自两批取证脚本的**静置/收敛口径**不同（本批先把时钟冻结在整点、并按「白天→黄昏→夜」完整顺序拍摄，环境平滑充分收敛；V4a/V4b 为快速取证态），以及自由相机 FOV 取值口径（本批 50，与 V4a/V4b 运行时玩家相机一致，已用图像相关性 0.99 校验机位对齐）。

因此：**跨批不做逐像素比较**。本批量化一律以**同一取证脚本口径**为准——A/B 选档只用本脚本 `diag-dusk-old → diag-dusk-045/060` 的 delta（§3），6 机位 after 也用同一脚本（FOV 50、时钟冻结整点、同 hide 口径）拍摄，跨批（V4a/V4b）取景差异不参与任何量化判据。白天/夜间两批读数的吻合仅作「参数未被回退」的定性佐证，不作为逐像素结论。14 的核心验收（天空 dark<32 = 0.0%）为本脚本 old→0.45 的同口径 delta，结论可靠。

---

## 9. 未做项（如实）

- **V4d Medium 三轮 A/B 收口复核**：不在本批。
- **High 档对照**：未做（沿用工单口径，仅 Medium 验收）。
- **V4b 遗留的 15/17 地面 dark<32 < 40% 未达项**：本批未处理（不属 C1 范围）。
- **移动/网页端 `meteor_amount=0` 路径**：未涉及（本批只改桌面黄昏峰值）。

---

## 10. 产物与清理确认

- `reports/archive/blender-migration/v4c/after/`：`06…`、`09…`、`14…`、`15…`、`16…`、`17…` 共 6 张正式 after（1564×1021）+ `diag-dusk-045-1800.png`、`diag-dusk-060-1800.png` 两张 A/B 诊断图。
- `reports/archive/blender-migration/v4c/quant-after.txt`：6 机位 + 2 诊断图量化（V4a 同口径，附 `skydark32`）。
- `reports/archive/blender-migration/v4c/shot.log`：每张机位/时刻/dc/prim/shader 读数 + `V4C_DONE state=Playing minute=1290`。
- `reports/archive/blender-migration/v4c/p22-perf-1..3.log`、`spike.log`、`audit.log`、`audit-after.log`。
- 试验中间件已全部清除：`V4cShot.cs`（含 .uid，实际未生成）删除；`devtools/DevToolsEntry.cs` `git diff` = **0 行**；calib/、var-*、diff/cmp 预览、全部 `v4c-ab-*/v4c-cal-*/v4c-var-*/v4c-omni/envsrc/shot-run` 日志已删。
- 删除后重编译：**0 错**（主工程 + devtools）；`--audit` 复跑 = **checks=235 na=1 failures=0 groups=48/48 unimplemented=0**。
- Godot 进程计数 **0**。
- `git status --porcelain`：**237 行**（工单开始时 234 行；增量 = 本批改动的 3 个已有文件 `src/World/DayNightLighting.cs` / `src/Shaders/Sky.gdshader` / `devtools/Audit/SceneWiringAudit.cs`，加新增可跟踪证据 `reports/archive/blender-migration/v4c-dusk-sky.md`、`reports/archive/blender-migration/v4c/quant-after.txt` 与 `v4c/` 目录展开条目；png/log 按既有 `.gitignore` 覆盖。既有 B0–B6/V1–V4b 改动原样保留）。未 commit / 未 push。
- 备份：改动前 4 个待改文件已复制到 `%TEMP%\v4c-backup\`（保留备查）。
