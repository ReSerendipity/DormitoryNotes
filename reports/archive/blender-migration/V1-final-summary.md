# V1 视觉升级「V1 总收口」报告（V1a–V1e）

> 日期：2026-12-25 ｜ 仓库：C:/Users/<user>/repo/DormitoryNotes ｜ 分支 `main` ｜ HEAD `634a3d8`
> 状态：**DONE（终态门禁复跑全绿；工作区未 commit / 未 push）**
> 口径提醒：**门禁通过 ≠ 画面完成**。本批只做收口（终态门禁复跑 + 汇总），未改任何产品代码/资产/审计断言，未新建临时工具；V1 交付的是环境底层（外围/绿带/树阵/街具/湖岸），中景密度、立面、地面、光照层次仍是后续范围。
> 本批改动仅限：新增本报告 + `reports/archive/blender-migration/v1final/` 终态门禁日志。

---

## 0. 摘要

- **五批一句话**：V1a 打破围墙外纯色虚空（远景地形/楼群/树线）；V1b 南墙内侧墙根出现连续绿带；V1c 五片点名空草坪空格占比 78.7%→23.6%（达标 ≤30%）；V1d 街具与停车场绿化落位（含返工 #1 修 3 处截图证据）；V1e 湖岸由秃变丰富（芦苇/卵石/花/草），花丛按预案 3 色降 2 色。
- **终态读数**（1564×1021 固定窗口、Medium、GUI 前台）：dc **698 / 697 / 697**（最大 698）、prim **884,973 / 883,570 / 883,570**、vram **1757 MB**、frame_ms **23.91 / 26.41 / 26.51**（中位 **26.41 ms**）。
- **审计**：`SCENE_AUDIT_PASS checks=226 na=1 failures=0 groups=48/48 unimplemented=0`；静态三项 PASS（content_sites=8 baseline=8、check_no_code_geom files=1 hits=1 baseline=1、check_local_paths files=2665）。
- **V1 总红线（相对 B6）全过但 dc 触顶无余量**：dc 698 ≤ 699（+39 / +40，仅剩 1 格）；prim +15,300 ≤ +180k；vram 1757 ≤ 1800；frame 中位 26.41 ≤ 27.5。
- **主要遗留**：dc 无余量（V2+ 需合批/复用或重估）；Bike_B / Shrub_B / Yellow 花未上屏；全部 CastShadow Off；静态摆放账依赖；12/13 画幅内无湖；测量口径敏感；工作区未提交。

---

## 1. 五批总表

| 批次 | 主题 | 资产 GLB（mesh/tris） | 节点组 / 批次数 | 主要实例数 | AUD | checks | perf（dc / prim / vram / frame 中位） | 报告 |
|---|---|---|---|---|---|---|---|---|
| V1a | 外围地形 + 远景层 | `site/v1_outer_backdrop_s73.glb`（6 / 3,428） | `Campus/V1_Backdrop` / 6 节点（1 MeshInstance3D + 5 MultiMesh） | 138（楼 18 + 远景树 120） | AUD-801 | 222 | 665 / 875,125 / 1757 / 24.52 | [V1a-outer-backdrop.md](V1a-outer-backdrop.md) |
| V1b | 墙根绿带 + 边界树篱 | `veg/v1_hedge_kit_s74.glb`（5 / 780） | `Campus/V1_Boundary` / 5 MultiMesh | 120（绿篱 81 + 灌木 39） | AUD-802 | 223 | 670 / 875,905 / 1757 / 23.04 | [V1b-boundary-green.md](V1b-boundary-green.md) |
| V1c | 校内树阵 + 三层绿化 | `veg/v1_tree_kit_s75.glb`（7 / 5,088） | `Campus/V1_Trees` / 9 MultiMesh | 195（乔木 58 + 灌木 72 + 树池 18 + 树线 47） | AUD-803 | 224 | max 683 / max 882,537 / 1757 / 26.06 | [V1c-campus-trees.md](V1c-campus-trees.md) |
| V1d | 街具生活道具 + 停车场绿化 | `prop/v1_street_kit_s76.glb`（10 / 1,092） | `Campus/V1_Street` / 12 MultiMesh | 98（单车 14、车架 4、车棚 2、宣传栏 3、横幅 6、路桩 16、垃圾箱 6、配电箱 3、货箱 12、停车树 10、树池 10、灌木 12） | AUD-804 | 225 | 692 / 883,038 / 1757 / 26.23（均为返工 #1 后） | [V1d-street-life.md](V1d-street-life.md) |
| V1e | 湖岸 + 草坪地被 | `veg/v1_shore_kit_s77.glb`（3 / 412） | `Campus/V1_Shore` / 5 MultiMesh | 264（芦苇 68 + 卵石 47 + 花 34 + 草 115） | AUD-805 | 226 | max 698 / max 884,973 / 1757 / 25.38 | [V1e-shore-detail.md](V1e-shore-detail.md) |

