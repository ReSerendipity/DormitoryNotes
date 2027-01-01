# V5 收口总验收报告（只读复跑 + 汇总，V5a–V5d）

> **后续更新（2026-12-27，V8b）**：本文中「真实背板在 `cant_shell_trim`、被 AUD-808 精确锁 `trimTris == 4632`」的表述已被回收取代——旧 `sign_board_outer/inner` 已移除，AUD-808 精确锁更新为 **trim 4,588 tris**、trim 世界 AABB 西界 10.92→**10.913**（`wall` 1,320 / `counter` 1,368 等其余断言不变）；详见 [V8-canteen-sign.md](V8-canteen-sign.md) §12。本文历史读数保持原样，不改写。

> 日期：2026-12-26 ｜ 仓库：`C:/Users/<user>/repo/DormitoryNotes` ｜ 分支 `main` ｜ HEAD `b911afa`
> 状态：**DONE（V5a–V5d 全部收口；本次只读复跑实测读数全过，四条红线全过）**
> 口径提醒：**本批为只读复跑 + 汇总**。未改任何产品代码 / 资产 / 审计断言 / 测试 / 既有报告正文；只新增本报告与 `reports/archive/blender-migration/v5-final/`（日志）。未 commit / 未 push。
> 环境：PowerShell 7；`$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"`；Godot 4.7.2 mono（`Godot_v4.7.2-stable_mono_win64_console.exe`，路径属本机、不在入库文本展开）。
> 日志全部在 `reports/archive/blender-migration/v5-final/`（`.log` 被 `.gitignore:53 reports/**/*.log` 覆盖，不入库）。

---

## 1. 状态与结论

**一句话**：V5a（只读侦察/提案）→ V5b（英雄资产 6 GLB）→ V5c（街道家具 5 GLB）→ V5d（标牌字形 2 牌 + 顶点色墨）四批均已收口；本次在 HEAD `b911afa` 上只读复跑 build / xUnit / gdUnit4Net / 三静态 / spike / audit / perf ×3，**实测读数全部命中期望，四条性能红线全部通过**，无一项 FAIL。

---

## 2. 本次复跑读数表

| # | 命令 | 实际读数 | 期望 | 日志 |
|---|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild --nologo` | **0 错 / 30 警**，EXIT=0 | 0 错 / 30 警 | `build.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | **已通过 784 / 总计 784，失败 0**（402 ms），EXIT=0 | 784/784 | `xunit.log` |
| 3 | gdUnit4Net（热缓存，`GODOT_BIN` 已设） | **4 / 4，失败 0**（867 ms），EXIT=0（无导入超时） | 4/4 | `gdunit4.log` |
| 4 | `python art/tools/check_no_code_geom.py` | **CHECK_NO_CODE_GEOM_PASS files=1 hits=1 baseline=1**，EXIT=0 | PASS | `check_no_code_geom.log` |
| 5 | `python art/tools/audit_code_geometry.py --check` | **CHECK_CODE_GEOM_V2_PASS content_sites=8 baseline=8**（0 stale / 0 unclassified），EXIT=0 | PASS | `audit_code_geometry.log` |
| 6 | `python tools/check_local_paths.py` | **CHECK_LOCAL_PATHS_PASS files=2840**，EXIT=0 | PASS files=2840 | `check_local_paths.log` |
| 7 | `godot --headless --path . --quit-after 30000` | **SPIKE_BUILT nodes=1818**；**SPIKE_PASS built=1818 waypoints=5 walked=101.4m on_floor=True**；**DORM2F_WALK waypoints=4/4 fell=False**；**P1A_PASS checks=1332**，EXIT=0 | 全部命中 | `spike.log` |
| 8 | `godot --headless --path . -- --audit` | **SCENE_AUDIT_PASS checks=239 na=1 failures=0 groups=48/48 unimplemented=0**，EXIT=0 | 239 / 0 失败 | `audit.log` |
| 9 | `& $godot --path . --resolution 1564x1021 -- --p22-perf --quality=Medium` ×3（每轮前静置 25 s、GUI 前台） | frame_ms **25.92 / 25.84 / 24.25（中位 25.84）**；dc **691 / 691 / 692**；prim **914,316 / 914,316 / 915,719**；vram **1758 ×3** | 见 §4 红线 | `p22-perf-1.log`、`p22-perf-2.log`、`p22-perf-3.log` |

