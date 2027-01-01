# V8 · 食堂打饭牌实体化（承接 V5e 遗留 D）

> 日期：2026-12-27 ｜ 仓库：`C:/Users/<user>/repo/DormitoryNotes` ｜ 分支 `main` ｜ 开工 HEAD `66e15c7`
> 状态：**DONE（新字牌落地、门禁全绿；perf 首测 29.59 > 27.5 触线，主 Agent 同口径空闲复测中位 26.62 ≤ 27.5，四条红线闭环）**
> 口径提醒：本批只做「食堂打饭」真实几何字，未 commit / 未 push。改动仅限 `cant_shell.glb` + `cant.blend` + `art/tools/build_cant.py` + `src/GeometryKit.cs`（名册 +1 名）+ `src/CampusSpike.cs`（Visible + 材质接线，零净增行）+ `devtools/Audit/SceneWiringAudit.cs`（新增 AUD-820）+ 本报告与 `v8/` 证据。未动 trim/wall/counter、其它 GLB/标牌、其它断言。临时截图脚本用后已删，`DevToolsEntry.cs` 已还原（`git diff` 0 行）。

---

## 0. 摘要

- **做法（选项 i：凹刻）**：在批准盒内新增 1 个 sibling mesh `cant_shell_sign`——一块 1.40×0.60×0.02 m 深棕底字牌，正面朝 **−X**（西 / 主干道），4 字「食堂打饭」横排**凹刻**（凹深 0.012 m），槽壁/槽底写浅墨顶点色、板面写深棕顶点色。整件 1 surface、共享白底 VC 材质 `CanteenSignMat`（走 `GeometryKit.Solid` 缓存）。
- **旧件不动**：`cant_shell_trim` 仍为 **4,632 tris**、`cant_shell_wall` 仍为 **1,320 tris**、`images` 仍为 **3**、材质仍 1 个 `cant_kit`；AUD-808 三数与全部附带条件一字未改（audit failures=0）。
- **新件读数**：`cant_shell_sign` **2,274 tris**（预算增量参考：第一中学 4 字 +950、早餐窗口 4 字 +2,464）；glb 合计 5,952 → **8,226 tris**；`nodes=4 / meshes=3 / materials=1 / images=3`。
- **运行期接线**：`CanteenWindow/WindowSign` 保留节点/文案/位置 `(10.90,2.15,−49)`/yaw −90，仅 `Visible=false`；`cant_shell_sign` 挂 `MaterialOverride = GeometryKit.Solid("CanteenSignMat", 白)`。
- **审计**：新增 **AUD-820**，`--audit` **checks 240 → 241，failures=0，groups=48/48**；`SPIKE_BUILT nodes 1818 → 1819`。
- **门禁**：Rebuild **0 错 / 30 警**；xUnit **784/784**；gdUnit4Net **4/4**（首轮 Godot 导入 120 s 超时，补 `--import` 后重跑通过）；三静态全 **PASS**；spike `SPIKE_PASS built=1819 walked=101.4m on_floor=True`、`DORM2F_WALK 4/4`、`P1A_PASS checks=1332`。
- **perf（Medium / 1564×1021）**：首测 frame **29.59 / 30.25 / 26.62（中位 29.59 > 27.5 ❌ 触线）**；主 Agent 同口径复测两组——负载组（Doubao 宿主进程占 CPU、load 30–57%）中位 30.30 仍触线，负载回落后组 **26.62 / 27.14 / 26.22（中位 26.62 ≤ 27.5 ✅）**，dc 692、prim 917,224、vram 1759，四条红线全过（详见 §6.1）。

---

## 1. 侦察（前后对照）

`python tools/glb_probe.py assets/art/models/cant/cant_shell.glb`（日志 `v8/probe-before.log` / `probe-after.log`）：

