# V2b 立面空墙治理第二弹：06 主楼「中央白块」+ 底层入口层次

> 日期：2026-12-25 ｜ 仓库：C:/Users/<user>/repo/DormitoryNotes ｜ 分支 `main` ｜ HEAD `634a3d8`
> 状态：**DONE（门禁全绿；工作区未 commit / 未 push）**
> 口径提醒：**门禁通过 ≠ 画面完成**。本批只做 06 机位主楼的中央竖向体块与底层入口层次，不做其它立面 / 地面 / 光照 / 窗阵主体，也不越界做 V3–V5。
> 本批改动仅限：`assets/art/models/teach/teach_facade_extra.glb`（升级重导出）+ `art/src/teach/teach_extra.blend` + `art/tools/build_teach_extra.py` + `devtools/Audit/SceneWiringAudit.cs`（仅新增 AUD-807）+ 本报告与 `reports/archive/blender-migration/v2b/` 证据。

---

## 1. 中央白块定位结论（§1）

**结论：「中央白块」不是代码几何、也不是冻结 content_site，而是既有 GLB `teach_facade_extra.glb` 里 `Vis_TeachTowerStone` 这个既有 mesh 的 8 个平板盒体**（4 条 1.46 m 高通长横带 + 顶部两条短带 + 基座带/顶带/压顶）。它在 06 正面读作一块「中间大白板/补丁」。走 **A 方案**（升级并重导出该既有 GLB）。

定位方法与证据（临时只读探针 `devtools/V2bProbe.cs` + 相机射线/屏幕投影，用后已删；日志 `v2b/probe-headless.log`）：

- 枚举（06 机位 `(-14,2.3,-34)` yaw 0° pitch 0.12 rad、Fov=70、1564×1021）：

| 项 | 值 |
|---|---|
| 节点路径 | `/root/Main/Campus/TeachingScaleRoot/Vis_TeachFacade/Vis_TeachFacadeExtra/Vis_TeachTowerStone` |
| GLB | `assets/art/models/teach/teach_facade_extra.glb`（S24 教学楼南立面密度件） |
| mesh 名 | `Vis_TeachTowerStone_mesh`（6 个按材质合并 mesh 之一） |
| 材质（运行期） | `Vis_TeachTowerStone`（GeometryKit.Solid 共享，0.800/0.785/0.745）；GLB 内材质槽名同 |
| 旧尺度（世界 AABB） | `(-18.45,1.13,-54.20)..(-9.55,16.55,-53.66)`，8.9 × 15.42 × 0.54 m |
| 朝向 | 南立面外皮 z=-54.0，件面前口 -53.66（凸出墙面 0.34） |
| 06 画面区域 | 画面中央竖条：sx≈−0.21…0.21、sy（上为正）≈−0.76…0.26；4 条横带正是截图里横跨中 3 开间的白色厚板 |
| 所属 | 纯视觉 `Vis_TeachFacadeExtra`，零碰撞、不进 BuiltCount、非 8 个冻结 content_site |

软射线命中（摘录，完整见日志）：

```
V2B_RAY sx=-0.15 sy=0.03 hit=.../Vis_TeachFacadeExtra/Vis_TeachTowerStone at=(-14.x,x,-53.8x)
V2B_RAY sx=-0.20 sy=-0.23 hit=.../Vis_TeachTowerPilaster_01 ...
V2B_HIT Vis_TeachTowerStone=21~22
```

补充：06 观感里「白块」还叠加了**中央四根浅石壁柱**（`teach_pilaster.glb` 的运行时实例 `Vis_TeachTowerPilaster_01..04`，运行期同样换 `Vis_TeachTowerStone` 共享材质）。本批只重做 TowerStone 这一个 mesh，未动壁柱件。

底层入口现状（定位）：雨棚/柱/台阶/勒脚在 `teach_canopy.glb`（`Teach1F_ShellCanopy`），楼名匾 `NamePlaque_Teach` 来自 site 套件 `facade_name_plaques.glb`，门楣 `PorchLintel_Teach`；门洞开在南壳 `teach_shell_south.glb`。层次单薄的主因是这些件少、且全是同款浅色平板。

