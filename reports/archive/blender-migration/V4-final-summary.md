# V4 视觉升级「V4 收口」报告（V4a–V4d）

> 日期：2026-12-26 ｜ 仓库：C:/Users/<user>/repo/DormitoryNotes ｜ 分支 `main` ｜ HEAD `634a3d8`
> 状态：**DONE（只读复跑全门禁绿；视觉硬指标部分未达：15/17 地面 dark<32 未稳定落到 <40%，如实记录）**
> 口径提醒：**门禁通过 ≠ 画面完成**。本批为 V4 收口：只读复跑 + Medium 三轮 A/B 复核 + 汇总；未改任何产品代码 / 资产 / 审计断言 / 测试 / 既有报告正文。
> 本批改动仅限：新增本报告 + `reports/archive/blender-migration/v4d/`（日志 + after 实拍 + 量化）。唯一临时改动是 devtools 截图脚本与 `devtools/DevToolsEntry.cs` 门控，拍完已删除 / 还原（`git diff` 0 行）。未 commit / 未 push。

---

## 0. 摘要

- **V4 三批一句话**：V4a 只读侦察出四类光照问题（夜景死黑 / 窗光均匀 / 路灯无光斑层次 / 黄昏暗斑＝sky shader 流星烟带）并给出 before 基线与方案；V4b 落地夜晚补光（环境光 + 月光感 + 夜段曝光）、窗光 Spill 三档分级 + 分波次熄灯、路灯光斑同心双环 + 距离地板；V4c 落地黄昏 C1（meteor/storm 峰值 1.0/0.72→0.45/0.45、cloud_cover 上限 0.97→0.85、云洞边界放宽）。
- **门禁（本收口只读复跑）**：build **0 错 / 30 警**；xUnit **784 / 784**；gdUnit4Net 热缓存 **4 / 4**；三静态全 **PASS**；spike `SPIKE_BUILT nodes=1818` + `SPIKE_PASS` + `DORM2F_WALK 4/4` + `P1A_PASS checks=1332`；`--audit` **checks=235 na=1 failures=0 groups=48/48 unimplemented=0**（清理后复跑同值）。
- **审计链**：B6 221 → … → V3 终态 233 → V4b **234**（AUD-813）→ V4c/本收口 **235**（AUD-814）；两条新断言均在 `devtools/Audit/SceneWiringAudit.cs` 源码中且已挂载（AUD-813 定义 L1972–2004、判定 L1997；AUD-814 定义 L2006–2032、判定 L2030）。
- **性能（本收口 ×3，Medium、1564×1021、GUI 前台、每轮前静置 25 s）**：frame_ms **25.77 / 24.75 / 24.31（中位 24.75）**；dc **696 / 697 / 697**；prim **897,146 / 898,549 / 898,549**；vram **1758 MB ×3**；四条红线全过。
- **V4d 复核量化（vs V4c 同口径，采用 01:04 版 after）**：14 天空 dark<32 **0.0%**（保持）；白天 06/09 不偏色（mean 120.6 / 111.3）；夜 16 地面 dark<32 **6.5%**（达）；**15 = 46.5%（>40%，未稳定达）**、**17 = 47.1%（>40%，未达）**；无过曝（bright≥200 0.0–0.3%）。
- **主要遗留（如实）**：15/17 地面暗部未稳定达 <40%（V4b §7 列出的 A/B/C 三方案未执行）；B2 地面湿反射未做；室内窗帘贴片 / 纵深未做（需新增几何，违「不新增可见节点」约束）；High 档对照未做；工作区未提交。

---

## 1. V4 目标与三批对照

### 1.1 V4 目标（`final-tour/visual-review.md` §4「V4 · 光照 / 后期」）

原文要求：① 夜景加月光 / 环境补光 / 地面反射，让前景不再死黑；② 窗光做随机亮灭 / 冷暖 / 亮度分级，增加室内窗帘贴片 / 纵深；③ 路灯加地面光斑层次；④ 修黄昏天空太阳周围暗斑 / 色带脏块；⑤ 默认 Medium 档下做白天 / 黄昏 / 夜晚三轮固定机位 A/B，避免「只在 High 档好看」。

### 1.2 三批对照表