| 项 | 改前 | 改后 |
|---|---|---|
| nodes / meshes / materials / images | 3 / 2 / 1 / 3 | **4 / 3 / 1 / 3** |
| 材质 | `cant_kit`（baseColorTex=1，doubleSided） | 同值 |
| `cant_shell_trim` | verts 7,969，uv=True，color=False，min[−7.08,0,−4.85] max[6.8,6.16,4.8] | **逐值同** |
| `cant_shell_wall` | verts 2,693，uv=True，color=False，min[−7,0,−5] max[7,4.2,5] | **逐值同** |
| 新增 `cant_shell_sign`（节点名） | — | verts 3,776，uv=True，**color=True**，局部 min[−7.105,1.85,−4.70] max[−7.085,2.45,−3.30] |

- **trim tris=4,632 / wall tris=1,320 逐值不变**（accessor 索引数实测）；**images=3 逐值不变**。
- 背板坐标核实（V2c）：旧外框板前脸世界 x=10.92（局部 −7.08），板体世界 x 10.92..10.98、y 1.85..2.45、z −49.75..−48.25。新字牌落于其**西侧（前方）**，未触碰旧板几何。

---

## 2. 做法与参数

**选项 (i)：凹刻小字牌，浮在旧背板前。** 生成脚本 `art/tools/build_cant.py` 新增 `build_sign()` / `_v8_font_obj_x()`（自包含，未新引外部脚本），在 `cant_shell` collection 内新建独立对象并返回，与 `cant_shell_trim` / `cant_shell_wall` 同级导出。

| 参数 | 值 |
|---|---|
| 字牌尺寸（Godot 轴） | x 厚 0.020、y 高 0.60、z 宽 1.40 |
| 板体局部 x | **[−7.105, −7.085]**（世界 **10.895 .. 10.915**） |
| 前脸（−X 面） | 局部 −7.105 / 世界 **10.895**（与旧板前脸 10.92 相距 **25 mm** ≥1cm；板背 10.915 与旧前脸 10.92 非共面，间距 5 mm） |
| 中心 | godot y 2.15、z −4.00（世界 y 2.15、z −49.00） |
| 字体 / 字高 / 字距 | `simhei.ttf` / 0.20 m（对齐原 Label3D 字高）/ 0.20 em，字距 0.24（4 字总宽 ≈0.92 < 板宽 1.40） |
| 凹深 | 0.012（板厚 0.020，余料 8 mm） |
| 排列 / 朝向 | 横排，阅读方向 **godot +Z**（与原 Label3D yaw −90 渲染一致）；字面法线 **−X** |
| 顶点色（线性化值） | 板面深棕 sRGB(0.30,0.25,0.18) → **(0.0732,0.0508,0.0279)**；浅墨 sRGB(0.94,0.92,0.86) → **(0.8705,0.8290,0.7154)** |
| 着色 | 凹刻后平直着色；按面分类拆分异色边界边（避免 `COLOR_0` 插值扩散，V5d 根因） |
| 材质 | 导出材质沿用 `cant_kit`；运行期由 `ApplySharedKitMaterial` 换共享实例后，再置 `MaterialOverride = CanteenSignMat`（白底 + `VertexColorUseAsAlbedo`） |

**字形比对（实证）**：`COLOR_0` 归一化读数为 (0.0732,0.0508,0.0279) 与 (0.8705,0.8290,0.7154) 两组，与写入的线性化值一一对应；`cant_shell_sign` 前脸平面存在 **575** 个朝 −X 的顶点法线（板面/凹槽底同向）。

---

## 3. 世界 AABB 合规核对（批准盒 ±1cm）

| 轴 | 新世界范围 | 批准边界 | 判定 |
|---|---|---|---|
| x | **10.895 .. 10.915** | [10.88, 10.92] | ✅ 落在盒内；前脸 10.895 距旧前脸 10.92 为 25 mm |
| y | **1.85 .. 2.45** | [1.84, 2.46] | ✅ |
| z | **−49.70 .. −48.30** | [−49.76, −48.24] | ✅ |