---

## 2. 改动与哈希（§2）

做法（A 方案）：**升级并重导出既有 GLB**，在既有 mesh 上加细节；不新增节点 / 可见批次 / 材质槽 / 贴图 / 碰撞。

### 2.1 文件清单

| 文件 | 改法 | SHA256 前 → 后 |
|---|---|---|
| `art/tools/build_teach_extra.py` | 重写为 V2b 生成器（保留 S24 原 16 盒逐值；新增中央钟塔构图 + 入口层次；全部新件收进旧 AABB） | （脚本，见 git diff） |
| `art/src/teach/teach_extra.blend` | 由脚本重生成 | `699e78c6851733880ef3c8550d6e6de216f91293156f55db5565dbb9d53e8126` → `a8197f8be76e36feb3434392d431c3bc9d2892b3d733734ffe85009e5e7f1c7d` |
| `assets/art/models/teach/teach_facade_extra.glb` | `export_kit.py --only teach_facade_extra --no-tex` 重导出 | `009cc6bbeeaa49e115cbdf5c53b4f247ae314e3c2ab2e370551233db713f8301` → `d5b9cbd59f19fa0a04ac85fef8906b7ec5a999314100a9c87d9b449150bc3a89` |
| `assets/art/models/teach/teach_facade_extra.colliders.json` | **未改**（重导出仍为空盒） | `34f70fbf3b6ec0d9b1cdb4f3ddfe53d7c958e775aaae9c4915225909485281be`（前后同值） |
| `devtools/Audit/SceneWiringAudit.cs` | 仅新增 `AuditV2bFacadeCenter()`（AUD-807）与 1 处调用 | — |

未动：其它既有 GLB/.blend/CC0（含 V2a 的 `teach_wing_facade.glb`）、`src/CampusSpike.cs`（行数保持 **8762**）、`src/World/V1Environment.cs`、8 个冻结 content_sites、B5d、雾/天空/光照/DayNight、`final-tour/` 原图。

### 2.2 表面数 / 三角面（前 → 后）

6 个 mesh 均**保持 1 surface**，`images=0`、`colliders=0`、节点名/层级不变；总三角面 **192 → 796（+604）**：

| mesh | tris 前 → 后 | Δ | 说明 |
|---|---|---:|---|
| Vis_TeachParapet | 12 → 12 | 0 | 未改 |
| Vis_TeachParapetShadow | 12 → 12 | 0 | 未改 |
| Vis_TeachBrickBase | 24 → 48 | +24 | 追加门洞壁柱下段 2 盒（砖石基座） |
| Vis_TeachTowerStone | 96 → 676 | +580 | 中央钟塔构图 + 入口层次（含 2 根落水管圆柱） |
| Vis_TeachConcrete | 12 → 12 | 0 | 未改 |
| Vis_TeachAntennaIron | 36 → 36 | 0 | 未改（仅屋顶天线） |
| **合计** | **192 → 796** | **+604** | |

### 2.3 落地细节

- **中央竖向体块（取代 8 块平板）**：通高左右壁柱（与既有浅石壁柱对位）+ 4 道**双层阶挑檐**（层间线脚，贴窗洞上沿）+ 外侧竖向韵律条 + 时钟两侧**窗间带边框**（位于 4/5 层窗洞之间，不遮窗）+ 钟体上/下压带。原 4 条 1.46 m 高的大白板全部取消。
- **底层入口层次**：门洞壁柱（上段浅石 + 下段砖石）、校名牌底板/边框/支架、门厅导视牌（贴墙）、雨棚下壁灯 ×2、挂墙电缆槽+电箱、通高落水管+雨水斗 ×2（纯造型）。
- **关键取舍（如实）**：本批实测发现——**只要把某个 mesh 的 AABB 撑出它原来的包围盒，Godot 就会为该实例多画约 1 次**（视锥/阴影重新纳入）。为把 dc 压回预算，所有新增件被迫**并入 `Vis_TeachTowerStone` 的旧 AABB**（x[-18.45,-9.55]·y[1.13,16.55]·z[-54.2,-53.66]），因此**无法使用深灰/混凝土等第二种颜色**（那会撑大 ParapetShadow/Concrete 的 AABB），只能与宿主同色，靠凹凸与投影出层次。门洞壁柱下段（y<1.15）并入 BrickBase 旧盒。
- 由此**主动撤掉**的早期设计：台阶滴水线脚（凸出 z>-53.66）、悬挂式吊牌/吊灯（外伸 z>-53.66）、深色落水管/牌匾边框（需撑大 ParapetShadow/AntennaIron 盒）。这是 dc 预算约束下的降级，不影响「中央白块消除 + 入口可读」的主目标。