| 批次 | 范围 | 改动要点 | 新增 AUD | checks | 关键读数 | 报告 |
|---|---|---|---|---|---|---|
| V4a | 只读侦察 + before 实拍 + 提案 | 四类问题归因（夜死黑 / 窗光均匀 / 路灯光斑单一 / 黄昏暗斑＝meteor 烟带）；6 机位 before + 4 张黄昏归因诊断 + 1 张 High 对照 + day/dusk/night 状态 dump；三项决策记录 | — | 233 | 15/16/17 地面 dark<32 = 64.3% / 38.7% / 75.1%；14 天空 dark<32 = 2.8% | [V4a-lighting-recon.md](V4a-lighting-recon.md) |
| V4b | 夜晚实施（B1a+B1c+B3a+B3b+B4） | 夜环境光 (0.26,0.30,0.40)、nightSkyExposure 0.28、夜段曝光微升；Sky 夜段月光感（背景能量 ×1+0.30×nightFade + 月光色叠加）；25 个 Spill 三档（0.35/0.55/0.80，range 1.8/2.4/3.0）；WindowLightRules 分波熄灯（教学 22:00/22:15/22:30、宿舍 23:25/23:30）+ 12 条新 xUnit（772→784）；LampPool 同心双环 + per-lamp tint/抖动 + 距离地板 0.22；P1a 3 条旧期望重钉；CampusSpike +24 行（8762→8786）致 3 条审计行号锚点重锚 | AUD-813 | 234 | 15/16/17 地面 dark<32 = 44.6% / 6.4% / 57.7%；白天 mean +0.2%/+0.5% | [V4b-night-lighting.md](V4b-night-lighting.md) |
| V4c | 黄昏 C1 | `_v4cDuskMeteorPeak/_v4cDuskStormPeak = 0.45`、`_v4cCloudCoverMax = 0.85`；Sky 两处云洞 smoothstep 放宽（0.900→0.995 / 0.915→0.997）；A/B 0.45 vs 0.60 选 0.45 | AUD-814 | 235 | 14 天空 dark<32 = **0.0%**（old 2.8%）；全图 dark<32 1.9%→0.9%；白天 mean +0.3%/−0.1% | [V4c-dusk-sky.md](V4c-dusk-sky.md) |
| **V4d（本批）** | 只读复跑 + Medium 三轮 A/B 复核 + 汇总 | 不改编译产物；临时 devtools 截图脚本复拍 6 机位 after 并量化 | — | 235 | 见 §3 / §4 | 本报告 + [v4d/](v4d) |

> 审计链全貌：B6 221 → V1 终态 226 → V2 终态 230 → V3a 231 → V3b 232 → V3c/终态 233 → V4b 234 → V4c/V4d **235**；`na=1` 恒为 AUD-582（永久 NA），`failures=0`、`groups=48/48`、`unimplemented=0` 自 V2 起不变。

---

## 2. V4 改动总清单（文件:行 / 常量前 → 后）

> 行号为当前源码实测；V4b 当时行号在 V4c 插入导出组后有个位数漂移，已注明。批次原始记录以各批报告为准。

### 2.1 `src/World/DayNightLighting.cs`

| 位置（现行） | 量 | 前 | 后 |
|---|---|---|---|
| L81 | `_nightAmbientColor` | (0.17, 0.20, 0.27) | **(0.26, 0.30, 0.40)** |
| L91 | `_nightSkyExposure` | 0.15 | **0.28** |
| L108 | `_gradingExposure[0]`（0:00） | 1.32 | 1.38 |
| L108 | `_gradingExposure[1]`（05:00） | 1.20 | 1.26 |
| L108 | `_gradingExposure[7]`（21:00） | 1.25 | 1.32 |
| L108 | `_gradingExposure[8]`（24:00） | 1.32 | 1.38 |
| L102–104 | 新增导出组「V4c 黄昏暗斑（C1）」 | 无（内联 1.0 / 0.72 / 0.97） | **`_v4cDuskMeteorPeak=0.45`、`_v4cDuskStormPeak=0.45`、`_v4cCloudCoverMax=0.85`** |
| L682–683 | `cloud_cover` 钳制上限 | 0.97 | `_v4cCloudCoverMax`（0.85） |
| L685–686 | `storm_mix` | `Clamp(warm*0.72, 0, 0.72)` | `Clamp(warm*_v4cDuskStormPeak, 0, _v4cDuskStormPeak)` |
| L690–691 | `meteor_strength` | `Clamp(duskWarm, 0, 1)` | `Clamp(duskWarm*_v4cDuskMeteorPeak, 0, _v4cDuskMeteorPeak)` |
| L599 | `BackgroundEnergyMultiplier`（ApplySkybox） | 夜段不额外抬升 | **`*= 1 + 0.30 × nightFade`**（满夜 0.28→0.364） |
| L648–653 | 月光色叠 zenith / horizon / horizonAway | 无 | 按 `nightFade×0.60` 叠 (0.045,0.070,0.150)/(0.110,0.140,0.240)/(0.070,0.095,0.170) |
| L167（V4b 时 L159） | `LampPoolFloor` 常数 | 无 | **0.22** |
| L257–258 | 收集灯池时写 `pool_strength` 抖动 / `pool_tint` | 单一 `LampPoolBaseStrength` | `LampPoolBaseStrength × LampPoolJitter(index)` + `LampPoolTintFor(index)` |
| L265 | `LampPoolJitter(index)` | 无 | `0.85 + 0.075×((index×7)%5)` → 0.85/0.925/1.00/1.075/1.15 |
| L272 | `LampPoolTintFor(index)` | 无 | 四档色温（暖→冷，±6% 以内） |
| L802（V4b 时 L788） | 分层系数 `factor` | `tier`（远灯归零） | **`LampPoolFloor + (1−LampPoolFloor)×tier`** |
| L851 | `SetWindowGlow` 逐格判定 | 仅按组时刻 | 改用 `WindowLightRules.IsPieceLit`（分波熄灭） |

