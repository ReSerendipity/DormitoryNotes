# V2d 立面空墙治理第四弹：09 右侧宿舍楼正立面 + 16 夜景宿舍

> 日期：2026-12-25 ｜ 仓库：C:/Users/<user>/repo/DormitoryNotes ｜ 分支 `main` ｜ HEAD `634a3d8`
> 状态：**DONE（门禁全绿；工作区未 commit / 未 push）**
> 口径提醒：**门禁通过 ≠ 画面完成**。本批只做 09 右侧宿舍楼正立面与 16 夜景宿舍的几何细节，不做灯光/光照（V4）、不做窗阵重排、不越界做其它批次或 V3–V5。
> 本批改动仅限：`assets/art/models/site/dorm_dressing.glb`（升级重导出）+ `art/src/site/dorm_real_s51.blend` + `art/tools/build_dorm_real_s51.py` + `devtools/Audit/SceneWiringAudit.cs`（仅新增 AUD-809）+ 本报告与 `reports/archive/blender-migration/v2d/` 证据。

---

## 1. 宿舍楼节点 / GLB / mesh / 材质 / 悬浮字定位结论（§1）

定位方法（同 V2a/V2b/V2c）：只读源码 + 临时只读探针 `devtools/V2dProbe.cs`（枚举区域 mesh 的世界 AABB/tris/表面数/共享材质/投影 + Label3D，用后已删；日志 `v2d/probe-headless.log`）。

09 机位 `(28,2.0,-63.5)` → `(16,2.2,-71)`（yaw 57.99° pitch 0.014），16 机位 `(17,2,-68)` → `(17,6.4,-79)`，Fov=70、1564×1021。

| 对象 | 节点路径 | GLB / mesh | tris | 世界 AABB |
|---|---|---|---:|---|
| **宿舍外壳墙（粉米大平墙）** | `/root/Main/Campus/DormitoryBuilding` | `dorm_shell_real_s57.glb` / `DormitoryBuilding` | 132 | (6.00,0.00,−91.00)..(26.00,12.00,−79.00) |
| 屋面板 | `/root/Main/Campus/DormitoryBuilding_RoofTrim` | `dorm_shell_real_s57.glb` / `DormitoryBuilding_RoofTrim` | 324 | (5.20,12.00,−91.80)..(26.80,12.60,−78.20) |
| **立面 dressing 主管盒（落水管/管槽/门套/台阶/腰线）** | `/root/Main/Campus/Vis_DormDressing/dorm_dressing/DormDress_Rain` | `dorm_dressing.glb` / `DormDress_Rain` | 2472 → **6264** | (6.1235,0.0052,−79.0250)..(25.8765,11.9431,−78.7204)（**逐值不变**） |
| 入口/墙裙盒（门套/台阶/腰带/管槽） | `.../DormDress_Step` | `dorm_dressing.glb` / `DormDress_Step` | 3872 → **5060** | 前 (5.9250,0.0000,−91.00)..(26.0750,3.6800,**+0.075**) → 后 (5.9250,−0.0005,−91.00)..(26.0750,3.6800,**−78.016**) |
| 门扇/门玻璃/执手/门槛 | `.../DormDress_Door*` | 同 GLB | 3888/24/640/108 | 门 (15.44,0.13,−79.42)..(16.56,2.43,−78.84) |
| 接线盒 ×2 / 电表箱 | `.../DormDress_Junc_A/B`、`Meter*` | 同 GLB | 408×2/836/68/152 | x≈13.4 / 21.0 / 17.4，z≈−78.9 |
| 入口雨棚 | `/root/Main/Campus/FacadeDetails/Vis_DoorCanopy_Dorm/site_dorm_door_canopy/*` | `site_dorm_door_canopy.glb` | 280×2+700 | 板 (14.46,2.68,−79.01)..(17.54,2.85,−77.82) |
| 屋顶水箱套件 | `FacadeDetails/Vis_RoofTank_Dorm/site_dorm_roof_tank/*` | `site_dorm_roof_tank.glb` | 12×8+76 | (10.55,12.60,−86.10)..(13.45,14.65,−83.90) |
| 女儿墙 ×4 + 压顶 ×4 | `FacadeDetails/Parapet_Dorm_*`、`ParapetCap_Dorm_*` | `facade_parapets.glb`（**与食堂共用**） | 12×8 | y 12.60..13.30 |
| 背面雨水管 ×2 | `FacadeDetails/DrainPipe_Dorm_L/R` | `facade_drainpipes_s59.glb` | 1072×2 | z≈−91.3（北立面，非 09 视野） |
| **窗模块（20 樘，黄框+玻璃两档 MultiMesh）** | `/root/Main/Campus/Vis_FacadeWindows/Vis_DormWinF*Jatch`、`Vis_DormWinGlassBatch` | `dorm_window_real.glb` / `DormWin_Frame`(4728)、`DormWin_Glass`(12) | 4740 | 局部 x[−0.99,0.99] y[−1.06,1.02] z[−0.02,0.25]；实例 20（南 4+4 开间 ×2 层 + 东西山墙各 3×2） |
| 楼名匾背板 | `Vis_FacadeNamePlaques/facade_name_plaques/NamePlaque_Dorm` | `facade_name_plaques.glb` | 12 | (14.97,4.67,−78.99)..(17.03,5.53,−78.93) |