- **V1 新增合计**：实例 **815** 个；MultiMeshInstance3D **36** 个 + 地形 MeshInstance3D 1 个（共 37 个批次节点）；5 个节点组（Backdrop / Boundary / Trees / Street / Shore）。
- 每批 `BuiltCount` 均不变（`SPIKE_BUILT nodes=1818`）；碰撞表全部为空 `{"units":"m","boxes":[]}`；images/textures/animations/skins/cameras/lights 均为 0。

---

## 2. 性能轨迹（B6 → 终态复跑）

固定口径：`--resolution 1564x1021 --quality=Medium`、GUI 前台空闲、Godot 4.7.2 mono；每格为三次读数。

| 阶段 | dc | prim | vram_mb | frame_ms（1/2/3） | frame 中位 | 来源 |
|---|---|---|---|---|---|---|
| B6 基线 | 659 / 659 / 658 | 869,673 / 869,673 / 868,270 | 1756 | 24.52 / 24.53 / 25.47 | 24.53 | `b6/final-p22-perf-1..3.log` |
| V1a | 665 / 665 / 665 | 875,125 ×3 | 1757 | 25.05 / 24.52 / 23.43 | 24.52 | `v1a/p22-perf-1..3.log` |
| V1b | 670 ×3 | 875,905 ×3 | 1757 | 23.58 / 22.66 / 23.04 | 23.04 | `v1b/p22-perf-1..3.log` |
| V1c | 683 / 682 / 682 | 882,537 / 881,134 / 881,134 | 1757 | 23.80 / 26.06 / 26.32 | 26.06 | `v1c/p22-perf-1..3.log` |
| V1d 首轮 | 693 / 693 / 692 | 884,441 / 884,441 / 883,038 | 1757 | 24.11 / 26.19 / 26.21 | 26.19 | `v1d/p22-perf-1..3.log` |
| V1d 返工 #1 | 692 ×3 | 883,038 ×3 | 1757 | 26.23 / 26.24 / 26.21 | 26.23 | `v1d/rew1-p22-perf-1..3.log` |
| V1e 3 色（废弃） | 699 / 698 / 698 | 885,021 / 883,618 / 883,618 | —（预算表未单列） | 24.39 / 26.26 / 26.06 | 26.06 | `v1e/budget.md` |
| V1e 最终（2 色） | 698 / 697 / 698 | 884,973 / 883,570 / 884,973 | 1757 | 24.52 / 25.38 / 25.79 | 25.38 | `v1e/p22-perf-1..3.log` |
| **终态复跑** | **698 / 697 / 697** | **884,973 / 883,570 / 883,570** | **1757** | **23.91 / 26.41 / 26.51** | **26.41** | `v1final/p22-perf-1..3.log` |

- dc 增量链：B6 659 → V1a 665（+6）→ V1b 670（+5）→ V1c 683（+13）→ V1d rew1 692（+9）→ V1e/终态 698（+6），累计 **+39**（红线 +40）。
- 读数波动（如实）：dc 有 ±1 抖动（V1d 同代码曾见 692/693/694）；prim 同代码可差约 ±1,403（V1c 882,537 vs 881,134），系视锥裁剪/时钟采样差异，故红线对账一律取**最大读数**。
- 3 色方案命中「dc ≥699 即砍色」预案条件（最大读数 699）后被废弃，未进入终态。

---

## 3. 终态门禁逐项读数（本批实际命令输出）