### 2.2 `src/Shaders/Sky.gdshader`

| 位置 | 量 | 前 | 后 |
|---|---|---|---|
| L213 | `glow_hole` | `smoothstep(0.935, 0.982, mu_glow)` | **`smoothstep(0.900, 0.995, mu_glow)`** |
| L303 | `glow_patch` | `smoothstep(0.945, 0.988, mu_glow)` | **`smoothstep(0.915, 0.997, mu_glow)`** |

- 两处均受 `glow_strength = warm` 门控，白昼 / 夜里恒 0，不影响昼夜。

### 2.3 `src/Shaders/LampPool.gdshader`

| 位置 | 量 | 前 | 后 |
|---|---|---|---|
| L6 | `instance uniform vec3 pool_tint` | 无 | 新增（per-lamp 色温，默认不偏色） |
| L26–31 | 径向渐隐 | 单层 | **同心双环**：窄亮核 `smoothstep(0.42,0,d)²×0.66` + 宽晕 `smoothstep(1.0,0.28,d)²×0.34`，权重和 =1.0 |

### 2.4 `src/CampusSpike.cs`

| 位置 | 改动 |
|---|---|
| L6437–6462 | `AttachWindowSpill(pane)` 去掉固定 0.55，改按档赋值 |
| L6465–6475 | 新增 `SpillTierFor(pane)`：按节点名尾部序号确定性取模（与 `WindowPieceIndex` 同口径） |

| 档位 | energy | OmniRange | LightColor | 分布（25 片） |
|---|---|---|---|---|
| 0 | 0.35 | 1.8 | (1.00,0.70,0.42) 暖 | 9 |
| 1 | 0.55 | 2.4 | (1.00,0.78,0.52) 中性 | 8 |
| 2 | 0.80 | 3.0 | (1.00,0.88,0.68) 偏冷 | 8 |

- 文件物理行数 **8762 → 8786（+24）**；材质身份（AUD-412）、WGlow 片数（AUD-411）、节点结构、灯总数（AUD-531）均未动。

### 2.5 `src/Core/WindowLightRules.cs` + `tests/WindowLightRulesTests.cs`

| 位置 | 改动 |
|---|---|
| WindowLightRules L90–107 | 新增 `OffMinuteForPiece(group, pieceIndex)` |
| WindowLightRules L115–122 | 新增 `IsPieceLit(group, pieceIndex, minute, staggerMinutes)` |
| DayNightLighting L851 | `SetWindowGlow` 逐格改用 `IsPieceLit` |
| tests L80–160 | **+12 条 xUnit**（Teaching 三波 6 例 Theory、末波到组灭点、宿舍整栋熄灯、起亮+分波熄灭一致、组灭点前全暗、None 组恒不亮、分波确定性） |

- 熄灯锚点：教学楼 **22:00 / 22:15 / 22:30**；宿舍 **23:25 / 23:30**；门房随组灭点 22:00。纯确定性（取模），既有 `IsGroupLit`/`OffMinuteFor` 语义与期望值一字未改。

### 2.6 `devtools/Audit/SceneWiringAudit.cs`

- L1972–2004：**AUD-813**（夜照不变量：ambient 分量下限、nightSkyExposure==0.28、分波熄灯锚点），判定行 L1997。
- L2006–2032：**AUD-814**（黄昏暗斑 C1：meteor_peak/storm_peak ∈ [0.30,0.50]、cloud_max ∈ [0.80,0.86]），判定行 L2030。
- 两条均在 `AuditLighting()` 内挂载，只增不改；`--audit` 实测 checks 234→235。

### 2.7 `devtools/P1aSelfTest.cs`（3 条旧期望随新基线重钉，非放宽）

| 位置（V4b 报告口径） | 原期望 | 现期望 | 原因 |
|---|---|---|---|
| L2578–2581（22:01 两组窗） | 22:01 两组窗都亮 | 首波（序号 0）已灭、次波仍亮、宿舍仍亮；另加 `WGlowT_01` 夹具 | B3b 三波熄灯后 22:00 起序号 0 已灭，属预期行为变化 |
| L4244–4255（深夜背景能量） | `< 0.3`（标签 0.18） | `∈ (0.25, 0.5)`（标签 ≈0.36） | B1a/B1c：0.15→0.28 再 ×1.30 |
| L4256–4258（深夜环境光） | R≈0.17 | R/G/B > 0.24 / 0.28 / 0.38 | B1a 温和档 (0.26,0.30,0.40) |

- 检查总数不变（**checks=1332**），无任何 AUD 旧断言被修改。

### 2.8 工具链（主 Agent 于 V4b 执行）