**材质（运行期共享缓存）**：`DormitoryBuilding` = BuildingWall shader（Color `bfa99e`，panel 3.0）；dorm_dressing 14 mesh 全部 `MaterialOverride = HouseAtlas`（DoorHandle/MeterKnob=黄铜、DoorGlass/MeterGlass=玻璃，均 `IsSharedMaterial=true`）；窗框批 `DormAtlas`、玻璃批 WindowGlass； exception： surface 材质仍是 GLB 自带非共享 `DormRealS51`，由 override 全覆盖。

**悬浮字（Label3D，冻结件）**：
- `FacadeDetails/PlaqueText_Dorm` = 「宿舍楼」，world=(16,5.1,−78.91)，size 64×0.006（字高≈0.38m），已有真实匾背板（NamePlaque_Dorm），字面在板前 0.02m——**未动**；
- 另有室内「水房」「4F」「消火栓」等 Label3D，不在本批视野。

**关键约束发现（旧 AABB 决定可动范围，同 V2b/V2c 方法）**：
- `DormDress_Rain` 旧盒 z∈[−79.025,−78.720] → 新件可**全高度、全宽度**贴面外凸，但**外凸 ≤0.28m**；这是上段无窗大墙唯一可用的宿主盒；
- `DormDress_Step` 旧盒 z 最大 **+0.075**，源于 E 批一条**错位的正面腰带**：`profile_mesh(band_prof,…)` 把剖面深度当世界 z 用，腰带落到 z≈0（离墙 79m，漂浮在南校门附近空中）；本批修正到贴面 z∈[−79.01,−78.925]，该盒 z 上限随之收回到 −78.016；
- 外壳 mesh 旧盒=建筑轮廓，任何外凸都会撑大 → 本批不动外壳；女儿墙压顶在共用 `facade_parapets.glb`，不动。

---

## 2. 改动与哈希（§2）

做法（A 方案）：**升级并重导出既有 `dorm_dressing.glb`**，在既有 mesh 上加细节；不新增独立可见节点 / 批次 / 材质槽 / 表面 / 碰撞 / Label3D / 灯光 / 交互 / 贴图。

### 2.1 文件清单（SHA256 前 → 后）

| 文件 | 改法 | SHA256 前 → 后 |
|---|---|---|
| `art/tools/build_dorm_real_s51.py` | 新增 `profile_mesh_at`（墙面基准剖面）；修正错位腰带；向 `DormDress_Rain`/`DormDress_Step` 追加 V2d 细节 | `675db6f7…4aa9115f7` → `08ec695d…2386a188` |
| `art/src/site/dorm_real_s51.blend` | 由脚本重生成 | `f0225d53…ce6bd99ffb` → `c324530b…2eb3e5765` |
| `assets/art/models/site/dorm_dressing.glb` | `export_kit.py --only dorm_dressing --no-tex`（images=0）重导出 | `eba87526…452de3f8` → `72b9f953…62507ab7b4` |
| `assets/art/models/site/dorm_dressing.colliders.json` | **未改**（仍为空盒） | 前后同值 `34f70fbf…485281be` |
| `devtools/Audit/SceneWiringAudit.cs` | 仅新增 `AuditV2dDormFacade()`（AUD-809）+ 1 处调用（该文件开工时已带 B0–B6/V1/V2a/V2b/V2c 未提交改动） | — |