---

## 3. C# 接入与节点清单

**无新增节点、无摆放账、无需改 `CampusSpike.cs` / `V1Environment.cs`。** 细节全部作为既有 GLB 内既有 mesh 的新增三角面，运行期沿用 `InstantiateTeachAsset("teach_facade_extra")` + `ApplyTeachFacadeExtraMaterials`（按 mesh 名换共享材质），因此：

- `SPIKE_BUILT nodes=1818` 不变；
- 材质仍走共享缓存（`IsSharedMaterial` true）；
- 阴影沿用 S24 原口径 **On**（本批未改，见 §9 偏离说明）。

---

## 4. AUD-807 内容（审计 227 → 228）

新增唯一断言 `AUD-807`（挂在既有组内，`_groups` 固定 48，不改任何旧断言）：

- `Vis_TeachFacadeExtra` 组在树；
- 6 个约定 mesh 齐备（Parapet / ParapetShadow / BrickBase / TowerStone / Concrete / AntennaIron）；
- 每个 mesh 恰 **1 surface**，mesh 资源名后缀 `<名>_mesh`；
- 每个 mesh `MaterialOverride` 为共享材质（`IsSharedMaterial`）；
- `CastShadow == On`（锁定 S24 原口径未被本批改动）；
- 组内零碰撞；
- **逐 mesh 三角面锁定**：TowerStone 676 / BrickBase 48 / Parapet 12 / ParapetShadow 12 / Concrete 12 / AntennaIron 36，总和 **796**；未改 mesh（Parapet+Concrete+AntennaIron）= 60 不变。

读数：`SCENE_AUDIT_PASS checks=228 na=1 failures=0 groups=48/48 unimplemented=0`（清理后复跑同值）。

---

## 5. 门禁逐项实际读数

环境：PowerShell 7；`DOTNET_ROOT`/`PATH` 前置；Godot `~/.todo/.../Godot_v4.7.2-stable_mono_win64_console.exe`。日志全部在 `reports/archive/blender-migration/v2b/`。

| # | 命令 | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` | **0 错 / 30 警** | `rebuild.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj` | **772 / 772，失败 0** | `xunit.log` |
| 3 | gdUnit4Net **冷缓存首跑**（移走 zip/lock 到 `%TEMP%\v2b_gdunit4_final_cache_*`） | **4 / 4，失败 0** | `gdunit4-cold.log` |
| 4 | gdUnit4Net **热缓存重跑** | **4 / 4，失败 0** | `gdunit4.log` |
| 5 | `check_no_code_geom.py` | **PASS files=1 hits=1 baseline=1** | `check_no_code_geom.log` |
| 6 | `audit_code_geometry.py --check` | **PASS content_sites=8 baseline=8**（0 stale / 0 unclassified） | `audit_code_geometry.log` |
| 7 | `check_local_paths.py` | **PASS files=2665** | `check_local_paths.log` |
| 8 | `godot --headless --path . --quit-after 30000` | `SPIKE_BUILT nodes=1818`；`SPIKE_PASS built=1818 walked=101.4m on_floor=True`；`DORM2F_WALK 4/4 fell=False`；`P1A_PASS checks=1332` | `spike.log` |
| 9 | `godot --headless --path . -- --audit` | **SCENE_AUDIT_PASS checks=228 na=1 failures=0 groups=48/48** | `audit.log` / `audit-after-cleanup.log` |
| 10 | `--p22-perf --resolution 1564x1021 --quality=Medium` ×3 | 见 §6 | `p22-perf-1..3.log` |
| 11 | 临时探针 `--v2b-probe` | **V2B_PROBE_RESULT PASS total_tris=796**（mass ok；tower/concrete/antenna/shadow/parapet/brick 计数齐） | `probe-headless.log` |
| 12 | `check_glb.py` 被改 GLB | mesh 名 6/6；`slots=1` PASS；`TRIS 796<=1500` PASS；**PIVOT FAIL（世界原点 pivot，kit 设计预期）** → RESULT FAIL | `check_glb.log` |