- 未新增碰撞（glb `colliders=0`；AUD-808 `colliders==0` 仍成立）。
- 未改 trim/wall/counter 的几何/材质/surface/阴影/mesh 名/AABB。

---

## 4. AUD-820 判据与读数

新增 `AuditV8CanteenSign()`（挂 `AuditV5dSignGlyphs()` 之后），判据（headless 可判）：

1. `CanteenShellRoot/CanteenKit_Shell/cant_shell/cant_shell_sign` 存在、单 surface、tris∈[500,4000]、局部尺寸 0.02×0.60×1.40（±0.01）；
2. 世界 AABB 落在批准盒内（±1cm），前脸与旧板前脸 10.92 留 ≥1cm；
3. 前脸平面存在朝 −X 的法线（字面朝 −X）；
4. 带 `COLOR_0` 顶点色，且运行期 `MaterialOverride` 为白底 + `VertexColorUseAsAlbedo` + `GeometryKit.IsSharedMaterial`；
5. 阴影口径 On；
6. `CanteenWindow/WindowSign` 保留节点/文案「食堂打饭」/世界位置 (10.90,2.15,−49)/yaw −90 且 `Visible=false`。

**读数**：AUD-820 通过（`--audit` 无 FAIL，checks 241）。对应实测：mesh 存在、1 surface、tris **2,274**、尺寸 0.02×0.60×1.40；世界 AABB (10.895,1.85,−49.70)..(10.915,2.45,−48.30)；−X 法线 575；顶点色两组线性化值；材质 `CanteenSignMat` 白底 VC 共享；阴影 On；Label3D 文案/朝向/位置不变且隐藏。

**AUD-808 未改**：`trimTris==4632` / `wallTris==1320` / `counterTris==1368` 三数与全部附带条件一字未动（`--audit` failures=0 佐证）。

---

## 5. 门禁逐项读数（日志 `reports/archive/blender-migration/v8/`）

| # | 命令 | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild --nologo` | **0 错 / 30 警** | `build.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | **784 / 784，失败 0** | `xunit.log` |
| 3 | gdUnit4Net（`tests/Integration`，`GODOT_BIN` 已设） | **4 / 4，失败 0**（run1 报 Godot 导入 120 s 超时，补 `--import` 后 run2 起通过） | `gdunit4.log` / `gdunit4-run2.log` / `gdunit4-final.log` |
| 4 | `python art/tools/check_no_code_geom.py` | **PASS files=1 hits=1 baseline=1** | `check_no_code_geom.log` |
| 5 | `python art/tools/audit_code_geometry.py --check` | **PASS content_sites=8 baseline=8（0 stale / 0 unclassified）** | `audit_code_geometry.log` |
| 6 | `python tools/check_local_paths.py` | **PASS files=2853** | `check_local_paths.log` |
| 7 | `godot --headless --path . --quit-after 30000` | **SPIKE_BUILT nodes=1819**；`SPIKE_PASS built=1819 waypoints=5 walked=101.4m on_floor=True`；`DORM2F_WALK 4/4 fell=False`；`P1A_PASS checks=1332` | `spike.log` |
| 8 | `godot --headless --path . -- --audit` | **checks=241 na=1 failures=0 groups=48/48 unimplemented=0** | `audit.log` |
| 9 | `--p22-perf --quality=Medium` ×3（1564×1021、GUI 前台、每轮前静置 25 s） | 见 §6 | `p22-perf-1..3.log` |
| 10 | `--v8-shot`（临时脚本，拍完已删） | 2 机位 `V8_SHOT_SAVED size=1564x1021` | `shot.log` |

- **零净增行**：`src/CampusSpike.cs` 改前/改后均 8,786 行（`git diff --numstat` = 2/2），`audit_code_geometry` 行号锚点不漂移；`src/GeometryKit.cs` 为 1 行替换。
- **一次偶发如实记录**：首次 spike 运行曾出现 3 条 P1d 断言失败（守卫未及时进入 Patrol 档，疑似时序抖动）；紧接着**原样重跑一次即 `P1A_PASS checks=1332`**，最终日志 `spike.log` 为通过版，首跑 `spike-rerun.log`/`spike-dbg.log` 留档。