- **期望逐项核对**：#1–#9 全部命中，无偏差、无跳过、无「绕口径」。
- **注**：`spike.log` 尾部含既有噪声栈（`FirstPersonController` NRE / `Node not found: "Camera3D"`），为各批一致的既有噪声，不影响 `SPIKE_EXIT=0` 与判定行；`gdunit4.log` 头部含 gdUnit4 关于「测试工程与主工程共有 110 文件」的固定提示，非错误。

---

## 3. V5a–V5d 逐批摘要表

| 批次 | 提交 | 改动 GLB 数与总 tris 前→后 | 新增 AUD | 关键偏离与受阻 | 各批报告 |
|---|---|---|---|---|---|
| **V5a** 只读侦察 + 提案 | `ed809a7` | 0 改动（只读解析 33 个 GLB） | — | 提出 A 教室 5 件 / B 南门 2 套件 / C 街道家具 / D 标牌字形；**Q1 采 B**（Label3D `Visible=false` + 字形并入既有 GLB）；明确不推荐树 / 伞面 / 新贴图 | [V5a-hero-recon.md](V5a-hero-recon.md) |
| **V5b** 英雄资产升级 | `3c8e238` | **6 个 GLB**（工单写 7，实为 6——水杯/伞杆同属一份 GLB）：**2,272 → 7,348 tris（+5,076）**；水杯 92→320、伞杆 60→224、作业本 176→376、讲台 548→1,132、黑板 396→792、名碑 460→1,472、门柱 716→1,404、灯头 324→628、石作 4×12→4×324 | **AUD-816**（236→237） | 名碑内沿线脚**只做 +Z 主视面与中段**（控 tris ≤1,600，背面未做）；按决策走**材质路线 A**（只用几何，零新贴图/零顶点色/不改 C# 材质，`images=0`）；gdUnit4 前两次 Godot 导入超时（环境内存压力，第三次通过）；`pages` 局部 x 0.286→0.2865（Δ0.0005） | [V5b-hero-assets.md](V5b-hero-assets.md) |
| **V5c** 街道家具轮廓升级 | `9c6ce1a` | **5 个 GLB**：**13,572 → 17,422 tris（+3,850）**；长椅 2,160→3,000、垃圾桶 1,392→2,038、路灯 1,012→1,468、旗杆 5,124→6,276、空调 3,884→4,640 | **AUD-817**（237→238） | **after 重拍一次**（构图纠正：01 改东南向、02 退到 6.8 m，属对「只跑一次」的一次偏离，如实记录）；01/02 定稿仍有前景遮挡；长椅 `BenchWood` 局部微缩 Δy 0.0006 / Δz 0.0005（不胀盒）；**生成脚本来源与工单猜测不符并已核实更正**（`ac_unit` 来自 `build_dorm_real_s51.py`，垃圾桶/路灯来自 `build_props_real_s55.py`） | [V5c-street-furniture.md](V5c-street-furniture.md) |
| **V5d** 标牌字形实体化 | `b911afa` | **2 个 GLB**：`phone_booth` 5,216→7,718（+2,502，招牌板 188→2,690）；`facade_name_plaques` 36→3,116（+3,080，宿舍匾 12→3,092）；**合计 +5,582** | **AUD-818**（238→239） | **落地 2 牌**（公共电话凹刻 4 字、宿舍楼凹刻 3 字）+ 顶点色墨对比度修复（白底 `VertexColorUseAsAlbedo`）；**受阻 3 牌**（食堂打饭 / 第一中学 / 早餐窗口）；perf 轨迹 27.61（触线）→ 25.56（重启后）→ **24.28**（对比度修复后）；板底色相偏差留遗留 | [V5d-sign-glyphs.md](V5d-sign-glyphs.md) |