| 文件 | 改动 |
|---|---|
| `art/tools/audit_code_geometry.py` | CampusSpike +24 行致 **3 条行号锚点重锚**（分类 / 语义 / 批号不变，`CHECK_CODE_GEOM_V2_PASS content_sites=8 baseline=8`） |
| `art/tools/export_kit.py` | `--vertex-color-mode` 默认 `MATERIAL` → **`AUTO`**（目标含 `playground_track_s63` 时自动 `ACTIVE`，其余保持 `MATERIAL`） |
| `art/tools/build_playground_track_s63.py` | 文档注释固化「重导出必须带 `--vertex-color-mode ACTIVE` / AUTO 已兜底」 |

### 2.9 未动项（如实）

- 审计锁：**AUD-412**（窗芯共享材质身份）、**AUD-491/492/493**（DirectionalLight3D==1，未新增月光方向光）、AUD-411（WGlow 25 片）、AUD-432/615/616（灯数 / 坏灯态）、AUD-702（曝光区间 (0.5,2.0)）。
- 冻结项：8 个 `content_sites`、B5d、`final-tour/` 原图、`V1_Shore` 实例数、湖碰撞（AUD-733/734）、`site_track_line`（AUD-617b）全部未动。
- 结构：`SPIKE_BUILT nodes=1818` 全程不变；零新增可见节点 / 批次 / 灯光节点 / 材质槽 / Label3D / 资产 / 碰撞。

---

## 3. 性能轨迹与四条红线对账

### 3.1 轨迹（V3 终态 → V4b → V4c → V4d 复跑）

固定口径：`--resolution 1564x1021 --quality=Medium`（置于 `--` 后）、GUI 前台空闲、每轮前静置 25 s。

| 阶段 | frame_ms（1/2/3） | 中位 | dc | prim | vram | 来源 |
|---|---|---:|---|---|---|---|
| V3 终态 | 25.30 / 26.95 / 25.78 | 25.78 | 697 / 696 / 696 | 898,549 / 897,146 / 897,146 | 1758 | `v3final/p22-perf-*.log` |
| V4b | 25.10 / 26.39 / 22.53 | 25.10 | 696 / 696 / 697 | 897,146 / 897,146 / 898,549 | 1758 | `v4b/p22-perf-1..3.log` |
| V4c | 24.27 / 22.91 / 27.12 | 24.27 | 696 / 696 / 696 | 897,146 / 897,146 / 897,146 | 1758 | `v4c/p22-perf-1..3.log` |
| **V4d 复跑** | **25.77 / 24.75 / 24.31** | **24.75** | **696 / 697 / 697** | **897,146 / 898,549 / 898,549** | **1758** | `v4d/p22-perf-1..3.log` |

### 3.2 四条红线对账（相对 B6 基线：dc 659 / prim 869,673 / vram 1756 MB / frame 中位 24.53 ms）

| 指标 | 红线 | V4d 实测 | 相对 B6 增量 | 余量 | 结论 |
|---|---:|---|---:|---:|---|
| dc | ≤ 699 | 最大 **697** | +38 | **2 格** | 通过（与 V3 / V4b 同档） |
| prim | ≤ 1,049,673 | 最大 **898,549** | +28,876 | ≈151,124 | 通过（约红线的 16%） |
| vram | ≤ 1800 MB | **1758 MB** | +2 | 42 MB | 通过 |
| frame_ms 中位 | ≤ 27.5 ms | **24.75 ms** | +0.22 ms | 2.75 ms | 通过（三轮均 ≤25.77） |

- 结论：四条红线全部满足，且与 V3 / V4b / V4c 同档；dc 余量仅 2 格（任何新增可见批次都会立即消耗）。

---

## 4. V4d Medium 三轮 A/B 复核

### 4.1 取证口径

- 真实 `Main.tscn` + 完整 `MountRuntimeSystems`；`--resolution 1564x1021`；`--quality=Medium`；GUI 前台。
- 开局修正：`MarkHookDone(dlg_prologue)` + 停 `PrologueDirector` + `ChangeState(Playing)`（否则雾 / 环境光不生效）。
- 独立 `Camera3D`，**FOV = 50**；隐藏 PlayerAvatar 与全部 UI CanvasLayer，**保留 PostGradeOverlay**。
- **时钟冻结**：`TimeManager.SetProcess(false)` 后手动 `AdvanceMinutes` 到整点；单调推进 09:00 → 18:00 → 21:30，每步静置 1.5 s；玩家传送到机位驱动路灯距离分层（本批有「冻结物理」与「自然沉降」两种取证态，见下）。
- 机位：06 `(-14,2.3,-34)` yaw0 pitch0.12 @09:00；09 `(28,2.0,-63.5)`→`(16,2.2,-71)` @09:00；14 `(-2,1.7,9)`→`(-14,5.5,-54)` @18:00；15 `(-8,2.2,-25)`→`(-14,7,-54)` @21:30；16 `(17,2,-68)`→`(17,6.4,-79)` @21:30；17 `(0,1.65,13)` yaw0 pitch0.03 @21:30。
- 量化口径与 V4a `quant.txt` / V4c `quant-after.txt` 相同（PIL 灰度；dark<16 / dark<32 / bright≥200；sky = 上 1/3、ground = 下 1/3；附 `skydark32`）。