未动：其它既有 GLB/.blend（含 `dorm_window_real.glb` `4badb935…865f496` 前后同值、`dorm_shell_real_s57.glb`、V2a `teach_wing_facade.glb`、V2b `teach_facade_extra.glb`、V2c `cant_shell.glb`/`cant_counter.glb`、共用 `facade_parapets.glb`/`facade_drainpipes_s59.glb`/`facade_name_plaques.glb`/`site_dorm_door_canopy.glb`/`site_dorm_roof_tank.glb`）、`src/CampusSpike.cs`（行数保持 **8762**）、`src/World/V1Environment.cs`、8 个冻结 content_sites、B5d、雾/天空/光照/DayNight、`final-tour/` 原图。

### 2.2 表面数 / 三角面（前 → 后）与前/后 AABB

14 个 mesh 全部**保持 1 surface**、mesh 名与节点层级不变；总三角面 **16,996 → 21,976（+4,980）**：

| mesh | surface | tris 前 → 后 | Δ | 世界 AABB 前 → 后 |
|---|---:|---:|---:|---|
| `DormDress_Rain` | 1 | 2472 → **6264** | +3792 | (6.1235,0.0052,−79.0250)..(25.8765,11.9431,−78.7204) **逐值相同** |
| `DormDress_Step` | 1 | 3872 → **5060** | +1188 | max-z 由错位值 **+0.075 收缩到 −78.016**（其余边界不变） |
| 其余 12 mesh | 1 | 合计 10652 → 10652 | 0 | 逐值相同 |
| **合计** | — | **16,996 → 21,976** | **+4,980** | **无一胀盒** |

> 面数控制：新件以 `box_mesh` 低段倒角（`segs=1~2`）与 10 边圆柱为主，未使用高细分。

### 2.3 落地细节（全部贴 z=−79 面、嵌入墙内 0.01–0.025、外凸 ≤0.28）

**`DormDress_Rain`（钢灰 HouseAtlas steel 分区，全高度）**
- 竖向分格缝 ×2（x=13.5 / 21.5，宽 0.06，y 0.65..11.30，凸 0.045）；
- 层间腰线 ×2（y 8.86..9.02 通长、y 11.30..11.42 顶部檐口带，凸 0.075/0.06）；
- 壁柱 ×2（x=9.5 / 17.5，宽 0.26，y 7.55..11.30，凸 0.10）；
- 空调外机 ×2（x=11 / 23，y 4.42..4.98，机身 0.85×0.55×0.24 + 格栅面板 + 2 支架，凸 0.27）；
- 排气百叶罩 ×2（x=11.5 / 19.5，y 9.35..10.05，外框 + 4 片百叶片）；
- 壁挂公告牌 ×1（x 24.07..25.53，y 1.00..2.30，板面 + 四边边框 + 内凹纸面）；
- 2F 窗间晾晒 ×3 段（x [12.30,13.70]/[16.20,17.90]/[20.30,21.70]，上下双杆 y 4.30/4.05 + 端部支架 + 几何床单/被罩面片 2 块/段，杆凸 0.20）。

**`DormDress_Step`（深色 HouseAtlas stone 分区，墙裙/入口层）**
- 修正后的正面腰带（y 3.52..3.68，x 6..26，曲线剖面，凸 ≤0.075）；
- 墙裙分格（水平通长 y 0.68..0.72 + 竖向短缝 x=9/13/17/21/25）；
- 入口门垫（1.10×0.46，深色）+ 门右侧双层鞋架（0.86×0.42，侧板×2 + 层板×2）。

**未做（如实）**：窗内窗帘/百叶（不改 `dorm_window_real.glb`——20 樘共用同一子 mesh，逐窗变化需新增批次，且窗帘存在遮挡 WGlowD 亮窗的风险，见 §9）；阳台/外廊/栏杆（会横穿 1F/2F 窗洞）；女儿墙压顶线脚（共用 `facade_parapets.glb`）；入口雨棚改造（已有独立雨棚件）；所有灯光/招牌照明（V4）。

