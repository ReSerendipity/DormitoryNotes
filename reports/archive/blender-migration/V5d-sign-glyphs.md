# V5d · 标牌字形实体化（合规路径 B：Label3D Visible=false + 字形并入既有 GLB 既有 mesh）

> **后续更新（2026-12-27，V8b）**：本文中候选 C「真实背板在 `cant_shell_trim`、被 AUD-808 精确锁 `trimTris == 4632` 而受阻」的表述已被后续落地取代——V8 以独立凹刻字牌 `cant_shell_sign` 落地「食堂打饭」，V8b 又经授权回收旧 `sign_board_outer/inner`；AUD-808 精确锁现为 **trim 4,588 tris**、trim 世界 AABB 西界 **10.913**（其余断言不变）；详见 [V8-canteen-sign.md](V8-canteen-sign.md) §12。本文历史读数保持原样，不改写。

> 日期：2026-12-26 ｜ 仓库：`C:/Users/<user>/repo/DormitoryNotes` ｜ 分支 `main` ｜ 开工 HEAD `9c6ce1a`
> 状态：**DONE（落地 2 牌 + 顶点色对比度修复 + 证据齐全；重启前 perf 曾触红线 27.61>27.5，重启后同口径复测 25.56 通过；对比度修复后 perf 中位 24.28，审计 239，after 已复拍且两牌可读）**
> 口径提醒：**门禁通过 ≠ 画面完成**。本批只做 V5a §3.1 D 的合规路径 B；A（公共电话）/ B（宿舍楼）落地；C / D / E 如实受阻未动。未 commit / 未 push。
> 本批改动仅限：2 个既有 GLB + 2 个 `.blend` + 2 个生成脚本 + `src/CampusSpike.cs`（2 个 Label3D 置 `Visible=false`；宿舍匾换用白底顶点色专用共享材质）+ `src/GeometryKit.cs`（`Solid()` 按名开 `VertexColorUseAsAlbedo`，同 V3c 先例）+ `devtools/Audit/SceneWiringAudit.cs`（新增 AUD-818）+ 本报告与 `v5d/` 证据。未动树 / 街道家具 / 教室与南门英雄件 / cant_shell / cant_counter / errand 早餐窗 / 其它资产；未新增贴图、材质槽、节点；未改任何旧断言。临时只读/截图脚本与预览图已删（保留 `%TEMP%\v5d-backup\` 改前备份 8 件、`%TEMP%\v5d-v1-backup\` 对比度修复前状态 9 件）。

---

## 0. 摘要

- **落地 2 牌**：`公共电话`（4 字凹刻进 `PhoneBooth_Sign`）、`宿舍楼`（3 字凹刻进 `NamePlaque_Dorm` / mesh `Cube.002`）。两牌对应 Label3D 节点与文案原样保留、仅 `Visible=false`（沿用 `SchoolSign` 先例）。
- **面数**：`phone_booth.glb` 5,216 → **7,718 tris**（+2,502，其中招牌板 188 → 2,690）；`facade_name_plaques.glb` 36 → **3,116 tris**（+3,080，其中宿舍匾 12 → 3,092）。渲染 prim 912,958 → 914,316（+1,358，含视锥裁剪）。
- **不变量**：两 GLB 的 mesh 名 / 节点名 / 层级 / 表面数（逐件 1 surface）/ 材质（各 1 个共享材质）/ `images=0` / 旧 AABB **逐值保持**（凹刻只减材料）；`SPIKE_BUILT nodes=1818` 不变；`--audit` **checks 238 → 239，failures=0**（新增 AUD-818）。
- **门禁**：Rebuild **0 错 / 30 警**；xUnit **784/784**；gdUnit4Net **4/4**；三静态全 **PASS**；spike `SPIKE_BUILT nodes=1818` / `SPIKE_PASS` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332`；`--audit` **239**。
- **性能（1564×1021、Medium、GUI 前台、每轮前静置 25 s）**：重启前 frame_ms **27.61 / 27.87 / 26.15（中位 27.61）**，**触红线 27.5**；同轮环境为 CPU 1,044 MHz / 负载 93% / 可用内存 3,743 MB。**机器重启后同口径复测：25.97 / 25.56 / 24.36（中位 25.56 ≤ 27.5）**，dc 692/691/692、prim 915,719/914,316/915,719、vram 1758，四条红线全过（详见 §6.1，两组读数如实并存）。
- **after 实拍**：**已拍 2 张**（公共电话亭 / 宿舍楼名牌近景，1564×1021、09:00 昼间；`v5d/after/*.png` + `shot*.log`）；**对比度修复（顶点色墨）后复拍定稿**，两牌字形清晰可读。
- **对比度（路线 A）**：凹刻槽底/槽壁写浅墨顶点色（板色区由原数值还原），运行期承接 mesh 用**白底 + `VertexColorUseAsAlbedo`** 的共享材质（`PhoneBoothSignMat` / 新 `DormPlaqueBoard`，均走 `GeometryKit.Solid` 缓存，AUD-541 合批口径不破）；导出用 `--vertex-color-mode ACTIVE`。电话牌底板偏亮偏冷、宿舍匾比教学/食堂匾偏浅（详见 §7-4，遗留校准项）。