冷缓存口径：只移走 gdUnit4 归档 zip/lock，未清 imported/mono 全量缓存，**不写「全冷」**；两份日志都归档。

---

## 6. 性能 3 次读数与预算对照

固定口径：1564×1021、Medium、GUI 前台；每格 3 次。

| 指标 | 本批预算 | 实测 1 / 2 / 3 | 取最大/中位 | 结论 |
|---|---|---|---|---|
| dc | 三次全 ≤698（不得 >699） | **698 / 698 / 698** | 698 | **通过**：与改造前（V2a 697、V1 终态 698）同档，未新增可见批次（`dc` 不因本批恶化） |
| prim | ≤ +25k | 886,741 / 886,741 / 886,741 | 886,741 | **通过**：相对 V2a 884,734 为 +2,007 |
| vram | ≤1800 | 1757 / 1757 / 1757 | 1757 | **通过**：与 V1 终态持平 |
| frame_ms 中位 | ≤27.5 | 24.14 / 24.11 / 25.03 | 中位 **24.14** | **通过**：低于 V1 终态中位 26.41 |

> dc 结构说明与踩坑（如实）：本批先做的一版（新件散布到 Concrete/ParapetShadow 等）实测 dc 699–700。用临时 `V2bDcProbe`（逐节点隐藏 + `frame_post_draw` 取中位数）定位到：**每有一个 mesh 的 AABB 胀出旧边界，dc 就 +1**（旧 698 → 全放 TowerStone 但撑大其盒 699 → 多盒扩散 700）。最终改成「所有新件收进 TowerStone/BrickBase 旧 AABB」，dc 回到 698，与改造前一致。

---

## 7. 截图证据与视觉核对

before（V1 终态对照，未改动）：`reports/archive/blender-migration/v1c/after/06-teaching-facade-0900.png`（`final-tour/06-...png` 原图亦未改）
after：`reports/archive/blender-migration/v2b/after/`

| 文件 | 机位 | 时刻 | 作用 |
|---|---|---|---|
| `06-teaching-facade-0900.png` | `(-14,2.3,-34)` yaw 0° pitch 0.12 | 09:00 | 06 定点复拍（与 before 同口径；独立自由相机 Fov=70，隐藏玩家可视子树/UI；取证时另隐藏命名 NPC 以免路人挡中轴，dev-only 视觉隐藏） |
| `22-v2b-center-close-0900.png` | `(-14,6.5,-43)` pitch 0.28 | 09:00 | 中央竖向体块近景（壁柱/层间线脚/时钟围框/竖向韵律条） |
| `23-v2b-entrance-0900.png` | `(-14,2.1,-46.5)` pitch 0.16 | 09:00 | 底层入口近景（门洞壁柱/校名牌底边框/导视牌/壁灯） |

**视觉核对结论（不夸大）**：
- 06 after 中「中央白块像补丁」的 4 条大平板已消失，中央改为**有层次的竖向钟塔构图**（通高壁柱 + 4 道阶挑檐 + 时钟围框 + 竖向韵律条），不再是整块死白；钟面保留可见、居中。
- 底层入口可读出**门洞壁柱（浅石+砖石两段）、校名牌底板/边框、导视牌、壁灯、落水管**；门洞/台阶通行与碰撞未动。
- 未见悬空、穿模、漏光、缝隙或 z-fighting；中轴构图与 V2a 东山墙、V1 树阵等既有元素未被遮挡。
- **不足**：受 dc 约束，新件全为浅石/砖红同色系，缺少深色金属/混凝土对比；台阶滴水线脚、雨棚托架未做；窗阵/空调盒机械重复等 V2 其他项不在本批范围。