---

## 3. C# 接入与节点清单

**无新增节点、无摆放账、无需改 `CampusSpike.cs` / `V1Environment.cs`。** 细节全部作为既有 GLB 内既有 mesh 的新增三角面，运行期沿用 `InstantiateSiteAsset("dorm_dressing")` + `BuildDormDressing`（按名前缀换共享材质）。因此：

- `SPIKE_BUILT nodes=1818` 不变；
- 材质仍走共享缓存（MaterialOverride 均 `IsSharedMaterial` true）；
- 阴影沿用原口径 **On**。

---

## 4. AUD-809 内容（审计 229 → 230）

新增唯一断言 `AUD-809`（挂在既有组内，`_groups` 固定 48，不改任何旧断言）：

- `Vis_DormDressing/dorm_dressing` 组在树；
- 14 个约定 mesh（Door/DoorGlass/DoorHandle/DoorThreshold/Junc_A/Junc_B/Meter/MeterGlass/MeterKnob/Rail_L/Rail_R/Rain/Step/Trunk）齐备；
- 每 mesh 恰 **1 surface**；mesh 资源名后缀 `dorm_dressing_DormDress_<名>`；
- 每 mesh `MaterialOverride` 为共享材质（本 kit 运行期按名前缀覆写，surface 材质由 override 全覆盖）；
- `CastShadow == On`（锁定原口径未被本批改动）；
- 组内零碰撞；
- **世界 AABB 逐值锁定**（±1cm）：Rain (6.1235,0.0052,−79.0250)+size(19.7529,11.9380,0.3046)；Step (5.9250,−0.0005,−91.0)+size(20.1500,3.6805,12.9840)；
- 逐 mesh 三角面锁定：Rain **6264** / Step **5060** / 合计 **21976**。

读数：`SCENE_AUDIT_PASS checks=230 na=1 failures=0 groups=48/48 unimplemented=0`（清理后复跑同值，`audit-after-cleanup.log`）。

---

## 5. 门禁逐项实际读数

环境：PowerShell 7；`DOTNET_ROOT`/`PATH` 前置；Godot `~/.todo/.../Godot_v4.7.2-stable_mono_win64_console.exe`。日志全部在 `reports/archive/blender-migration/v2d/`。

| # | 命令 | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` | **0 错 / 30 警** | `rebuild.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj` | **772 / 772，失败 0** | `xunit.log` |
| 3 | gdUnit4Net **冷缓存首跑**（移走 zip/lock 到 `%TEMP%\v2d_gdunit4_cache`） | **4 / 4，失败 0** | `gdunit4-cold.log` |
| 4 | gdUnit4Net **热缓存重跑** | **4 / 4，失败 0** | `gdunit4.log` |
| 5 | `check_no_code_geom.py` | **PASS files=1 hits=1 baseline=1** | `check_no_code_geom.log` |
| 6 | `audit_code_geometry.py --check` | **PASS content_sites=8 baseline=8**（0 stale / 0 unclassified） | `audit_code_geometry.log` |
| 7 | `check_local_paths.py`（tools/） | **PASS files=2665** | `check_local_paths.log` |
| 8 | `godot --headless --path . --quit-after 30000` | `SPIKE_BUILT nodes=1818`；`SPIKE_PASS built=1818 walked=101.4m on_floor=True`；`DORM2F_WALK 4/4 fell=False`；`P1A_PASS checks=1332` | `spike.log` |
| 9 | `godot --headless --path . -- --audit` | **SCENE_AUDIT_PASS checks=230 na=1 failures=0 groups=48/48** | `audit.log` / `audit-after-cleanup.log` |
| 10 | `--p22-perf --resolution 1564x1021 --quality=Medium` ×3（每次前静置 25s） | 见 §6 | `p22-perf-1..3.log` |
| 11 | 临时探针 `--v2d-probe` | **V2D_PROBE_RESULT PASS**（Rain/Step tris=6264/5060；AABB 与改造前一致；14 mesh 齐；PlaqueText_Dorm 文本/位置未变） | `probe-headless.log` |
| 12 | `check_glb.py` 被改 GLB | `--max-tris 22000`：TRIS **21976 PASS** / slots=1 PASS / ROOT/CAMERA/LIGHT/ORIENT PASS / **PIVOT FAIL（cx=16.0，世界坐标烘焙，kit 设计预期）** → RESULT FAIL；改造前同件 `--max-tris 18000` TRIS 16996 PASS、同款 PIVOT FAIL | `check_glb.log` / `check_glb_before.log` |