---

## 4. 累计账

### 4.1 审计链

**236 → 237（V5b，AUD-816）→ 238（V5c，AUD-817）→ 239（V5d，AUD-818）**。本次 `--audit` 实测 **checks=239 na=1 failures=0 groups=48/48 unimplemented=0**；`na=1` 恒为 AUD-582（永久 NA），自 V2 起不变。三条新断言均只增不改、已在 `devtools/Audit/SceneWiringAudit.cs` 内挂载。

### 4.2 GLB 面数累计（V5b–V5d）

| 批次 | GLB 数 | tris 前→后 | 增量 |
|---|---:|---|---:|
| V5b | 6 | 2,272 → 7,348 | **+5,076** |
| V5c | 5 | 13,572 → 17,422 | **+3,850** |
| V5d | 2 | 5,252 → 10,834（5,216+36 → 7,718+3,116） | **+5,582** |
| **合计** | **13** | — | **+14,508** |

（V5d 的 +5,582 = 电话牌 2,502 + 宿舍匾 3,080。）

### 4.3 perf 轨迹表（1564×1021、Medium、GUI 前台、每轮前静置 25 s）

| 阶段 | frame_ms（1/2/3） | 中位 | dc（最大） | prim（最大） | vram | 来源 |
|---|---|---:|---:|---:|---:|---|
| V4e（V4 终态调优后） | 23.46 / 23.40 / 25.48 | **23.46** | 697 | 898,549 | 1758 | `v4e/p22-perf-*.log` |
| V5b | 25.58 / 24.66 / 24.62 | **24.66** | 697 | 900,173 | 1758 | `v5b/p22-perf-*.log` |
| V5c | 26.91 / 24.97 / 25.54 | **25.54** | 695 | 912,958 | 1758 | `v5c/p22-perf-*.log` |
| V5d 重启前 | 27.61 / 27.87 / 26.15 | **27.61** ❌触线 | 691 | 914,316 | 1758 | `v5d/p22-perf-*.log` |
| V5d 重启后 | 25.97 / 25.56 / 24.36 | **25.56** | 692 | 915,719 | 1758 | `v5d/p22-perf-postboot-*.log` |
| V5d 对比度修复后 | 23.53 / 24.28 / 24.53 | **24.28** | 692 | 915,719 | 1758 | `v5d/p22-perf-contrast2-*.log` |
| **本次复跑** | 25.92 / 25.84 / 24.25 | **25.84** | 692 | 915,719 | 1758 | `v5-final/p22-perf-*.log` |

- V5d 重启前触线读数已用「机器重启后同口径复测」闭环（25.56 ≤ 27.5），判为负载 / 降频环境读数（同期 CPU 1,044 MHz / 负载 93%），非本批改动引入的劣化；两组读数在各批报告中如实并存、未覆盖。
- 本次复跑中位 **25.84 ms**，落在 V5c（25.54）与 V5d 对比度修复后（24.28）之间的既有波动带内，四条红线全过。

### 4.4 四条红线对账（B6 基线：dc 659 / prim 869,673 / vram 1756 MB / frame 中位 24.53 ms）

| 指标 | 红线 | 本次实测 | 相对 B6 增量 | 余量 | 结论 |
|---|---:|---|---:|---:|---|
| dc | ≤ 699 | 最大 **692** | +33 | **7 格** | ✅ 通过 |
| prim | ≤ 1,049,673 | 最大 **915,719** | +46,046 | **133,954** | ✅ 通过 |
| vram | ≤ 1800 MB | **1758 MB** | +2 | **42 MB** | ✅ 通过 |
| frame_ms 中位 | ≤ 27.5 ms | **25.84 ms** | +1.31 ms | **1.66 ms** | ✅ 通过 |