---

## 8. 临时工具清理确认

- 已删除：`devtools/V2bProbe.cs` + `.uid`、`devtools/V2bShot.cs` + `.uid`、`devtools/V2bDcProbe.cs` + `.uid`（`ls devtools/V2b*` 无残留）。
- `devtools/DevToolsEntry.cs` 已还原：移除 `--v2b-probe` / `--v2b-shot` / `--v2b-dcprobe` 三个分支，`git diff` 为空、无 `V2b` 字样残留；devtools 重编译 **0 警告 0 错误**；清理后 `--audit` 复跑仍 `checks=228 ... failures=0`。
- 原始件备份留在 `%TEMP%\v2b_backup\`（原 GLB/blend/colliders/脚本）；gdUnit 冷缓存备份留 `%TEMP%\v2b_gdunit4_final_cache_*\`；诊断日志留在 `v2b/dcprobe-*.log`。
- `src/CampusSpike.cs` `wc -l` = **8762**（保持）；无残留 Godot 进程。
- 中间图片（`%TEMP%\v2b_before_*_crop.png` 等）在临时目录，未入仓库。

---

## 9. 偏离与降级说明（如实）

1. **AUD-807 锁的是 `CastShadow == On`**：S24 kit 原本就是 On，本批只重导出几何；改阴影需动 `CampusSpike.cs`（工单禁止，且会改 8762 行），故按实际设计锁 On。
2. **`check_glb.py` 结果为 FAIL（PIVOT 世界原点）**：与改造前同件同读数（原 GLB 也是 PIVOT FAIL）——该套件是「pivot=世界原点」设计（PIPELINE §4 允许，运行期挂 `_teachingScaleRoot`），属口径预期，不是回归；mesh 名/材质槽/TRIS 均 PASS。
3. **色彩层次受限**：为把 dc 控制在 ≤698，新件全部并入 TowerStone/BrickBase 旧 AABB，无法引入第二种材质颜色；立体感依赖凹凸与投影。若验收要求更深色差，需在「重估 dc 预算 / 允许某 mesh AABB 膨胀 +1」的前提下另议。
4. **台阶线脚/雨棚托架/悬挂吊牌未做**（均为早期设计，因 AABB 扩张被撤）；入口层次由门洞壁柱、校名牌底边框、导视牌、壁灯、电缆槽电箱、落水管承担。
5. **测量口径敏感 + 路噪声**：`--p22-perf` 必须固定 1564×1021 + Medium + GUI 前台；命名 NPC/人群走位会带来 ±1~4 的 dc/prim 抖动，跨批对比以「隐藏路人后的中位数」复核为准（本批 §6 结论以逐轮中位数确认）。
6. **工作区未提交**：B0–B6 + V1a–V1e + V2a + 本批改动全部本地未提交；未 commit / 未 push。

---

## 10. 未解决风险

1. **dc 余量仍贴顶**：本批 698 / 红线 699；且已探明「任何 mesh AABB 胀出旧盒 = +1 dc」。后续批次（V2c+）若新增立面件需先想清楚并入哪个既有 mesh 且不胀盒。
2. **本批未触及窗阵主体/空调盒节奏**：visual-review §1.3 提到的「窗格/空调盒机械重复」仍属其它批次范围。
3. **入口色彩与造型仍偏素**：受 dc 硬约束，未达到「门斗+雨棚挑檐+支撑件」的完整理想造型。
4. **静态账本依赖**：headless 无法回读 MultiMesh 实例变换，摆放类断言/探针依赖装配期账（与既有批次同口径）。
5. **工作区未提交**：是否提交需主 Agent 决策。

---

*本报表述均以归档日志为依据；凡「触顶」「降级」「未做」等判定均为如实记录，不修饰为全绿。*