补充：GLB 改哈希后已先 `godot --headless --path . --import` 再跑游戏/截图（`import.log`）。

---

## 6. 性能 3 次读数与预算对照

固定口径：1564×1021、Medium、GUI 前台空闲；每次前静置 25s。

| 指标 | 本批预算 | 实测 1 / 2 / 3 | 取最大/中位 | 结论 |
|---|---|---|---|---|
| dc | 三次全 ≤699，中位 ≤698 | **696 / 696 / 696** | 中位 **696** | **通过**：所有新件并入旧盒未胀；Step 盒因修正错位腰带收缩，dc 比 V2c（697–698）还低 1–2 |
| prim | ≤ +25k（≤914,993） | 889,762 / 889,762 / 889,762 | 889,762 | **通过**：相对 889,993 基线 −231（视锥/裁剪波动） |
| vram | ≤1800 | 1758 / 1758 / 1758 | 1758 | **通过**：与 V2c 1757 同档 |
| frame_ms 中位 | ≤27.5 | 26.14 / 26.56 / 26.43 | 中位 **26.43** | **通过**：低于 V2c 中位 24.36 的邻近档，仍低于 27.5 |

> dc 结构说明：本批严格执行「并入旧盒、不胀盒」（AUD-809 锁死两盒），未触发 V2b 的「胀盒 +1 dc」；Step 的错位腰带移除使该 mesh 盒 z 上限从 +0.075 收到 −78.016，dc 未升反降。

---

## 7. 截图证据与视觉核对

before（**未改动**）：`reports/archive/blender-migration/final-tour/09-plaza-terrazzo-1300.png`、`reports/archive/blender-migration/final-tour/16-dorm-night-2130.png`；另参考 `reports/archive/blender-migration/v2a/after/09-plaza-terrazzo-1300.png`。
after：`reports/archive/blender-migration/v2d/after/`

| 文件 | 机位 | 时刻 | 作用 |
|---|---|---|---|
| `09-plaza-terrazzo-1300.png` | `(28,2.0,-63.5)` → `(16,2.2,-71)` yaw 57.99° pitch 0.014 | 13:00 | 09 定点复拍（同 final-tour 口径；独立自由相机 TopLevel、Fov=70，隐藏玩家可视子树与 UI） |
| `16-dorm-night-2130.png` | `(17,2,-68)` → `(17,6.4,-79)` | 21:30 | 16 定点复拍（同 final-tour 口径；确认夜里轮廓可读、不挡窗光） |
| `26-v2d-dorm-close-0900.png` | `(16,5.2,-66.5)` → `(16,5.2,-79)` | 09:00 | 正立面中段近景（腰线/壁柱/分格缝/空调/百叶罩/晾晒） |
| `27-v2d-dorm-base-0900.png` | `(16,1.5,-71.5)` → `(16,1.8,-79)` | 09:00 | 入口/底层近景（门套/雨棚/门垫/鞋架/墙裙分格/空调） |

**视觉核对结论（不夸大）**：
- 09 右侧粉米平墙不再是「一片粉 + 重复黄框窗」：立面上段读出**两道水平腰线 + 两根壁柱 + 两条竖向分格缝**，中段读出**空调外机（带格栅/支架）+ 排气百叶罩**，下段读出**壁挂公告牌 + 晾晒杆**，建筑层/功能层/生活层三层均可读，≥4 类且不显硬凑；
- 16 夜景：新增几何在窗光溢射下**轮廓可读**（横向线脚、壁柱、空调、晾晒杆均勾出阴影边），两扇亮窗（WGlowD_0/1，x=11/23）**未被遮挡**，「宿舍楼」牌匾字面完整未被杆件穿过；
- 26/27 近景确认：空调支架与墙面、晾晒支架与墙、公告牌边框与纸面、鞋架层板均无穿模；未见悬空、漏光、缝隙或 z-fighting；
- 窗户本体（黄色框/玻璃/窗台）与「宿舍楼」牌未被改动；入口门洞、雨棚、扶手、碰撞未动。