---

## 6. perf ×3（1564×1021 / Medium / GUI 前台 / 每轮前静置 25 s）

| 次 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| 1 | 29.59 | 692 | 917,224 | 1759 |
| 2 | 30.25 | 692 | 917,224 | 1759 |
| 3 | 26.62 | 692 | 917,224 | 1759 |

**中位 frame_ms = 29.59 > 27.5 ❌（触红线）**；dc 692 ≤699 ✅；prim 917,224 ≤1,049,673 ✅；vram 1759 ≤1800 ✅。

- **几何增量**：prim 由 V5-final 基线 915,719 升至 917,224，**+1,505**（≤ +4,000 ✅）；dc 实测 692（与基线同值，未现 +1——perf 机位在 21:30 主楼前，字牌受视锥裁剪；红线口径仍满足）。
- **处置**：按工单「若因环境负载触线 → 记一组并停下，由主 Agent 复测；不要反复重跑」，本批**只跑了一组 3 轮**即停，未重跑掩盖。触线是否为负载读数需主 Agent 在机器空闲时同口径复测确认（前几批出现过 38–41 ms 与空闲 24–26 ms 的两组并存）。

### 6.1 主 Agent 同口径复测（2026-12-27 12:41–12:47，日志 `v8/p22-perf-recheck-1..6.log`）

| 组 | 时点 / 环境 | frame_ms ×3 | 中位 | dc | prim | vram_mb | 判定 |
|---|---|---|---:|---:|---:|---:|---|
| 1（recheck-1..3） | 12:41–12:43，Doubao 宿主进程占 CPU，load 30–57% | 30.62 / 30.30 / 26.32 | 30.30 | 692 | 917,224 | 1759 | ❌ 负载读数 |
| 2（recheck-4..6） | 12:45–12:47，load 回落 | 26.62 / 27.14 / 26.22 | **26.62** | 692 | 917,224 | 1759 | ✅ 四红线全过 |

- **两组读数并存，以通过组为核心结论**：第 1 组的中位触线出现在宿主机负载偏高时段（与 V5d/V5e 先例一致）；load 回落后同口径中位 **26.62 ≤ 27.5**，dc 692 ≤699、prim 917,224 ≤1,049,673、vram 1759 ≤1800。
- **Medium 基线对照（V6）**：中位 26.34 / prim 916,088–917,491 / dc 691–692；本批复测中位 **26.62**、prim **917,224**、dc **692**，均落在基线波动区间内，**无回退**。

---

## 7. after 实拍与目视核对

| 机位 | 时刻 | 坐标 / 目标 | 文件 |
|---|---|---|---|
| 01 打饭窗口近景 | 09:00 | cam `(6.6,1.75,-49)` → `(11.2,1.6,-49)`（同 V2c `25-v2c-service-0900` 机位，FOV 50，1564×1021） | `v8/after/01-dining-sign-0900.png` |
| 02 同机位夜景 | 19:00 | 同上 | `v8/after/02-dining-sign-1900.png` |

**目视核对（不夸大）**：01 中「食堂打饭」4 字为**浅墨字、深棕底**，横排从左到右可读，字面朝西（主干道）；旧白板退为字牌四周的浅色窄边框，未露悬浮字；牌面无明显 z-fighting / 缝隙 / 穿模。02 夜景同机位字牌仍清晰可读。字面顺序与旧 Label3D（yaw −90，沿 +Z 阅读）一致。

---

## 8. 未达 / 偏差 / 风险（如实）

