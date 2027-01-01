# V6 · 树升级（v1_tree_kit_s75 冠层轮廓升级，预算内原地重导出）

> 日期：2026-12-26 ｜ 仓库：`C:/Users/<user>/repo/DormitoryNotes` ｜ 分支 `main` ｜ 开工 HEAD `1171889`
> 状态：**DONE**（结构/门禁/AUD-819/perf 复测全过；perf 首测环境触线经批准同口径复测一次闭环；after 只拍一次）。未 commit / 未 push。
> 口径提醒：本批只升级 `v1_tree_kit_s75.glb` 一件套件的 4 棵校内乔木 + 2 条墙外树线的冠层轮廓；不改摆放、不改 `V1Environment.cs`、不改其它资产。**门禁通过 ≠ 画面完成**。
> 本机路径一律写作 `C:/Users/<user>/repo/DormitoryNotes` 占位符（`check_local_paths` 只放行 `<user>`）。

---

## 0. 摘要

- **资产**：`assets/art/models/veg/v1_tree_kit_s75.glb` 原地重导出：**总 tris 5,088 → 6,860（+1,772，+34.8%）**，落在批准目标区间 **[6,400, 7,200]**；7 mesh 名 / 层级 / 表面顺序 / 5 材质名 / `images=0` / 无顶点色 / 零碰撞全部不变。
- **结构**：4 乔木各保持 2 surface（0=`V1TreeBark`，1=`V1TreeLeaf`/`V1TreeLeafPine`）；树线与树池各 1 surface；`V1Environment.AddV1TreeBatch` 的「i==0 bark，其余 leaf」接线与 `V1TreeSurfaceMat` 分类**未被触碰且仍成立**（AUD-819 直读 GLB 复核）。
- **包络**：逐 mesh 局部尺寸**逐值不变**（Δ≈0%，远优于 ±3% 约束），冠层加密未胀盒、未造成相邻树穿插风险。
- **审计**：新增 **AUD-819**（只增不改），`--audit` 实测 **checks=240 na=1 failures=0 groups=48/48 unimplemented=0**（旧 239 + 1），清理后复跑同值。
- **门禁**：Rebuild 主工程 **0 错 / 30 警**、devtools **0 错 / 0 警**；xUnit **784/784**；gdUnit4 **4/4**；三静态 PASS；spike `SPIKE_BUILT nodes=1818` / `SPIKE_PASS` / `DORM2F_WALK 4/4` / `P1A_PASS checks=1332`。
- **perf**：首测中位 **38.46 ms ❌触线**（环境降频 1,044 MHz）；经用户批准同口径空闲复测中位 **26.34 ms ✅**，dc 692、prim **917,491**（相对 V5-final **+1,772** ≤ +45,000）、vram 1759。两组读数并存，见 §5。
- **视觉**：06 / 07 / 12 三机位 after 各一张（1564×1021），只拍一次；见树机位下冠层团块分层与外缘碎度提升可辨（中等幅度，见 §6 如实判定）。

---

## 1. 审批记录（原文）

> 授权：用户 2026-12-26「按照顺序」。

1. **prim 预算**：本批允许树 kit 升级带来的 prim 增量 **≤ +45,000**（相对 V5-final 复跑 `prim` 最大 915,719 → 期望实测 ≤ ~960,000，红线 1,049,673 仍须过）。超出即停。
2. **仅原地重导出** `assets/art/models/veg/v1_tree_kit_s75.glb`（脚本 `art/tools/build_v1_tree_kit_s75.py`，blend `art/src/veg/v1_tree_kit_s75.blend`）：不改 `v1_hedge_kit_s74.glb`、旧树（`nature/tree_*_v2.glb`、`veg/veg_tree_*`）与 `V1Environment.cs` 的摆放/实例逻辑。
3. 允许新增 1 条审计 **AUD-819**（只增不改）锁定 V6 不变量。

**执行中追加确认**：perf 首测 frame 中位 38.46 ms 触红线后，就用「是否允许同口径空闲复测一次」请示，用户选择 **允许同口径复测一次（机器空闲时），据实记录两组读数后继续收尾**。本批据此复测一次，未反复重跑、未换口径。

**执行对照**：批准 1 使用 +1,772 prim（远低于上限）；批准 2 严格只改 1 个 GLB + 其 `.blend` + 生成脚本；批准 3 新增 AUD-819 且只增不改（239→240）。

---

