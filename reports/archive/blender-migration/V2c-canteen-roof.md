# V2c 立面空墙治理第三弹：04/05 食堂立面与屋顶设备层

> **后续更新（2026-12-27，V8b）**：本文中 `cant_shell_trim` 1644→**4632** 与 AUD-808「trim **4632**」的读数已被后续回收取代——西立面旧「食堂打饭」背板 `sign_board_outer/inner` 已移除，AUD-808 精确锁更新为 **trim 4,588 tris**、trim 世界 AABB 西界 10.92→**10.913**（`wall` 1,320 / `counter` 1,368 等其余断言不变）；详见 [V8-canteen-sign.md](V8-canteen-sign.md) §12。本文历史读数保持原样，不改写。

> 日期：2026-12-25 ｜ 仓库：C:/Users/<user>/repo/DormitoryNotes ｜ 分支 `main` ｜ HEAD `634a3d8`
> 状态：**DONE（门禁全绿；工作区未 commit / 未 push）**
> 口径提醒：**门禁通过 ≠ 画面完成**。本批只做 04/05 食堂（西立面 + 屋顶设备层），不做其它立面 / 地面 / 光照 / 窗阵主体，也不越界做 V3–V5。
> 本批改动仅限：`assets/art/models/cant/cant_shell.glb`、`assets/art/models/cant/cant_counter.glb`（升级重导出）+ `art/src/cant/cant.blend` + `art/tools/build_cant.py` + `devtools/Audit/SceneWiringAudit.cs`（仅新增 AUD-808）+ 本报告与 `reports/archive/blender-migration/v2c/` 证据。

---

## 1. 食堂节点 / GLB / mesh / 材质 / 悬浮字定位结论（§1）

定位方法（同 V2a/V2b）：只读源码 + 临时只读探针 `devtools/V2cProbe.cs`（枚举区域 mesh 的世界 AABB/tris/材质/投影，用后已删；日志 `v2c/probe-headless.log`）。04 机位 `(3,1.65,-33)` yaw −50° pitch 0.07rad，05 机位 `(18,10,-30)` → `(18,4.2,-45)`，Fov=70、1564×1021。

| 对象 | 节点路径 | GLB / mesh | tris | 世界 AABB |
|---|---|---|---:|---|
| 食堂外壳（视觉墙） | `/root/Main/Campus/CanteenShellRoot/CanteenKit_Shell/cant_shell/Canteen` | `cant_shell.glb` / `cant_shell_cant_shell_wall` | 1320 | (11,0,−50)..(25,4.2,−40) |
| 食堂外壳（ trim：楼板等/屋面设备/窗台） | `.../cant_shell/cant_shell_trim` | `cant_shell.glb` / `cant_shell_cant_shell_trim` | 1644 | (10.92,0,−49.85)..(24.8,6.16,−40.2) |
| 屋面结构板 | `/root/Main/Campus/Canteen_RoofTrim` | `facade_residual_s72.glb`（与宿舍亮窗/教学楼亮窗同包） | 44 | (10.2,4.2,−50.8)..(25.8,4.8,−39.2) |
| 女儿墙 ×4 + 压顶 ×4 | `FacadeDetails/Parapet_Canteen_*`、`ParapetCap_Canteen_*` | `facade_parapets.glb`（**与宿舍共用**） | 12×8 | y 4.8..5.56 |
| 背面雨水管 ×2 | `FacadeDetails/DrainPipe_Canteen_L/R` | `facade_drainpipes_s59.glb` | 1072×2 | z≈−50.12 |
| 楼名匾 + 「食堂」字 | `Vis_FacadeNamePlaques/.../NamePlaque_Canteen` + `FacadeDetails/PlaqueText_Canteen`（Label3D） | `facade_name_plaques.glb` | 12 | 匾 (17.23..18.77, 1.17..2.03, −39.99..−39.93)，字 world=(18,1.6,−39.91) |
| 早餐窗口套件 | `ErrandSources/ErrandSource_CanteenWindow/{FrameMesh,Counter,SvcWin_*}` + `WindowSign`（Label3D） | `errand_breakfast_window_s60.glb`（西墙 x≈10.5..11.0） | 见 GLB | FrameMesh (10.65,0,−42.2)..(10.95,1.8,−39.8) |
| 打饭窗口台面 | `SceneProps/CanteenWindow/SvcWin_Counter/cant_counter` | `cant_counter.glb` / `cant_counter_cant_counter`（2 surface） | 1104 | (10.32,0,−49.79)..(11.02,1.84,−48.21) |
| 空调外机 | `Vis_FacadeEquipment/Vis_AC_C_W/E` | `ac_unit.glb` | 1788+… | y≈3.6..4.3 东西墙 |

