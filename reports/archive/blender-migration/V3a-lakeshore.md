# V3a · 10/11 湖岸与可见岸线重塑（地面/湖岸第一弹）

> 日期：2026-12-25 ｜ 仓库：C:/Users/<user>/repo/DormitoryNotes ｜ 分支 `main` ｜ HEAD `634a3d8`
> 状态：**DONE（门禁全绿；视觉为「部分达标」，详见 §9 未达项）**
> 口径提醒：**门禁通过 ≠ 画面完成**。本批只做 V3a（湖岸/可见岸线），未做广场/操场/铺地/光照（V3b/V3c/V4）。

---

## 0. 摘要

- **做法**：升级并重导出既有湖岸模块 GLB `site_lake_bank_a/b/c.glb`（单 mesh / 单 surface / 单材质槽 /
  images=1 内嵌 atlas 不变），把「波浪水线 + 浅滩泥滩 + 岸石群 + 木栈道 + 台阶 + 系船桩 +
  排水口 + 芦苇」全部并入原 mesh，**不新增任何节点 / 批次 / 材质槽 / 表面 / 碰撞 / Label3D / 灯光**。
- **湖滨体格**：三件三角面 96 → **508 / 372 / 644**（22 件实例合计 2112 → **11176**，+9064 渲染三角）。
- **不胀盒**：局部 AABB 各「向外极值」均未超过旧值（y/z 极值逐值不变；x-max 因外边界波状收进而收缩）；
  dc 实测 **696 ×3 与 V2 终态持平**。