---

## 1. 逐牌判定表

| 牌 | 判定 | 承载 mesh / GLB | 字 | 结果与原因 |
|---|---|---|---|---|
| A 公共电话 | **落地** | `PhoneBooth_Sign` / `site/phone_booth.glb` | 「公共电话」4 字 | 凹刻入既有招牌板（0.74×0.20×0.045），凹深 0.030；Label3D `PhoneBooth/PhoneSign` `Visible=false`，Text/位置不动 |
| B 宿舍楼 | **落地** | `NamePlaque_Dorm`（mesh `Cube.002`）/ `site/facade_name_plaques.glb` | 「宿舍楼」3 字 | 凹刻入既有匾板（2.06×0.85×0.06），凹深 0.030；Label3D `PlaqueText_Dorm` `Visible=false`（教学/食堂两块仍可见），Text/位置不动 |
| C 食堂打饭 | **受阻** | 工单猜测 `cant/cant_counter.glb`；**实测真实背板在 `cant/cant_shell.glb` 的 `cant_shell_trim`** | 「食堂打饭」4 字 | ①前提不符：`cant_counter.glb` 只有 1 mesh（2 surface，AABB 0.7×1.8×1.58），无背板；②唯一含背板的 `cant_shell_trim` 被 **AUD-808 精确锁 `trimTris == 4632`**、`cant_counter` 被锁 `counterTris == 1368`；加字形必破旧断言（只增不改）→ 不做。详见 §5 |
| D 第一中学 | **受阻** | `SouthGate_NamePylon` / `site/south_gate_real_s66.glb` | 竖排「第一中学」4 字 | 承载名碑现 1,472 tris，被 **AUD-816 锁 [1300,1600]**，仅剩 128 tris 预算；实测本批字体单字约 500–1,000 tris，4 字必超 1600。同 GLB 的 `PostL`(1404∈[1200,1500]) / `_Lamp`(628∈[600,750]) 预算更小，无合规落点 → 不做（不放宽 AABB、不改 AUD-816） |
| E 早餐窗口 | **受阻** | `site/errand_breakfast_window_s60.glb` | 「早餐窗口」4 字 | 字面 world (10.50,2.15,−41)；套件内最高既有面为 `FrameMesh`（世界 y≤1.8，局部 ±0.9 + node T y=0.9），菜单牌顶 y≈1.875，**没有任何既有 mesh 表面到达 y≈2.15**；任何底板/字形都须撑过该 GLB 旧 AABB → 胀盒（V2c §9 已放弃同一子项）→ 不做 |

- **其余冻结件**：图书馆 / 小卖部 / 活动点牌 / 北大门 `SchoolSign`（已是隐藏 + 实体刻字先例）等未动。

---

## 2. 改前 / 改后只读探针（证据 `v5d/probe-before.log` / `probe-after.log`）

一次性只读解析脚本（`%TEMP%` 临时，收尾已删）：逐 GLB 读 nodes/meshes/materials/images 与逐 mesh 的 surface 数、tris、材质名、局部 AABB（glTF POSITION accessor min/max）。