环境：PowerShell 7，仓库根；`$env:DOTNET_ROOT="$env:USERPROFILE/.dotnet"`、`PATH` 前置；Godot `~/.todo` 无关——使用 `%USERPROFILE%/TODO/tools/godot-4.7.2-mono/.../Godot_v4.7.2-stable_mono_win64_console.exe`。全部日志在 `reports/archive/blender-migration/v1final/`。

| # | 命令 | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild --nologo` | **0 个错误 / 30 个警告**（5.35s） | `rebuild.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | **已通过 772 / 总计 772，失败 0** | `xunit.log` |
| 3 | gdUnit4Net **冷缓存首跑**（先把 `tests/Integration/.godot/gdunit4/*.zip`+`*.lock` 移到 `%TEMP%\v1final_gdunit4_cache_20261225_041251`） | **4 / 4，失败 0**（923 ms） | `gdunit4-cold.log` |
| 4 | gdUnit4Net **热缓存重跑** | **4 / 4，失败 0**（878 ms） | `gdunit4.log` |
| 5 | `python art/tools/check_no_code_geom.py` | **CHECK_NO_CODE_GEOM_PASS files=1 hits=1 baseline=1** | `check_no_code_geom.log` |
| 6 | `python art/tools/audit_code_geometry.py --check` | **CHECK_CODE_GEOM_V2_PASS content_sites=8 baseline=8**（扫描 79 = collision_aux 66 + 内容 8 + excluded_infra 5；0 stale / 0 unclassified） | `audit_code_geometry.log` |
| 7 | `python tools/check_local_paths.py` | **CHECK_LOCAL_PATHS_PASS files=2665** | `check_local_paths.log` |
| 8 | `godot --headless --path . --quit-after 30000` | `SPIKE_BUILT nodes=1818`；`SPIKE_PASS built=1818 waypoints=5 walked=101.4m on_floor=True`；`DORM2F_WALK waypoints=4/4 fell=False`；`P1A_PASS checks=1332`；既有噪声 2 条 ERROR：`Node not found: "Camera3D"`（P1fStepWalker）与 `FirstPersonController._Ready()` NRE（各批 spike 日志均存在，非本批引入；P1A 仍 PASS） | `spike.log` |
| 9 | `godot --headless --path . -- --audit` | **SCENE_AUDIT_PASS checks=226 na=1 failures=0 groups=48/48 unimplemented=0** | `audit.log` |
| 10 | `godot --path . --resolution 1564x1021 -- --p22-perf --quality=Medium` ×3 | frame 23.91 / 26.41 / 26.51（中位 26.41）；dc 698 / 697 / 697（最大 698）；prim 884,973 / 883,570 / 883,570；vram 1757 | `p22-perf-1/2/3.log` |
| 11 | 资产门禁（前批已跑，本批复核日志在案） | V1a PIVOT FAIL（多件套件预期）；V1b/V1d/V1e RESULT PASS；V1c PIVOT FAIL（预期） | `v1a..v1e/check_glb.log` |

- 冷缓存口径声明：只移走 gdUnit4 归档（zip/lock），**未清 Godot imported/mono 全量缓存**，不写「全冷」；两份日志都归档。
- `--audit` 通过的项不逐条打印（`Check()` 只打印失败），AUD-805 由 checks 总数 226 佐证。

---

## 4. V1 总红线对账（相对 B6：659 / 869,673 / 1756 / 帧中位 24.53）

| 指标 | 红线 | 终态实测 | 相对 B6 增量 | 结论 |
|---|---:|---|---:|---|
| dc | ≤ +40（总 ≤ 699） | 最大 **698**（中位 697） | **+39** | **过线但触顶**：只剩 1 格余量；历史峰值 699（V1e 3 色废弃方案）；±1 抖动随时可能触 699；**无余量，禁止再新增独立可见批次** |
| prim | ≤ +180k（总 ≤ 1,049,673） | 最大 884,973 | +15,300 | **通过**：约为红线的 8.5%，余量充足（同代码 prim 本身有 ±1.4k 视锥波动） |
| vram | ≤ 1800 MB | 1757 MB | +1 | **通过**：余量 43 MB；整个 V1 期间稳定 1757 |
| frame_ms 中位 | ≤ 27.5 ms | **26.41 ms** | +1.88 ms | **通过**：余量 1.09 ms；注意高负载下 worst 达 29–30 ms（终态 p1 worst 30.09 ms），工单口径为中位 |