## 2. 改动与逐 mesh 对照

### 2.1 脚本参数思路（`art/tools/build_v1_tree_kit_s75.py`）

原树冠为「少数噪声 icosphere 团（subdiv=1，80 tris/团）+ 外缘叶卡（2 tris/张）」。V6 采用**加法式升级**，原有几何（含定义外缘包络的外圈叶卡）用独立随机流**原样保留**，新增几何全部经**包络拒绝采样**约束在原 AABB 内：

- **分层补团**：每棵乔木加「核心副团 + 外侧小簇」两层（`add_clumps`，半径更小、jitter 更大 → 轮廓更不规则、层间密度差）；
- **次级枝 / 枝梢**：每棵加 4–6 根 4 边开口锥细枝（`add_twig`，8 tris/根，计入 bark 表面）+ 2 张梢头叶卡；
- **外缘加密**：每棵加 20–40 张小尺寸外缘叶卡（`add_cards`，保守 AABB 检查）；
- **树线**：每条加 1 个中部叶团 + 10 张外缘叶卡（1 surface / `V1TreeLine` 不变，每件 +80 ≤ 批准 +120）；
- **树池**：不动（72 tris）。

新增 helper：`_env_ok` / `add_clumps` / `add_cards` / `add_twig`，全部确定性（`random.Random(seed+偏移)`），无 `Random` 全局态。

### 2.2 逐 mesh tris / surface / 材质 / 尺寸（前 → 后）

| mesh | surface 数 | surf0（bark） | surf1（leaf/pine） | 总 tris 前→后 | Δ | 尺寸 长×高×深 (m) 前→后 |
|---|---:|---:|---:|---:|---:|---|
| `Tree_Camphor_A` | 2→2 | 152→192 | 1,300→1,720 | **1,452→1,912** | +460 | 6.7613×7.2389×5.8109 → **同值** |
| `Tree_Plane_B` | 2→2 | 176→224 | 1,160→1,584 | **1,336→1,808** | +472 | 8.1543×7.4864×7.5110 → **同值** |
| `Tree_Cedar_C` | 2→2 | 100→140 | 888→1,228 | **988→1,368** | +380 | 4.2173×7.1063×4.6297 → **同值** |
| `Tree_Osmanthus_D` | 2→2 | 100→140 | 640→900 | **740→1,040** | +300 | 4.3735×4.2190×4.0848 → **同值** |
| `TreeLine_A` | 1→1 | — | 250→330 | **250→330** | +80 | 3.5989×7.0504×3.3553 → **同值** |
| `TreeLine_B` | 1→1 | — | 250→330 | **250→330** | +80 | 4.1895×6.7417×3.8671 → **同值** |
| `TreePit_A` | 1→1 | — | 72→72 | **72→72** | 0 | 1.8000×0.1200×1.8000 → **同值** |
| **合计** | — | — | — | **5,088→6,860** | **+1,772** | 逐件 Δ≈0% |

- **材质名（5 个，原样）**：`V1TreeBark`、`V1TreeLeaf`、`V1TreeLeafPine`、`V1TreeLine`、`V1TreePit`；4 乔木 surf0= bark、surf1= leaf/pine（Cedar 为 pine）。
- **节点/层级**：单 root + 7 mesh 节点，顺序与命名逐值不变；`nodes=8 meshes=7 materials=5 images=0 textures=0 animations=0 skins=0 cameras=0 lights=0`。
- **顶点色**：全部 mesh `COLOR_0=no`（`--no-tex` + 默认 `--vertex-color-mode AUTO`→`MATERIAL`）。
- **碰撞**：`EXPORT ... colliders=0`，`.colliders.json` 仍为 `{"units":"m","boxes":[]}`。
- 探针：`v6/probe-before.log` / `v6/probe-after.log`（逐 surface tris / 材质 / union 局部 AABB / COLOR_0）。

### 2.3 尺寸包络核对

4 乔木 union 局部 AABB 前后**逐值相同**（探针输出一致），相对旧值偏差 **0.000% ≤ ±3%**。灰盒比较（`cmp_v1c.png` / `cmp_v6.png` 裁剪留档于临时目录）显示左缘两棵树冠外缘由原「大团 + 稀疏叶卡」变为「多小团 + 更密叶卡」，树高与冠幅未变。

---

## 3. AUD-819 判据与读数