> **最终采用哪一次（主 Agent 指定）**：以 **01:04 版** after（`v4d/after/*.png`，mtime 01:04；对应 `v4d/shot.log`，取证态为冻结玩家物理）为准，`quant-after.txt` 已按该套图重算。后续复跑（自然沉降态，`shot-run2/shot-run3/shot-dbg.log`）dc/prim 与 V4c 逐值一致但暗部读数不同（15≈46%、17≈57%），说明灯池 / 窗光 / 前景遮挡对传送位置与静置时长敏感；本报告不追平，按指定版本如实记录。

### 4.2 逐机位读数（最终一套）

| 机位 | dc | prim | cover(meteor/storm/cloud) | 全图 mean | 地面 mean | 地面 dark<32 | 天空 dark<32 | bright≥200 |
|---|---:|---:|---|---:|---:|---:|---:|---:|
| 06 09:00 | 596 | 1,047,251 | 0.00/0.00/0.44 | 120.6 | 100.8 | 0.1% | 0.0% | 0.1% |
| 09 09:00 | 673 | 1,230,151 | 0.00/0.00/0.44 | 111.3 | 105.4 | 0.0% | 0.0% | 0.0% |
| 14 18:00 | 829 | 1,021,271 | 0.45/0.45/0.85 | 91.2 | 75.6 | 1.3% | **0.0%** | 0.4% |
| 15 21:30 | 608 | 1,028,053 | 0.00/0.00/0.34 | 37.5 | 40.1 | **46.5%** | 54.5% | 0.2% |
| 16 21:30 | 603 | 1,139,238 | 0.00/0.00/0.34 | 54.6 | 57.8 | **6.5%** | 35.2% | 0.3% |
| 17 21:30 | 898 | 1,015,475 | 0.00/0.00/0.34 | 39.4 | 36.2 | **47.1%** | 31.2% | 0.0% |

（cover 与 V4c 逐值一致；dc / prim 为本版取证态读数：596/673/829/608/603/898 与 1,047,251/1,230,151/1,021,271/1,028,053/1,139,238/1,015,475——自然沉降态为 591/670/831/605/600/900，差异属传送 / 沉降口径不同。）

### 4.3 与 V4c after 对比（同脚本口径）

| 图 | 量 | V4c | V4d | Δ |
|---|---|---:|---:|---:|
| 06 | 全图 mean / 地面 dark<32 | 120.7 / 0.1% | 120.6 / 0.1% | −0.1 / 0.0 |
| 09 | 全图 mean / 地面 dark<32 | 111.2 / 0.0% | 111.3 / 0.0% | +0.1 / 0.0 |
| 14 | 全图 mean / 天空 dark<32 | 91.5 / 0.0% | 91.2 / **0.0%** | −0.3 / 0.0 |
| 15 | 全图 mean / 地面 mean / 地面 dark<32 | 38.2 / 42.5 / 38.5% | 37.5 / 40.1 / **46.5%** | −0.7 / −2.4 / **+8.0 pct** |
| 16 | 全图 mean / 地面 dark<32 | 54.1 / 6.5% | 54.6 / 6.5% | +0.5 / 0.0 |
| 17 | 全图 mean / 地面 mean / 地面 dark<32 | 37.7 / 29.9 / 54.9% | 39.4 / 36.2 / **47.1%** | +1.7 / +6.3 / **−7.8 pct** |

- **跨批（V4a before）仅作定性参考**：V4a/V4b 与 V4c/V4d 两套取证口径存在静置 / 收敛差异（V4c 报告 §8.1 已注明），不做逐像素结论。
- **差异定位（如实）**：01:04 版与 V4c 在白天 06 / 09 与黄昏 14 接近（mean 差 ≤0.3 级）；夜间 15 / 17 因**玩家传送位置、路灯距离分层与静置收敛时长**不同而在暗部阈值附近偏离（15 地面 dark<32 +8.0 pct、17 −7.8 pct）。两版 dc / prim 也随取证态不同（本版 1.02–1.23M vs V4c 0.74–0.98M）。判断为**取证敏感性**，不是参数或渲染状态回归（源码常量、AUD-813/814、机位与 cover 均未变）。
- **稳定性**：01:04 版读数 15 = **46.5%**、17 = **47.1%**；自然沉降复跑 15 ≈ **45.8–46.8%**、17 ≈ **57.3–57.4%**。两态都**未低于 40%**，15 稳定贴线偏上、17 对取证态敏感；综合判定 **15/17 在 40% 线附近波动、未稳定压到 40% 以下**（按主 Agent 指示不再重拍）。

### 4.4 量化目标复核（如实判定）