> 结论：四条红线全部满足，但 dc 是**贴线通过**；V1 收口后的 dc 结构性地只剩 1 格，属后续规划必须处理的硬约束。

---

## 5. 审计链（AUD-801 → AUD-805，checks 222 → 226）

| AUD | 归属 | 一句话说明 |
|---|---|---|
| AUD-801 | V1a | `Campus/V1_Backdrop` 组存在、6 节点齐备、组内零碰撞、地形 ArrayMesh 挂共享材质且 `CastShadow=Off` |
| AUD-802 | V1b | `Campus/V1_Boundary` 组在树、5 个 MultiMesh 齐备、零碰撞、逐表面共享材质、`CastShadow=Off`、实例数区间 |
| AUD-803 | V1c | `Campus/V1_Trees` 组在树、9 个 MultiMesh 齐备、零碰撞、共享材质、全 Off、实例数与树/灌最小间距（静态摆放账实算） |
| AUD-804 | V1d | `Campus/V1_Street` 组在树、12 个 MultiMesh 齐备、零碰撞、共享材质、全 Off、12 类实例数区间与跨批净距 |
| AUD-805 | V1e | `Campus/V1_Shore` 组在树、5 个 MultiMesh 齐备、零碰撞、共享材质、全 Off、实例数区间与自/跨类净距（静态账实算） |

- checks 链：B6 221 → V1a **222** → V1b **223** → V1c **224** → V1d **225** → V1e/终态 **226**；`na=1`（AUD-582 三档后处理永久 NA）、`failures=0`、`groups=48/48`、`unimplemented=0`。
- 静态：`content_sites=8 baseline=8`（扫描 79，0 stale / 0 unclassified）；`check_no_code_geom files=1 hits=1 baseline=1`；`check_local_paths files=2665`。
- `src/CampusSpike.cs` 行数全程 8,762（终态复核 `wc -l` = 8762）；`devtools/DevToolsEntry.cs` diff 为空。

---

## 6. 截图证据索引

before = `reports/archive/blender-migration/final-tour/` 原图（**未改动**，mtime 仍为 2026-12-24 15:04–15:05）；after = 各批 `v1*/after/`。

| 批次 | after 目录 | 张数 | 覆盖机位 |
|---|---|---:|---|
| V1a | `reports/archive/blender-migration/v1a/after/` | 4 | 01 / 03 / 12 / 13（修正相机口径后重拍：原复用玩家相机 FOV=50，改为独立相机 FOV=70，与 final-tour 对齐；见 `shot-f68-investigation.log`） |
| V1b | `reports/archive/blender-migration/v1b/after/` | 8 | 01 / 03 / 07 / 09 / 12 / 13 + 墙线补拍 `v1b-wall-line-0900` + 缺口补拍 `v1b-gap-0900` |
| V1c | `reports/archive/blender-migration/v1c/after/` | 8 | 06 / 01 / 04 / 07 / 09 / 10 / 12 / 13 |
| V1d | `reports/archive/blender-migration/v1d/after/` | 8 | 01 / 04 / 07 / 09 / 12 / 13 / 18（停车场绿岛）/ 19（单车棚近景，返工 #1 新增） |
| V1e | `reports/archive/blender-migration/v1e/after/` | 5 | 10 / 11 / 09 / 12 / 13 |

**已知限制 / 以哪张为准**：

1. **V1c 10 号有 NPC 路人占左前景**（已目视核验 `v1c/after/10-lake-wide-1300.png`）；湖景干净版**以 V1e 的 `10-lake-wide-1300.png` 为准**（已目视核验无人物）。
2. **V1d 18 号只拍中央绿岛**（树/树池/灌木/车位）；车棚/车架/单车**以 19 号 `19-bike-shelter-0900.png` 为准**（返工 #1 专用近景）。
3. **V1e 12/13 画幅内无湖**（沿用 fixed 机位，与 before 同口径）；湖岸丰富度**由 10/11 号核验**，12/13 只能佐证草坪绿量。
4. V1b 外侧（W/E/N）墙脚绿带在既有鸟瞰机位被墙身遮挡，存在感弱；V1a 03 号南门中轴信息密度偏低。

---