**悬浮字（Label3D，本批当冻结件处理：不移动 / 不删除 / 不改字 / 不改样式）**：
- `ErrandSource_CanteenWindow/WindowSign` = 「早餐窗口」，world=(10.50,2.15,−41)，yaw −90，FontSize 96 × PixelSize 0.005（字高≈0.48m）；
- `SceneProps/CanteenWindow/WindowSign` = 「食堂打饭」，world=(10.90,2.15,−49)，yaw −90，FontSize 40 × PixelSize 0.005（字高≈0.20m）；
- `FacadeDetails/PlaqueText_Canteen` = 「食堂」，world=(18,1.6,−39.91)，已有真实匾背板（NamePlaque_Canteen）。

两个 WindowSign 不在 8 个冻结 content_sites 内，但被 AUD-223 与 P1a 文案/朝向断言钉住；本批仅在「食堂打饭」其后加真实背板，未改任何 Label3D 属性。

**关键约束发现（旧 AABB 决定可动范围）**：`cant_shell_trim` 的世界盒是 (10.92,0,−49.85)..(24.8,6.16,−40.2)。据此：
- 西立面（x=11 面）外侧唯一空余是 **x 10.92..11.0（外挑 ≤0.08m）**；
- 南/北/东三面外墙皮（z=−40 / −50 / x=25）都在 trim 旧盒**之外**，任何外挑件都会撑大 AABB → 按 V2b 教训 +1 dc，故本批**不做**这三面的外挑件；
- 屋顶（板顶 4.8）上方到 6.16 有 **1.36m 设备限高**。

**「左附房」核实**：全场景未发现独立的食堂附房/操作间 mesh。04 画面左侧那团白色体块经投影核对就是**早餐窗口套件本身**（0.3m 实厚白框 + 台面 + 菜单牌），不是另一栋建筑。因此工单里的「左附房加小窗/门/围栏」**无落地对象**，如实记为未做（不硬造一个新附房）。

---

## 2. 改动与哈希（§2）

做法（A 方案）：**升级并重导出既有 GLB**，在既有 mesh 上加细节；不新增独立可见节点 / 批次 / 材质槽 / 碰撞 / Label3D / 灯光 / 交互。

### 2.1 文件清单（SHA256 前 → 后）

| 文件 | 改法 | SHA256 前 → 后 |
|---|---|---|
| `art/tools/build_cant.py` | 追加 V2c 生成器（`v2c_roof_equipment` / `v2c_west_facade` / `v2c_counter_canopy` + Godot 轴 helper）；小件 `segments=1` 低面数倒角 | `87be5898…ed563e8e` → `1185d363…c869e70347` |
| `art/src/cant/cant.blend` | 由脚本重生成 | `201f13be…541764c` → `eebbdbcd…fc409fa` |
| `assets/art/models/cant/cant_shell.glb` | `export_site.py --kit cant --only cant_shell,cant_counter`（**保留内嵌图集 3 图**）重导出 | `4aed6c50…4551e744` → `3e22551a…27c7aa36` |
| `assets/art/models/cant/cant_counter.glb` | 同上 | `52d20601…9b34eac8` → `b6d39ae8…c345ee5bc` |
| `assets/art/models/cant/*.colliders.json` | **未改**（仍为空盒） | 前后同值 `34f70fbf…485281be` |
| `devtools/Audit/SceneWiringAudit.cs` | 仅新增 `AuditV2cCanteenRoof()`（AUD-808）+ 1 处调用（该文件开工时已带 B0–B6/V1/V2a/V2b 未提交改动） | 改后 `81558714…46cd91849` |