| 目标 | 结果 | 判定 |
|---|---|---|
| 14 机位 18:00 天空 dark<32 ≤ 1.0% | **0.0%**（全图 dark<32 0.9%） | **达**（与 V4c 一致） |
| 白天 06 / 09 不偏色 | mean 变化 ≤±0.1（≤±2%），目视正常 | **达** |
| 夜 15 地面 dark<32 < 40% | 本次 **46.5%**（V4c 口径 38.5%） | **未稳定达**（40% 线附近波动） |
| 夜 16 地面 dark<32 < 40% | **6.5%** | **达** |
| 夜 17 地面 dark<32 < 40% | **47.1%**（V4c 54.9%） | **未达** |
| 无过曝 | bright≥200 = 0.0–0.4%，未上升 | **达** |
| 夜景月光 / 环境补光可读性 | 15/16/17 天空 dark<16 由 78.0%/49.5%/61.0% 降至 26.0%/3.0%/6.1%，地面均值显著抬头 | **达**（目视 + 量化） |

---

## 5. 视觉验收核对表（对照 visual-review §4「V4」逐项）

| # | visual-review 对 V4 的要求 | 落实 | 状态与证据 |
|---|---|---|---|
| 1 | 夜景月光 / 环境补光，前景不再死黑 | V4b（B1a+B1c） | ✅ `_nightAmbientColor=(0.26,0.30,0.40)`、`nightSkyExposure=0.28`、背景能量 ×1.30 + 月光色；15/16/17 地面暗部大幅抬头（15 64.3%→46.5%、16 38.7%→6.5%、17 75.1%→47.1%） |
| 2 | 地面反射（湿光感） | — | ❌ **B2 未做**（备选，未执行） |
| 3 | 窗光随机亮灭 | V4b（B3b） | ✅ 教学楼 22:00/22:15/22:30 三波、宿舍 23:25/23:30 分波熄灯（+12 xUnit） |
| 4 | 窗光冷暖 / 亮度分级 | V4b（B3a） | ⚠️ **部分**：25 个 Spill 三档（0.35/0.55/0.80，暖→中性→偏冷）已做；**窗芯因 AUD-412（共享材质）未动**，玻璃芯仍同亮同暖 |
| 5 | 室内窗帘贴片 / 纵深 | — | ❌ **未做**：需新增几何 / 贴图，违「不新增可见节点」硬约束 |
| 6 | 路灯加地面光斑层次 | V4b（B4） | ✅ LampPool 同心双环 + per-lamp 抖动 / 色温 + 距离地板 0.22（远灯不全灭）；17 远处路面基础光斑可读 |
| 7 | 修黄昏天空暗斑 / 色带脏块 | V4c（C1） | ✅ meteor/storm 峰值 0.45、cloud_cover 上限 0.85、云洞边界放宽；14 天空 dark<32 2.8%→**0.0%**，烟带仍可辨 |
| 8 | Medium 档白天 / 黄昏 / 夜晚三轮固定机位 A/B | V4d（本批） | ✅ 本批完成 6 机位 × 3 时段复核（dc/prim/cover 与 V4c 一致）；⚠️ **High 档对照未做**（沿用工单 Medium 口径） |

> 结论：V4 的「夜景补光 / 窗光时序与光晕分级 / 路灯光斑 / 黄昏暗斑 / Medium 三轮复核」均已落地并能量化；**「地面反射」「窗芯明暗分级」「室内窗帘 / 纵深」「High 档对照」四项受硬约束或范围限制未做**，故 V4 视觉为「大部分达标、少数受阻 / 未达」。

---

## 6. V4 未达 / 未做 / 局限清单（如实）

