# V3b · 09 广场与铺地治理（地面/广场重塑第二弹）

> 日期：2026-12-25 ｜ 仓库：C:/Users/<user>/repo/DormitoryNotes ｜ 分支 `main` ｜ HEAD `634a3d8`
> 状态：**DONE（门禁全绿；视觉「部分达标」——圆盘轮廓/铺地达标，周边垂直家具受阻未做，见 §9）**
> 口径提醒：**门禁通过 ≠ 画面完成**。本批只做 V3b（09 广场圆盘 + 铺地模块），未做操场（V3c）、湖岸（V3a 已收口）、光照（V4）。

---

## 0. 摘要

- **做法**：升级并重导出两个既有 GLB——`plaza_terrazzo_s64.glb`（三层水磨石圆盘）与 `site_plaza_slab.glb`（2m 湿前庭铺地模块），全部细节并入旧 mesh / 旧 AABB，**不新增任何可见节点 / 批次 / 表面 / 材质槽 / 碰撞 / Label3D / 灯光**。
- **圆盘**：外缘由正圆改为 **16 瓣扇贝轮廓**（瓣尖落在坐标轴，x/z 极值仍等于旧半径）、盘面 **16 扇区放射分格浅浮雕**、外缘起拱收边、内盘中心 medallion、同心缩缝加深；三件三角面 6400 → **8960**（+2560）。
- **铺地**：`site_plaza_slab`  module接缝 16mm → **5mm**，并按 4×4 单元把 UV 覆写进既有 `site_ground_trim` 九区（granite 分色带 / asphalt 深色修补与污渍区 / concrete 修补块 / joint 深色嵌块）；**拓扑与三角面不变（80 面）**，以守住 prim 预算（该模块被 `Vis_WetForecourt` 复用 **578 次**，任何拓扑加密都会按实例数放大）。
- **不胀盒**：圆盘三件局部/世界 AABB 与旧值逐值相同（浮点 ≤4e-7 m）；铺地模块仅顶面外缘每边 +5.5mm（内缩 8mm→2.5mm 的直接结果），无任何断言锁定该盒。
- **审计**：新增 **AUD-811**（只增不改），`--audit` **checks 231 → 232，na=1 failures=0 groups=48/48**。
- **门禁**：Rebuild 0 错 / 30 警；xUnit **772/772**；gdUnit4Net 冷 **4/4** + 热 **4/4**；静态三项 PASS；headless `SPIKE_BUILT nodes=1818` / `SPIKE_PASS on_floor=True` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332`；探针 `V3B_PROBE_RESULT PASS failures=0`；`check_glb` TRIS/MATERIAL/ORIENT/SIZE PASS、**PIVOT FAIL（套件原点口径，非回归）**。
- **性能**（1564×1021、Medium、GUI 前台、每次前静置 25 s）：dc **696 / 696 / 696**、prim **900,458 ×3（+1,632）**、vram **1758 ×3**、frame_ms **27.29 / 26.27 / 26.10**（中位 **26.27 ms**）。**四条红线全部达标**。
- **视觉**：09 after 里「三个正圆片」的剪影被打破（花瓣/扇贝形广场），铺地从「2m 深色大方格」变为分色/修补的小规格板材；但**圆盘周边树池/花坛/座凳/地灯未做**（硬约束下无落地对象，见 §9），故判「部分达标」。

---

## 1. 侦察定位（§1）

侦察方式：只读源码 + 临时只读探针 `devtools/V3bProbe.cs`（用完已删，证据 `reports/archive/blender-migration/v3b/probe.log`，1483 mesh / 92 MultiMesh）。

### 1.1 节点 / 资产对照

| 可见元素 | 节点路径 | 来源资产 | mesh/表面 | tris | 局部 AABB（Godot） | 运行期材质 | 碰撞 |
|---|---|---|---|---|---|---|---|
| 外圈散水盘 | `Campus/PlazaTerrazzo/PlazaApron` | `assets/art/models/site/plaza_terrazzo_s64.glb` | 1 / 1 | 1792→2560 | ±10.2 × 0.04 × ±10.2，node pos (16,−0.010,−70) | 共享 `PlazaApron`（Solid，运行时 MaterialOverride） | 无 |
| 压边环 | `Campus/PlazaTerrazzo/PlazaRing` | 同上 | 1 / 1 | 1792→3072 | ±9.5 × 0.045 × ±9.5，pos (16,0.0025,−70) | 共享 `PlazaRing`（Solid） | 无 |
| 水磨石内盘 | `Campus/PlazaTerrazzo/PlazaTerrazzoInner` | 同上 | 1 / 1 | 2816→3328 | ±8.4 × 0.04 × ±8.4，pos (16,0.015,−70) | 共享 `PlazaTerrazzo`（Textured Terrazzo，Uv1Scale 6,6,1） | 无 |
| 09 圆盘周边地表 | `Campus/Ground`（MultiMesh n=1260） | `site_ground_tile.glb` | 1 / 1（每实例） | 80/件 | 顶面 y=0（CustomAABB 覆盖 120×170） | 共享 `GroundGrass` 世界空间 shader | **碰撞真源 `Ground_Collider`（StaticBox 120×0.2×170 @(0,−0.1,−50)）** |
| 「粗黑方格铺地」本体 | `Campus/Vis_WetForecourt`（MultiMesh n=578） | `site_plaza_slab.glb` | 1 / 1 | 80/件 | 2×0.055×2（旧 1.984 顶面），顶面 y=0.022 | 共享 `SiteGroundTrim`（MaterialOverride，VertexColorUseAsAlbedo=true） | 无 |
| 步道（同一资产族） | `Campus/Path_Teaching`（n=16） | `site_pave_walk.glb` | 1 / 1 | 268/件 | 2.5×2，顶面 y=0.03 | 共享 `SiteGroundTrim` | 无 |
| 路缘 / 雨水篦 | `Site_CurbLine`(178) / `Site_DrainGrates`(16) | `site_curb.glb` / `site_drain_grate.glb` | 各 1 | — | 沿主路 x=±3.15 | 共享 `SiteGroundTrim` | 无 |
| 既有树池 | `V1_Trees_Pits`(18) / `V1_Street_Pits`(10) | V1 树池模块（MultiMesh） | — | — | 散布 | V1 共享 | 无 |

### 1.2 广场范围内既有 V1d 街具（本批一律不动）

`Bench_4(12,−70)`、`TrashCan_2(12.5,−72)`、`Lamp_18(6,−76.5)`/`Lamp_19(26,−76.5)`、`PhoneBooth(17,−73.1)`、`Battery_Plaza(14,0.65,−66)`、`DormSuppliesStation(x≈20.3–23.3,z≈−75.6)`、`MailParcel(20,−73.5)`、`Rec_Store SpotPost(9,−73.1)`、树 `Vis_Tree_05(9,−72)`。

### 1.3 碰撞 / 锁定结论

- 广场铺装**唯一真源是 `Ground_Collider`**（StaticBody3D，120×0.2×170 顶面 y=0）；圆盘零碰撞（AUD-614）。地面行走高度、导航不受本批影响。
- 既有锁定：**AUD-611/612/613**（圆盘 ArrayMesh + AABB 20.4×0.04 / 19.0×0.045 / 16.8×0.04 + 顶面标高 0.010/0.025/0.035）、**AUD-614**（广场零碰撞）；**AUD-715**（草地/主路世界空间 shader 挂载）、**AUD-724/725/726**（场地模块实例数 1260/15/16/578/178/16、落位高度、前庭 34×68 与 CustomAabb、无 BoxMesh 残留）；**AUD-541**（共享材质）；P1a 不读广场几何。
- **纯视觉可改**：圆盘三件与铺地模块均为 Blender 几何，无碰撞/导航/剧情绑定，且运行期以共享材质覆盖，改几何不改材质即可。

### 1.4 与工单前提的两处偏差（如实，先口头汇报并经确认按可行子项推进）

1. **09 画幅内没有「大块深色方格铺地」**：09 机位 (28,2.0,−63.5)→(16,2.2,−71) 看向宿舍前广场，画幅内圆盘周边是**草地**（`Ground` 草地方格）。粗黑大方格的真正载体是 `Vis_WetForecourt`（教学楼前湿前庭，34×68，**04/06 可见**）与 `Path_Teaching`。故本批「铺地」落在 `site_plaza_slab`。
2. **圆盘旧盒是扁平盒**：y 向仅 0.04/0.045/0.04，顶面最高 0.035m；周边也没有任何可容纳垂直构件的既有盒。树池/花坛/座凳/地灯（0.3–0.5m 高）放进去必然**胀盒**，违反「新件并入旧 AABB 不胀盒」与拟增的 AUD-811 不胀判据；**新增独立可见节点/批次又被工单禁止**。经提问确认，本批做可行子项、把周边家具列为受阻项（§9）。

---

## 2. 设计（A 方案：升级既有 GLB，细节并入旧盒）

### 2.1 圆盘（`plaza_terrazzo_s64.glb`，三件）

坐标：node-local Godot 系，node 原点即旧圆柱中心；CampusSpike 用旧锚点钉回，顶面标高由代码保证，故 AUD-611~613 继续成立。

| 特征 | 实现 | 是否吃预算 |
|---|---|---|
| ① 扇贝轮廓 | 外缘半径 `R·s(θ)`，`s=1−a+a·cos(16θ)`；16 瓣、瓣尖在坐标轴（θ=k·22.5°），故 max\|x\|=\|z\|=R 不变 | 只增加角段，不吃额外径向带 |
| ② 放射分格 | 盘面 16 扇区交替浅浮雕（奇扇区比基准低 1.8mm）；与扇贝同相 | 零额外几何（仅高度函数） |
| ③ 同心收边 | 外缘 0.90R–1.0R 起拱带回顶面；既有同心缩缝加深到 3.5–4.0mm（仍在半高内） | 径向带边缘 |
| ④ 中心 medallion | 内盘 r<0.16R 抬回顶面成圆形心盘 | 一个径向边界 |
| 角段数 | apron 160 / ring 128 / inner 128（均能被 16 整除，扇区边界落在顶点上） | — |

**为什么不做更醒目的拼花**：三件材质为 `Solid`/`Textured`，均**未开 VertexColorUseAsAlbedo**，颜色由共享材质固定（运行时覆盖），几何浅浮雕在 13:00 高日照、15–20m 视距下投影不足；在「不新增贴图/材质槽/批次」的前提下，**剪影（扇贝轮廓）是唯一能稳定读到大尺度变化的手段**。放射分格/收边已做但主要在近景可读。

### 2.2 铺地（`site_plaza_slab.glb`）

模块 2×2m、厚 0.055（pivot 顶面中心），被 `Vis_WetForecourt` 复用 **578 次**。设计约束：**拓扑与三角面必须不变**（80 面），否则 prim 按 578 倍放大（预算仅 +6,000）。因此：

- 周边内缩 **8mm → 2.5mm**：模块间接缝由 16mm 收到 **5mm**（粗黑直缝变细）；
- 保持 4×4 拓扑（0.5m 单元）；
- 逐单元把 UV 覆写进 `site_ground_trim` 既有九区（**零新贴图、零新增面**）：
  - `granite` 分色带单元 ×2、`asphalt` 深色修补/污渍单元 ×1、`concrete` 修补块 ×1、`joint` 深色嵌块 ×1，其余 `wetstone` 基底；
  - 效果：远看不再是均质深色大方格，而是带分色带与修补块的板材铺装。
- **未做**：井盖 / 排水篦 / 路缘草边。原因：井盖/篦子放进入module会每 2m 重复一次（读作密集井盖），路缘在广场周边不存在（广场边缘就是草地）；把这些做进 `site_plaza_slab` 会引入明显重复母题，主动放弃（见 §9）。

---

## 3. 改动文件与几何证据

### 3.1 文件清单

| 文件 | 改动 | SHA256 前 → 后 |
|---|---|---|
| `art/tools/build_plaza_terrazzo_s64.py` | 重写为 V3b 生成器（扇贝/放射分格/收边/medallion） | 改前未留档（见下注） |
| `art/src/site/plaza_terrazzo_s64.blend` | 由新脚本重建 | 改前未留档（见下注） |
| `assets/art/models/site/plaza_terrazzo_s64.glb` | 升级重导出（3 mesh / 3 材质名 / images=0） | `90a457f2…38d6b` → `a0278995…efde45` |
| `art/tools/build_site.py` | `build_plaza_slab` 重写（窄缝 + 逐单元 UV 分区） | `1e5fc5e2…da03` → `a0701952…d21a0` |
| `art/src/site/site.blend` | 重建（仅 `site_plaza_slab` 集合内容变化） | `4d0204fc…cb134` → `5cff0d24…0876` |
| `assets/art/models/site/site_plaza_slab.glb` | 重导出（**保留内嵌图集 images=1**，未用 `--no-tex`） | `ec200f60…7c36a` → `dd2e0b04…fdf09` |
| `devtools/Audit/SceneWiringAudit.cs` | 新增 `AuditV3bPlazaPaving()`（AUD-811）+ 调用点 | 见 git diff |
| `reports/archive/blender-migration/v3b/**`、`V3b-plaza-paving.md` | 报告与日志 | — |
| 临时（已删） | `devtools/V3bProbe.cs`、`devtools/V3bShot.cs`（含 `.uid`）；`DevToolsEntry.cs` 临时接线已还原（diff=0，SHA256 `0ea4e4a9…fe18e6`） | — |

> 注：`plaza_terrazzo_s64.blend` / `build_plaza_terrazzo_s64.py` 自 B4b 起即为**未跟踪新件**，重建时直接覆盖且未先备份，改前哈希无法留档（流程疏忽，已如实记）。可核验的改前证据是 **GLB 改前 SHA256**（上表，已核对 Git LFS 指针 oid 一致）+ B4b 报告 §2.1 的 tris/AABB 记录。`site_plaza_slab.glb` 改前哈希来自 LFS 指针 `ec200f60…`，与本地改前文件一致。

### 3.2 逐 mesh tris / 表面数 / AABB（前后）

| GLB / mesh | 表面数 前→后 | tris 前→后 | 局部 AABB 尺寸 前→后 | 结论 |
|---|---|---|---|---|
| plaza / `part_PlazaApron` | 1→1 | 1792→**2560** | (20.4,0.04,20.4)→同值 | 不胀 |
| plaza / `part_PlazaRing` | 1→1 | 1792→**3072** | (19.0,0.045,19.0)→同值 | 不胀 |
| plaza / `part_PlazaTerrazzoInner` | 1→1 | 2816→**3328** | (16.8,0.04,16.8)→同值（浮点 −1e-6） | 不胀 |
| slab / `site_plaza_slab` | 1→1 | 80→**80** | (1.984,0.055,1.984)→(1.995,0.055,1.995) | 顶面外缘 +5.5mm/边（窄缝直接结果） |

- 圆盘 **tris 合计 6400 → 8960（+2560）**；世界 AABB 三件逐值不变（探针实测 (5.8,−0.03,−80.2)..(26.2,0.01,−59.8) 等，前=后）。
- `colliders.json` 两件均**前后同值**（`34f70fbf…485281be`，空盒），零新增碰撞。
- 材质槽 1/1/1（plaza）、1（slab）；`images` plaza=0、slab=1（沿用各自旧口径）；节点名/层级不变。

---

## 4. AUD-811（审计 231 → 232）

`devtools/Audit/SceneWiringAudit.cs` 新增 `AuditV3bPlazaPaving()`，挂在 `AuditV3aLakeshore()` 之后、`AuditLake()` 之前（`_groups` 固定 48 不变）。判据：

1. 圆盘三件在树、`ArrayMesh`、**恰 1 surface**；
2. 运行期 `MaterialOverride` 为共享材质（`GeometryKit.IsSharedMaterial`，与 AUD-806 同口径；GLB 自带 fallback 表面材质不入缓存，故不判表面材质）；
3. `CastShadow == On`（沿用原口径）；
4. `mesh.ResourcePath` 含 `plaza_terrazzo_s64`；
5. 组内**零碰撞**（`CountCollidersUnderPrefixes(_spike,"Plaza")==0`）；
6. **局部 AABB 逐值锁定 ±5mm**：apron (−10.2,−0.02,−10.2)/(20.4,0.04,20.4)；ring (−9.5,−0.0225,−9.5)/(19.0,0.045,19.0)；inner (−8.4,−0.02,−8.4)/(16.8,0.04,16.8)；
7. **不胀盒**：不得撑出旧盒（±5mm）；
8. **逐 mesh tris 锁定** 2560 / 3072 / 3328，合计 **8960**；
9. 铺地模块 glb 直读：单 surface、**80 面**、顶面 footprint 1.995×1.995（±2mm）；
10. `Vis_WetForecourt` 仍 578 实例 + `SiteGroundTrim` 共享实例。

读数：`SCENE_AUDIT_PASS checks=232 na=1 failures=0 groups=48/48 unimplemented=0`（`audit.log`；清理后 `audit-after-cleanup.log` 同值）。`na=1` 为永久 NA 的 AUD-582。

---

## 5. 门禁逐项实际读数（日志在 `reports/archive/blender-migration/v3b/`）

| # | 命令 | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` | **0 错 / 30 警** | `rebuild-after-cleanup.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj` | **772 / 772，失败 0** | `xunit.log` |
| 3 | gdUnit4Net **冷缓存首跑**（移走 zip/lock） | **4 / 4，失败 0**（858 ms） | `gdunit4-cold.log` |
| 4 | gdUnit4Net **热缓存重跑** | **4 / 4，失败 0**（898 ms） | `gdunit4.log` |
| 5 | `python art/tools/check_no_code_geom.py` | **PASS files=1 hits=1 baseline=1** | `check_no_code_geom[-after-cleanup].log` |
| 6 | `python art/tools/audit_code_geometry.py --check` | **PASS content_sites=8 baseline=8**（0 stale / 0 unclassified） | `audit_code_geometry[-after-cleanup].log` |
| 7 | `python tools/check_local_paths.py` | **PASS files=2665** | `check_local_paths[-after-cleanup].log` |
| 8 | `godot --headless --path . --quit-after 30000` | **SPIKE_BUILT nodes=1818**；`SPIKE_PASS built=1818 waypoints=5 walked=101.4m time=15.7s on_floor=True`；`DORM2F_WALK 4/4 fell=False`；`P1A_PASS checks=1332` | `spike[-after-cleanup].log` |
| 9 | `godot --headless --path . -- --audit` | **checks=232 na=1 failures=0 groups=48/48** | `audit[-after-cleanup].log` |
| 10 | `godot --headless --path . -- --v3b-probe` | **V3B_PROBE_RESULT PASS failures=0**（圆盘 tris/AABB、铺地 80 面、前庭 578） | `probe.log` |
| 11 | `check_glb.py` ×2 | plaza：ROOT/CAMERA/LIGHT/MESH/TRIS 8960/MATERIAL/ORIENT **PASS**，**PIVOT FAIL**；slab：TRIS 80/MATERIAL/ORIENT/SIZE **PASS**，**PIVOT FAIL** | `check_glb_plaza.log`、`check_glb_slab.log` |
| 12 | `--p22-perf --resolution 1564x1021 --quality=Medium` ×3（每次前静置 25 s） | 见 §6 | `p22-perf-1..3.log` |
| 13 | `godot --path . --resolution 1564x1021 --quality=Medium -- --v3b-shot` | 3 张 1564×1021 保存 | `shot.log` |

`check_glb` 的 **PIVOT FAIL 为套件原点口径**（多件语义套件无单一底面中心 pivot；改前同样 FAIL），**非回归**；TRIS/MATERIAL/ORIENT/SIZE 均 PASS。

---

## 6. 性能（`--p22-perf` ×3，1564×1021、Medium、GUI 前台、每次前静置 25 s）

| 次 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| 1 | 27.29 | 696 | 900,458 | 1758 |
| 2 | 26.27 | 696 | 900,458 | 1758 |
| 3 | 26.10 | 696 | 900,458 | 1758 |

**中位 frame_ms = 26.27 ms。**

预算对照（相对 V3a 后基线 696 / 898,826 / 1758 / 中位 27.14）：

| 指标 | 预算 | 实测 | 结论 |
|---|---:|---|---|
| dc | 三次 ≤699、中位 ≤698（目标 696–697，绝不 700） | **696 / 696 / 696** | **通过，达目标档**（未因新件加批次/胀盒而升） |
| prim | ≤ +6,000（≤904,826） | 900,458（**+1,632**） | 通过：来自圆盘 tris +2,560（视锥/合批后 prim 增量小于资产增量），铺地面数不变 |
| vram | ≤1800 MB | 1758（+0） | 通过：atlas 未变；slab 保留 images=1 |
| frame_ms 中位 | ≤27.5（目标 ≤27.2） | **26.27** | 通过且低于目标档（三轮原值 27.29/26.27/26.10 已如实记录） |

---

## 7. 截图

- **before**（未改动原图）：`reports/archive/blender-migration/v2d/after/09-plaza-terrazzo-1300.png`（另复制一份到 `reports/archive/blender-migration/v3b/before/`）。
- **after**：`reports/archive/blender-migration/v3b/after/`
  - `09-plaza-terrazzo-1300.png`：机位 `(28,2.0,−63.5)` yaw 57.99° pitch 0.014，13:00，同 V2d 09。
  - `30-v3b-plaza-close-1300.png`：近景 `(24,1.8,−62)` yaw 45° pitch −0.125，13:00（东南低机位看西北，避开 (9,−72) 树冠）。
  - `31-v3b-paving-close-1300.png`：近景 `(−6,0.8,−40)` yaw 33.69° pitch −0.108，13:00（湿前庭铺地）。

截图口径：独立自由相机 `TopLevel=true` / `Current=true`、`Fov=70`、`KeepAspect=Height`；隐藏玩家可视子树与 `PanelsCanvas`/`HUDCanvas`；显式窗口 1564×1021、`--quality=Medium`。

---

## 8. 视觉核对结论（不夸大）

- **「三个正圆片」剪影被打破**：09 after 中圆盘外缘由正圆变为 16 瓣扇贝/花瓣形，草盘交界随之内凹外凸；近景 30 可清楚读到扇贝轮廓与外缘起拱收边。这是本批最明确的收益。
- **铺地不再是大方格**：近景 31 中湿前庭由均质深色 2m 方格变为带 **granite 分色带 / asphalt 深色修补 / concrete 修补块 / joint 深色嵌块** 的板材铺装，板缝由 16mm 收到 5mm；可讀类别 ≥3（分色带、修补块、深色嵌块/污渍）。
- **未见穿模 / 悬空 / 漏光 / z-fighting**：09 与近景中盘面交接、盘草交界、铺地分色块均自然；水面/水位/shader/碰撞未动。
- **未遮既有元素**：09 中 V2a/V2d 立面、V1d 长椅/宣传栏/电话亭/供给站、树阵均在，新件未挡中轴。
- **放射分格/中心 medallion 在读感上偏弱**：13:00 高日照 + 15–20m 视距下，盘面浅浮雕（1.8–4.0mm）基本不可辨；它们主要服务近景与未来更斜的光照（V4）。**不把「拼花层次」说成已达成**。

---

## 9. 未做 / 局限（如实）

1. **圆盘周边树池 / 花坛 / 座凳 / 地灯 / 铺装收边（垂直构件）未做——受阻项**：
   - 圆盘旧盒 y 向仅 0.04/0.045/0.04（顶面最高 0.035m），周边无任何可容纳 0.3–0.5m 高构件的既有盒；放入即胀盒，违反工单「不胀盒」与 AUD-811 不胀判据。
   - 新增独立可见节点/批次被工单禁止；`BuiltCount=1818` 不可变。
   - **可行方案建议**（需主 Agent 决策、另立批次）：
     a. 允许新增 1 个 `MultiMeshInstance3D`（家具件共用一个 module，实例摆放），代价是 dc +1（余量 3 格）且需改 `CampusSpike.cs`（当前工单禁止改行数）；
     b. 放宽「单件必须并入旧盒」为「允许外扩盒 + 允许 dc 中位 ≤698」，把家具并回圆盘/邻近铺地盒；
     c. 复用现有 V1d 街具的 GLB（prop_bench/trashcan/street_lamp）做「变体」——会改动全部同类实例，需要逐件拆分资产，工程量最大。
2. **井盖 / 排水篦 / 路缘草边未做**：放进 2m 模块会每 2m 重复成密集母题；广场周边无实体路缘（边缘即草地）。如要做，建议在后续批次给 `site_plaza_slab` 配独立「角部模块 / 边部模块」（会增加 MultiMesh 或实例，需 dc 预算）。
3. **09 画幅看不到铺地**：本批铺地收益只在 04/06（教学楼前湿前庭）；09 圆盘周边仍是草地。若验收要求 09 画幅内出现铺地变化，需要另立「圆盘周边铺装」批次（同样受第 1 条盒约束）。
4. **`site_pave_walk`（06 步道）未改**：它已有 0.25m 分格，粗缝问题不如 `site_plaza_slab` 突出；为控 prim 未纳入。
5. **`check_glb` PIVOT FAIL**：预期（套件原点口径），非回归。
6. **改前哈希留档不全**：`plaza_terrazzo_s64.blend` / `build_plaza_terrazzo_s64.py` 改前未备份（未跟踪件被覆盖），已在 §3.1 注明；GLB 级改前哈希完整。
7. **工作区未提交**：未 commit / 未 push；B0–B6 + V1a–V1e + V2a–V2d + V3a 既有未提交改动原样保留。

---

## 10. 临时工具清理确认

- 已删 `devtools/V3bProbe.cs`、`devtools/V3bShot.cs` 及各自 `.uid`；`devtools` 下 `V3b*` 残留 = **0**。
- `devtools/DevToolsEntry.cs` 已从 `%TEMP%\v3b_DevToolsEntry.cs.bak` 还原：SHA256 `0ea4e4a902c485f8b6bf867f1c7e17aaeded1057ba37a80f94c4f3c789fe18e6`，`git diff` 为空。
- 清理后复跑：Rebuild **0 错 / 30 警**；`--audit` **checks=232 failures=0**；headless SPIKE/P1A 同值（`*-after-cleanup.log`）。
- 中间裁剪图（`v3b/_probe/crop_*.png`）已删；空目录 `v3b/_probe/` 保留（未做递归/目录删除）。
- `src/CampusSpike.cs` 物理行数 **8762**（保持）；`src/World/V1Environment.cs` 未动。
- `git status --porcelain`：开工 **218 行** → 交付 **220 行**（+2 为本批涉及的资产/脚本条目；既有 B0–B6+V1+V2+V3a 改动原样保留，未 reset / 未 checkout / 未 clean / 未 stash / 未 commit / 未 push；`v3b/*.png`、`v3b/*.log` 被 `.gitignore` 覆盖，不计入）。

---

## 11. 未解决风险

1. **周边家具受阻**（§9.1）：若验收坚持「圆盘周边出现树池/花坛/座凳/地灯至少 3 类可读」，本批**不达标**，需按 §9.1 方案另立批次。
2. **拼花/medallion 可读性弱**：浅浮雕在正午顶光下几乎不可见；若要求近景也读出扇形拼花，需要在「允许新增贴图/材质槽」或「放开盒高」之间二选一，超出本批约束。
3. **铺地分色/修补的重复周期**：`site_plaza_slab` 每 2m 重复同一 4×4 分区母题，规律性较强；要更自然需要多模块轮转（会增实例/批次）。
4. **frame 余量**：中位 26.27 ms（红线 27.5），本轮第 1 次 27.29 ms 仍偏高（与既有批次同现象，密集构建后瞬时）；机器高负载下 worst 可能触线。
5. **工作区未提交**：是否提交需主 Agent 决策。

---

*本报表述均以归档日志 / 探针实测为依据；凡「未做」「受阻」「局限」「FAIL」等判定均为如实记录，不修饰为全绿。*