未动：其它既有 GLB/.blend（含 V2a `teach_wing_facade.glb`、V2b `teach_facade_extra.glb`、`facade_parapets.glb`、`facade_residual_s72.glb`、`facade_drainpipes_s59.glb`、`errand_breakfast_window_s60.glb`）、`src/CampusSpike.cs`（行数保持 **8762**）、`src/World/V1Environment.cs`、8 个冻结 content_sites、B5d、雾/天空/光照/DayNight、`final-tour/` 原图。

### 2.2 表面数 / 三角面（前 → 后）与前/后 AABB

| mesh | surface | tris 前 → 后 | Δ | 世界 AABB 前 = 后 |
|---|---:|---:|---:|---|
| `cant_shell_trim` | 1 | 1644 → **4632** | +2988 | (10.92,0,−49.85)..(24.80,6.16,−40.20) **逐值相同** |
| `cant_shell_wall`（运行时改名 `Canteen`） | 1 | 1320 → 1320 | 0 | (11,0,−50)..(25,4.2,−40) **逐值相同** |
| `cant_counter` | 2 | 1104 → **1368** | +264 | (10.32,0,−49.79)..(11.02,1.84,−48.21) **逐值相同** |
| 合计（两 GLB） | — | 4068 → **7320** | +3252 | 无一胀盒 |

> 面数控制：V2c 新件全部 `segments=1` 倒角（44 tris/盒，默认 2 段要 108），圆柱降为 10/12 边 + 小倒角；`cant_shell` 总计 5952 ≤ 其 S13 预算 6000，`cant_counter` 1368 ≤ 预算 2400（也 ≤ check_glb 默认 1500）。

### 2.3 落地细节（材质一律走既有 `cant_kit` 图集分区，无新材质槽）

**屋顶设备层（并入 `cant_shell_trim`）**
- 太阳能热水器组 ×2（西半屋面一南一北）：每组 2 块 30° 朝南倾斜集热板（roofdark）+ 前后钢支架 + 顶部横向连管（steel）。
- 不锈钢水箱（中偏北，避开 05 右侧树遮）：石材基座 + 4 钢支架 + 圆柱罐体 + 顶盖 + 南侧爬梯（钢）。
- 厨房排烟（中偏东）：风机箱 + 水平接管 + 立式排烟管 + 防雨钢风帽 + 支腿。
- 屋面检修口（中南）：石材 curb + 钢盖板 + 2 铰链。
- 屋面雨水口 ×2：钢短管 + 方形格栅盖板。
- 女儿墙检修爬梯（北立面内侧，顶 5.56 < 6.16）：双轨 + 2 踏棍。
- 屋面分格缝/防水压条：4 纵 + 4 横浅凸棱（roofdark）。

**西立面（并入 `cant_shell_trim`，外挑收在 0.08m 内）**
- 通长勒脚带、3 条竖向分格缝（paint 深绿）。
- 早餐窗口窗楣（roofdark）。
- **「食堂打饭」悬浮字真实背板**：外框板（plaster）+ 退芯板（paint），世界 x 10.92..10.98、y 1.85..2.45、z −4.75..−3.25（局部），字面在板前 0.02m。
- 中带实墙价目牌：木框 + 深绿芯板 + 3 条纸面横档。
- 雨水管 + 雨水斗 + 3 道卡箍（steel，北端实墙带）。
- 电箱 + 箱门（paint）+ 电缆槽 + 穿墙短管（steel）。

**打饭窗口雨棚（并入 `cant_counter` 旧盒，depth 0.68m）**
- 外挑钢檐板 + 深色檐口 fascia + 2 三角加劲肋 + 2 托架；檐口顶 1.80 < 旧盒顶 1.84。

**未做（如实）**：南/北/东三面外挑件；女儿墙压顶滴水线脚（压顶在共用的 `facade_parapets.glb`，动它会改宿舍屋面）；「早餐窗口」悬浮字背板（见 §9）；建议清单里的遮阳篷/气瓶/货箱/拖把池等生活小件（旧盒无外挑余量、且不得新增独立可见节点，未硬凑）；窗台板沿用既有 `sill_dining/sill_breakfast` 真模件。

---

## 3. C# 接入与节点清单