1. **15 地面 dark<32 未稳定达 <40%**：V4c 口径 38.5%（贴线），本复跑 01:04 版 46.5%（自然沉降复跑 45.8–46.8%），在 40% 线附近波动。剩余暗部主要来自前景遮挡投影与远离灯源的路面；单靠环境光抬升边际递减。V4b §7 给出 A/B/C 三方案（抬 ambient / 抬灯池地板 / 天空增量换地面增量）**均未执行**。
2. **17 地面 dark<32 未达 <40%**：01:04 版 47.1%（V4c 54.9%，before 75.1%；自然沉降复跑 57.3–57.4%），随取证态在 40–57% 间波动、从未压到 40% 以下。校门机位离灯源远、前景树冠剪影大，同样受上述方案未执行影响。
3. **16 = 6.5% 达**，未回退。
4. **B2 地面湿反射未做**（V4b 备选）。
5. **室内窗帘贴片 / 纵深未做**：需新增几何 / 贴图，违当前「不新增可见节点」约束。
6. **High 档对照未做**：仅 Medium 验收（沿用工单口径）。
7. **跨批取证口径差异**：V4a/V4b 与 V4c/V4d 的静置 / 收敛口径不同（V4c §8.1），跨批只做定性参考；本收口一律以 V4c/V4d 同口径为准。
8. **V4d 复核与 V4c 在 15/17 暗部阈值附近波动**：01:04 版 15 = 46.5% / 17 = 47.1%（V4c 38.5% / 54.9%），自然沉降复跑 15 ≈ 46% / 17 ≈ 57%；差异来自玩家传送位置 / 灯分层 / 收敛时长的取证敏感性（见 §4.3），非回归。15/17 结论按「40% 线附近波动、未稳定达标」保守记录。
9. **既有断言 / 行号重钉**：P1a 3 条旧期望随 V4b 基线重钉；`audit_code_geometry.py` 3 条行号锚点随 CampusSpike +24 行重锚（语义 / 分类不变）。
10. **CampusSpike 行数 8762 → 8786**（V4b 插入 +24 行）。
11. **改前哈希留档**：V4b / V4c 改动前文件备份在 `%TEMP%\v4b-backup\`（7 件）与 `%TEMP%\v4c-backup\`（6 件），**非仓库内**；仓库内未新增备份文件。
12. **工作区全部未提交**：HEAD `634a3d8`、分支 `main`，未 commit / 未 push；B0–B6 + V1–V4c 既有改动原样保留。

---

## 7. 风险与回滚

- **改动性质**：全部为**参数 / 曲线 / shader 常量 / 纯逻辑**级，无资产、节点结构、材质槽、碰撞变更；`SPIKE_BUILT nodes=1818` 全程不变。
- **逐项回滚**：
  - V4b 夜参数：`_nightAmbientColor→(0.17,0.20,0.27)`、`_nightSkyExposure→0.15`、`_gradingExposure[0/1/7/8]→1.32/1.20/1.25/1.32`、背景能量系数 `1+0.30×nightFade→1`、删除月光色叠加；LampPool 恢复单层径向渐隐并移除 `pool_tint`；`LampPoolFloor→0`（或恢复 `factor=tier`）；Spill 恢复固定 0.55/range2.4/(1,0.78,0.52)；WindowLightRules 移除 `OffMinuteForPiece/IsPieceLit` 并恢复 DNL L851 逐格判定；删除 AUD-813。
  - V4c 黄昏参数：三个峰值回 1.0 / 0.72 / 0.97，Sky 两个 smoothstep 回 `0.935→0.982` / `0.945→0.988`；删除 AUD-814。
  - P1a 3 条期望回旧值；`audit_code_geometry.py` 3 条锚点回旧行号。
- **已知取舍**：夜色由「死黑压抑」转为「可读暗蓝」，压抑表达减弱（`GetDarknessFactor` 按时间判定，玩法不受影响）；黄昏天空更干净、更暖亮，压城感略降（既定 C1 取舍）。
- **AUD-702**：所有曝光关键帧仍在 (0.5, 2.0) 内；对比 >1.0、饱和 >1.15 未动。
- **AUD-412 未破**：窗芯共享材质身份未动；若未来要做玻璃芯明暗，须先改 AUD-412（需批准）。
- **性能**：dc/prim/vram 与 V3/V4b 持平，frame 中位优于 V3；dc 余量仅 2 格，后续任何新增可见批次会立即触线。

---

## 8. 收口只读复跑 · 逐命令实际读数

> 环境：PowerShell 7，仓库根；dotnet / Godot 命令均前置 `$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"`、`$env:PATH="$env:DOTNET_ROOT;$env:PATH"`，Godot 另设 `$env:GODOT_BIN`；构建与测试串行。日志全部在 `reports/archive/blender-migration/v4d/`。

| # | 命令 | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild --nologo` | **0 错 / 30 警**，EXIT=0 | `build.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | **已通过 784 / 总计 784，失败 0**（313 ms），EXIT=0 | `xunit.log` |
| 3 | gdUnit4Net 热缓存 `dotnet test tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj --nologo` | **4 / 4，失败 0**（927 ms），EXIT=0 | `gdunit4.log` |
| 4 | `python art/tools/check_no_code_geom.py` | **CHECK_NO_CODE_GEOM_PASS files=1 hits=1 baseline=1** | `check_no_code_geom.log` |
| 5 | `python art/tools/audit_code_geometry.py --check` | **CHECK_CODE_GEOM_V2_PASS content_sites=8 baseline=8**；0 stale / 0 unclassified | `audit_code_geometry.log` |
| 6 | `python tools/check_local_paths.py` | **CHECK_LOCAL_PATHS_PASS files=2665** | `check_local_paths.log` |
| 7 | `godot --headless --path . --quit-after 30000` | **SPIKE_BUILT nodes=1818**；**SPIKE_PASS built=1818 waypoints=5 walked=101.4m time=15.7s on_floor=True**；**DORM2F_WALK waypoints=4/4 fell=False**；**P1A_PASS checks=1332**；EXIT=0（既有噪声 2 条 ERROR：`Node not found: "Camera3D"` / FirstPersonController NRE，各批均有） | `spike.log` |
| 8 | `godot --headless --path . -- --audit` | **SCENE_AUDIT_PASS checks=235 na=1 failures=0 groups=48/48 unimplemented=0**，EXIT=0 | `audit.log` |
| 9 | `& $godot --path . --resolution 1564x1021 -- --p22-perf --quality=Medium` ×3（每轮前静置 25 s；`--` 必须有） | frame 25.77 / 24.75 / 24.31（中位 24.75）；dc 696 / 697 / 697；prim 897,146 / 898,549 / 898,549；vram 1758 ×3 | `p22-perf-1.log`、`p22-perf-2.log`、`p22-perf-3.log` |
| 10 | 临时截图脚本 `godot --path . --resolution 1564x1021 -- --v4d-shot --quality=Medium` | 6 机位全部 `err=Ok`；`V4D_DONE state=Playing minute=1290`；采用 01:04 版 | `shot.log`（01:04，最终采用）；`shot-run2.log`、`shot-run3.log`、`shot-dbg.log`（自然沉降复跑，未采用，留档佐证敏感性） |
| 11 | PIL 量化（同 V4a/V4c 口径） | 见 §4.2 | `quant-after.txt` |
| 12 | 清理后重编译 `dotnet build ... -t:Rebuild` | **0 错 / 30 警** | `build-after-cleanup.log` |
| 13 | 清理后 `--audit` 复跑 | **checks=235 na=1 failures=0 groups=48/48 unimplemented=0** | `audit-after-cleanup.log` |

