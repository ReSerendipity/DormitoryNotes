# V5b · 英雄资产升级（教室近景 5 件 + 南门名碑/门柱/灯头/柱础柱帽）

> 日期：2026-12-26 ｜ 仓库：`C:/Users/<user>/repo/DormitoryNotes` ｜ 分支 `main` ｜ 开工 HEAD `ed809a7`
> 状态：**DONE（几何升级 + 重导出完成；门禁全绿；性能四条红线全过）**
> 口径提醒：**门禁通过 ≠ 画面完成**。本批只做 V5a §3.1 的 A/B 两块原地升级，未动标牌 Label3D / 树 / 伞面 / 街道家具 / 其它资产；未 commit / 未 push。
> 本批改动仅限：6 个既有 GLB + 4 个 `.blend` + 4 个生成脚本 + `devtools/Audit/SceneWiringAudit.cs`（AUD-816）+ 本报告与 `v5b/` 证据。临时 devtools 截图脚本已删、`DevToolsEntry.cs` 已还原（`git diff` 0 行）。

---

## 0. 摘要

- **做了什么**：把教室近景 5 件（水杯 / 伞杆 / 作业本 / 讲台 / 黑板）与南门 2 套件（名碑 / 门柱 / 灯头、柱础 / 柱帽 4 件）从「等效低模」升级到带卷边 / 分件 / 剖面 / 叠级的真模，全部**并入旧 mesh、旧 AABB 包络**重导出。
- **面数**：6 个 GLB 合计 **2,272 → 7,348 tris**（详见 §2）。单件均落在工单目标区间：水杯 92→**320**、伞杆 60→**224**、作业本 176→**376**、讲台 548→**1,132**、黑板 396→**792**、名碑 460→**1,472**、门柱 716→**1,404**、灯头 324→**628**、石作 4×12→**4×324**。
- **不变量**：mesh 名 / 层级 / 槽数（材质槽）/ 表面数（逐件 1 surface）/ 旧 AABB 包络**逐值保持**；`images=0`（零新贴图）；`SPIKE_BUILT nodes=1818` 不变；`--audit` **checks 236 → 237，failures=0**（新增 AUD-816）。
- **门禁**：Rebuild **0 错 / 30 警**；xUnit **784/784**；gdUnit4Net **4/4**（前两次为内存压力下的 Godot 导入超时，非回归，第三次通过）；三静态全 **PASS**（`check_no_code_geom` / `audit_code_geometry` / `check_local_paths files=2830`）；spike `SPIKE_BUILT nodes=1818` / `SPIKE_PASS` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332`；`--audit` 237。
- **性能（1564×1021、Medium、GUI 前台、每轮前静置 25 s）**：frame_ms **25.58 / 24.66 / 24.62（中位 24.66）**；dc **696 / 697 / 697**；prim **898,770 / 900,173 / 900,173**；vram **1758 ×3**。四条红线（dc≤699 / prim≤1,049,673 / vram≤1800 / frame 中位≤27.5）**全部通过**。
- **视觉**：4 张 after（08 教室 / 02 名碑 / 01 校门 09:00、17 南门夜 21:30）已出，见 §7。

### 0.1 一处口径澄清（工单写「7 个 GLB」，实为 6 个）

工单 A 块列「5 个既有 GLB」，但**水杯与伞杆同属 `assets/art/models/teach/classroom_pilot_props_s70.glb`**（一份 GLB 两个 mesh）。故本批实际改 **6 个 GLB**（A 块 4 个 + B 块 2 个），覆盖 7 个「件」。AUD-816 按 **6 个 GLB** 锁定。已如实按实际文件数实现，未虚构第 7 个文件。

---

## 1. 改前 / 改后只读探针（证据 `v5b/probe-before.log` / `probe-after.log`）

探针为一次性只读解析脚本（`%TEMP%\v5b_probe.py`，收尾已删）：逐 GLB 读 nodes/meshes/materials/images 与逐 mesh 的 surface 数、tris、材质名、局部尺寸。

### 1.1 逐 GLB / 逐 mesh 对照

| GLB | mesh（节点名） | surface | tris 前→后 | tris 目标 | 材质（不变） | 局部 AABB 前→后 (m) |
|---|---|---:|---|---|---|---|
| `teach/classroom_pilot_props_s70.glb` | `ClassroomTeacherCup` | 1→1 | 92→**320** | 300–400 ✅ | `ClassroomPaper` | 0.08×0.12×0.08 → **同值** |
| 同上 | `ClassroomUmbrellaShaft` | 1→1 | 60→**224** | 180–240 ✅ | `ClassroomUmbrella` | 0.035×0.92×0.035 → **同值** |
| `cls/cls_notebook.glb` | `nb_cover_mesh` | 1→1 | 132→**244** | 合计 320–400 ✅ | `cls_kit` | 0.303×0.03×0.226 → **同值** |
| 同上 | `nb_pages_mesh` | 1→1 | 44→**132** | 同上 | `cls_kit` | 0.286×0.024×0.212 → 0.2865×0.024×0.212（Δx 0.0005） |
| `cls/cls_podium.glb` | `cls_podium` | 1→1 | 548→**1,132** | 1,100–1,400 ✅ | `cls_kit` | 1.28×0.97×0.80 → **同值** |
| `cls/cls_blackboard.glb` | `cls_blackboard` | 1→1 | 396→**792** | 700–900 ✅ | `cls_kit` | 5.12×1.54×0.165 → **同值** |
| `site/south_gate_real_s66.glb` | `SouthGate_NamePylon` | 1→1 | 460→**1,472** | 1,300–1,600 ✅ | `SouthGateGraniteSmooth` | 1.70×4.90×1.70 → **同值** |
| 同上 | `SouthGate_PostL` | 1→1 | 716→**1,404** | 1,200–1,500 ✅ | `SouthGatePostStoneSmooth` | 0.82×3.30×0.82 → **同值** |
| 同上 | `SouthGate_PostL_Lamp` | 1→1 | 324→**628** | 600–750 ✅ | `GatePostLampGlow` | 0.46×0.12×0.46 → **同值** |
| `site/site_south_gate_stone.glb` | `SouthGate_NameBase` | 1→1 | 12→**324** | 260–340 ✅ | `SouthGateGranite` | 2.02×0.42×2.02 → **同值** |
| 同上 | `SouthGate_NameCap` | 1→1 | 12→**324** | 260–340 ✅ | `SouthGateGranite` | 2.18×0.24×2.18 → **同值** |
| 同上 | `SouthGate_PostL_Base` | 1→1 | 12→**324** | 260–340 ✅ | `SouthGateCapStone` | 1.05×0.34×1.05 → **同值** |
| 同上 | `SouthGate_PostL_Cap` | 1→1 | 12→**324** | 260–340 ✅ | `SouthGateCapStone` | 1.10×0.22×1.10 → **同值** |

- **合计 tris**：2,272 → **7,348**（+5,076；工单预估渲染 prim +4k～6k，实测视锥合成后 prim +1,624，见 §5）。
- **节点 / mesh 名**：全部保持旧语义名（`AdoptKitMesh`/`OverrideSiteAssetMaterial` 按节点名解析，运行期接线不破）。
- **mesh 数据名**：`site_south_gate_stone.glb` 的 4 个 mesh 数据名经全局改名后钉回旧值 `Cube` / `Cube.001` / `Cube.002` / `Cube.003`（与 HEAD 逐值一致）；其余 GLB 的 mesh 数据名沿用导出器默认，**节点名不变**。
- **材质槽 / 表面数**：逐件 1 surface、材质槽 ≤1；`materials` 总数不变（teach 2 / notebook 1 / podium 1 / board 1 / s66 3 / stone 2），`images=0` 全程不变（零新贴图）。
- **PIVOT / 朝向**：`check_glb` 前后一致，见 §3.2。

### 1.2 生成脚本与 .blend

| 文件 | 改动 |
|---|---|
| `art/tools/build_classroom_pilot_props_s70.py` | 新增 `lathe_bm` 旋成体构造；水杯改空心卷边杯、伞杆改底托+握把锥套+伞尖 |
| `art/tools/build_cls.py` | `build_notebook` / `build_podium` / `build_blackboard` 重写（书脊台阶 / 挑沿+踢脚+抽屉+检修门 / 框剖面台阶+滴水线+加深粉笔槽） |
| `art/tools/build_south_gate_real_s66.py` | 门柱 5→7 段 + 缝芯倒角；名碑三段叠石 + 2 道内凹石缝 + 边框线脚 + 顶段收分；灯头多层收分 + 底沿 |
| `art/tools/build_s29_porch_gate.py` | `add_box` 增 bevel/segments；`build_gate_stone` 4 件改三级叠级 / 柱帽线脚；新增 `join_boxes` 与 mesh 数据名钉回 |

对应 `.blend`：`art/src/teach/classroom_pilot_props_s70.blend`、`art/src/cls/cls.blend`、`art/src/site/south_gate_real_s66.blend`、`art/src/site/site_s29_porch_gate.blend`（均由脚本重建，仅目标 collection 内容变）。

导出命令（`--no-tex`，默认 `--vertex-color-mode AUTO` → 本批全走 `MATERIAL`，与历史一致）：

```
blender -b --factory-startup -P art/tools/build_*.py -- --out <blend>
blender -b <blend> -P art/tools/export_kit.py -- --out assets/art/models/<dir> --only <collection> --no-tex
```

---

## 2. 逐件改法（几何要点）

### A. 教室近景

1. **水杯 `ClassroomTeacherCup`（92→320）**：实心微锥 → 旋成体空心杯。轮廓含内收底足、微锥外壁、杯口外沿、**卷边翻卷**、内唇、内壁、内底角；20 段。**不加把手**（会超 0.08 宽盒）。
2. **伞杆 `ClassroomUmbrellaShaft`（60→224）**：微锥杆 → **底托外扩箍 + 杆身 + 防滑握把锥套 + 收分伞尖**；14 段。**不做伞面**；运行期 `Rotation=(0.12,0,0.10)` 代码不动。
3. **作业本（176→376/件，3 实例）**：封面 = 上下封板 + **三级弧面书脊（下肩/脊峰/上肩）** + 胶装背衬 + 前口微卷唇边；纸芯 = 主芯 + **两张错缝薄板**（恰好补齐旧 0.024 厚度）。2 mesh 结构不变。
4. **讲台（548→1,132）**：台体不变，新增**台面下挑沿勒带**、**踢脚第二级台基**、正面**双抽屉分缝 + 外凸拉手槽 + 中缝**、两侧**检修门片 + 两道横分格缝**、抽屉上方小铭牌位。单 mesh 单 surface。
5. **黑板（396→792）**：木框新增**内侧台阶四根**（外沿→台阶→凹板三层剖面）、上楣下沿**滴水线**、**粉笔槽加深**（前沿仍在旧 y-max）、槽下托座一对 + 上楣压顶条。粉笔字 Label3D 不动。

### B. 南门

6. **`south_gate_real_s66.glb`**：
   - **名碑（460→1,472）**：三段叠石（顶段微收分）+ **2 道内凹水平石缝**（缝芯退台 0.06）+ 四周**双层边框线脚**（外框 + 中段 +Z 主视面内沿线脚，环间留槽即「内凹」）。内沿线脚只在中段 + 碑名所在 +Z 面（Label3D 贴在 +Z 面前），用于控总面数。
   - **左门柱（716→1,404）**：5 段 → **7 段石块 + 6 道内凹灰缝**（净宽 0.028，缝芯倒角）。GLB 不含右柱（右柱为隐藏节点 + StaticBox，无 visual mesh），故无同步件。
   - **灯头（324→628）**：**底沿线脚 → 下台阶 → 下灯室 → 中环 → 上灯室 → 顶环 → 顶盖收分尖**，最大外沿 ±0.23、y ±0.06 逐值保持；`CastShadow=Off` / `Layers=32` / 自发光为 C# 侧属性，本批不动，P1a 断言复跑通过（`P1A_PASS checks=1332`）。
7. **`site_south_gate_stone.glb`**：4 个 12 面扁盒 → **三级叠级 plinth / 柱帽下沿线脚 + 内收 + 上口滴水线**，各件最大外沿逐值不变（2.02 / 2.18 / 1.05 / 1.10），高度区间不变。

---

## 3. 验收校验

### 3.1 前后 SHA256

`v5b/sha256-before.txt` / `sha256-after.txt`（14 个文件）。改前备份在 `%TEMP%\v5b-backup\`（6 GLB + 4 blend + 4 脚本 + `DevToolsEntry.cs.bak`，共 15 件）。

### 3.2 `check_glb.py`（前 `check-glb-before.log` / 后 `check-glb-after.log`）

| GLB | 改前 RESULT | 改后 RESULT | 说明 |
|---|---|---|---|
| `classroom_pilot_props_s70.glb` | FAIL（PIVOT） | FAIL（PIVOT） | 套件口径：杯/杆各自中心在原点、整体 ymin=-0.46；其余 PASS |
| `cls_notebook.glb` | PASS | **PASS** | TRIS 176→376 ≤600 |
| `cls_podium.glb` | PASS | **PASS** | SIZE 1.28×0.97×0.80 ±5mm，TRIS 1132≤2000 |
| `cls_blackboard.glb` | PASS | **PASS** | SIZE 5.12×1.54×0.165 ±5mm，TRIS 792≤1200 |
| `south_gate_real_s66.glb` | FAIL（PIVOT） | FAIL（PIVOT） | 套件口径：名碑居中、ymin=-2.45；TRIS 1500→3504≤4000，其余 PASS |
| `site_south_gate_stone.glb` | FAIL（PIVOT） | FAIL（PIVOT） | 套件口径：4 件散布于世界锚点；TRIS 48→1296≤2000，其余 PASS |

**PIVOT FAIL 改前改后一致，为套件/门语义原点口径，非回归**；`ROOT/CAMERA/LIGHT/MATERIAL/ORIENT` 全部 PASS。

### 3.3 Godot 导入

`godot --headless --path . --import` 重导入 6 个 GLB（`.glb.import` mtime 已刷新；该命令尾部有一条 `EditorSettings not instantiated yet` 噪声 ERROR，为重导入后编辑器布局关闭时的既有噪声，不影响导入与后续门禁）。

---

## 4. AUD-816（只增不改；审计 236 → 237）

- 位置：`devtools/Audit/SceneWiringAudit.cs`，新增 `AuditV5bHeroAssets()`（挂在 `AuditV3cPlayground()` 之后）+ 4 个私有 helper（`ScanHeroGlb` / `HeroTotal` / `HeroMeshCount` / `HeroCheck`）。
- **判据（headless 可判，直读 GLB 资源，不依赖场景接线）**：
  1. 6 个 GLB 的**关键 mesh 名齐备**且**单 surface**（teach 2 / notebook 2 / podium 1 / board 1 / s66 3 / stone 4，逐 GLB 锁 mesh 数）；
  2. **tris 落区间**（不锁精确值）：cup [300,400]、shaft [180,240]、notebook 合计 [320,400]、podium [1100,1400]、board [700,900]、pylon [1300,1600]、post [1200,1500]、lamp [600,750]、石作每件 [260,340]；
  3. **局部 AABB 对旧包络 ±5mm**（逐件逐轴）；
  4. **总 tris 下限 7000**（实 ~7,348，防「升级被回退成低模」）。
- 读数：`SCENE_AUDIT_PASS checks=237 na=1 failures=0 groups=48/48 unimplemented=0`（`v5b/audit.log`；清理后 `audit-after-cleanup.log` 同值）。

---

## 5. 门禁逐项读数（日志 `reports/archive/blender-migration/v5b/`）

| # | 命令 | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild --nologo` | **0 错 / 30 警** | `build.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | **已通过 784 / 总计 784，失败 0** | `xunit.log` |
| 3 | gdUnit4Net（热缓存） | **4 / 4，失败 0**（run1/run2 报 Godot 导入 120s 超时，为内存压力环境噪声；run3 通过） | `gdunit4.log`、`gdunit4-run2.log`、`gdunit4-run3.log` |
| 4 | `python art/tools/check_no_code_geom.py` | **PASS files=1 hits=1 baseline=1** | `check_no_code_geom.log` |
| 5 | `python art/tools/audit_code_geometry.py --check` | **PASS content_sites=8 baseline=8**（0 stale / 0 unclassified） | `audit_code_geometry.log` |
| 6 | `python tools/check_local_paths.py` | **PASS files=2830**（开工时 HEAD `ed809a7` 基线为 FAIL hits=50；主 Agent 于 `8fbe3b2` 将 28 个已跟踪报告脱敏后复跑通过，见 §6.1） | `check_local_paths.log` |
| 7 | `godot --headless --path . --quit-after 30000` | **SPIKE_BUILT nodes=1818**；`SPIKE_PASS built=1818 waypoints=5 walked=101.4m on_floor=True`；`DORM2F_WALK waypoints=4/4 fell=False`；`P1A_PASS checks=1332` | `spike.log` |
| 8 | `godot --headless --path . -- --audit` | **checks=237 na=1 failures=0 groups=48/48 unimplemented=0** | `audit.log`、`audit-after-cleanup.log` |
| 9 | `--p22-perf` ×3 | 见 §5.1 | `p22-perf-1..3.log` |
| 10 | `--v5b-shot`（临时脚本，拍完已删） | 4 机位全部 `V5B_SHOT_SAVED size=1564x1021`，`V5B_DONE state=Playing minute=1290` | `shot.log` |
| 11 | 清理后 `dotnet build ... -t:Rebuild` | **0 错 / 30 警** | `build-after-cleanup.log` |
| 12 | 清理后 `--audit` | **checks=237 failures=0** | `audit-after-cleanup.log` |

### 5.1 性能 ×3（1564×1021、Medium、GUI 前台、每轮前静置 25 s）

| 次 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| 1 | 25.58 | 696 | 898,770 | 1758 |
| 2 | 24.66 | 697 | 900,173 | 1758 |
| 3 | 24.62 | 697 | 900,173 | 1758 |

**中位 frame_ms = 24.66 ms。** 四条红线：dc 最大 697 ≤699 ✅；prim 最大 900,173 ≤1,049,673 ✅；vram 1758 ≤1800 ✅；frame 中位 24.66 ≤27.5 ✅。

**相对 V4e 中位（23.46 ms / prim 898,549）**：frame 中位 **+1.20 ms**、prim 最大 **+1,624**。prim 增量远低于工单预估（+4k～6k），因新增细节集中在单实例/低实例件且受视锥裁剪。frame 变化在既有批次波动范围内（V4d 三轮 25.77/24.75/24.31、V3c 26.16/25.83/26.01），本机同期内存吃紧（可用 ~3.2 GB），判定为取证态波动 + 极小真实开销，未触任何红线。

---

## 6. 未达 / 偏差 / 风险（如实）

### 6.1 `check_local_paths`：开工基线红 → 主 Agent 脱敏后 PASS

- 开工时读数（HEAD `ed809a7`）：`CHECK_LOCAL_PATHS_FAIL hits=50 checked=1544`，命中**全部在已跟踪 `reports/archive/blender-migration/*.md|*.txt`**（如 `V5a-hero-recon.md` L3、`V4-final-summary.md` L3、`HANDOFF_PROMPT.md` L3/L85），内容为 `C:\Users\<user>` / `C:/Users/<user>`。本批未新增/修改任何被扫描的已跟踪文本（`v5b/` 为未跟踪目录，不被 `git ls-files` 扫描），故**与 V5b 改动无关**。
- 处置：按「只动 7 GLB 及其 .blend/脚本 + AUD + 报告证据」的硬约束，本批未自行改动历史报告；由**主 Agent** 于 **`8fbe3b2`**（chore(reports)：已跟踪报告本机路径脱敏为 `<user>` 占位符）修复。
- 复跑（本批按要求重跑并覆盖证据日志）：**`CHECK_LOCAL_PATHS_PASS files=2830`**（EXIT=0）。当前 HEAD=`8fbe3b2`，本批工作区改动不受影响。

### 6.2 gdUnit4 前两次导入超时

run1/run2 均报 `Importing the referenced Godot project ... did not complete within ... 120000ms`（手动计时同一导入约 128 s，机器可用内存仅 ~3.2 GB）。run3 在同样命令下 **4/4 通过**。判为环境时序问题，非代码回归；未改任何超时配置。

### 6.3 其它如实项

1. **工单「7 个 GLB」与实存 6 个不符**（水杯/伞杆共有一点 GLB），已按 6 个实现并另册说明（§0.1）。
2. **名碑内沿线脚只在 +Z 主视面**（碑名 Label3D 所在面）与中段做，背面未做——为把 tris 压在 1,600 上限内的取舍；外框 / 石缝 / 收分为四面对称。
3. **.asset 材质对比仍弱**：本批按已确认决策「材质路线 A（只用几何，零新贴图、零顶点色、不改 C# 材质）」，故 `images=0`、纯色 / 共享 atlas 材质不变；画面提升全部来自几何轮廓与剖面。若验收要求材质层差，需另批批准贴图/材质路线。
4. **`pages` 局部 x 尺寸 0.286 → 0.2865**（Δ0.0005，来自新增错缝薄板的外沿），远小于 ±5 mm 口径，探针与 check_glb 均记 PASS。
5. **跨批画面对比仅定性**：before 引用既有归档图（`final-tour/08-classroom-cup-0900.png`、`final-tour/02-gate-pylon-0900.png`、`final-tour/01-gate-campus-0900.png`、`v4d/after/17-gate-night-2130.png`），与本批 after 取证态不同（时钟冻结 / 玩家传送 / 静置时长），不做逐像素追平。
6. **工作区未提交**：未 commit / 未 push。

---

## 7. before → after 实拍清单

after（本批新拍，1564×1021、Medium、时钟冻结、玩家传送、独立相机 FOV=50）：

| 机位 | 时刻 | 坐标 / 朝向 | 文件 |
|---|---|---|---|
| 08 教室 | 09:00 | `(-20.5,1.35,-63.2)` yaw 45° pitch −0.12 | `v5b/after/08-classroom-cup-0900.png` |
| 02 名碑 | 09:00 | `(4.8,1.65,7)` yaw −11.3° pitch 0.11 | `v5b/after/02-gate-pylon-0900.png` |
| 01 校门 | 09:00 | `(0,1.65,13)` yaw 0° pitch 0.03 | `v5b/after/01-gate-campus-0900.png` |
| 17 南门夜 | 21:30 | `(0,1.65,13)` yaw 0° pitch 0.03 | `v5b/after/17-gate-night-2130.png` |

before 参照（既有归档图，跨批口径仅定性）：`final-tour/08-classroom-cup-0900.png`、`final-tour/02-gate-pylon-0900.png`、`final-tour/01-gate-campus-0900.png`、`v4d/after/17-gate-night-2130.png`。

**目视核对（不夸大）**：
- 08：黑板木框出现「外沿→台阶→凹板」三层剖面与上檐压顶；讲台有挑沿、踢脚两级、正面双抽屉分缝 + 拉手槽 + 铭牌、侧面检修门分格；水杯/作业本在讲台上可读为有厚度的物件。
- 02 / 01：名碑从「素面厚板」变为有边框线脚 + 2 道水平石缝 + 顶部微收分 + 三级叠级基座；左门柱从 5 段变 7 段（灰缝更密）；柱础/柱帽出现叠级。
- 17：夜间名碑/门柱/灯头轮廓与 01 一致，灯头仍为自发光（P1a 材质断言通过）。
- 未见穿模 / 悬空 / 漏光 / z-fighting；既有树、NPC、铁栅、建筑立面均未遮挡。

---

## 8. 清理确认

- 临时脚本 `devtools/V5bShot.cs`（未生成 `.uid`）**已删除**；`devtools/V5bShot*` 残留 = **0**。
- `devtools/DevToolsEntry.cs` 已从 `%TEMP%\v5b-backup\DevToolsEntry.cs.bak` 还原，**`git diff` = 0 行**。
- 一次性只读探针 `%TEMP%\v5b_probe.py` **已删除**；`%TEMP%\v5b-backup\` 保留 15 件改前备份（含 `DevToolsEntry.cs.bak`）。
- 清理后重编译：主工程 **0 错 / 30 警**；devtools 工程 **0 错 / 0 警**。
- 清理后 `--audit`：**checks=237 na=1 failures=0 groups=48/48 unimplemented=0**。
- **无残留 Godot 进程**（计数 0）。
- `git status --porcelain`：**17 行** = 14 个已跟踪修改（6 GLB + 4 `.blend` + 4 脚本）+ `devtools/Audit/SceneWiringAudit.cs` + 新增未跟踪件 `reports/archive/blender-migration/V5b-hero-assets.md` 与目录 `reports/archive/blender-migration/v5b/`。**没有其它改动、没有 commit / push**。
- `teach/classroom_pilot_props_s70.colliders.json` 曾被重导出器改成pretty 格式，已按 HEAD 字节（LF、紧凑）还原，`git diff` 为空。

---

## 9. 回滚说明

所有拟改 GLB / `.blend` / 生成脚本均为 git 跟踪件，且开工前已备份到 `%TEMP%\v5b-backup\` 并留档 SHA256（`v5b/sha256-before.txt`）。回退到开工基线 `ed809a7`：

- 6 个 GLB：`assets/art/models/{teach/classroom_pilot_props_s70, cls/cls_notebook, cls/cls_podium, cls/cls_blackboard, site/south_gate_real_s66, site/site_south_gate_stone}.glb`
- 4 个 `.blend`：`art/src/teach/classroom_pilot_props_s70.blend`、`art/src/cls/cls.blend`、`art/src/site/south_gate_real_s66.blend`、`art/src/site/site_s29_porch_gate.blend`
- 4 个脚本：`art/tools/build_classroom_pilot_props_s70.py`、`build_cls.py`、`build_south_gate_real_s66.py`、`build_s29_porch_gate.py`
- 审计：删除 `devtools/Audit/SceneWiringAudit.cs` 的 `AuditV5bHeroAssets()` 及其 helper 与挂载行（`--audit` 回到 236）。
- 报告/证据：删除 `reports/archive/blender-migration/V5b-hero-assets.md` 与 `reports/archive/blender-migration/v5b/`。

---

*本报表述均以归档日志 / 探针 / 门禁实测为依据；凡「未达」「FAIL」「偏差」「受限」等判定均为如实记录，不修饰为全绿。*