新增 `AuditV6TreeCrown()`（`devtools/Audit/SceneWiringAudit.cs`，只增不改），直读 GLB 资源（`GD.Load<PackedScene>` → MeshInstance3D）：

1. **7 个 mesh 名齐备**（Camphor/Plane/Cedar/Osmanthus/TreeLine_A/B/Pit）；
2. **4 乔木各 2 surface**，surface0 材质名非 leaf/pine（bark）、surface1 含 `pine` 或 `leaf`（与 `V1Environment.V1TreeSurfaceMat` 同口径）；树线/树池各 1 surface；
3. **逐棵 tris 区间**（下限证明冠层加密、上限防超预算）：Camphor [1650,2600] / Plane [1650,2500] / Cedar [1200,2000] / Osmanthus [950,1700] / TreeLine A·B [270,420] / Pit [60,90]；
4. **总 tris ∈ [6400, 7500]**；
5. **4 乔木局部 AABB 对 V5 旧值 ±3%**（逐轴相对容差）；
6. **无顶点色**（全部 surface 无 COLOR_0）。

**实测**：4 乔木 tris = 1,912 / 1,808 / 1,368 / 1,040；树线 330+330；树池 72；**总 6,860**（∈[6400,7500]）；表面与材质分类全部正确；尺寸逐值在 ±3% 内；无顶点色 → **AUD-819 PASS**。
`--audit`：**checks=240 na=1 failures=0 groups=48/48 unimplemented=0**（`na=1` 恒为永久 NA 的 AUD-582；清理后 `audit-after-cleanup.log` 同值）。

---

## 4. 门禁实测（日志 `reports/archive/blender-migration/v6/`）