**无新增节点、无摆放账、无需改 `CampusSpike.cs` / `V1Environment.cs`。** 全部新几何是既有 GLB 内既有 mesh 的新增三角面，运行期沿用 `InstantiateSiteAsset("cant_shell")` + `ApplySharedKitMaterial(inst,"cant_shell")`（逐表面共享克隆）与 `InstantiateSiteAsset("cant_counter")`。因此：

- `SPIKE_BUILT nodes=1818` 不变；
- 材质仍走共享缓存（逐 surface `IsSharedMaterial` true，MaterialOverride 为空，与 S13 原口径一致）；
- 阴影沿用 S13 原口径 **On**。

---

## 4. AUD-808 内容（审计 228 → 229）

新增唯一断言 `AUD-808`（挂在既有组内，`_groups` 固定 48，不改任何旧断言）：

- `CanteenShellRoot/CanteenKit_Shell/cant_shell` 在树；`cant_shell_trim` 与 `Canteen`（墙）两 mesh 齐备；
- 每 mesh 恰 **1 surface**、mesh 资源名后缀 `<名>`、逐表面材质共享、`CastShadow == On`、组内零碰撞；
- **世界 AABB 逐值锁定**（±1cm）：trim (10.92,0,−49.85)/(13.88,6.16,9.65)、wall (11,0,−50)/(14,4.2,10)——证明没有任何 mesh 撑出旧盒；
- 逐 mesh 三角面锁定：trim **4632** / wall **1320**；
- 打饭窗口雨棚并入 `cant_counter`：surf==2（cant_kit + cant_glass）、逐表面共享材质、tris **1368**、AABB (10.32,0,−49.79)/(0.70,1.84,1.58) 未胀。

读数：`SCENE_AUDIT_PASS checks=229 na=1 failures=0 groups=48/48 unimplemented=0`（清理后复跑同值，`audit-after-cleanup.log`）。

---

## 5. 门禁逐项实际读数

环境：PowerShell 7；`DOTNET_ROOT`/`PATH` 前置；Godot `~/.todo/.../Godot_v4.7.2-stable_mono_win64_console.exe`。日志全部在 `reports/archive/blender-migration/v2c/`。

| # | 命令 | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` | **0 错 / 30 警** | `rebuild.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj` | **772 / 772，失败 0** | `xunit.log` |
| 3 | gdUnit4Net **冷缓存首跑**（移走 zip/lock 到 `%TEMP%\v2c_gdunit4_cache`） | **4 / 4，失败 0** | `gdunit4-cold.log` |
| 4 | gdUnit4Net **热缓存重跑** | **4 / 4，失败 0** | `gdunit4.log` |
| 5 | `check_no_code_geom.py` | **PASS files=1 hits=1 baseline=1** | `check_no_code_geom.log` |
| 6 | `audit_code_geometry.py --check` | **PASS content_sites=8 baseline=8**（0 stale / 0 unclassified） | `audit_code_geometry.log` |
| 7 | `check_local_paths.py` | **PASS files=2665** | `check_local_paths.log` |
| 8 | `godot --headless --path . --quit-after 30000` | `SPIKE_BUILT nodes=1818`；`SPIKE_PASS built=1818 walked=101.4m on_floor=True`；`DORM2F_WALK 4/4 fell=False`；`P1A_PASS checks=1332` | `spike.log` |
| 9 | `godot --headless --path . -- --audit` | **SCENE_AUDIT_PASS checks=229 na=1 failures=0 groups=48/48** | `audit.log` / `audit-after-cleanup.log` / `audit-final.log`（最终 rebuild 后复跑同值） |
| 10 | `--p22-perf --resolution 1564x1021 --quality=Medium` ×3 | 见 §6 | `p22-perf-1..3.log` |
| 11 | 临时探针 `--v2c-probe` | **V2C_PROBE_RESULT PASS**（trimTris=4632 wallTris=1320 counterTris=1368；三盒逐值等于改造前；两个悬浮字文本未变） | `probe-headless.log` |
| 12 | `check_glb.py` 被改 GLB | shell `--max-tris 6000`：TRIS **5952 PASS** / slots=1 PASS / PIVOT FAIL（cx=−0.04，世界原点 pivot，kit 设计）；counter `--max-tris 2400`：TRIS **1368 PASS** / slots=2 PASS / PIVOT FAIL（cx=−0.33，贴墙中心 pivot，kit 设计） | `check_glb.log` |