## 7. 偏离与降级汇总（全部如实，前批报告已各自记录）

- **CustomAabb 口径**：工单建议并入 `campusFoliageBounds`/并集；V1b 实测该盒容不下强制摆放（整批被剔除），改用 `V1BoundaryAabb`（并集最小外接）；V1c 实测并集使 dc 683→695 超预算，改用**每批实例实际包围盒**（含 2m 余量）；V1d/V1e 沿用实际盒。功能等价、字面不同。
- **V1c 4 条**：① CustomAabb 用实例实际盒（并集 695 超标）；② 近景树统一 `CastShadow=Off`（工单为「可开」授权而非强制；关投影变体实测 dc 无变化）；③ 占用点按源码公式重建（headless 下 MMI `GetInstanceTransform()` 恒零，GUI 与 headless 布局差 1 棵）；④ 新增只读静态摆放账字段供审计/探针实算。
- **V1d**：动手前 Σsurface 16 > 预算 10，首轮 dc=694 超 693 后合并两批（去 `Bikes_B`/`Shrubs_B`，Σsurface→13）；宣传栏第 3 座因让位落在停车场北缘 (22,-36.2)；第二组车棚/车架/单车落食堂西南侧；`check_glb` PIVOT 实际 PASS（逐件归一化，与工单「多件 FAIL」预期不同，如实记）；dc ±1 抖动。**返工 #1** 修 3 处截图证据：宣传栏 (26,-63)→(20,-55) 解 09 挡镜、12/13 关雾「世界 env + 相机级 Environment」双保险重拍、加拍 19 号单车棚近景；生产代码唯一改动即宣传栏锚点一行。
- **V1e**：花丛 3 色首测 dc 699 命中预案 → 降 2 色（去 Yellow 节点与账本，Σsurface 6→5，节点 6→5，花总数不变 34）；pebbles 目标 48 实测 47（未强凑）；PIVOT 实际 PASS。
- **V1a**：`check_glb` PIVOT FAIL 为多件套件预期（不写全绿）；该批 gdUnit 仅热缓存（冷缓存口径留待后续，终态本批已补做）；FOV 口径修正后重拍 4 张；运行期探针清理后以归档日志为准。
- **CastShadow 全 Off**：V1 全部 36 个 MultiMesh 批次均为 Off（dc 预算所迫）。
- **gdUnit 冷缓存口径**：本批为「移走 zip/lock 后首跑 4/4 + 热缓存重跑 4/4」，未清 imported/mono 全量缓存，不写「全冷」。
- **check_glb PIVOT 如实记录**：V1a/V1c 为 FAIL（预期），V1b/V1d/V1e 为 PASS（逐件 pivot 归一化）。
- **工作区未提交**：B0–B6 + V1a–V1e 全部改动原样保留（开工时 git status 191 行 porcelain，交付时 192 行 = 原 191 + 本报告新增 1 行；`v1final/*.log` 被 `.gitignore` 覆盖不计）。

---

## 8. 遗留风险与后续建议

1. **dc 无余量（最高优先级）**：终态 698 / 红线 699，历史峰值 699（3 色废弃方案）。V2+ 任何新增独立可见批次都可能立即破线；建议优先「复用既有批次/合批」或正式重估预算，并把 dc 触顶写入 V2 工单前置约束。
2. **Bike_B / Shrub_B / Yellow 花未上屏**：mesh 保留在 GLB（资产门禁不受影响），运行期不实例化；若验收要求全部上屏，当前没有 dc 余量。
3. **全部 CastShadow Off**：近景立体感弱于理想口径；开投影对 dc 的影响已实测（V1c 无变化），如需开投影需单独评估。
4. **静态账本依赖**：headless 无法回读 MMI 实例变换，AUD/探针依赖装配期摆放账；运行期若有人改写实例，账本不会同步（当前无此路径）。
5. **12/13 画幅内无湖**：湖岸鸟瞰只能在 10/11 近景核验；如验收要求鸟瞰直接看湖岸，需要另加机位（超出固定口径）。
6. **测量口径敏感**：`--p22-perf` 必须固定 1564×1021 + Medium + GUI 前台空闲；未固定窗口时 UI 增量约 +27 dc、frame 升至 ~32 ms（V1b 实测）。跨批/跨机对比前先统一分辨率。
7. **截图证据限制**：V1c 10 号有路人（以 V1e 10 号为准）、V1d 18 号不含车棚组（以 19 号为准）、V1e 12/13 无湖。
8. **门禁通过 ≠ 画面完成**：V1 只完成环境底层；中景/近景密度、立面、地面、光照层次仍是后续范围。
9. **工作区未提交**：所有改动（含 B0–B6、V1a–V1e）均为本地未提交状态；本报告与日志也在版本控制之外（`.gitignore`）。是否提交需主 Agent 决策。