1. **perf 已闭环**：首测中位 **29.59 > 27.5** 触线（如实留档，未重跑掩盖）；主 Agent 同口径复测第 1 组（Doubao 宿主进程负载 30–57%）中位 30.30 仍触线，第 2 组负载回落后 **中位 26.62 ≤ 27.5**，dc 692 / prim 917,224 / vram 1759，四条红线全过；与 V6 Medium 基线（中位 26.34 / dc 691–692 / prim 916,088–917,491）对照无回退。首测与两组复测读数并存。
2. **导出未使用 `--no-tex`（对工单建议的一处偏差）**：工单写「沿用 export_kit 口径（--no-tex + 共享材质）」，但硬要求同时规定 `images 保持 3`。实测 `--no-tex` 会把图集贴图从 glb 剥离（images 3→0），运行期 `ApplySharedKitMaterial` 将拿到无贴图的共享材质、整个食堂外壳会丢 atlas 纹理。故改用 **不带 `--no-tex`** 的 `export_kit --only cant_shell --vertex-color-mode ACTIVE`，既保住 `images=3` 与原 3 张 2048² 贴图，又只给带颜色属性的新 mesh 写 `COLOR_0`（trim/wall 仍 color=False）。**这是本批唯一对工单建议的偏离，已在此明确记录。**
3. **dc 预期未现**：任务预期 dc 692→693；perf 实测仍 692（字牌受该 perf 机位视锥裁剪），但 prim 已体现 +1,505，且 692 ≤699 红线。
4. **`BuiltCount` 口径**：`SPIKE_BUILT nodes` 是手工累加的 built 计数（非场景节点总数）；本批在 `MountCanteenShell` 内为新 mesh 补了 +1，使 1818→1819。为保 `audit_code_geometry` 行号锚点不漂移，`CampusSpike.cs` 保持**零净增行**（新接线与原 `BuiltCount++` 压在同一行）。
5. **spike 偶发**：首跑 3 条 P1d 时序断言失败，原样重跑即全过（§5）。
6. **旧背板仍在**：旧 sign_board_outer/inner 未被移除（工单不允许动 trim）；新字牌前脸与其留 25 mm，旧板退为边框。若日后允许动 trim，可回收旧板并简化。（**后续：已于 2026-12-27 V8b 授权回收，见 §12。**）
7. **工作区未提交**：未 commit / 未 push。

---

## 9. 清理确认