| # | 命令 | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild --nologo` | **0 错 / 30 警** | `build.log`；清理后 `build-after-cleanup.log` 同值 |
| 1b | `dotnet build devtools/DormitoryNotesDevTools.csproj -t:Rebuild --nologo` | **0 错 / 0 警** | `build-devtools-after-cleanup.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | **784 / 784，失败 0** | `xunit.log` |
| 3 | gdUnit4Net（`tests/Integration`，`GODOT_BIN` 已设） | **4 / 4，失败 0**（886 ms，无导入超时） | `gdunit4.log` |
| 4 | `python art/tools/check_no_code_geom.py` | **PASS files=1 hits=1 baseline=1** | `check_no_code_geom.log` |
| 5 | `python art/tools/audit_code_geometry.py --check` | **PASS content_sites=8 baseline=8** | `audit_code_geometry.log` |
| 6 | `python tools/check_local_paths.py` | **PASS files=2844**（报告文本用 `<user>` 占位） | `check_local_paths.log` |
| 7 | `godot --headless --path . --quit-after 30000` | **SPIKE_BUILT nodes=1818**；**SPIKE_PASS built=1818 waypoints=5 walked=101.4m on_floor=True**；**DORM2F_WALK waypoints=4/4 fell=False**；**P1A_PASS checks=1332**；`V1C_TREES group=V1_Trees trees=58 near=14 shrubs=72 pits=18 line=47 gap_tree=3.514 gap_shrub=1.391` | `spike.log` |
| 8 | `godot --headless --path . -- --audit` | **checks=240 na=1 failures=0 groups=48/48 unimplemented=0** | `audit.log`；`audit-after-cleanup.log` 同值 |
| 9 | `python art/tools/check_glb.py ... --max-tris 7500 --require-mesh ×7` | ROOT/CAMERA/LIGHT/MESH/TRIS/MATERIAL/ORIENT **PASS**；PIVOT **FAIL（多件套件预期）**；RESULT FAIL | `check-glb-v6.log` |
| 10 | `blender -b --factory-startup -P build_v1_tree_kit_s75.py -- --out art/src/veg/...blend` | **S75_TREE_TOTAL 6860 meshes=7** | `build-blender-v6.log` |
| 11 | `blender -b ...blend -P export_kit.py -- --out assets/... --only v1_tree_kit_s75 --no-tex` | **EXPORT mesh=7 colliders=0** | `export-v6.log` |
| 12 | `godot --headless --path . --import` | reimport **DONE**（console 包壳随后挂起，已按工单结束该挂起进程） | `import.log` |

> `check_glb` 的 PIVOT FAIL 为 7 件套件单一 root 的既有预期口径（改前亦为 FAIL），不写「全绿」。
> `--p22-perf` 读数见 §5。

---

## 5. perf ×3（1564×1021 / Medium / GUI 前台 / 每轮前静置 25 s）

### 5.1 首测（触线，如实记录）

| 次 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| 1 | 39.32 | 691 | 914,733 | 1759 |
| 2 | 38.46 | 691 | 914,733 | 1759 |
| 3 | 33.45 | 691 | 914,733 | 1759 |

**中位 38.46 ms > 27.5 ❌**。环境实测：`CurrentClockSpeed=1044 MHz`（标称 4500）、负载 48%、可用内存 5.3 GB；Doubao/妙手 多进程高占用——与 V5d / V5e 首次触线同一环境（当时 1,044 MHz / 51–59%）。**dc / prim / vram 三项均无回归**（prim 甚至低于 V5-final 基线 986），故判为降频环境读数，非本批几何引入。

### 5.2 批准复测（空闲，同口径一次）

用户批准「同口径复测一次（机器空闲时），据实记录两组读数后继续收尾」。等待负载降至 5% 后同口径复跑：

| 次 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| 1 | 26.59 | 691 | 916,088 | 1759 |
| 2 | 26.34 | 691 | 916,088 | 1759 |
| 3 | 24.46 | 692 | 917,491 | 1759 |

**中位 26.34 ms ≤ 27.5 ✅**；dc 最大 692 ≤ 699 ✅；vram 1759 ≤ 1800 ✅。

### 5.3 相对 V5-final 复跑增量核对

V5-final 基线：中位 **25.84 ms** / dc **692** / prim **915,719** / vram **1758**。

| 指标 | 复测值 | 增量 | 预算 / 红线 | 结论 |
|---|---:|---:|---|---|
| frame_ms 中位 | 26.34 | **+0.50 ms** | ≤ 27.5 ms | ✅（落在既有波动带内） |
| dc | 692 | **0** | ≤ 699 | ✅ |
| prim | 917,491 | **+1,772** | ≤ +45,000（红线 1,049,673） | ✅ 余量充足 |
| vram | 1759 | **+1 MB** | ≤ 1800 | ✅ |

> **prim 增量 +1,772 远低于批准上限 +45,000**：`--p22-perf` 机位（`(-14,1.7,-30)` 北望）可见树有限且受视锥剔除；kit 实例加权理论上限约 +27k，实测更低。首测的 914,733 与复测 916,088–917,491 的差异属运行间剔除/负载波动，两组读数均如实留档。

---

## 6. before → after 实拍清单与目视核对（只拍一次）

工具：临时 `devtools/V6TreeShot.cs`（用后已删），口径同 final-tour / V5b–V5e：独立自由相机（`TopLevel=true`/`Current=true`、Fov=70、KeepAspect=Height），隐藏玩家可视子树与全部 UI CanvasLayer，窗口 1564×1021，`--quality=Medium`。

| # | 时刻 | 机位（位置 / yaw / pitch） | before | after |
|---|---|---|---|---|
| 06 | 09:00 | `(-14,2.3,-34)` yaw 0° pitch 0.12 | `final-tour/06-teaching-facade-0900.png` | `v6/after/06-teaching-facade-0900.png` |
| 07 | 09:00 | `(-18,1.65,-31.5)` yaw 122° pitch 0.02 | `final-tour/07-playground-track-0900.png` | `v6/after/07-playground-track-0900.png` |
| 12 | 15:00（拍瞬间关雾、拍完还原） | `(42,36,8)` yaw 47° pitch −0.60 | `final-tour/12-aerial-campus-1500.png` | `v6/after/12-aerial-campus-1500.png` |

- 运行日志 `v6/shot.log`：3 机位均 `V6_SHOT_SAVED size=1564x1021`，`V6_TREE_SHOT_DONE shots=3`。出图尺寸全部 1564×1021。
- **before 口径声明**：`final-tour/06` 为 **V1c 之前**原图（含随后被移走的 `TreeV2_Plane_04` 大叶片卡片），跨批仅作定性参照，不做像素级相减。
- **目视核对（如实，不夸大）**：
  - **06**：构图与 `v1c/after/06` 同机位一致；左缘两棵冠层由「大团 + 稀疏叶卡」变为「多小团 + 更密外缘叶卡」，轮廓更碎、层间密度可读；教学楼立面完整无遮挡（立面本身差异属 V2b/V5 跨批改动，非本批）。
  - **07**：围墙外远景树线与外环树可读，无悬空 / 穿地 / 明显穿插；因机位距树较远，单棵差异以整体轮廓碎度体现。
  - **12**：鸟瞰下校内树簇与墙外树线轮廓更不规则、团块感减弱；未见悬浮、穿地或互相穿插。
  - **幅度判定**：在以上 3 个见树机位，升级效果**中等偏温和**（+34.8% tris 主要转化为小团与叶卡密度，远观是「更细碎」而非「更大」）；本批未专拍近景单树，故不对近景质感做强断言。

---

## 7. 未达 / 偏差 / 风险（如实）

1. **perf 首测触线已闭环**：首测 frame 中位 38.46 ms > 27.5（CPU 1,044 MHz / 负载 48%）；经用户批准同口径空闲复测中位 **26.34 ms** ≤ 27.5，四条红线全过。两组读数并存（§5.1/§5.2），判定为负载降频环境读数，非回归（prim/dc 均未升）。
2. **check_glb RESULT=FAIL 为套件预期**：PIVOT FAIL 是多件套件单一 root 的全局包围盒中心不在原点（改前亦如此），工单已注明不得写全绿；其余校验项全 PASS。
3. **视觉幅度有限**：tris +34.8% 在 3 个见树机位呈中等偏温和提升；近景单树未取证，不做更强断言。
4. **未做 High 档 / 真机复验**：沿用 `--quality=Medium` 口径。
5. **工作区未提交**：未 commit / 未 push（按硬约束）。
6. **摆放/接线未动**：`V1Environment.cs`、实例数（58/14/72/18/47）、最小间距（3.514 / 1.391）逐值不变，AUD-803 依赖的结构前提保持。

---

## 8. 清理确认

- **临时 devtools 脚本已删**：`devtools/V6TreeShot.cs`（无 `.uid` 残留；`Get-ChildItem devtools -Filter 'V6*'` 为空）。
- **`devtools/DevToolsEntry.cs` 已还原**：从 HEAD 内容写回，`git diff -- devtools/DevToolsEntry.cs` = **0 行**。
- **TEMP 中间件已删**：只读探针脚本、裁剪对比图、临时 dims 脚本、临时 blend；`%TEMP%\v6-backup\`（4 件改前备份 + `DevToolsEntry.cs` 改动前后两份额外副本 + sha256-before）按工单保留。
- **清理后重编译**：主工程 **0 错 / 30 警**（`build-after-cleanup.log`）；devtools **0 错 / 0 警**（`build-devtools-after-cleanup.log`）。
- **清理后 `--audit`**：**checks=240 na=1 failures=0 groups=48/48 unimplemented=0**（`audit-after-cleanup.log`）。
- **无残留 Godot 进程**：计数 **0**。
- **`git status --porcelain` = 6 行**：4 个已跟踪修改（`v1_tree_kit_s75.glb` + `.blend` + `build_v1_tree_kit_s75.py` + `SceneWiringAudit.cs`）+ 新增未跟踪 `reports/archive/blender-migration/v6/` 与 `reports/archive/blender-migration/V6-tree-upgrade.md`。`.log` / `.png` 被 `.gitignore` 覆盖，不入库。

---

## 9. 回滚说明（回退到开工基线 HEAD `1171889`）

- **资产/脚本（4 件，git 跟踪）**：`assets/art/models/veg/v1_tree_kit_s75.glb`、`art/src/veg/v1_tree_kit_s75.blend`、`art/tools/build_v1_tree_kit_s75.py`、`devtools/Audit/SceneWiringAudit.cs`（移除 AUD-819 与 `AuditV6TreeCrown()`、`IsLeafMat()`，`--audit` 回到 239）。
- **报告/证据**：删除 `reports/archive/blender-migration/V6-tree-upgrade.md` 与 `reports/archive/blender-migration/v6/`。
- **Godot 侧**：重跑 `godot --headless --path . --import` 重新导入旧 GLB。
- **备份还原**：`%TEMP%\v6-backup\` 内 4 件改前副本（另有 `DevToolsEntry.cs` 改动前后两份额外副本），SHA256 见 `v6/sha256-before.txt`；也可 `git checkout HEAD -- <上述 4 件>`（本批未使用该命令，列为回滚手段）。

---

*本报表述均以归档日志 / 探针 / 门禁实测为依据；凡「触线」「FAIL」「受阻」均如实记录，未修饰为全绿。未 commit / 未 push。*