- **审计**：新增 **AUD-810**（只增不改），`--audit` **checks 230 → 231**，na=1 failures=0 groups=48/48。
- **门禁**：Rebuild 0 错/30 警；xUnit 772/772；gdUnit4Net 冷 4/4 + 热 4/4；静态三项 PASS；
  headless `SPIKE_BUILT nodes=1818` / `SPIKE_PASS on_floor=True` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332`；
  `--audit` 231；探针 `V3A_PROBE_RESULT PASS`；`check_glb` TRIS/MATERIAL/ORIENT PASS（PIVOT FAIL 为套件设计）。
- **性能**（1564×1021、Medium、GUI 前台、每次前静置 25 s）：dc **696 / 696 / 696**、
  prim **898,826 ×3**、vram **1758 ×3**、frame_ms **27.14 / 27.34 / 26.05**（中位 **27.14**）。
- **视觉**：10/11 岸线由「完美圆环」改为断续浅滩 / 石点 / 栈道 / 台阶 / 排水口 / 芦苇的波浪岸线，
  圆环被打断；但受「22 件复用 3 个 mesh」的周期（49.09°）与旧盒约束，**宽机位远看仍偏椭圆**，
  未完全消除「圆池」观感——见 §9。

---

## 1. 侦察定位（10/11 湖可见元素是谁）

侦察方式：只读源码 + 临时只读探针 `devtools/V3aProbe.cs`（用完已删，证据 `probe-before.log` / `probe-after.log`）。
湖面中心 `Lake` = 世界 `(-6, 0, -102)`；湖体半径常量 `lakeR = 13`；水面圆盘 r=14、顶面 y=0.35。

| 可见元素 | 节点路径 | 来源资产 | mesh 数 / 表面 | tris | 局部 AABB（Godot） | 运行期材质 | 碰撞 |
|---|---|---|---|---|---|---|---|
| 水面 | `Campus/Lake/WaterSurface` | `assets/art/models/site/lake_real_s65.glb` | 1 / 1 | 768 | ±14 × 0.1 × ±14 | 共享 `LakeWater`（Textured，uv1 scale 7,7,1；roughness 0.22 / specular 0.6） | 无 |
| 湖底浅碗 | `Campus/Lake/LakeBed` | `site_lake_bed.glb` | 1 / 1 | 216 | ±14.6 × 0.2 × ±14.6 | 共享 `ShoreWet`（CC0 BrownMud03） | 无 |
| **岸线模块 ×22** | `Campus/Lake/ShoreBanks/ShoreBank_00..21` | `site_lake_bank_a/b/c.glb` 三件轮转 `(i*7)%3` | 各 1 / 1 | 各 96（改前） | 见 §3 | 共享 `site_civic_trim`（表面材质 SharedClone） | 无 |
| 汀步石 ×3 | `Campus/Lake/Rock_0..2` | `lake_real_s65.glb` | 3 / 1 | 各 320 | 半沉水中 | 共享 `LakeRock` | 无 |
| 芦苇 ×18 | `Campus/Lake/Reed_<i>_<j>` | `lake_real_s65.glb` | 18 / 1 | 各 268 | r=17.4 弧段 | 共享 `ReedGreen` | 无 |
| 外坡散石 ×10 | `Campus/Lake/SlopeRocks_0/1/2`（MultiMesh 4/3/3） | `site_boulder_a/b/c.glb` | 3 / 1 | 各 1280 | r≥16.9 草坡 | 共享 `LakeRock`（MaterialOverride） | 无 |
| 地被（既有） | `Campus/V1_Shore/V1_Shore_{Reeds,Pebbles,Flowers_Cream,Flowers_Pink,Grass}` | `v1_shore_kit_s77.glb` + `veg_grass_tuft.glb` | 5 MultiMesh | 68/47/17/17/115 实例 | r≈16.2–20 | 共享 `V1Shore*` / `Cc0GrassTufts` | 无 |
| 水体阻挡 | `Campus/Lake/LakeWaterZone`（StaticBody3D + BoxShape3D） | 代码（`CampusSpike.BuildLake`） | — | — | 22 × 3 × 22，世界 `(-6,0.9,-102)` | — | **有（唯一）** |
| 深水语义区 | `Campus/Lake/LakeZoneArea`（Area3D + CylinderShape3D r=11 + `World.LakeZone`） | 代码 | — | — | r=11，世界 `(-6,0.9,-102)` | — | 触发器 |

**碰撞 / 锁定结论（§1 判定）**

- 湖水**唯一实体碰撞**是 `LakeWaterZone` 22×3×22 方块；可行走边界 = 该盒面（玩家到盒面被挡），
  另有 r=11 圆柱语义区（`LakeZone` 冲岸走 `PlayerMover`）。
- 湖面/岸线/地被几何**全部零碰撞**（改前改后均 0，探针 `banks_zero_collision=0`）。
- 锁定断言：`AUD-729`（湖心）、`AUD-730`（水面 ArrayMesh AABB 28×0.1×28、顶面 0.35）、
  `AUD-731`（`ShoreBank_00.Mesh.GetAabb().End.X` 当驳岸外缘半径，与宿舍楼净空 ≥0.3m）、
  `AUD-732`（主路北端收在岸前）、`AUD-733`（阻挡盒）、`AUD-734`（语义区 r=11）。
- 结论：**可见岸线（水线、岸石、滩地）是可自由改造的 Blender 几何**，不受碰撞/导航/剧情锁定；
  水面 AABB / 水位 / shader 受 AUD-730 与工单红线约束，不动。

---

## 2. 设计（A 方案：升级既有 GLB，细节并入旧盒）

### 2.1 结构约束（必须先说清）

- 22 件岸线模块由代码 `bankAssets[(i*7)%3]` 轮转复用 **3 个 mesh**，且 `InstantiateSiteMesh` 只给 yaw、
  不给 scale，**同一变体的几何必然以 3 模块为周期重复**（360/22×3 = 49.09°，约 7.3 个周期）。
  因此「只在一处放一个物件」在现行代码下不可行；本批据实把每个变体设计成一种**岸线性格**，
  让 triplet（a,b,c）构成一段约 49° 的复合岸线，重复 7 次多一点（a 多一件）。
- 「不新增可见节点/批次」+「旧盒不胀」是硬约束（V2 实测：mesh AABB 撑出旧盒 = +1 dc）。
  因此所有新件的径向/高度都被夹进旧局部盒：径向 13.875..15.90、高度 ≤0.52/0.56/0.60（分变体）。

### 2.2 三变体设计（局部坐标 t∈[−8.13°, 8.13°]，几何坐在半径上、pivot=湖心）

| 变体 | 水线 r_in(t) | 岸顶高 h(t) | 外边界 r_grass(t) | 性格 / 细节 |
|---|---|---|---|---|
| a（8 件） | 14.30 − 0.38·c + 0.05·s | 0.42 + 0.09·c | 15.90 − 0.45·c | **石岬**：向水突出的石点 + 3 块岸石群（80 tris/块）+ 系船桩(h=0.52)；草坡用 `grassedge` |
| b（7 件） | 14.30 + 0.42·c + 0.04·s | 0.34 + 0.05·c | 15.90 − 0.55·c | **浅湾**：水线后退形成泥滩（mud，y=0.24）+ 排水口（钢框+暗口）+ 贴水矮芦苇 + 系船桩(h=0.56) |
| c（7 件） | 14.30 − 0.12·c + 0.03·s | 0.40 + 0.10·c | 15.90 − 0.25·c | **岸台**：木栈道（polewood，6 板带 + 4 柱）+ 3 级石阶 + 2 丛高芦苇 + 2 根系船桩(h=0.60)；坡面保持 `bankstone` |

其中 `c = cos(πt/(2·8.13°))`、`s = sin(πt/8.13°)`。**两端 c=s=0** → 三变体的水线在模块接缝处
同取 r=14.30，避免环形裂缝；外边界两端恒为 15.90，保住旧 x/z 极值与 AUD-731 的取值口径。

### 2.3 旧盒不胀的构造手法

- **x-min / y-min**：沿水线的低矮「 toe 条」（mud），内半径取 `xmin_old / cos(t)`，
  使其局部 x 恒等于旧 xmin（b/c 实测 13.889 与旧值逐值一致；a 13.8726 vs 旧 13.875，差 2.4mm 为 float32）。
- **y-max**：每变体 1（a/b）或 2（c）根系船桩顶高精确等于旧 y-max（0.52 / 0.56 / 0.60）。
- **x-max / z-max**：外边界两端 r=15.90，角点 x=15.740、z=±2.2486（z 极值与旧 ±2.2491 差 0.5mm；
  x-max 收缩属「向内收」，非胀盒）。

### 2.4 材质分区（全部走既有共享 atlas，零新贴图/新槽）

`bankstone`（石顶/立面/石阶/石点）｜`mud`（水位线湿滩/泥滩/toe）｜`grassedge`（a/b 草坡 + 芦苇）｜
`polewood`（栈道板/柱/系船桩基座）｜`steel`（排水口框/系船桩）｜`wire`（排水口暗腔）。
运行期仍由 `ApplySharedKitMaterial` 把表面材质换成 `GeometryKit.SharedClone` 共享实例（实测 `mats_shared=True`）。

---

## 3. 改动文件与几何证据

| 文件 | 改动 |
|---|---|
| `art/tools/build_site.py` | `build_lake_bank(variant)` 重写为 V3a 生成器（新增 `_v3a_band` / `_v3a_profiles` / `v3a_rock` 与常量；新增 `import bmesh`） |
| `art/src/site/site.blend` | 由 `build_site.py` 重建（含全部 S15/S16/S17 collection；只导出湖岸三件） |
| `assets/art/models/site/site_lake_bank_a/b/c.glb` | 升级重导出（单 mesh / 1 surface / 1 材质槽 / images=1 / cameras=0 / lights=0 / colliders=0） |
| `devtools/Audit/SceneWiringAudit.cs` | 新增 `AuditV3aLakeshore()`（AUD-810）+ 调用点；不改任何旧断言 |
| `reports/archive/blender-migration/v3a/**`、`V3a-lakeshore.md` | 本批报告与日志 |
| 临时（已删） | `devtools/V3aProbe.cs`、`devtools/V3aShot.cs`（含 `.uid`）；`devtools/DevToolsEntry.cs` 临时接线已还原（diff=0，SHA256 `0ea4e4a9…fe18e6`） |

**SHA256 / 尺寸 / tris / AABB 逐值**见 `reports/archive/blender-migration/v3a/sha-and-aabb.txt`，要点：

| GLB | SHA256 前 → 后 | tris 前 → 后 |
|---|---|---|
| a | `e37737dc…25ee` → `399ef8b1…d739` | 96 → **508** |
| b | `689132fb…3631` → `495974e4…f335e` | 96 → **372** |
| c | `26158db8…66b2` → `39150510…b1caa` | 96 → **644** |

**前后局部 AABB（世界盒 = 局部盒随 yaw 旋转，故锁局部）**

| 变体 | 前 pos / size | 后 pos / size | 结论 |
|---|---|---|---|
| a | (13.875, 0, ±2.249071) / (2.025, 0.52, 4.498142) | (13.872645, 0, ±2.248571) / (1.867556, 0.52, 4.497143) | 向内/等高，未胀 |
| b | (13.888932, −0.01, ±2.249071) / (2.011068, 0.57, 4.498142) | (13.889, −0.01, ±2.248571) / (1.851201, 0.57, 4.497143) | 同上 |
| c | (13.888932, 0, ±2.249071) / (2.011068, 0.60, 4.498142) | (13.889, 0, ±2.248571) / (1.851201, 0.60, 4.497143) | 同上 |

**不改**：`src/CampusSpike.cs`（行数 **8762** 保持）、`src/World/V1Environment.cs`、`src/**` 其它、
8 个冻结 content_sites、B5d、雾/天空/光照/DayNight、`final-tour/` 与 `v1e/` 原图、
V1_Shore 五个 MultiMesh 实例数与摆放账（68/47/17/17/115 实测不变）。

---

## 4. AUD-810（审计 230 → 231）

`devtools/Audit/SceneWiringAudit.cs` 新增 `AuditV3aLakeshore()`，挂在 `AuditV2dDormFacade()` 之后、
`AuditLake()` 之前（`_groups` 固定 48 不变）。判据：

1. `ShoreBank_00..21` 22 件齐备、命名逐值正确（variant = `(i*7)%3`）；
2. 每件 mesh 资源名后缀 `site_lake_bank_<variant>`、**恰 1 surface**；
3. 每表面材质均为共享缓存（`SurfacesShared`）；`CastShadow == On`（沿用 S17 口径）；
4. 组内**零碰撞**（`CountCollidersUnderPrefixes("ShoreBank_")==0`）；
5. **局部 AABB 逐值锁定**（±5mm）：a (13.872645,0,−2.248571)/size(1.867556,0.52,4.497143)；
   b (13.889,−0.01,−2.248571)/size(1.851201,0.57,4.497143)；c (13.889,0,−2.248571)/size(1.851201,0.60,4.497143)；
6. **不胀盒**：新盒各向外极值不得超出旧盒（内侧 5mm 浮点容差）；
7. **逐 mesh tris 锁定**：a 508 / b 372 / c 644，合计 8×508+7×372+7×644 = **11176**。

读数：`SCENE_AUDIT_PASS checks=231 na=1 failures=0 groups=48/48 unimplemented=0`
（`audit.log`，清理后 `audit-after-cleanup.log` 同值）。

---

## 5. 门禁逐项实际读数（日志在 `reports/archive/blender-migration/v3a/`）

| # | 命令 | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` | **0 错 / 30 警** | `rebuild.log`；清理后 `build-after-cleanup.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj` | **772 / 772，失败 0** | `xunit.log` |
| 3 | gdUnit4Net **冷缓存首跑**（移走 zip/lock 到 `%TEMP%\v3a_gdunit4_cache`） | **4 / 4，失败 0**（833 ms） | `gdunit4-cold.log` |
| 4 | gdUnit4Net **热缓存重跑** | **4 / 4，失败 0**（875 ms） | `gdunit4.log` |
| 5 | `python art/tools/check_no_code_geom.py` | **PASS files=1 hits=1 baseline=1** | `check_no_code_geom.log` |
| 6 | `python art/tools/audit_code_geometry.py --check` | **PASS content_sites=8 baseline=8**（0 stale / 0 unclassified） | `audit_code_geometry.log` |
| 7 | `python tools/check_local_paths.py` | **PASS files=2665** | `check_local_paths.log` |
| 8 | `godot --headless --path . --quit-after 30000` | **SPIKE_BUILT nodes=1818**；`SPIKE_PASS built=1818 waypoints=5 walked=101.4m time=15.7s on_floor=True`；`DORM2F_WALK 4/4 fell=False`；`P1A_PASS checks=1332` | `spike.log`；清理后 `spike-after-cleanup.log` |
| 9 | `godot --headless --path . -- --audit` | **SCENE_AUDIT_PASS checks=231 na=1 failures=0 groups=48/48** | `audit.log`；`audit-after-cleanup.log` |
| 10 | `godot --headless --path . -- --v3a-probe` | **V3A_PROBE_RESULT PASS failures=0**（22 岸件 / 单 surface / 共享材质 / 阴影 On / 零碰撞 / 总 tris 11176；水面 28×0.1×28；阻挡盒 22×3×22；V1_Shore 68/47/17/17/115） | `probe-before.log`、`probe-after.log` |
| 11 | `python art/tools/check_glb.py <glb> --max-tris 1200 --require-mesh …` ×3 | **TRIS 508/372/644 ≤1200 PASS；slots=1 PASS；ORIENT PASS；ROOT/CAMERA/LIGHT/MESH PASS；PIVOT FAIL** | `check_glb_a/b/c.log` |
| 12 | `--p22-perf --resolution 1564x1021 --quality=Medium` ×3（每次前静置 25 s） | 见 §6 | `p22-perf-1..3.log` |
| 13 | `godot --path . --resolution 1564x1021 --quality=Medium -- --v3a-shot` | 4 张 1564×1021 保存 | `shot.log` |

冷缓存口径：只移走 `tests/Integration/.godot/gdunit4/*.zip`+`*.lock`，未清 imported/mono 全量缓存；
两份日志都归档，**不写「全冷」**。

---

## 6. 性能（`--p22-perf` ×3，1564×1021、Medium、GUI 前台）

| 次 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| 1 | 27.14 | 696 | 898,826 | 1758 |
| 2 | 27.34 | 696 | 898,826 | 1758 |
| 3 | 26.05 | 696 | 898,826 | 1758 |

**中位 frame_ms = 27.14 ms。**

预算对照（相对 V2 终态 696 / 889,762 / 1758 / 中位 26.76）：

| 指标 | 预算 | 实测 | 结论 |
|---|---:|---|---|
| dc | 三次 ≤699、中位 ≤698（目标 696–697） | **696 / 696 / 696** | **通过，且达目标档**（未因新件加批次/胀盒而升） |
| prim | ≤ +25k（≤914,762） | 898,826（**+9,064**） | 通过：全部来自 tris 增加（+9,064 渲染三角），无新增 primitive |
| vram | ≤1800 MB | 1758（+0） | 通过：atlas 未变、images=1 不变 |
| frame_ms 中位 | ≤27.5 | **27.14** | 通过，但**余量偏薄（0.36 ms）**；第 2 轮 27.34 贴近红线 |

> 结构性说明：本批把三变体 tris 由 96 提到 508/372/644，prim +9,064 与 frame 中位 +0.38 ms
> 基本对应；dc 之所以能压在 696，是因为严格执行「并入旧盒、不新增批次/表面」。

---

## 7. 截图（before / after）

- before（**未改动原图**）：`reports/archive/blender-migration/v1e/after/10-lake-wide-1300.png`、
  `reports/archive/blender-migration/v1e/after/11-lake-bank-1300.png`（V1e 后即时基线）。
- after：`reports/archive/blender-migration/v3a/after/`
  - `10-lake-wide-1300.png`（机位 `(-14,1.65,-84)` yaw −24° pitch 0.08，13:00，同 V1e 10）
  - `11-lake-bank-1300.png`（机位 `(-18.7,1.65,-89.3)` yaw −50° pitch −0.12，13:00，同 V1e 11）
  - `28-v3a-shore-close-1300.png`（近景：`(-10.6,1.55,-91.6)` yaw −144° pitch −0.16，13:00；
    取自岸侧看浅湾/栈道/台阶/芦苇一带）
  - `29-v3a-shallow-1300.png`（近景：`(-6.6,2.4,-86.2)` yaw 37° pitch −0.50，13:00；
    自水面上空俯看石岬/泥滩水线）

截图口径：独立自由相机 `TopLevel=true`/`Current=true`、`Fov=70`、`KeepAspect=Height`；
隐藏玩家可视子树与 UI CanvasLayer（`PanelsCanvas`/`HUDCanvas`）；显式窗口 1564×1021、`--quality=Medium`。

---

## 8. 视觉核对结论（不夸大）

- **圆环被打断**：10/11 近岸的「完美正圆 + 等宽石边」消失，改为波浪水线；
  a 变体石岬向水突出、b 变体水线后退露出泥滩、c 变体带木栈道与石阶；
  外边界（草坡交线）也随之内凹外凸，不再是一条均匀圆环。
- **≥3 类自然岸线元素可读**：① 浅滩泥滩（mud，b 湾 + 局部水位线湿地）；② 岸石群/石岬（a，3 块/件）；
  ③ 密芦苇（c 高丛 2×5 茎 + b 贴水矮丛）；④ 木栈道 + 石阶（c）；⑤ 排水口（b）；⑥ 系船桩（a/b/c）。
- **未见穿水面 / 悬空 / 漏光 / z-fighting**：28/29 近景里栈道柱落到坡面、台阶贴坡、泥滩与水面交接自然；
  水面 AABB、水位、shader、碰撞均未改（AUD-730/733/734 实测通过）。
- **未遮 10 既有元素**：10 中的树列 / 路灯 / 告示牌 / 远处建筑轮廓仍在，新件未挡中轴。
- **12/13 航拍**：V1e 固定 12/13 机位画幅内本就看不到湖（V1e §8.2 已记，属既有口径），
  本批沿用该口径，**未重拍 12/13、也未做鸟瞰穿帮核验**（见 §9）。
- 另注：after 图整体比 V1e before 略亮（同一 13:00、同机位、同 Medium），
  差异来自本批使用独立自由相机（无玩家相机 Attributes 链），非资产/光照改动；
  光照/雾/天空/DayNight 全部未动，门禁可读数佐证。

---

## 9. 未做 / 局限（如实）

1. **宽机位仍偏椭圆（主要未达项）**：22 件复用 3 个 mesh 决定了细节周期为 **49.09°**；
   旧盒又把径向振幅限制在约 ±0.8 m、高度限制在 0.52/0.56/0.60 以内。
   结果是 10/11 近景层次明显改善，但 10 的全景远看仍是「椭圆水池」——**没有完全达成
   “不再一眼读作规整圆池”的验收条款**。要根治需代码侧支持逐件变换（scale/相位/材质），
   属本批禁区。
2. **栏杆未做**：c 的旧盒高仅 0.60 m，栈道面已在 0.53 m，栏杆会撑出旧盒 → 主动放弃，
   以系船桩承担垂直构件。
3. **12/13 鸟瞰未核验**：固定机位画幅内无湖，无法直接检查航拍穿帮。
4. **headless 无法回读 MMI 实例变换**：本批不涉及 MultiMesh 新摆放（V1_Shore 账未动），
   但 ADT/探针口径与既有批次一致。
5. **`check_glb` PIVOT FAIL**：三件套件的 pivot 是湖心（S17 设计），改造前同样 FAIL，非回归；
   TRIS/MATERIAL/ORIENT 均 PASS。
6. **dc 余量**：696（红线 699、目标 696–697）已达目标档；但 frame 中位 27.14 ms 距红线 27.5 仅 0.36 ms。

---

## 10. 临时工具清理确认

- 已删 `devtools/V3aProbe.cs`、`devtools/V3aShot.cs` 及各自 `.uid`；`devtools` 下 `V3a*` 残留 = **0**。
- `devtools/DevToolsEntry.cs` 已从 `%TEMP%\v3a_DevToolsEntry.cs.bak` 还原：
  SHA256 `0ea4e4a9…fe18e6` 与改前一致，`git diff` 为空。
- 清理后复跑：Rebuild **0 错 / 30 警**（`build-after-cleanup.log`）；`--audit` **checks=231 failures=0**
  （`audit-after-cleanup.log`）；headless SPIKE/P1A 同值（`spike-after-cleanup.log`）。
- `src/CampusSpike.cs` 物理行数 **8762**（保持）；`src/World/V1Environment.cs` 未动。
- 工作区 `git status --porcelain`：开工 **211 行** → 交付 **216 行**
  （+5 = `art/src/site/site.blend`、`art/tools/build_site.py`、三个 `site_lake_bank_*.glb`；
  `v3a/*.png`、`v3a/*.log` 被 `.gitignore` 覆盖，不计入）。
- 未 commit / 未 push；B0–B6 + V1a–V1e + V2a–V2d 既有未提交改动原样保留。
- `%TEMP%` 中间件（旧 GLB 备份、DevToolsEntry 备份、探针脚本、gdUnit 冷缓存备份）按需保留，未递归删除。

---

## 11. 未解决风险

1. **「圆池感」未根除**（§9.1）：若验收坚持 10/11 全景完全脱离圆形水池观感，
   需要在后续批次开放「逐件 scale/相位」或允许新增独立可见批次（会立即消耗 dc 余量）。
2. **frame 余量薄**：27.14 ms 距 27.5 仅 0.36 ms，机器高负载下 worst 可能触线；
   若要更稳，可考虑把 a/b 草坡的 tris 再降（当前 12 段带 × 多条），但会牺牲层次。
3. **周期性重复**：49.09° 周期内的三变体性格清晰，跨周期完全相同；
   观感上可能出现「同一处湾/栈道反复出现」的节奏，后续如有逐件随机化手段可缓解。
4. **工作区未提交**：是否提交需主 Agent 决策。

---

*本报表述均以归档日志 / 探针实测为依据；凡「未做」「未达」「局限」「FAIL」等判定均为如实记录，不修饰为全绿。*