> dc 余量由 V4 期的 2 格回升到 7 格（V5 各批均未新增可见批次 / 灯光节点，dc 稳定在 691–697 区间）；prim 余量仍充足（约红线的 12.8%）；vram 恒 1758 MB（全程 `images=0`，零新贴图）。

---

## 5. 未落地 / 受阻 / 遗留清单（汇总四批）

**V5b**
1. 工单列「7 个 GLB」，实存 **6 个**（水杯与伞杆同属 `classroom_pilot_props_s70.glb`），已按 6 个实现并另册说明，未虚构第 7 个文件。
2. 名碑内沿线脚**只在 +Z 主视面（碑名 Label3D 所在面）与中段做**，背面未做——为把 tris 压在 1,600 上限内的取舍。
3. 按已确认决策走**材质路线 A**：只用几何，零新贴图、零顶点色、不改 C# 材质（`images=0`）；画面提升全部来自轮廓 / 剖面 / 叠级。
4. `nb_pages_mesh` 局部 x 0.286→0.2865（Δ0.0005），远小于 ±5 mm 口径。

**V5c**
5. **after 实拍跑了两次**（首拍 01 被树冠大面积遮挡、02 灯头出画，做一次构图纠正重拍），属对「只跑一次」指令的一次偏离，已如实记录。
6. 01 / 02 定稿仍有前景遮挡（邻近构件 / 既有叶卡），灯杆、灯臂、灯头仍可读；未再重拍。
7. 长椅 `BenchWood` 局部尺寸微缩 Δy 0.0006 / Δz 0.0005（加厚倒角倒角带内缩，不胀盒）。
8. 生成脚本来源与工单猜测不符并已核实更正（`ac_unit` 真正来源是 `build_dorm_real_s51.py`；`build_ac_unit_s41.py` 非来源、未改）。

**V5d**
9. **受阻 3 牌（未动）**：食堂打饭（真实背板在 `cant_shell.glb` 的 `cant_shell_trim`，被 AUD-808 精确锁 `trimTris == 4632`）、第一中学（名碑被 AUD-816 锁 [1300,1600]，仅剩 128 tris 预算，4 字必超）、早餐窗口（套件内无任何既有 mesh 表面到达字面高度 y≈2.15，加底板/字形必胀盒，V2c 已放弃同一子项）。
10. **板底色相偏差（遗留风险）**：白底 VC 路线下板色由顶点色数值还原，电话牌底板偏亮偏冷、宿舍匾比教学/食堂匾偏浅；未做实证色彩校准（需一次专拍 A/B）。
11. **`check_glb` 默认 1500 上限读数**：`facade_name_plaques.glb` 加字后新增一条 `TRIS FAIL`（3,116 > 1500）；显式 `--max-tris 5000` 下仅 PIVOT FAIL（改前已存在）。非门禁项，留档。
12. **`PhoneBooth_Sign` UV 副产**：布尔导出后该 mesh 由无 UV 变为有 UV（无贴图、材质不变，运行期不受影响）。
13. **after 时钟非精确冻结**：两机位实读 `minute=543`（目标 540＝09:00），属轻微时间漂移，仍归 09:00 昼间口径。
14. **重启前 perf 曾触线**（27.61 > 27.5）：已用重启后同口径复测（25.56）闭环，非回归。

---

## 6. git 提交序列

| # | hash | 主题 | 一句话 |
|---|---|---|---|
| 1 | `a10c541` | feat(visual): B0–B6 真实资产替换 + V1–V4e 视觉升级 | V5 系列的开工基线（B0–B6 真模 + V1–V4e 视觉，含全部既有未提交工作） |
| 2 | `ed809a7` | docs(visual): V5a 英雄资产只读侦察与提案 | 只读盘点 33 个 GLB + 提案 A/B/C/D，Q1 定 B 方案 |
| 3 | `8fbe3b2` | chore(reports): 已跟踪报告本机路径脱敏为 `<user>` 占位符 | 修复 `check_local_paths` 门禁（28 个已跟踪报告），与 V5 几何改动无关 |
| 4 | `3c8e238` | feat(visual): V5b 英雄资产升级 | 6 GLB：教室 5 件 + 南门名碑/门柱/灯头/柱础柱帽（AUD-816） |
| 5 | `9c6ce1a` | feat(visual): V5c 街道家具轮廓升级 | 5 GLB：长椅/垃圾桶/路灯/旗杆/空调外机（AUD-817） |
| 6 | `b911afa` | feat(visual): V5d 标牌字形实体化 | 2 牌凹刻字 + 顶点色墨 + 共享白底材质（AUD-818） |