---

## 9. 终态清洁核对

- HEAD `634a3d8`、分支 `main`（未变）；未 commit / 未 push。
- `devtools/DevToolsEntry.cs` diff = 0 行；`devtools` 下无 `V1*` 临时文件残留。
- `src/CampusSpike.cs` `wc -l` = **8762**（保持）。
- 无残留 Godot 进程（`Get-Process *odot*` 计数 0）。
- git status porcelain：开工 **191 行** → 交付 **192 行**（+1 为本报告 `V1-final-summary.md` 未跟踪条目；`v1final/*.log` 被 `.gitignore` 的 `reports/**/*.log` 覆盖，不改变计数）。除本报告外无其它新增/改动。
- 受保护范围未动：`src/**`（除既有未提交改动）、`devtools/Audit/SceneWiringAudit.cs`、`assets/**`、`art/**` 均保持原样；`final-tour/` 原图 mtime 未变；V1a–V1e 五份报告与既有日志/截图未改。
- 本批临时件：仅 `%TEMP%\v1final_gdunit4_cache_20261225_041251`（冷缓存备份 zip+lock，保留未删，可供冷缓存复现）；无新建探针/截图工具。
- 本批出现的 spike 噪声（Camera3D、FirstPersonController NRE）经与各批历史 spike 日志比对确认**既有**，非本批引入，且 `P1A_PASS checks=1332` 不受影响。

---

## 10. 本批新增文件清单

- 报告：`reports/archive/blender-migration/V1-final-summary.md`（本文件）
- 日志目录：`reports/archive/blender-migration/v1final/`
  - `rebuild.log`、`xunit.log`
  - `gdunit4-cold.log`、`gdunit4.log`
  - `check_no_code_geom.log`、`audit_code_geometry.log`、`check_local_paths.log`
  - `spike.log`、`audit.log`
  - `p22-perf-1.log`、`p22-perf-2.log`、`p22-perf-3.log`

---

## 11. 交叉核对结论与勘误

**核对结论**：五份前批报告的 perf 行、audit checks、gdUnit 4/4、静态三项读数与各自归档日志**逐项一致**，未发现数字性冲突；B6 基线三次读数（659/659/658、869,673/869,673/868,270、24.52/24.53/25.47）与 `b6/final-p22-perf-*.log` 一致。以下仅为文档性不一致/口径注意，已在本报告中说明，**未回改前批报告**：

1. **V1a 报告头仓库路径为占位符** `C:/Users/<user>/repo/DormitoryNotes`，其余四份均为 `C:/Users/<user>/repo/DormitoryNotes`；数字不受影响。
2. **`v1b/gdunit4-cold.log` 命名含 cold 但实为热缓存**：V1b 报告 §0/§5 已如实声明该批两次运行均未清缓存（第二次 886ms、第一次 954ms）；文件名属历史遗留，本批不改名、不改前批文件。
3. **V1d 报告 §10「after/*.png（7 张）」为返工前清单**：§12.4 与实际目录为 8 张（返工新增 `19-bike-shelter-0900.png`）；清单滞后，非数据错误。
4. **V1e 报告 §11 未提交清单列到 V1d 为止**（写报告时 V1e 自身尚未收口），属措辞性遗漏。
5. **口径注意（非错误）**：B6 三次 dc 为 659/659/658、prim 有 ±1.4k 波动；本报告红线对账统一取**最大读数**（dc 659、prim 869,673）；各批「相对上一批基线」按其报告引用值，未强行拉平。

---

*本报表述均以归档日志/前批报告为依据；凡「触顶」「无余量」「未上屏」「画幅内无湖」等判定均为如实记录，不修饰为全绿。*