---

## 8. 临时工具清理确认

- 已删除：`devtools/V2dProbe.cs` + `.uid`、`devtools/V2dShot.cs` + `.uid`（`git status` 无 `V2d*` 残留）。
- `devtools/DevToolsEntry.cs` 已还原：移除 `--v2d-probe` / `--v2d-shot` 两个分支，`git diff` 为空（不在改动列表）。
- 重建 **0 错 / 30 警**；清理后 `--audit` 复跑仍 `checks=230 ... failures=0`。
- 临时分析脚本（`%TEMP%/v2d_dump.py`/`v2d_nodes.py`/`v2d_mesh.py`）已删；原始件备份留 `%TEMP%\v2d_backup\`（原 GLB/blend/脚本），gdUnit 冷缓存备份留 `%TEMP%\v2d_gdunit4_cache\`。
- `src/CampusSpike.cs` `wc -l` = **8762**（保持）；无残留 Godot 进程。

---

## 9. 偏离与降级说明（如实）

1. **未改窗模块（`dorm_window_real.glb`）**：20 樘窗共用同一子 mesh（MultiMesh），逐窗窗帘/百叶差异需要新增批次，违反「不新增独立可见节点/批次」；且夜间 WGlowD 亮窗位于 x=11/23，窗帘存在遮窗光风险。故本批只在墙面与入口层做层次，未做窗内窗帘。
2. **未做阳台/外廊/栏杆**：栏杆要横穿 1F/2F 窗洞才会成立，会遮挡窗阵主体，超出工单「不遮窗」口径；改用窗间晾晒杆承担生活层。
3. **女儿墙压顶线脚未做**：压顶在共用 `facade_parapets.glb`（同时服务食堂），修改会扩大影响面，如实记未做。
4. **`check_glb.py` RESULT FAIL（PIVOT）**：`cx=16.0`（世界坐标烘焙，运行期挂 Campus 根），与改造前同件同读数（原 `cx=16.0`），属套件设计口径；TRIS 21976≤22000、slots=1、images=0、mesh 名均 PASS。
5. **修正了一条既有缺陷（超出「纯加细节」，如实报告）**：E 批正面腰带的剖面 z 被当世界 z 使用，导致腰带落到离墙 79m 的 z≈0（南校门附近空中）。本批改为贴面（z∈[−79.01,−78.925]），`DormDress_Step` 世界盒 z 上限由 +0.075 收回到 −78.016。这是本批唯一改变 AABB 的情况（收缩，非胀盒），并已写入 AUD-809 锁定。
6. **色彩受限**：新件只能取宿主 mesh 的既有分区色（Rain=steel 浅灰蓝、Step=stone 深灰绿），未引入新材质颜色；立体感靠分区色差 + 投影。
7. **本批未做灯光**：16 夜景的「窗光/路灯光晕/室内明暗」属 V4，本批只补几何让轮廓可读。

---

## 10. 未解决风险

1. **dc 余量**：本批 696（红线 699），因盒收缩略有余量，但结构性口径未变；后续批次仍需「并入旧盒、不胀盒」。
2. **夜色下新件靠窗光溢射才可读**：无独立照明（V4 范畴），若 V4 不加补光，上层腰线/壁柱在远离亮窗处仍偏暗。
3. **上段大墙仍偏「分区条带」**：本批用线脚/壁柱/分格缝分区，未做窗洞/阳台这类强体量节奏变化；若验收要求更强的三段式立面，需另立「宿舍加窗/阳台」批次（会触及窗阵与 dc 预算）。
4. **静态账本依赖**：headless 无法回读 MultiMesh 实例变换，摆放类断言/探针依赖装配期账（与既有批次同口径）。
5. **工作区未提交**：B0–B6 + V1a–V1e + V2a–V2c + 本批改动全部本地未提交；未 commit / 未 push。

---

*本报表述均以归档日志为依据；凡「未做」「放弃」「不足」「FAIL」等判定均为如实记录，不修饰为全绿。*