### 2.1 落地 GLB 逐 mesh 对照

| GLB | mesh（节点名） | surface | tris 前→后 | 材质（不变） | 局部 AABB 前→后 (m) |
|---|---|---:|---|---|---|
| `site/phone_booth.glb` | `PhoneBooth_Frame` | 1→1 | 3,688→3,688 | `DormRealS51` | 1.02×2.2726×1.02 → 同值 |
| 同上 | `PhoneBooth_Glass` | 1→1 | 24→24 | `DormRealS51` | 0.828×0.58×0.70 → 同值 |
| 同上 | `PhoneBooth_Phone` | 1→1 | 1,316→1,316 | `DormRealS51` | 0.345×0.4195×0.13 → 同值 |
| 同上 | **`PhoneBooth_Sign`** | 1→1 | **188→2,690** | `DormRealS51` | **0.74×0.20×0.045 → 同值**（min −0.37/1.88/0.4025，max 0.37/2.08/0.4475） |
| 同上 | 合计 | — | **5,216→7,718（+2,502）** | 1 种 | nodes=5 / meshes=4 / images=0 不变 |
| `site/facade_name_plaques.glb` | `Cube.001` / `NamePlaque_Canteen` | 1→1 | 12→12 | `BoardFrame` | 1.54×0.85×0.06 → 同值 |
| 同上 | **`Cube.002` / `NamePlaque_Dorm`** | 1→1 | **12→3,092** | `BoardFrame` | **2.06×0.85×0.06 → 同值**（min 14.97/4.675/−78.99，max 17.03/5.525/−78.93） |
| 同上 | `Cube` / `NamePlaque_Teach` | 1→1 | 12→12 | `BoardFrame` | 2.06×0.85×0.06 → 同值 |
| 同上 | 合计 | — | **36→3,116（+3,080）** | 1 种 | nodes=4 / meshes=3 / images=0 不变 |

- **mesh 名 / 节点名 / 层级**：逐值保持（含 `phone_booth` 根与 `facade_name_plaques` 根的父子结构）。
- **表面数**：逐件 1 surface；材质槽 1；`images=0` 全程不变（零新贴图、零新材质）。
- **AABB**：两件落地 mesh 的 min/max 与改前**逐值相同**（凹刻只减料，不胀盒）。
- 一处非几何变化：`PhoneBooth_Sign` 导出后 UV 属性由无变为有（布尔重三角化副产），**无贴图、材质不变**，运行期仍为纯色/共享材质，不影响接线。

### 2.2 字形来源与参数

| 牌 | 字体 | 字号(em) | 字距 | 凹深 | 字阵列中心 | 承接面 |
|---|---|---:|---:|---:|---|---|
| 公共电话 | `C:\Windows\Fonts\simhei.ttf`（黑体优先） | 0.15 | 0.165（4 字总宽 0.66 < 板宽 0.74） | 0.030（板厚 0.045，余料 0.015） | (0, 1.98) 局部 | 招牌板 +Z 前面（Blender −Y） |
| 宿舍楼 | `simhei.ttf` | 0.44 | 0.50（3 字总宽 1.50 < 板宽 2.06） | 0.030（板厚 0.06，余料 0.030） | (16.0, 5.1) 世界 | 匾板 +Z 前面（Blender −Y） |

- 做法：FONT curve（`resolution_u=6`）→ mesh → **焊接重复顶点成封闭实体** → 逐字布尔 `DIFFERENCE`（EXACT）→ 删除 cutter。焊接是必须的：Blender 5.3 的 FONT→mesh 在棱线处留下重复顶点（每条边都是 boundary），直接布尔会产生碎片（本轮实测复现并修复，见 §7-6）。
- 着色：凹刻后把承接 mesh 逐面设 **平直着色**（仅逐面属性，不动材质/表面数）。原因见 §7-7。
- **顶点色墨（对比度路线 A）**：按面分类（槽底/槽壁 = 字面，其余 = 板色）后写 CORNER 域 `FLOAT_COLOR`；因 glTF `COLOR_0` 是逐顶点属性，先按面拆分异色边界边，避免墨色在大三角面上插值扩散（只增顶点，tris/AABB/表面数不变）。板色：电话 (0.20,0.32,0.28)、宿舍匾 (0.30,0.25,0.18)；墨：(0.94,0.92,0.86)。