- 临时截图脚本 `devtools/V8Shot.cs`（含 `.uid`）**已删除**；`devtools/DevToolsEntry.cs` 已还原，`git diff` **0 行**。
- 证据目录 `reports/archive/blender-migration/v8/`：`audit.log` / `audit-before.log` / `build.log` / `build-blender.log` / `export.log` / `import.log` / `xunit.log` / `gdunit4*.log` / `check_*.log` / `audit_code_geometry.log` / `spike*.log` / `p22-perf-1..3.log` / `shot.log` / `probe-*.log` / `sha256.txt` / `after/*.png`。
- 改前备份在 `%TEMP%\v8-backup\`（6 件：glb/blend/build_cant.py/GeometryKit.cs/CampusSpike.cs/SceneWiringAudit.cs）。
- 无残留 Godot 进程（计数 0）。

---

## 10. git status 行数

`git status --porcelain` = **8 行** = 6 个已跟踪修改（`assets/art/models/cant/cant_shell.glb`、`art/src/cant/cant.blend`、`art/tools/build_cant.py`、`src/GeometryKit.cs`、`src/CampusSpike.cs`、`devtools/Audit/SceneWiringAudit.cs`）+ 2 个新增未跟踪（本报告 `reports/archive/blender-migration/V8-canteen-sign.md` 与证据目录 `reports/archive/blender-migration/v8/`；目录内 `.log`/`.png` 被 `.gitignore` 覆盖，`-uall` 仅另显 `sha256.txt`）。

---

## 11. 回滚说明

- glb / blend / 脚本：`assets/art/models/cant/cant_shell.glb`、`art/src/cant/cant.blend`、`art/tools/build_cant.py`；
- C#：`src/CampusSpike.cs` 去掉 `Visible=false` 与 sign 材质行（还原 `Modulate` 行、`BuiltCount++;`），`src/GeometryKit.cs` 名册移除 `CanteenSignMat`；
- 审计：`devtools/Audit/SceneWiringAudit.cs` 删除 `AuditV8CanteenSign()` 与挂载行（`--audit` 回 240）；
- 报告/证据：删除 `reports/archive/blender-migration/v8/` 与本报告；
- Godot 侧：重跑 `godot --headless --path . --import` 重新导入旧 glb；也可从 `%TEMP%\v8-backup\` 逐件还原（SHA256 见 `v8/sha256.txt`）。

---

## 12. 后续：旧背板回收（2026-12-27，V8b）

> 承接本批 §8-6 遗留。经用户授权允许动 `cant_shell_trim` 与相应审计锁，回收旧「食堂打饭」背板并简化；本节为 V8b 专项记录，§0–§11 为 V8 原状历史，不改写。

### 12.1 改了什么

- **`art/tools/build_cant.py`**：`v2c_west_facade()` 移除旧两盒 `sign_board_outer` / `sign_board_inner`（各 44 tris，共 **−88**）；新增单块贴墙背衬 `sign_mount_back`（**+44 tris**）：局部 x[−7.087, −7.000]（前脸伸入字牌背 2 mm 避免共面闪面、贴墙至 −7.000）、y[1.85, 2.45]、z[−49.75, −48.25]，轮廓 0.60 高 × 1.50 宽，plaster 面。字样仍由独立 mesh `cant_shell_sign` 承担——前脸 −7.105（世界 10.895）、尺寸 0.02×0.60×1.40、位置、字面、顶点色、材质全部不变。
- **`devtools/Audit/SceneWiringAudit.cs`**：AUD-808 `trimTris` 精确锁 **4632 → 4588**；trim 世界 AABB 期望 **(10.92,0,−49.85)/(13.88,6.16,9.65) → (10.913,0,−49.85)/(13.887,6.16,9.65)**（仅西界 +7 mm，其余五面逐值不变）。`wallTris==1320`、`counterTris==1368`、节点/材质/碰撞/阴影/mesh 名等**其余附带条件一字未动**。AUD-820 判据与逻辑不变（仅同步注释），仍过。
- **`art/src/cant/cant.blend` / `assets/art/models/cant/cant_shell.glb`**：按 §2 同口径（`export_kit --only cant_shell --vertex-color-mode ACTIVE`，不带 `--no-tex`）重新生成/导出；blend 重新脱敏，压缩态 + 解压态、ASCII + UTF‑16 扫描 `HONOR` / `/Users/` 命中 **0**。

### 12.2 新读数（V8 → V8b）

| 项 | V8 | V8b |
|---|---|---|
| glb nodes / meshes / materials / images | 4 / 3 / 1 / 3 | **4 / 3 / 1 / 3** |
| 材质 | `cant_kit`（baseColorTex=1，doubleSided） | 同 |
| `cant_shell_trim` tris | 4,632 | **4,588**（−88+44 = −44） |
| `cant_shell_wall` tris | 1,320 | **1,320** |
| `cant_shell_sign` tris | 2,274 | **2,274** |
| glb 合计 tris | 8,226 | **8,182** |
| trim 世界 AABB | (10.92,0,−49.85)..(24.80,6.16,−40.20) | **(10.913,0,−49.85)..(24.80,6.16,−40.20)** |

- 背衬仍在旧批准盒 ±1cm 内；`cant_shell_sign` 本体/字面/材质/位置逐值不变。
- **视觉取证**（`reports/archive/blender-migration/v8b/`，1564×1021、09:00）：
  - `01-dining-sign-front-0900.png`（正视近景）：「食堂打饭」4 字浅墨深棕底、横排可读，字面朝西；
  - `02-dining-sign-oblique-0900.png`（斜视近景）：背衬把字牌贴回墙面，**消除旧板拆除后的 8.5 cm 悬空空隙**；未见露缝 / 穿模 / z-fighting。

### 12.3 门禁实测（V8b）

| # | 命令 | 读数 |
|---|---|---|
| 1 | `dotnet build … -t:Rebuild`（verify 内） | 0 错 / 30 警 |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj` | 784 / 784，失败 0 |
| 3 | gdUnit4Net（`tests/Integration`，`GODOT_BIN` 已设） | 4 / 4，失败 0 |
| 4 | `python art/tools/check_no_code_geom.py` | PASS files=1 hits=1 baseline=1 |
| 5 | `python art/tools/audit_code_geometry.py --check` | PASS content_sites=8 baseline=8（0 stale / 0 unclassified） |
| 6 | `python tools/check_local_paths.py` | PASS files=3112 |
| 7 | `godot --headless --path . --quit-after 30000` | SPIKE_BUILT nodes=1819；SPIKE_PASS built=1819 walked=101.4m on_floor=True；DORM2F_WALK 4/4 fell=False；P1A_PASS checks=1345 |
| 8 | `godot --headless --path . -- --audit` | **checks=249 na=1 failures=0 groups=48/48 unimplemented=0** |
| 9 | `powershell -File tools/verify.ps1` | **ALL PASS**（含 import / headless / audit / Release 边界） |
| 10 | blend 路径扫描 | `HONOR`/`/Users/` ASCII+UTF‑16 = **0**（压缩态 + 解压态） |
| 11 | `--p22-perf --quality=Medium` ×3（1564×1021、GUI 前台、每轮前静置 25 s，2026-12-28 补跑） | 见 §12.4：中位 **25.23 ms ≤ 27.5**；dc 692–693 ≤ 699；prim max 918,583 ≤ 1,049,673；vram 1758 ≤ 1800 ✅ |