### 8.1 AUD-813 / AUD-814 齐全性核验

源码 `devtools/Audit/SceneWiringAudit.cs`（只读）：

- **AUD-813**：注释起 L1972，`Check(...)` 判定行 **L1997**（`AuditLighting()` 内，AUD-495 之后）。
- **AUD-814**：注释起 L2006，`Check(...)` 判定行 **L2030**（紧接 AUD-813 之后）。
- 两条均在同一审计链内挂载；`checks=235` 与「V4b 234 + V4c 1」相符。**均在位且已挂载。**

---

## 9. 产物与清理确认

### 9.1 产物（`reports/archive/blender-migration/v4d/`）

- `after/`：`06-teaching-facade-0900.png`、`09-plaza-terrazzo-0900.png`、`14-dusk-handoff-1800.png`、`15-mainblock-night-2130.png`、`16-dorm-night-2130.png`、`17-gate-night-2130.png`（6 张，1564×1021）。
- `quant-after.txt`：6 机位 PIL 量化（mean / dark<16 / dark<32 / bright≥200 / sky·ground 分区 / skydark32）。
- 日志：`build.log`、`xunit.log`、`gdunit4.log`、`check_no_code_geom.log`、`audit_code_geometry.log`、`check_local_paths.log`、`spike.log`、`audit.log`、`p22-perf-1..3.log`、`shot.log`（**01:04 最终采用**）、`shot-run2.log`、`shot-run3.log`、`shot-dbg.log`（自然沉降复跑，未采用）、`build-v4dshot.log`、`build-after-cleanup.log`、`audit-after-cleanup.log`。

### 9.2 清理确认

- 临时脚本 `devtools/V4dShot.cs` **已删除**（未生成 `.uid`，`ls devtools/V4dShot*` 为空）。
- `devtools/DevToolsEntry.cs` 已用改前备份（`%TEMP%\v4d-backup\DevToolsEntry.cs`）还原，**`git diff` = 0 行**。
- 删除后重编译：**0 错 / 30 警**（`build-after-cleanup.log`）；`--audit` 复跑 = **checks=235 na=1 failures=0 groups=48/48 unimplemented=0**。
- **无残留 Godot 进程**（`Get-Process *odot*` 计数 0）。
- `git status --porcelain`：工单开始 **237 行** → 交付 **239 行**（+1 为新增未跟踪目录 `reports/archive/blender-migration/v4d/`，+1 为本报告 `V4-final-summary.md`；png/log 按既有 `.gitignore` 覆盖）。既有 B0–B6 / V1–V4c 改动原样保留，未 reset / checkout / clean / stash，未 commit / 未 push。
- 备份：`%TEMP%\v4b-backup\`（7 件）、`%TEMP%\v4c-backup\`（6 件）、`%TEMP%\v4d-backup\DevToolsEntry.cs`（本批临时入口备份）。

---

## 10. 未解决风险

1. **dc 余量仅 2 格**（697 / 699）：后续任何新增可见批次都会立即触线。
2. **15/17 地面暗部未稳定达 <40%**：需主 Agent 在 V4b §7 的 A/B/C 方案中决策（抬 ambient / 抬灯池地板 / 天空增量换地面增量），并同步 AUD-813 或新增断言。
3. **地面反射 / 窗芯分级 / 室内窗帘纵深**三项受「不新增可见节点 / AUD-412」硬约束阻塞，需另立设计并同步审计。
4. **跨批取证口径差异**：若后续批次要与 V4a/V4b 原图比较，须统一静置 / 收敛口径。
5. **工作区未提交**：V4 全部改动与本收口报告处于未提交状态，是否提交需主 Agent 决策。

---

*V4 收口为只读复跑 + 复核 + 汇总，未改动任何仓库既有文件（除新增本报告与 v4d/ 日志 / 截图）；临时 devtools 脚本已删除、入口已还原；工作区保持未提交状态。*