---

## 3. 生成脚本与 .blend

| 文件 | 改动 |
|---|---|
| `art/tools/build_dorm_real_s51.py` | 新增 `v5d_carve_glyphs()` / `_v5d_glyph_obj()`；`build_phone_booth` 内在 `assemble("PhoneBooth_Sign")` 后凹刻「公共电话」（其余 collection 与 phone booth 其余 3 mesh 不动） |
| `art/tools/build_name_plaques_s33.py` | 新增同名 helper + `v5d_paint_glyph_ink()`；`main()` 中 `NamePlaque_Dorm` 创建后凹刻「宿舍楼」并上墨（教学/食堂/图书馆不动） |
| `src/GeometryKit.cs` | `Solid()` 的 `VertexColorUseAsAlbedo` 名单追加 `PhoneBoothSignMat` / `DormPlaqueBoard`（同 V3c `TrackRed`/`FieldGreen` 先例，1 行改动、零净增行） |

对应 `.blend`：`art/src/site/dorm_real_s51.blend`、`art/src/site/site_s33_name_plaques.blend`（均由脚本整体重建，仅目标件内容变）。运行期另在 `CampusSpike.cs` 把电话牌 `signMat` 改白底、宿舍匾改用新共享材质 `DormPlaqueBoard`（教学/食堂仍 `BoardFrame`）。

导出命令（`--no-tex` + `--vertex-color-mode ACTIVE`；显式 ACTIVE 才能让本批 COLOR_0 生效，默认 AUTO/MATERIAL 会写全白）：

```
blender -b --factory-startup -P art/tools/build_dorm_real_s51.py     -- --out art/src/site/dorm_real_s51.blend
blender -b art/src/site/dorm_real_s51.blend -P art/tools/export_kit.py -- --out assets/art/models/site --only phone_booth --no-tex --vertex-color-mode ACTIVE
blender -b --factory-startup -P art/tools/build_name_plaques_s33.py  -- --out art/src/site/site_s33_name_plaques.blend
blender -b art/src/site/site_s33_name_plaques.blend -P art/tools/export_kit.py -- --out assets/art/models/site --only facade_name_plaques --no-tex --vertex-color-mode ACTIVE
```

---

## 4. 验收校验

### 4.1 前后 SHA256 / 备份