补充：GLB 改哈希后必须先 `godot --headless --path . --import` 再跑游戏（`import.log`）；实测直接跑游戏会加载 `.godot/imported` 旧缓存（tris 仍是旧值），这是流程坑，不是回归。

---

## 6. 性能 3 次读数与预算对照

固定口径：1564×1021、Medium、GUI 前台空闲；每次前静置 25s。

| 指标 | 本批预算 | 实测 1 / 2 / 3 | 取最大/中位 | 结论 |
|---|---|---|---|---|
| dc | 三次全 ≤699，中位 ≤698 | **697 / 698 / 698** | 中位 **698** | **通过**：所有新件都在旧 AABB 内，dc 与 V2b（698）同档、未新增可见批次 |
| prim | ≤ +25k（≤911,741） | 888,590 / 889,993 / 889,993 | 889,993 | **通过**：相对 886,741 为 +3,252 |
| vram | ≤1800 | 1757 / 1757 / 1757 | 1757 | **通过**：与 V2b 持平 |
| frame_ms 中位 | ≤27.5 | 25.71 / 24.36 / 23.74 | 中位 **24.36** | **通过**：低于 V2b 中位 24.14 的邻近档，低于 V1 终态 26.41 |

> dc 结构说明：本批把「不胀盒」作为硬约束执行（AUD-808 锁死三个 AABB），因此没有触发 V2b 的「胀盒 +1 dc」。第 1 次 697 与 V2b 个别轮次 697 同档，属视锥/NPC 抖动。

---

## 7. 截图证据与视觉核对

before（V1 终态对照，**未改动**）：`reports/archive/blender-migration/final-tour/04-canteen-breakfast-0900.png`、`05-canteen-roof-0900.png`
after：`reports/archive/blender-migration/v2c/after/`

| 文件 | 机位 | 时刻 | 作用 |
|---|---|---|---|
| `04-canteen-breakfast-0900.png` | `(3,1.65,-33)` yaw −50° pitch 0.07 | 09:00 | 04 定点复拍（同 final-tour 口径；独立自由相机 Fov=70，隐藏玩家可视子树/UI） |
| `05-canteen-roof-0900.png` | `(18,10,-30)` → `(18,4.2,-45)` | 09:00 | 05 定点复拍（同 final-tour 口径） |
| `24-v2c-roof-close-0900.png` | `(17.5,8.2,-35.5)` → `(17.6,4.9,-45.5)` | 09:00 | 屋顶设备近景（太阳能组/水箱/排烟/检修口/分格缝） |
| `25-v2c-service-0900.png` | `(6.6,1.75,-49)` → `(11.2,1.6,-49)` | 09:00 | 打饭窗口近景（雨棚/「食堂打饭」背板/价目牌/管线） |

**视觉核对结论（不夸大）**：
- 05 屋顶不再是「两根管 + 一个盒」：读出**太阳能集热板组（2 组 4 块，倾斜带支架）**、**不锈钢水箱（带支架/爬梯）**、**厨房排烟（风机箱+立管+防雨风帽）**、**检修口**、**屋面雨水口**、**检修爬梯**、**分格缝**，≥3 类设备可读且不挡 05 构图、不遮远处宿舍。
- 04 食堂西立面不再是大片素灰墙：读出**打饭窗口外挑雨棚**、**「食堂打饭」真实背板**（的字不再悬空）、**木框价目牌**、**竖向分格缝/勒脚**、**雨水管+雨水斗**、**电箱+电缆槽**；屋面设备沿女儿墙一字排开，轮廓有变化。
- 25 近景确认：雨棚檐口/托架、背板与字面间距（约 2cm）、台面器物与墙面分格条均无穿模；未见悬空、漏光、z-fighting 或缝隙。
- **不足**：西立面受旧 AABB 限制只能外挑 8cm，雨棚/招牌偏「贴面」，体积感弱于理想挑檐；屋面设备集中在西半与中部，东侧大片屋面仍偏空；「早餐窗口」字仍悬空（见 §9）。

---

## 8. 临时工具清理确认