- **本次开工状态**：HEAD `b911afa`、分支 `main`、`git status --porcelain` = **0 行**（干净）。
- **本次交付状态**：`git status --porcelain` = **1 行**（新增未跟踪 `reports/archive/blender-migration/V5-final-summary.md`）；`v5-final/*.log` 被 `.gitignore:53 reports/**/*.log` 忽略，不显示。除此之外无任何改动。
- **未 push 说明**：远程 `origin` = `https://github.com/ReSerendipity/DormitoryNotes.git`，`origin/main` 停在 `9204c70`；本地 `main` 领先 **646 个提交**（含 V5 系列 6 条）。按硬约束**未 commit / 未 push**，全部改动保留在本地工作区与本地提交历史中。
- 全程未使用 `git reset` / `git checkout -- .` / `git clean` / `git stash`。

---

## 7. 清理确认

- **无残留 Godot 进程**：`Get-Process *odot*` 计数 **0**（perf 三轮 GUI 退出后复核）。
- **`devtools/DevToolsEntry.cs` `git diff` = 0 行**（本批为纯只读，从未触碰 devtools 入口）。
- **无临时 devtools 脚本残留**：`devtools/V5*Shot*` 匹配数 **0**（本批未新建任何临时脚本）。
- 本批新增可入库文本仅 `reports/archive/blender-migration/V5-final-summary.md` 一份；日志目录 `reports/archive/blender-migration/v5-final/` 内 12 份 `.log` 均被 gitignore 覆盖。
- 本报告正文内本机路径一律写作 `C:/Users/<user>/repo/DormitoryNotes` 占位符（`check_local_paths` 只放行 `<user>`）。

---

## 8. 建议的后续可选事项（不承诺、不执行）

1. **板底色相校准专拍 A/B**：白底 VC 路线下电话牌偏冷、宿舍匾偏浅，目前仅定性目视。建议用同一机位对「VC 板 vs 原共享材质板」做一次专拍 A/B，才能定量给出校准系数（对应 V5d §7-4 遗留）。
2. **受阻 3 牌另批决策**：①食堂打饭需先解锁 / 重划 AUD-808 对 `cant_shell_trim` 的精确 tris 锁，或改用独立背板节点；②第一中学需在 AUD-816 的 [1300,1600] 预算内腾挪（如削名碑其它细节）或另立包络放宽审批；③早餐窗口需先解决「无既有 surface 到达字面高度」的包络问题（V2c 已放弃同一子项）。
3. **是否做 High 档 / 真机复验**：本批及各批一律沿用 `--quality=Medium` 口径，未做 High 档对照；若验收要求高画质档位或真机帧率，需另立口径与基线（当前机器内存吃紧、易触发导入超时与环境性 perf 触线）。
4. **树升级仍是最重的未做项**：冠层升级 prim 乘数最大（预估 +26k～44k），须先批预算并锁定「同 kit、保 7 mesh 名与 2 surface、材质名含 pine/leaf」的结构口径，否则会破坏 `V1Environment.FindKitMesh` 接线与 AUD-803。

---

## 9. 口径声明

*本报表述均以归档日志 / 实测为依据；凡未达 / FAIL 均如实记录。本次只读复跑未改动任何仓库既有文件（除新增本报告与 `v5-final/` 日志），未 commit / 未 push；V5a–V5d 的偏离、受阻与遗留项均按各批报告原样汇总，未修饰为全绿。*