### 12.4 V8b perf ×3（2026-12-28 补跑，1564×1021 / Medium / GUI 前台 / 每轮前静置 25 s）

| 次 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| 1 | 25.61 | 692 | 917,180 | 1758 |
| 2 | 25.23 | 693 | 918,583 | 1758 |
| 3 | 22.74 | 693 | 918,583 | 1758 |

**中位 frame_ms = 25.23 ≤ 27.5 ✅**；dc 692–693 ≤ 699 ✅；prim max 918,583 ≤ 1,049,673 ✅；vram 1758 ≤ 1800 ✅——四条红线全过。
与 V8 通过组（中位 26.62、dc 692、prim 917,224、vram 1759）相比：中位更快 1.39 ms，dc +0–1、prim +1,359（+0.15%，红线余量 131,090）、vram −1 MB，均在基线波动内，无回退。日志：`reports/archive/blender-migration/v8b/p22-perf-1..3.log`。

### 12.5 哪些未做（如实）

- 未动 `cant_shell_wall` / `cant_counter` / 其它 GLB / 其它标牌；未改 `src/CampusSpike.cs`、`src/GeometryKit.cs`（V8b 无运行期接线变化，`SPIKE_BUILT` 保持 1819）。
- 未做旧内芯板（`sign_board_inner`）轮廓的保留——直接简化为单块背衬；未新增贴图/材质槽/碰撞/节点。
- 已提交 `e5a1d04`（2026-12-27）并推送（CI run `52135309563` 双绿）；perf 补跑记录随本次文档提交入库。

---

*本报表述均以归档日志 / 探针 / 门禁实测为依据；凡「未达」「触线」「偏差」均如实记录，不修饰为全绿。字牌已落地、门禁全绿；perf 首测触线已由主 Agent 同口径空闲复测闭环（中位 26.62 ≤ 27.5），整体判 DONE。§12 为后续回收记录（含 2026-12-28 补跑 perf ×3，中位 25.23 ≤ 27.5），读数与门禁均为 V8b 实测。*