`v5d/sha256-before.txt` / `sha256-after.txt`（各 8 个文件）。改前备份在 `%TEMP%\v5d-backup\`（8 件：2 GLB + 2 blend + 2 脚本 + `CampusSpike.cs` + `SceneWiringAudit.cs`）。

### 4.2 `check_glb.py`（`v5d/check-glb-before.log` / `check-glb-after.log`）

| GLB | 改前 RESULT | 改后 RESULT | 说明 |
|---|---|---|---|
| `phone_booth.glb` | PASS | **PASS** | `--max-tris 9000`：TRIS 5,216→7,718；PIVOT 0,0,0 |
| `facade_name_plaques.glb` | FAIL（PIVOT） | FAIL（PIVOT） | 世界坐标烘焙导致 cx=1.87 / cz=−59.46，**改前改后一致**，套件/门语义原点口径；`--max-tris 5000`：TRIS 36→3,116 |

- **默认 1500 上限口径**（如实）：`facade_name_plaques.glb` 会多一条 `TRIS FAIL`（3,116 > 1500），这是加字后的新增读数，非门禁项；`phone_booth.glb` 改前 5,216 已超默认上限，改前即 FAIL(TRIS)。
- `ROOT/CAMERA/LIGHT/MATERIAL/ORIENT` 改前改后全 PASS。

### 4.3 Godot 导入

`godot --headless --path . --import` 两次（首次 14:56、更新后 15:25）均跑到 `[ DONE ] import`（尾部 1 条既有噪声 `EditorSettings not instantiated yet`，为重导入后编辑器布局关闭噪声）；`phone_booth.glb.import` / `facade_name_plaques.glb.import` mtime 已刷新为 15:25:34。

---

## 5. AUD-818（只增不改；审计 238 → 239）

- 位置：`devtools/Audit/SceneWiringAudit.cs`，新增 `AuditV5dSignGlyphs()`（挂 `AuditV5cStreetFurniture()` 之后），复用既有 `ScanHeroGlb` / `HeroMeshCount` / `HeroCheck` / `HeroTotal`。
- **判据（headless 可判）**：
  1. **Label3D 节点仍在树、Text 不变、`Visible=false`**：`PhoneBooth/PhoneSign` Text=="公共电话"；`PlaqueText_Dorm` Text=="宿舍楼"；
  2. **承接 mesh 存在、单 surface、tris ≥ 下限、AABB 对旧包络 ±10mm**：`phone_booth.glb` mesh 数=4、`PhoneBooth_Sign` tris∈[500,4000] 且尺寸 (0.74,0.20,0.045)；`facade_name_plaques.glb` mesh 数=3、`NamePlaque_Dorm` tris∈[200,5000] 且尺寸 (2.06,0.85,0.06)；
  3. **两件总 tris 下限 9000**（实 7,718+3,116=10,834，防「升级被回退」）。不锁精确值。
  4. **顶点色墨不变量**：承接 mesh 带 `COLOR_0`；运行期材质为白底 + `VertexColorUseAsAlbedo`（`MaterialOverride is StandardMaterial3D`、`AlbedoColor≈白`）。
- 读数：`SCENE_AUDIT_PASS checks=239 na=1 failures=0 groups=48/48 unimplemented=0`（对比度修复后 `v5d/audit-final.log` 仍 239；含上述 VC 判据）。

---

## 6. 门禁逐项读数（日志 `reports/archive/blender-migration/v5d/`）

| # | 命令 | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild --nologo` | **0 错 / 30 警** | `build.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | **已通过 784 / 总计 784，失败 0** | `xunit.log` |
| 3 | gdUnit4Net（热缓存，`GODOT_BIN` 已设） | **4 / 4，失败 0** | `gdunit4.log` |
| 4 | `python art/tools/check_no_code_geom.py` | **PASS files=1 hits=1 baseline=1** | `check_no_code_geom.log` |
| 5 | `python art/tools/audit_code_geometry.py --check` | **PASS content_sites=8 baseline=8（0 stale / 0 unclassified）** | `audit_code_geometry.log` |
| 6 | `python tools/check_local_paths.py` | **PASS files=2836** | `check_local_paths.log` |
| 7 | `godot --headless --path . --quit-after 30000` | **SPIKE_BUILT nodes=1818**；`SPIKE_PASS built=1818 waypoints=5 walked=101.4m on_floor=True`；`DORM2F_WALK waypoints=4/4 fell=False`；`P1A_PASS checks=1332` | `spike.log` |
| 8 | `godot --headless --path . -- --audit` | **checks=239 na=1 failures=0 groups=48/48 unimplemented=0** | `audit.log` |
| 9 | `--p22-perf` ×3 | 见 §6.1 | `p22-perf-1..3.log` |
| 10 | `--v5d-shot`（临时脚本，拍完已删） | 两机位均 `V5D_SHOT_SAVED size=1564x1021`；`V5D_DONE state=Playing minute=543` | `shot.log` |
| 11 | 清理后重编译（主工程 + devtools） | 主工程 **0 错 / 30 警**；devtools **0 错 / 0 警** | `build-after-cleanup.log`、`build-devtools-after-cleanup.log` |
| 12 | 清理后 `--audit` | **checks=239 na=1 failures=0 groups=48/48 unimplemented=0** | `audit-after-cleanup.log` |

### 6.1 性能 ×3（1564×1021、Medium、GUI 前台、每轮前静置 25 s）

| 次 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| 1 | 27.61 | 691 | 914,316 | 1758 |
| 2 | 27.87 | 691 | 914,316 | 1758 |
| 3 | 26.15 | 691 | 914,316 | 1758 |

**中位 frame_ms = 27.61 ms。** 四条红线：dc 691 ≤699 ✅；prim 914,316 ≤1,049,673 ✅；vram 1758 ≤1800 ✅；**frame 中位 27.61 > 27.5 ❌（触线，三轮中两轮 27.61/27.87 亦 >27.5）**。

**相对 V5c（中位 25.54 ms / prim 最大 912,958 / dc 695 / vram 1758）**：frame 中位 **+2.07 ms**、prim **+1,358（+0.15%）**、dc **−4**、vram **±0**。

**重启前触线时的处置（如实）**：prim 仅 +1,358（比 V5b→V5c 的 +12,785 还小一个量级，后者 frame 仅 +0.88 ms），本批新增三角集中在两个单实例件且受视锥裁剪，**不可能解释 +2.07 ms**；同轮环境实测 CPU 当前时钟 1,044 MHz（标称 4,500）、负载 93%、可用内存 3,743 MB、妙手/Doubao 等合计约 3.6 GB。按工单「红线触线即停、不绕过」，当时**未重跑、未换口径**，判 BLOCKED 并停步。

### 6.2 机器重启后同口径复测（主 Agent 代跑，17:54–17:56）

同一命令 / 同一 1564×1021 Medium / GUI 前台 / 每轮前静置 25 s，日志 `p22-perf-postboot-1..3.log`（重启前原三轮 `p22-perf-1..3.log` 保留不动）：

| 次 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| 1 | 25.97 | 692 | 915,719 | 1758 |
| 2 | 25.56 | 691 | 914,316 | 1758 |
| 3 | 24.36 | 692 | 915,719 | 1758 |

**中位 frame_ms = 25.56 ≤ 27.5**，dc ≤699、prim ≤1,049,673、vram ≤1800 —— **四条红线全过**。结论：重启前的触线读数属**机器负载 / 降频造成的环境读数**（与原读数同期的 1,044 MHz / 93% 负载一致），非本批改动引入的性能劣化；两组读数如实并存，不覆盖、不修饰。

### 6.3 对比度修复（路线 A）后复核 —— 最终读数

修复内容：凹刻槽底/槽壁写顶点色浅墨 + 运行期白底 `VertexColorUseAsAlbedo`（见 §2.2/§3）。拆边只增顶点，tris/AABB/表面数不变。

| 项 | 读数 | 日志 |
|---|---|---|
| Rebuild 主工程 | **0 错 / 30 警** | `build-contrast.log`、`build-final.log` |
| devtools | **0 错 / 0 警** | `build-devtools-contrast.log`、`build-devtools-final.log` |
| xUnit | **784 / 784** | `xunit-contrast.log` |
| gdUnit4Net | **4 / 4** | `gdunit4-contrast.log` |
| 三静态 | **PASS**（no_code_geom / audit_code_geometry content_sites=8 / local_paths files=2836） | `check_no_code_geom-contrast.log`、`audit_code_geometry-contrast.log`、`check_local_paths-contrast.log` |
| spike | **SPIKE_BUILT nodes=1818 / SPIKE_PASS / DORM2F_WALK 4/4 / P1A_PASS 1332** | `spike-contrast.log`、`spike-contrast2.log` |
| `--audit` | **checks=239 na=1 failures=0 groups=48/48** | `audit-contrast.log`…`audit-final.log` |
| perf ×3（拆边版） | **23.53 / 24.28 / 24.53（中位 24.28 ≤ 27.5）**；dc 692、prim 915,719、vram 1758 | `p22-perf-contrast2-1..3.log` |
| after 复拍 | 两机位 `V5D_SHOT_SAVED size=1564x1021`；`V5D_DONE state=Playing minute=543` | `shot-contrast2.log` |

---

## 7. 未达 / 偏差 / 风险（如实）

1. **重启前 perf 曾触红线，重启后复测通过（已闭环）**：首轮 frame 中位 27.61 > 27.5（CPU 1,044 MHz / 负载 93%）；机器重启后同口径复测中位 **25.56** ≤ 27.5（§6.2）。两组读数并存，未重跑掩盖。
2. **after 已拍、但时钟非精确冻结**：两机位 `V5D_DONE state=Playing minute=543`（目标 540＝09:00），因 `TimeManager._Process` 在 Playing 下按真实 delta 推进，相机 settle 期间又走了约 3 分钟；仍属 09:00 昼间口径，与 V5c 的 minute=540 相比为轻微时间漂移，如实记。
3. **对比度修复（路线 A）已落地并目视可读**：凹刻槽底/槽壁写浅墨顶点色，运行期白底 VC 材质；after 复拍中「公共电话」「宿舍楼」均清晰可读。过程中修正一处实现缺陷：glTF `COLOR_0` 为逐顶点属性，槽边界与前面共享顶点会让墨色在大三角面上插值扩散成整块浅区——已按面分类拆分异色边界边修复（只增顶点，tris/AABB/表面数不变）。
4. **板底色相偏差（遗留风险）**：白底 VC 路线下，板色区由顶点色数值还原原共享材质色；引擎内电话牌底板比原深绿偏亮偏冷，宿舍匾比教学/食堂匾（仍 `BoardFrame`）偏浅。受限尝试不允许为校准反复重拍，故未做实证色 calibration，留作后续可选校准项（需一次专拍 A/B）。
5. **工单前提更正（C）**：候选 C 述「背板已并入 `cant_counter`」与实存不符——`cant_counter.glb` 只有台体/玻璃挡板；真实背板在 `cant_shell.glb` 的 `cant_shell_trim`，而它被 AUD-808 以精确 tris（4632/1368）锁死。故 C 判受阻而非「选做」。
6. **Blender 5.3 字体网格陷阱**：FONT→mesh 缝边重复顶点使 cutter 非流形，首轮布尔产出碎片（已复现）；以焊接修复后方得干净凹刻。
7. **平直着色取舍**：凹刻后若沿用原平滑着色，电话招牌前脸会因布尔重三角化读成大块明暗碎片；改平直着色后干净。此为逐面属性改动，不动材质/表面数。
8. **`check_glb` 默认口径**：`facade_name_plaques.glb` 在默认 1500 上限下新增 TRIS FAIL（3,116）；显式 `--max-tris 5000` 下仅 PIVOT FAIL（改前已存在）。已如实留档。
9. **`PhoneBooth_Sign` UV 副产**：布尔导出后该 mesh 从无 UV 变为有 UV；无贴图、材质不变，不影响运行期。
10. **零净增行写法**：`CampusSpike.cs` 的 Label3D `Visible=false` 与宿舍匾材质切换均保持零净增行，`GeometryKit.cs` 为 1 行替换，保证 `audit_code_geometry` 行号锚点不漂移（未改基线）。
11. **工作区未提交**：未 commit / 未 push。

---

## 8. before → after 实拍清单

after（本批新拍，1564×1021、Medium、09:00 昼间、独立相机 FOV=50、隐藏玩家可视子树、保留 PostGradeOverlay；时钟目标 540，实读 543）：

| 机位 | 时刻 | 坐标 / 目标 | 文件 |
|---|---|---|---|
| 01 公共电话亭 | 09:00 | cam `(16.75,2.05,-71.50)` → `(17.00,1.98,-72.68)`（PhoneBooth @ `(17,0,-73.1)`） | `v5d/after/01-phone-sign-0900.png` |
| 02 宿舍楼名牌 | 09:00 | cam `(15.70,5.15,-76.85)` → `(16.00,5.10,-78.96)`（NamePlaque_Dorm 板心） | `v5d/after/02-dorm-plaque-0900.png` |

- 运行日志：`v5d/shot.log`（首拍，凹刻初版、未上墨）→ `v5d/shot-contrast.log`（路线 A 首拍，墨色被顶点插值扩散，作废）→ **`v5d/shot-contrast2.log`（拆边修复后定稿）**；三者均两机位 `V5D_SHOT_SAVED size=1564x1021`、`V5D_DONE state=Playing minute=543`。
- **目视核对（不夸大）**：定稿中 01「公共电话」与 02「宿舍楼」均为浅色墨字、清晰可读；两牌底板较原共享材质偏亮（电话偏冷、宿舍匾偏浅，详 §7-4）。
- **离线预览（非正式 after）**：`v5d/preview/phone-sign-carve.png` / `dorm-plaque-carve.png`（Blender 单件正视 EEVEE 日光渲染），仅作字形几何可读的辅助佐证。
- before 参照（跨批口径仅定性）：既有 `final-tour/`、`v5b/` 等归档图未覆盖这两牌近景，故只列 after。

---

## 9. 清理确认

- 临时截图脚本 `devtools/V5dShot.cs`（含 `.uid`）**已删除**（对比度修复复拍后再次清理），`devtools/V5dShot*` 残留 = **0**；`devtools/DevToolsEntry.cs` 已从 `%TEMP%\v5d-backup\DevToolsEntry.cs` 还原，**`git diff` = 0 行**。
- 一次性只读/预览脚本（`v5d_probe.py` / `v5d_preview*.py` / `v5d_diag.py` / `v5d_single*.py` / `v5d_font*.py` / `v5d_fresh4.py` / `v5d_real_single.py`）及全部预览 PNG 已从 `%TEMP%` 删除；`%TEMP%\v5d-backup\`（改前备份 8 件 + `DevToolsEntry.cs`）保留。
- `%TEMP%` 下另有非本批创建的 `v5d_monitor.log` / `v5d_monitor.ps1` / `v5d_prompt.txt`，**未触碰**。
- 无残留 Godot 进程（计数 0）。
- **清理后重编译**：主工程 `dotnet build -t:Rebuild` **0 错 / 30 警**；devtools `dotnet build` **0 错 / 0 警**（`build-final.log` / `build-devtools-final.log`）。
- **清理后 `--audit`**：**checks=239 na=1 failures=0 groups=48/48 unimplemented=0**（`audit-final.log`）。
- `git status --porcelain`：**11 行** = 9 个已跟踪修改（2 GLB + 2 `.blend` + 2 生成脚本 + `CampusSpike.cs` + `GeometryKit.cs` + `SceneWiringAudit.cs`）+ 新增未跟踪 `reports/archive/blender-migration/V5d-sign-glyphs.md` 与 `reports/archive/blender-migration/v5d/`。两个 `.colliders.json` 逐值不变（`git diff` 空）。

---

## 10. 回滚说明

所有拟改 GLB / `.blend` / 生成脚本均为 git 跟踪件，开工前已备份到 `%TEMP%\v5d-backup\` 并留档 SHA256（`v5d/sha256-before.txt`）。回退到开工基线 `9c6ce1a`：

- 2 个 GLB：`assets/art/models/site/{phone_booth, facade_name_plaques}.glb`
- 2 个 `.blend`：`art/src/site/{dorm_real_s51, site_s33_name_plaques}.blend`
- 2 个脚本：`art/tools/{build_dorm_real_s51, build_name_plaques_s33}.py`
- C#：`src/CampusSpike.cs` 去掉两处 `Visible=false` 并把宿舍匾材质切回 `BoardFrame`（零净增行，直接还原即可）；`src/GeometryKit.cs` 的 `Solid()` 名单移除 `PhoneBoothSignMat` / `DormPlaqueBoard`
- 顶点色：两个 GLB 重导出时不传 `--vertex-color-mode ACTIVE`（或从构建脚本删除 `v5d_paint_glyph_ink` 调用）
- 审计：删除 `devtools/Audit/SceneWiringAudit.cs` 的 `AuditV5dSignGlyphs()` 与挂载行（`--audit` 回到 238）
- 报告/证据：删除 `reports/archive/blender-migration/V5d-sign-glyphs.md` 与 `reports/archive/blender-migration/v5d/`
- Godot 侧回退：重跑 `godot --headless --path . --import` 重新导入 2 个旧 GLB。

---

*本报表述均以归档日志 / 探针 / 门禁实测为依据；凡「未达」「FAIL」「偏差」「受限」等判定均为如实记录，不修饰为全绿。重启前 perf 触线已用重启后同口径复测闭环（§6.2）；对比度路线 A 已落地并复拍可读（§6.3/§7-3），板底色相偏差为遗留项（§7-4）；最终状态判 DONE。*
