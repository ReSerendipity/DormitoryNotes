# V5c · 街道家具轮廓升级（长椅 / 垃圾桶 / 路灯 / 旗杆 / 空调外机）

> 日期：2026-12-26 ｜ 仓库：`C:/Users/<user>/repo/DormitoryNotes` ｜ 分支 `main` ｜ 开工 HEAD `3c8e238`
> 状态：**DONE（5 个既有 GLB 原地升级 + 重导出；门禁全绿；性能四条红线全过）**
> 口径提醒：**门禁通过 ≠ 画面完成**。本批只做 V5a §3.1 C 的 5 个既有 GLB；未动树 / 标牌 Label3D / 伞面 / 教室与南门 V5b 英雄件 / 其它资产；材质路线 A（只用几何，零新贴图、零顶点色、不改 C# 材质）；未 commit / 未 push。
> 本批改动仅限：5 个既有 GLB + 4 个 `.blend` + 4 个生成脚本 + `devtools/Audit/SceneWiringAudit.cs`（AUD-817）+ 本报告与 `v5c/` 证据。临时 devtools 截图脚本已删、`DevToolsEntry.cs` 已还原（`git diff` 0 行）。

---

## 0. 摘要

- **做了什么**：把 5 个街道家具既有 GLB 从「等效低模」升级到带**环筋 / 翻边 / 倒角 / 封板 / 加肋 / 斜撑 / 散热筋 / 罩网 / 环箍 / 吊环**的真模，全部**并入旧 mesh、旧 AABB 包络**重导出。
- **面数**：5 个 GLB 合计 **13,572 → 17,422 tris（+3,850）**。单件均落工单目标区间：长椅 2,160→**3,000**、垃圾桶 1,392→**2,038**、路灯 1,012→**1,468**、旗杆 5,124→**6,276**、空调 3,884→**4,640**。
- **不变量**：mesh 名 / 层级 / 槽数（逐件 1 材质槽）/ 表面数（逐件 1 surface）/ 旧 AABB 包络**逐值保持**（最大偏差 ≤0.6 mm，来自木条加厚倒角的倒角带内缩，**不胀盒**）；`images=0`；`SPIKE_BUILT nodes=1818` 不变；`--audit` **checks 237 → 238，failures=0**（新增 AUD-817）。
- **门禁**：Rebuild **0 错 / 30 警**；xUnit **784/784**；gdUnit4Net **4/4**；三静态全 **PASS**；spike `SPIKE_BUILT nodes=1818` / `SPIKE_PASS` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332`；`--audit` **238**。
- **性能（1564×1021、Medium、GUI 前台、每轮前静置 25 s）**：frame_ms **26.91 / 24.97 / 25.54（中位 25.54）**；dc **695 ×3**；prim **912,958 ×3**；vram **1758 ×3**。四条红线全过；相对 V5b（中位 24.66 ms / prim 最大 900,173 / dc 697 / vram 1758）为 frame **+0.88 ms**、prim **+12,785**、dc **−2**、vram **±0**。
- **视觉**：5 张 after（长椅+垃圾桶 / 路灯 / 旗杆 / 空调 / 校门复验）见 §7；其中 01、02 有前景植被遮挡，已如实记录。

### 0.1 生成脚本对应关系核实（工单猜测有一处不符，如实更正）

| GLB | 工单猜测脚本 | **实测真正来源脚本** | 判定依据 |
|---|---|---|---|
| `prop/prop_bench.glb` | `build_prop.py` 等 | **`art/tools/build_prop.py`**（collection `prop_bench`） | 用该脚本重建 `prop.blend` 并导出，tris/mesh 名/AABB 与在盘 GLB **逐值一致**（2160） |
| `prop/prop_trashcan.glb` | 同上 | **`art/tools/build_props_real_s55.py`**（collection `prop_trashcan`） | S55 重建得 1392 tris，与在盘一致；`build_prop.py` 的旧桶身只有 540 tris（已被 S55 覆盖） |
| `site/site_street_lamp.glb` | 同上 | **`art/tools/build_props_real_s55.py`**（collection `site_street_lamp`） | S55 重建得 1012 tris，与在盘一致 |
| `prop/flagpole_real_s62.glb` | `build_flagpole_real_s62.py` | **`art/tools/build_flagpole_real_s62.py`** | 一致（5124） |
| `site/ac_unit.glb` | `build_ac_unit_s41.py` | **`art/tools/build_dorm_real_s51.py`**（collection `ac_unit`） | 在盘 GLB 材质名 `DormRealS51`、3 mesh 共 3884 tris；S51 重建导出**逐值一致**。`build_ac_unit_s41.py` 是更早的 3 基元版本（约 60 tris），**不是**当前 GLB 的来源 |

> 结论：本批实际编辑 4 个脚本：`build_prop.py`、`build_props_real_s55.py`、`build_flagpole_real_s62.py`、`build_dorm_real_s51.py`；`build_ac_unit_s41.py` **未改**（非来源）。

---

## 1. 改前 / 改后只读探针（证据 `v5c/probe-before.log` / `probe-after.log`）

探针为一次性只读解析脚本（`%TEMP%\v5c_probe.py`，收尾已删）：逐 GLB 读 nodes/meshes/materials/images 与逐 mesh 的 surface 数、tris、材质名、局部 AABB（glTF POSITION accessor min/max）。

### 1.1 逐 GLB / 逐 mesh 对照

| GLB | mesh（节点名） | surface | tris 前→后 | 目标 | 材质（不变） | 局部 AABB 前→后 (m) |
|---|---|---:|---|---|---|---|
| `prop/prop_bench.glb` | `BenchWood` | 1→1 | 1080→**1616** | 合计 2860–3060 ✅ | `prop_kit` | 1.7800×0.5515×0.5359 → **1.7800×0.5509×0.5354** |
| 同上 | `LegL` | 1→1 | 756→**1060** | — | `prop_kit` | 1.6100×0.9950×0.5672 → **同值** |
| 同上 | `LegR` | 1→1 | 108→108 | — | `prop_kit` | 0.0500×0.4400×0.0500 → **同值** |
| 同上 | `BenchArm_L` | 1→1 | 108→108 | — | `prop_kit` | 0.0500×0.1900×0.0500 → **同值** |
| 同上 | `BenchArm_R` | 1→1 | 108→108 | — | `prop_kit` | 0.0500×0.1900×0.0500 → **同值** |
| `prop/prop_trashcan.glb` | `CanBody` | 1→1 | 892→**1538** | 合计 1900–2100 ✅ | `prop_kit` | 0.5100×0.8750×0.5100 → **同值** |
| 同上 | `CanTrim` | 1→1 | 500→500 | — | `prop_kit` | 0.4640×0.7104×0.4760 → **同值** |
| `site/site_street_lamp.glb` | `Post` | 1→1 | 560→**724** | 合计 1360–1510 ✅ | `SiteReal` | 0.3600×4.1800×0.3600 → **同值** |
| 同上 | `Arm` | 1→1 | 112→**184** | — | `SiteReal` | 0.4000×0.2420×0.0840 → **同值** |
| 同上 | `Head` | 1→1 | 152→**372** | — | `SiteReal` | 0.5000×0.2800×0.4400 → **同值** |
| 同上 | `Cap` | 1→1 | 144→144 | — | `SiteReal` | 0.5600×0.0743×0.3750 → **同值** |
| 同上 | `Glass` | 1→1 | 44→44 | — | `SiteReal` | 0.4200×0.0300×0.3600 → **同值** |
| `prop/flagpole_real_s62.glb` | `Pole` | 1→1 | 1884→**3020** | 合计 6120–6520 ✅ | `FlagPole` | 0.3200×11.0000×0.3200 → **同值** |
| 同上 | `FlagBall` | 1→1 | 1304→**1704** | — | `FlagPole` | 0.2400³ → **同值** |
| 同上 | `FlagRope` | 1→1 | 1936→**1552** | — | `FlagPole` | 0.0400×10.9000×0.0400 → **同值** |
| `site/ac_unit.glb` | `AcBody` | 1→1 | 1788→**2116** | 合计 4480–4680 ✅ | `DormRealS51` | 0.8600×0.6675×0.3340 → **同值** |
| 同上 | `AcFan` | 1→1 | 1504→**1852** | — | `DormRealS51` | 0.4619×0.4586×0.0410 → **同值** |
| 同上 | `AcBracket` | 1→1 | 592→**672** | — | `DormRealS51` | 0.7400×0.3000×0.5000 → **同值** |

- **合计 tris**：13,572 → **17,422**（+3,850）。
- **节点名 / mesh 名**：全部保持旧语义名。长椅铁件节点名 `LegL` / `LegR` / `BenchArm_L` / `BenchArm_R` **未改**（AUD-716 按名取材质）。mesh **数据名**（Blender 内部名）因新增物件改变（如 `Cube.010`→`Cube.012`），与节点名无关，运行期按**节点名**接线，不受影响。
- **材质槽 / 表面数**：逐件 1 surface、1 材质槽；`materials` 总数不变；`images=0` 全程不变（零新贴图）。
- **旗杆锚点**：`Pole (0,5.5,0)` / `FlagBall (0,11.1,0)` / `FlagRope (-0.11,5.45,0)` 逐值不变；`Pole` 局部 AABB 仍精确 `min(-0.16,-5.5,-0.16) size(0.32,11,0.32)`。

### 1.2 生成脚本与 .blend

| 文件 | 改动 |
|---|---|
| `art/tools/build_prop.py` | `build_bench`：木条改**厚倒角**（座板/4 座板条/3 靠背条 0.008–0.010 宽、2–3 段）+ 座板两端**端头封板**（2 块横向封边，贴座板底不超包络）；侧架加**低处横拉肋 + 前腿到横梁斜肋**（均并入 `LegL`）。5 mesh / 铁件节点名不变 |
| `art/tools/build_props_real_s55.py` | `build_trashcan`：桶身加**环筋两道**（半径随收分）+ **投口翻边**（盖顶卷边）+ **底座内收圈**；`build_street_lamp`：杆加**法兰螺栓 ×6 + 检修线槽**，灯臂加**斜撑 + 根部加厚块**，灯头加**顶面散热筋 ×5**。2 / 5 mesh 不变 |
| `art/tools/build_flagpole_real_s62.py` | `build_pole`：节段箍 **3 → 7 道**，加**系绳羊角一对**（y 0.90/2.05）+ **顶部旗绳导环**；`build_ball`：加**顶端吊环 + 底颈第二道箍**；`build_rope`：螺旋分段 **120 → 96**（降密度，缆径不变）。3 mesh / 包络不变 |
| `art/tools/build_dorm_real_s51.py` | `build_ac_unit`：机身百叶 **7 → 9 片** + **罩环螺栓 ×4**，风扇加**外罩网圈 + 4 根辐条 + 轴端盖**，支架加**墙板螺栓 ×4**。3 mesh 不变 |

对应 `.blend`：`art/src/prop/prop.blend`、`art/src/prop/props_real_s55.blend`、`art/src/prop/flagpole_real_s62.blend`、`art/src/site/dorm_real_s51.blend`（均由脚本整体重建，仅目标 collection 内容变；其余 collection 逐值不变）。

导出命令（`--no-tex`，默认 `--vertex-color-mode AUTO` → 本批全走 `MATERIAL`，与历史一致）：

```
blender -b --factory-startup -P art/tools/build_<kit>.py -- --out art/src/<dir>/<kit>.blend
blender -b art/src/<dir>/<kit>.blend -P art/tools/export_kit.py -- --out assets/art/models/<dir> --only <collection> --no-tex
```

---

## 2. 逐件改法（几何要点）

1. **长椅（2,160→3,000）**：座板 / 4 条座板 / 3 条靠背改厚倒角（可见板厚斜面）；座板两端各加一块横向**端头封板**（读出封边木条）；两侧铸铁架各加一根**低处横拉肋**（连接前后腿）与一根**前腿→横梁斜肋**（矩形截面旋转 37.9°，落在 LegL 包络内）。
2. **垃圾桶（1,392→2,038）**：桶身外加**两道环筋**（半径 0.212/0.218 随桶身收分）；盖顶加**投口翻边**卷边（r0.205）；底部加**内收圈**（r0.170 短柱，读出内收台阶）。
3. **路灯（1,012→1,468）**：杆基座加**法兰螺栓 ×6** 与**竖向检修线槽**；灯臂加**斜撑圆管**（根端→臂中）与**根部加厚块**；灯头顶面加**5 片散热筋**（薄鳍片）。坏灯态（`Lamp_06/Lamp_17` 材质）不动。
4. **旗杆（5,124→6,276）**：杆身节段箍 **3→7 道**；加**一对系绳羊角**（与原羊角同形，-X 侧，|x|≤0.158）；加**顶部旗绳导环**（绕杆小环 r0.078）；顶球加**顶端吊环**与**底颈第二道箍**；旗绳螺旋分段 120→96（**降密度**，截面半径 0.013–0.020 不变）。
5. **空调外机（3,884→4,640）**：机身右侧百叶 **7→9 片**；风扇加**外罩网圈**（r0.222）+ **4 根辐条** + **轴端盖**；支架墙板加**螺栓 ×4**。

---

## 3. 验收校验

### 3.1 前后 SHA256

`v5c/sha256-before.txt` / `sha256-after.txt`（各 14 个文件）。改前备份在 `%TEMP%\v5c-backup\`（5 GLB + 4 blend + 4 脚本 + `SceneWiringAudit.cs` + `DevToolsEntry.cs`）。

### 3.2 `check_glb.py`（`v5c/check-glb-before.log` / `check-glb-after.log`）

| GLB | 改前 RESULT | 改后 RESULT | 说明 |
|---|---|---|---|
| `prop_bench.glb` | FAIL（PIVOT） | FAIL（PIVOT） | 套件口径（cx=0、cz=−0.0336）；TRIS 2160→3000 ≤4000，其余 PASS |
| `prop_trashcan.glb` | PASS | **PASS** | TRIS 1392→2038 ≤3000 |
| `site_street_lamp.glb` | FAIL（PIVOT） | FAIL（PIVOT） | 套件口径（cx=0.25，灯头偏置）；TRIS 1012→1468 ≤2500，其余 PASS |
| `flagpole_real_s62.glb` | PASS | **PASS** | TRIS 5124→6276 ≤7000，含 PIVOT 0,0,0 |
| `ac_unit.glb` | FAIL（PIVOT） | FAIL（PIVOT） | 套件口径（ymin=−0.395，支架anchor）；TRIS 3884→4640 ≤6000，其余 PASS |

**PIVOT FAIL 改前改后一致，为套件/门语义原点口径，非回归**；`ROOT/CAMERA/LIGHT/MESH/MATERIAL/ORIENT` 全部 PASS。

### 3.3 Godot 导入

`godot --headless --path . --import` **完整跑完**（39.5 s，未中途 kill），5 个 GLB 的 `.glb.import` mtime 已刷新；尾部 1 条 `EditorSettings not instantiated yet` 噪声 ERROR 为重导入后编辑器布局关闭时的既有噪声，不影响导入与后续门禁。

---

## 4. AUD-817（只增不改；审计 237 → 238）

- 位置：`devtools/Audit/SceneWiringAudit.cs`，新增 `AuditV5cStreetFurniture()`（挂在 `AuditV5bHeroAssets()` 之后，L116 后）+ 复用既有 `ScanHeroGlb` / `HeroMeshCount` / `HeroCheck` / `HeroTotal`。
- **判据（headless 可判，直读 GLB 资源，不依赖场景接线）**：
  1. **关键 mesh 名齐备 + 单 surface**：bench 5 / trash 2 / lamp 5 / flag 3 / ac 3，逐 GLB 锁 mesh 数；
  2. **tris 落区间**（不锁精确值，重导出抖动不误报）：BenchWood [1500,1750]、LegL [980,1120]、LegR/BenchArm [90,130]；CanBody [1450,1620]、CanTrim [430,560]；Post [680,790]、Arm [150,220]、Head [330,420]、Cap [120,170]、Glass [30,60]；Pole [2900,3160]、FlagBall [1600,1800]、FlagRope [1400,1700]；AcBody [2000,2260]、AcFan [1750,1960]、AcBracket [600,770]；
  3. **局部 AABB 对旧包络 ±10mm**（逐件逐轴，不胀盒）；
  4. **5 件总 tris 下限 17000**（实 17,422，防「升级被回退成低模」）。
- 读数：`SCENE_AUDIT_PASS checks=238 na=1 failures=0 groups=48/48 unimplemented=0`（`v5c/audit.log`；清理后 `audit-after-cleanup.log` 同值）。

---

## 5. 门禁逐项读数（日志 `reports/archive/blender-migration/v5c/`）

| # | 命令 | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild --nologo` | **0 错 / 30 警** | `build.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | **已通过 784 / 总计 784，失败 0** | `xunit.log` |
| 3 | gdUnit4Net（热缓存） | **4 / 4，失败 0** | `gdunit4.log` |
| 4 | `python art/tools/check_no_code_geom.py` | **PASS files=1 hits=1 baseline=1** | `check_no_code_geom.log` |
| 5 | `python art/tools/audit_code_geometry.py --check` | **PASS content_sites=8 baseline=8**（0 stale / 0 unclassified） | `audit_code_geometry.log` |
| 6 | `python tools/check_local_paths.py` | **PASS files=2833** | `check_local_paths.log` |
| 7 | `godot --headless --path . --quit-after 30000` | **SPIKE_BUILT nodes=1818**；`SPIKE_PASS built=1818 waypoints=5 walked=101.4m on_floor=True`；`DORM2F_WALK waypoints=4/4 fell=False`；`P1A_PASS checks=1332` | `spike.log` |
| 8 | `godot --headless --path . -- --audit` | **checks=238 na=1 failures=0 groups=48/48 unimplemented=0** | `audit.log`、`audit-after-cleanup.log` |
| 9 | `--p22-perf` ×3 | 见 §5.1 | `p22-perf-1..3.log` |
| 10 | `--v5c-shot`（临时脚本，拍完已删） | 5 机位全部 `V5C_SHOT_SAVED size=1564x1021`，`V5C_DONE state=Playing minute=540` | `shot-run1.log`、`shot.log` |
| 11 | 清理后 `dotnet build ... -t:Rebuild` | **0 错 / 30 警**；devtools 工程 **0 错 / 0 警** | `build-after-cleanup.log`、`build-devtools-after-cleanup.log` |
| 12 | 清理后 `--audit` | **checks=238 failures=0** | `audit-after-cleanup.log` |

### 5.1 性能 ×3（1564×1021、Medium、GUI 前台、每轮前静置 25 s）

| 次 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| 1 | 26.91 | 695 | 912,958 | 1758 |
| 2 | 24.97 | 695 | 912,958 | 1758 |
| 3 | 25.54 | 695 | 912,958 | 1758 |

**中位 frame_ms = 25.54 ms。** 四条红线：dc 695 ≤699 ✅；prim 912,958 ≤1,049,673 ✅；vram 1758 ≤1800 ✅；frame 中位 25.54 ≤27.5 ✅（三轮均 ≤26.91）。

**相对 V5b（中位 24.66 ms / prim 最大 900,173 / dc 697 / vram 1758）**：frame 中位 **+0.88 ms**、prim **+12,785（+1.4%）**、dc **−2**、vram **±0**。prim 增量**低于**工单预估 +21k–29k，因新增细节集中在低实例/单实例件且受视锥裁剪（路灯 21 盏多在校门机位视锥外）。

---

## 6. 未达 / 偏差 / 风险（如实）

1. **生成脚本对应关系与工单猜测不符（已核实并更正）**：`ac_unit.glb` 的真实来源是 `build_dorm_real_s51.py`，不是 `build_ac_unit_s41.py`；垃圾桶 / 路灯来源是 `build_props_real_s55.py`。详见 §0.1。`build_ac_unit_s41.py` 未改。
2. **after 实拍跑了两次（构图纠正，非像素追平）**：首拍 5 张中 **01 被前景树冠大面积遮挡、02 灯头出画**，遂做**一次**构图纠正重拍（01 改从东南向西北、02 退到 6.8 m 并隐藏臆想黑影）。两次日志分别留档 `shot-run1.log` / `shot.log`；定稿采用第二次。**其余 3 张两版一致**。此为对「只跑一次」指令的一次偏离，如实记录。
3. **01 / 02 定稿仍有前景遮挡**：01 下方有邻近构件、02 有前景树叶卡片（黑色叶卡，既有植被，非本批改动），灯杆/灯臂/灯头仍可读。未再重拍。
4. **长椅 `BenchWood` 局部尺寸微缩**：1.7800×0.5515×0.5359 → 1.7800×**0.5509**×**0.5354**（Δy 0.0006 / Δz 0.0005），来自加厚倒角后倒角带内缩，**不胀盒**、远小于 ±10 mm 口径；探针与 check_glb 均记 PASS。
5. **材质层差未做**：按已确认决策「材质路线 A」，`images=0`、纯色 / 共享 atlas 材质不变；画面提升全部来自几何轮廓。若验收要求材质层差，需另批。
6. **跨批画面对比仅定性**：before 引用既有归档图（`final-tour/07-playground-track-0900.png` 等），与本批 after 取证态不同（时钟冻结 / 玩家传送 / 静置时长），不做逐像素追平；归档图未覆盖全部 5 类，故部分件只列 after。
7. **工作区未提交**：未 commit / 未 push。

---

## 7. before → after 实拍清单

after（本批新拍，1564×1021、Medium、09:00 昼间、时钟冻结、玩家传送、独立相机 FOV=50、隐藏 PlayerAvatar 与 HUD/Panels、保留 PostGradeOverlay）：

| 机位 | 时刻 | 坐标 / 目标 | 文件 | 备注 |
|---|---|---|---|---|
| 01 长椅+垃圾桶 | 09:00 | cam `(15.0,1.35,-68.0)` → `(12.2,0.55,-71.2)` | `v5c/after/01-bench-trash-0900.png` | Bench_4 `(12,0,-70)` yaw90 + TrashCan_2 `(12.5,0,-72)`；前景有邻近构件 |
| 02 路灯 | 09:00 | cam `(10.2,1.55,-71.2)` → `(6.0,2.50,-76.5)` | `v5c/after/02-street-lamp-0900.png` | Lamp_18 `(6,0,-76.5)`；前景树叶卡片部分遮挡 |
| 03 旗杆 | 09:00 | cam `(-18.0,1.65,-31.6)` → `(-17.5,6.0,-30.0)` | `v5c/after/03-flagpole-0900.png` | 参考 final-tour 07 方向；杆身 7 道箍 + 旗绳 + 顶球可读 |
| 04 空调外机 | 09:00 | cam `(14.6,5.5,-75.4)` → `(13.0,4.9,-78.9)` | `v5c/after/04-ac-unit-0900.png` | Vis_AC_D_S1 宿舍南立面 2F；风扇罩网 + 百叶可读 |
| 05 校门复验 | 09:00 | cam `(0,1.65,13)` → `(0,2.0,-10)` | `v5c/after/05-gate-campus-0900.png` | 既有画面未破 |

before 参照（既有归档图，跨批口径仅定性）：`final-tour/07-playground-track-0900.png`（旗杆/操场）、`final-tour/01-gate-campus-0900.png`（校门）、`v4d/after/06` / `v4d/after/09`（长椅/垃圾桶/路灯/空调出镜）。

**目视核对（不夸大）**：
- 03：旗杆从「光滑直筒 + 3 道箍」变为 **7 道节段箍**，杆身锥形与旗绳绞股可读，顶球带吊环/赤道箍，旗面（既有 prop）位置未变。
- 04：空调从「白盒 + 十字辐条」变为 **同心罩网 + 米字辐条 + 轴端盖**，机身右侧**百叶加密**可读，支架锚点/包络不变。
- 01：长椅座板/靠背木条出现**倒角斜面与端头封边**，铁架有低处横拉肋；垃圾桶桶身**环筋 + 盖顶翻边 + 底座内收**可读。
- 02：路灯杆身法**兰螺栓**与检修线槽、灯臂**斜撑**、灯头**散热筋**可读（部分被前景叶卡遮挡）。
- 05：校门名碑/门柱/铁栅/门卫室与 V5b 一致，未见穿模 / 悬空 / 漏光 / z-fighting。

---

## 8. 清理确认

- 临时脚本 `devtools/V5cShot.cs`（含 `.uid`）**已删除**；`devtools/V5cShot*` 残留 = **0**。
- `devtools/DevToolsEntry.cs` 已从 `%TEMP%\v5c-backup\DevToolsEntry.cs` 还原，**`git diff` = 0 行**。
- 一次性只读探针 `%TEMP%\v5c_probe.py` **已删**；`%TEMP%\v5c-backup\` 保留 15 件改前备份。
- 清理后重编译：主工程 **0 错 / 30 警**；devtools 工程 **0 错 / 0 警**。
- 清理后 `--audit`：**checks=238 na=1 failures=0 groups=48/48 unimplemented=0**。
- **无残留 Godot 进程**（计数 0）。
- `git status --porcelain`：**15 行** = 14 个已跟踪修改（5 GLB + 4 `.blend` + 4 脚本 + `SceneWiringAudit.cs`）+ 新增未跟踪目录 `reports/archive/blender-migration/v5c/`。**没有其它改动、没有 commit / push**。

---

## 9. 回滚说明

所有拟改 GLB / `.blend` / 生成脚本均为 git 跟踪件，且开工前已备份到 `%TEMP%\v5c-backup\` 并留档 SHA256（`v5c/sha256-before.txt`）。回退到开工基线 `3c8e238`：

- 5 个 GLB：`assets/art/models/{prop/prop_bench, prop/prop_trashcan, site/site_street_lamp, prop/flagpole_real_s62, site/ac_unit}.glb`
- 4 个 `.blend`：`art/src/prop/prop.blend`、`art/src/prop/props_real_s55.blend`、`art/src/prop/flagpole_real_s62.blend`、`art/src/site/dorm_real_s51.blend`
- 4 个脚本：`art/tools/build_prop.py`、`build_props_real_s55.py`、`build_flagpole_real_s62.py`、`build_dorm_real_s51.py`
- 审计：删除 `devtools/Audit/SceneWiringAudit.cs` 的 `AuditV5cStreetFurniture()` 与挂载行（`--audit` 回到 237）。
- 报告/证据：删除 `reports/archive/blender-migration/V5c-street-furniture.md` 与 `reports/archive/blender-migration/v5c/`。
- Godot 侧回退：重跑 `godot --headless --path . --import` 重新导入 5 个旧 GLB。

---

*本报表述均以归档日志 / 探针 / 门禁实测为依据；凡「未达」「FAIL」「偏差」「受限」等判定均为如实记录，不修饰为全绿。*