- 已删除：`devtools/V2cProbe.cs` + `V2cProbe.cs.uid`、`devtools/V2cShot.cs` + `V2cShot.cs.uid`；调试残留 `art/src/cant/cant.blend.dbg` / `.dbg1` 已删。
- `devtools/DevToolsEntry.cs` 已还原：移除 `--v2c-probe` / `--v2c-shot` 两个分支，`git status` 中该文件**干净（不在改动列表）**、全仓 `V2c*` 无残留。
- devtools 重编译 **0 警告 0 错误**；清理后 `--audit` 复跑仍 `checks=229 ... failures=0`。
- 原始件备份留 `%TEMP%\v2c_backup\`（原 GLB/blend/colliders/脚本）；冷缓存备份留 `%TEMP%\v2c_gdunit4_cache\`。
- `src/CampusSpike.cs` 行数 **8762**（保持）；无残留 Godot 进程；中间文件均在 `%TEMP%`，未入仓库。

---

## 9. 偏离与降级说明（如实）

1. **「早餐窗口」悬浮字未加背板**：字面 world x=10.50，而 `cant_shell_trim` 旧盒西界 x=10.92，差 **0.42m**；在既有 mesh 内做背板要么离字过远（仍显悬空），要么撑大 AABB（+1 dc）。按工单「若偏离过远则记录并放弃」，**本批放弃该子项**，只在墙面加了独立价目牌/分格缝等层次。
2. **南/北/东立面未做**：这三面外墙皮在 trim 旧盒之外，任何外挑件都会胀盒 +1 dc；本批只做西立面 + 屋面。04 中露出的东/北立面仍偏素（若 12/13 航拍露空，属其它批次）。
3. **女儿墙压顶线脚未做**：压顶/女儿墙在 `facade_parapets.glb`（与宿舍共用），修改会同时改宿舍屋面并在无工单授权下扩大影响面；如实记未做。
4. **「左附房」不存在**：如 §1，04 左侧白块是早餐窗口套件，不是独立建筑，故「附房加小窗/门/围栏」无对象。
5. **check_glb.py 结果为 RESULT FAIL**：两件都是 **PIVOT FAIL**（`cant_shell` cx=−0.04、`cant_counter` cx=−0.33）——S13 kit 是「世界原点 / 贴墙中心」pivot 设计（PIPELINE 允许，运行期挂 `_teachingScaleRoot`/`window`），与改造前同类；按各自预算 `cant_shell 5952≤6000`、`cant_counter 1368≤2400`，TRIS 均 PASS；mesh 名/material slots 均保持。
5b. **`images` 不是 0 而是保持 3**：`cant_shell/cant_counter` 原本就内嵌 `cant_kit` 的 baseColor/ORM/normal 三张图集（`export_site.py --kit cant`，非 `--no-tex`）。实测若按 V2a/V2b 的 `--no-tex` 重导出会丢图集、运行期整体刷白（已复现并回退），与工单「材质沿用该 GLB 既有/共享材质」冲突，故保留 images=3；这是对着工单里通用写法「images=0」的**有意偏离**，理由如实记录在此。
6. **色彩受限**：新件只能用既有 `cant_kit` 图集分区色（深绿/深灰蓝/钢/木/石），不能引入新材质颜色；立体感靠分区色差 + 投影。
7. **dc 余量仍贴顶**：本批 697–698，红线 699、median 698 通过但结构性余量未恢复；后续批次仍需「并入旧盒、不胀盒」。
8. **工作区未提交**：B0–B6 + V1a–V1e + V2a + V2b + 本批改动全部本地未提交；未 commit / 未 push。

---

## 10. 未解决风险

1. **早餐窗口招牌仍悬空**：V2 标牌系统统一仍未覆盖「早餐窗口」（需另立「可后退 AABB 或换悬挂方案」的小批）。
2. **04 西侧雨棚深度不足**：dc 约束下只能贴面 8cm，若要真实挑檐需重估 dc 预算。
3. **东侧屋面与南立面仍空**：本批未触及，12/13 鸟瞰里的食堂体量仍有素面。
4. **静态账本依赖**：headless 无法回读 MultiMesh 实例变换，摆放类断言/探针依赖装配期账（与既有批次同口径）。
5. **工作区未提交**：是否提交需主 Agent 决策。

---

*本报表述均以归档日志为依据；凡「未做」「放弃」「不足」「FAIL」等判定均为如实记录，不修饰为全绿。*
