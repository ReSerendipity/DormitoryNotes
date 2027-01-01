# V1c · 校内树阵与三层绿化（v1_tree_kit_s75）收尾报告

> 日期：2026-12-25 ｜ 仓库：C:/Users/<user>/repo/DormitoryNotes ｜ 分支 `main` ｜ HEAD `634a3d8`
> 状态：**DONE（有 4 处对工单字面口径的偏离/降级，全部如实记录，详见 §3）**。工作区未 commit / 未 push。
> 口径提醒：**门禁通过 ≠ 画面完成**。本批交付的是校内乔木/灌木/树池/墙外树线底层，不是整体美术升级。

---

## 0. 摘要

- **资产**：新增单套件真模 `assets/art/models/veg/v1_tree_kit_s75.glb`（7 mesh / 5,088 tris / 5 材质名 / images=0 / textures=0 / animations=0 / skins=0 / cameras=0 / lights=0；碰撞表空 `{"units":"m","boxes":[]}`）。`check_glb.py`：ROOT/CAMERA/LIGHT/MESH/TRIS/MATERIAL/ORIENT **PASS**，PIVOT **FAIL（多件套件预期，见 §2）**，故 RESULT=FAIL，不写「全绿」。
- **代码**：`src/World/V1Environment.cs` 追加 `BuildV1CampusTrees`（组 `Campus/V1_Trees` + 9 个 MultiMesh）；`SceneWiringAudit` 新增 **AUD-803**，checks **223 → 224**。`src/CampusSpike.cs` 仅把 `TreeV2_Plane_04` 坐标文本改为 `(-23.5f, 0f, -40f)`，行数不变（改动前后均 8,762 行）。`BuiltCount` 不变（`SPIKE_BUILT nodes=1818`）。
- **摆放**：校内乔木 **58 棵**（含近路树 14 棵）、灌木 **72 团**（复用 V1b Shrub_A/B）、树池 **18 个**、墙外中景树线 **47 棵**；树-树最小间距 3.514m、灌木-灌木 1.391m（装配账实算），组内零碰撞。
- **门禁**：Rebuild 0 错/30 警；xUnit 772/772；gdUnit4Net 冷/热各 4/4；静态三项 PASS；headless SPIKE/P1A 全过；`--audit` checks=224 failures=0；perf ×3 达预算但 **dc 触顶 683**。
- **视觉**：06 前景无叶卡糊镜头、教学楼立面完整；12/13 大片空草坪被树阵打破（工单五片草坪 6m 格网空草坪格占比 **78.7% → 23.6%**，达 ≤30% 目标；全校园草坪口径 81.2% → 54.5%，仍偏开敞，见 §8）。

---

## 1. 范围与不做项

### 1.1 本批做（仅 V1c）

1. Blender 建模导出 `v1_tree_kit_s75.glb`（4 校内乔木 + 2 树线 + 树池，零碰撞）。
2. `BuildV1CampusTrees` 接入：9 个 MultiMesh + 共享材质 + 确定性摆放 + 让位判据。
3. `SceneWiringAudit` 新增 AUD-803（只增不改）。
4. `TreeV2_Plane_04` 移出 06 视线锥。
5. 固定机位 after 复拍（8 张）。
6. 全量门禁归档 `reports/archive/blender-migration/v1c/` 与 `placements.json`。

### 1.2 不做（硬约束）

- 不做 V1d–V1e / V2–V5；不改碰撞、导航、剧情、存档、`BuiltCount`、雾/天空/光照/DayNight。
- 不改 8 个冻结 content_sites、B5d 行为、既有 AUD/P1a 断言；不改既有 GLB/.blend/CC0 文件与哈希。
- 不改 `final-tour/` 原图；不 commit / 不 push。

---

## 2. 资产

| 项 | 路径 / 值 |
|---|---|
| Blender 脚本 | `art/tools/build_v1_tree_kit_s75.py` |
| `.blend` | `art/src/veg/v1_tree_kit_s75.blend` |
| GLB | `assets/art/models/veg/v1_tree_kit_s75.glb`（312,548 B）+ `.glb.import` |
| 碰撞表 | `assets/art/models/veg/v1_tree_kit_s75.colliders.json` = `{"units":"m","boxes":[]}` |

GLB 顶层：单 root + 7 mesh 节点；计数 `images=0 / textures=0 / animations=0 / skins=0 / cameras=0 / lights=0 / extensions=[]`。

| Mesh | tris | 尺寸 长×高×深 (m) | GLB 材质槽 | 规格区间 |
|---|---:|---|---|---|
| `Tree_Camphor_A` | 1,452 | 6.76 × 7.24 × 5.81 | `V1TreeBark` + `V1TreeLeaf` | 1200–1500 ✓ / 6.5–7.5m ✓ |
| `Tree_Plane_B` | 1,336 | 8.15 × 7.49 × 7.51 | `V1TreeBark` + `V1TreeLeaf` | 1100–1400 ✓ / 7–8.5m ✓ |
| `Tree_Cedar_C` | 988 | 4.22 × 7.11 × 4.63 | `V1TreeBark` + `V1TreeLeafPine` | 900–1100 ✓ / 6–8m ✓ |
| `Tree_Osmanthus_D` | 740 | 4.37 × 4.22 × 4.08 | `V1TreeBark` + `V1TreeLeaf` | 650–900 ✓ / 3.5–4.5m ✓ |
| `TreeLine_A` | 250 | 3.60 × 7.05 × 3.36 | `V1TreeLine` | 180–260 ✓ / 5–8m ✓ |
| `TreeLine_B` | 250 | 4.19 × 6.74 × 3.87 | `V1TreeLine` | 180–260 ✓ / 5–8m ✓ |
| `TreePit_A` | 72 | 1.80 × 0.12 × 1.80 | `V1TreePit` | 60–90 ✓ / 1.8×0.12×1.8 ✓ |
| **合计** | **5,088** | — | 5 材质名 | ≤6000 ✓ |

- 树冠为 **3D 噪声变形叶团（subdiv-1 icosphere，非交叉大卡片）+ 外缘小叶卡**混合；叶团 UV 落在叶图集的高密度区（`Leaves_NormalTree_C.png`/`Leaf_Pine_C.png`），冠底高度 ≥2.1–4.2m。
- `check_glb.log`：TRIS 5088 ≤ 6000 PASS；MATERIAL slots=2 PASS；ORIENT PASS；**PIVOT FAIL**（cx=-0.1063, cz=0.0955, ymin=-0.0243）——7 件套件单一 root 的全局包围盒中心不在原点，属多件套件**预期**，工单已注明「出现 PIVOT FAIL 属多件套件预期，不得写全绿」，故本项如实记 FAIL。

---

## 3. 与工单字面口径的偏离 / 降级（如实记录）

1. **`CustomAabb` 未并入 `campusFoliageBounds`**：工单建议「参考 V1b 做法取并集」。实测并入全校园大盒会让所有批次恒与视锥相交、无法剔除，`--p22-perf` dc 从 683 升到 **695（超 683 预算）**（诊断日志 `p22-perf-aabb.log`）。改为每批使用**实例实际包围盒**（`V1BatchBounds(source.GetAabb(), transforms)`，含 2m 余量）；探针逐点验证每个摆放点都被所在批次 AABB 覆盖（`custom_aabb_covers_points` PASS），不再整批消失。功能等价于「包围全部实例的最小盒」，但不等于并集。
2. **近景树未开 CastShadow**：工单写「10–15 棵近景树**可**开 CastShadow」（授权而非强制）。为满足 dc 预算，本批**统一 CastShadow=Off**；14 棵近路树作为实例子集并入对应树种批（不单独成批）。AUD-803 锁定「全部 Off」。测过关投影变体（`p22-perf-noshadow.log` vs 初版）dc 无变化，故最终取更简单口径。
3. **占用点不按运行期 MMI 变换读取**：headless 下 `MultiMesh.GetInstanceTransform()` 恒返回零（既有 TreeKitV2 批次同样如此，探针实测），GUI 下才返回真值——若按它收集既有摆放，审计布局与实机布局会不一致（实测同一代码 headless 58 棵 / GUI 57 棵）。改为**按源码公式重建既有摆放点**（树/路灯/长椅/电池/公告板/石/花/草/芦苇共 454 点，含运行期单件 MeshInstance 与长椅/路灯等命名节点），实现 headless/GUI 布局逐值一致（两语境均 58/14/72/18/47、gap 3.514/1.391）。
4. **新增摆放账静态字段**（`V1TreePoints/V1ShrubPoints/V1PitPoints/V1TreeKinds/V1NearTreeCount/V1TreeMinGap/V1ShrubMinGap`）：因 headless 无法回读 MMI 实例缓冲，AUD-803 与探针改用装配期落盘的实际 `SetInstanceTransform` 值核对数量与间距。属生产代码新增只读账本，不生成几何、不计 BuiltCount。

> AUD-803 节点清单为 **9 个**（工单枚举的 4 校内树种 + 2 树线 + 树池 + 2 灌木；未含独立近景批，见偏离 2）。

---

## 4. C# 接入与节点清单

`Campus/V1_Trees` 下 9 个 `MultiMeshInstance3D`（均为零碰撞、CastShadow=Off、CustomAabb=实例实际盒）：

| 节点 | 实例数 | 网格来源 | 表面材质（共享缓存） |
|---|---:|---|---|
| `V1_Trees_Interior_Camphor_A` | 19 | `Tree_Camphor_A` | bark=`TreeV2BarkNormal`(0.38,0.33,0.28) / leaf=`TreeV2LeafPlane`(0.36,0.50,0.24) |
| `V1_Trees_Interior_Plane_B` | 11 | `Tree_Plane_B` | 同上 |
| `V1_Trees_Interior_Cedar_C` | 11 | `Tree_Cedar_C` | bark 同上 / leaf=`TreeV2LeafPine`(0.26,0.40,0.23) |
| `V1_Trees_Interior_Osmanthus_D` | 17 | `Tree_Osmanthus_D` | 同 Camphor |
| `V1_Trees_Line_A` | 24 | `TreeLine_A` | `V1FarFoliage`(0.13,0.20,0.14) |
| `V1_Trees_Line_B` | 23 | `TreeLine_B` | `V1FarFoliage` |
| `V1_Trees_Pits` | 18 | `TreePit_A` | `V1TreePit`(0.30,0.24,0.17) |
| `V1_Trees_Shrubs_A` | 36 | V1b `Shrub_A` | `V1ShrubLeafA`(0.22,0.33,0.17) |
| `V1_Trees_Shrubs_B` | 36 | V1b `Shrub_B` | `V1ShrubLeafB`(0.26,0.38,0.20) |

- 加载走 `InstantiateKitAsset(V1VegAssetDir, campus, "v1_tree_kit_s75", ...)` + `FindKitMesh` + `ReleaseKitRoot`；缺失只 `GD.PushError`，不回退代码几何。树 kit 与 hedge kit 分两次实例化/释放。
- 材质按 GLB 表面材质名映射：含 `pine` → `TreeV2LeafPine`，含 `leaf` → `TreeV2LeafPlane`，否则 bark；`GeometryKit.Cc0Nature/TreeLeaf/Solid` 全部返回缓存实例，探针实测与既有 `TreeKitV2` 树表面**引用相等**（shared refs=12 对，要求 ≥3）。
- 让位：`V1TreeSpotAllowed` = `|x|≤6` + V1b `PointAllowed` + 图书馆/医务室/广播室/高三办公室矩形 + 广场 r≤10.5 / 湖心 r<19；既有建筑/操场/停车场/围墙/校门/土路保留矩形沿用 V1b。
- 既有占据：公式化 454 点（含 TreeKitV2 14 处、Vis_Trees/Cc0/Pines/Legacy 21 处、长椅 6、坐地 2、电池 4、公告板 1、路灯 21、花 36、草 112、石 24+10、芦苇 18），另加运行期单件 MeshInstance 与命名小件节点。
- 摆放确定性：哈希驱动、无 `Random`；近路树 14 棵（香樟 8 / 桂花 6，|x|≈12.5–19.5 两条路缘带）；6 片树簇 44 棵按 4 树种轮转、缩放 0.85–1.20、yaw 哈希；灌木为每棵树 1–2 卫星位 + 簇缘补足至 72；树池取最靠主路的 18 棵树根。

---

## 5. 审计影响

- `SceneWiringAudit` 新增 **AUD-803**（只增不改旧断言）：`V1_Trees` 组在树、9 个 MultiMesh 齐备、组内零碰撞、逐表面材质 `IsSharedMaterial`、全部 CastShadow=Off、实例数锁定（乔木 50–60 / 灌木 60–75 / 树池 16–20 / 树线 40–50）、树-树 ≥3.5m 与灌木-灌木 ≥1.2m（静态摆放账实算）。
- `--audit` 读数：**checks 223 → 224，na=1 failures=0 groups=48/48 unimplemented=0**（`audit.log`；清理后复核 `audit-after-cleanup.log` 同值）。
- `audit_code_geometry.py --check`：**PASS content_sites=8 baseline=8**（扫描 79 处，0 stale / 0 unclassified）。`check_no_code_geom.py`：**PASS files=1 hits=1 baseline=1**。
- `src/CampusSpike.cs`：**行数不变**（改动前 8,762 → 现在 8,762；仅 1 行坐标文本替换）。

---

## 6. 门禁实测（日志在 `reports/archive/blender-migration/v1c/`）

| # | 命令（PowerShell，仓库根；先设 `DOTNET_ROOT`/`PATH`） | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild --nologo` | **0 错 / 30 警** | `build.log`、清理后 `build-after-cleanup.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | **已通过 772 / 总计 772，失败 0** | `xunit.log` |
| 3 | `$env:GODOT_BIN=$godot; dotnet test tests/Integration/... --nologo` ×2 | **4 / 4，失败 0**（冷缓存首跑 963ms、热缓存 927ms） | `gdunit4-cold.log`、`gdunit4.log` |
| 4 | `python art/tools/check_no_code_geom.py` | **PASS files=1 hits=1 baseline=1** | `check_no_code_geom.log` |
| 5 | `python art/tools/audit_code_geometry.py --check` | **PASS content_sites=8 baseline=8** | `audit_code_geometry.log` |
| 6 | `python tools/check_local_paths.py` | **PASS files=2665** | `check_local_paths.log` |
| 7 | `& $godot --headless --path . --quit-after 30000` | `SPIKE_BUILT nodes=1818`；`SPIKE_PASS built=1818 waypoints=5 walked=101.4m on_floor=True`；`DORM2F_WALK 4/4 fell=False`；`P1A_PASS checks=1332`；既有噪声 `Node not found: "Camera3D"` | `spike.log` |
| 8 | `& $godot --headless --path . -- --audit` | **SCENE_AUDIT_PASS checks=224 na=1 failures=0 groups=48/48 unimplemented=0** | `audit.log` |
| 9 | `& $godot --headless --path . -- --v1c-probe` | **V1C_PROBE_RESULT PASS failures=0**（trees=58 near=14 shrubs=72 pits=18 line=47；gap 3.514/1.391；colliders=0；built=1818；与 TreeKitV2 材质 shared_refs=12） | `probe-headless.log` |
| 10 | `python art/tools/check_glb.py ... --max-tris 6000 --require-mesh ×7` | ROOT/CAMERA/LIGHT/MESH/TRIS/MATERIAL/ORIENT **PASS**；PIVOT **FAIL（预期）**；RESULT FAIL | `check_glb.log` |
| 11 | `& $godot --path . --resolution 1564x1021 -- --p22-perf --quality=Medium` ×3 | 见 §7 | `p22-perf-1/2/3.log` |

> gdUnit4Net 冷缓存口径：先把 `tests/Integration/.godot/gdunit4/*.zip`+`*.lock` 移到 `%TEMP%` 备份再跑（未清 Godot imported/mono 缓存），首跑即 4/4，未出现工单预期的 3 条超时；两份日志都归档，**不写成「首次即绿」以外的更强的「全冷」结论**。

---

## 7. 性能（`--p22-perf` ×3，GUI 前台，固定窗口 **1564×1021**，Medium）

| 次 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| 1 | 23.80 | 683 | 882,537 | 1757 |
| 2 | 26.06 | 682 | 881,134 | 1757 |
| 3 | 26.32 | 682 | 881,134 | 1757 |

**中位 frame_ms = 26.06 ms。**

预算对照（相对 V1b 基线 dc=670 / prim=875,905 / vram=1757 / 帧中位 23.04）：

| 指标 | 本批预算 | 实测 | 结论 |
|---|---|---|---|
| dc | ≤ +13（总 ≤683） | 683 / 682 / 682（最大 683） | **触顶但未超**，无余量；V1 总红线 ≤699 亦过 |
| prim | ≤ +80k | 渲染可见 +6,632 | 通过 |
| vram | ≤ 1800 MB | 1757 MB（+0） | 通过 |
| frame_ms 中位 | ≤ 27.5 ms | 26.06 ms | 通过 |

调试留档：`p22-perf-aabb.log`（并集大盒 695，超预算）、`p22-perf-noshadow.log` / `p22-perf-merged.log`（关投影/合并近景批均仍 683）。**dc 无余量是后续批次风险，见 §10。**

---

## 8. 固定机位前后对照

before = `reports/archive/blender-migration/final-tour/` 原图（未改动）；after = `reports/archive/blender-migration/v1c/after/`。

| # | 时刻 | 机位（位置 / yaw / pitch） | before | after |
|---|---|---|---|---|
| 06 | 09:00 | `(-14,2.3,-34)` yaw 0° pitch 0.12 | `final-tour/06-teaching-facade-0900.png` | `v1c/after/06-teaching-facade-0900.png` |
| 01 | 09:00 | `(0,1.65,13)` yaw 0° pitch 0.03 | `final-tour/01-gate-campus-0900.png` | `v1c/after/01-gate-campus-0900.png` |
| 04 | 09:00 | `(3,1.65,-33)` yaw -50° pitch 0.07 | `final-tour/04-canteen-breakfast-0900.png` | `v1c/after/04-canteen-breakfast-0900.png` |
| 07 | 09:00 | `(-18,1.65,-31.5)` yaw 122° pitch 0.02 | `final-tour/07-playground-track-0900.png` | `v1c/after/07-playground-track-0900.png` |
| 09 | 13:00 | `(28,2.0,-63.5)` 看向 `(16,2.2,-71)`（yaw 57.99° pitch 0.014） | `final-tour/09-plaza-terrazzo-1300.png` | `v1c/after/09-plaza-terrazzo-1300.png` |
| 10 | 13:00 | `(-14,1.65,-84)` yaw -24° pitch 0.08 | `final-tour/10-lake-wide-1300.png` | `v1c/after/10-lake-wide-1300.png` |
| 12 | 15:00（拍瞬间关雾，拍完还原） | `(42,36,8)` yaw 47° pitch -0.60 | `final-tour/12-aerial-campus-1500.png` | `v1c/after/12-aerial-campus-1500.png` |
| 13 | 15:00（拍瞬间关雾，拍完还原） | `(0,50,72)` yaw 0° pitch -0.464 | `final-tour/13-aerial-ring-1500.png` | `v1c/after/13-aerial-ring-1500.png` |

- 截图口径：`--quality=Medium`、独立自由相机（`TopLevel=true`/`Current=true`、Fov=70、KeepAspect=Height），隐藏玩家可视子树与全部 UI CanvasLayer；工具内显式 `Window.Size=1564×1021`（出图 1564×1021，见 `shot.log`）。
- 出图尺寸全部 1564×1021。

### 8.1 空草坪格占比（6m 格网，估算）

方法：以 6m 网格中心代表单元格；单元格 6×6m 与「树（按树种×缩放半径）/灌木(1.1m)/树池(0.9m)」任一圈相交即视为「有竖向信息」，否则计空。树半径：香樟 2.9、梧桐 3.4、雪松 2.1、桂花 1.9（×缩放）；before 用 V1c 之前的既有树位（TreeKitV2 14 + Vis_Trees/Cc0/Pines/Legacy 21，统一 3.0m）。原始数据 `placements.json`，脚本输出 `lawn-grid.log`。

| 口径 | before 空 | after 空 | 目标 |
|---|---:|---:|---|
| **工单五片草坪**（南门内东西、食堂—宿舍/停车场东、宿舍北、湖外环 r19–32、教学楼西翼） | **78.7%**(137/174) | **23.6%**(41/174) | ≤30% **达标** |
| 全校园草坪（内墙内除保留区） | 81.2%(307/378) | 54.5%(206/378) | —（工单未给全校园目标） |
| 「13 可见大草坪」近似（\|x\|≥14 且 z≤44） | 83.4%(271/325) | 54.2%(176/325) | — |

结论：工单点名的五片空草坪被显著打破（降幅 55.1 个百分点，达 ≤30%）；若把口径扩到全校园所有草坪，仍有 54.5% 空格——这是 50–60 棵预算下的密度上限，**不能说「空草坪已全部消除」**。

---

## 9. 视觉验收（如实判定）

| 检查项 | 结果 |
|---|---|
| 06 前景 2m 内是否有叶卡糊镜头 | **无**： TreeV2_Plane_04 移出视线锥后，画面右侧原本的大树冠消失，前景干净。 |
| 06 教学楼立面是否被挡 | **完整**：五层立面、时钟、入口与旗杆无遮挡。 |
| 12/13 大片空草坪是否被打破 | **已打破**：南草坪树阵、近路双列、东侧与宿舍北树簇、湖环与墙外树线均可见；五片指定草坪空革格 78.7%→23.6%。 |
| 09/10/12/13 三层（乔木+灌木+地被）是否可读 | **可读**：09 宿舍前广场边缘有乔+灌；10 湖岸有树线与湖环树；12/13 鸟瞰乔/灌/树池三层可辨。 |
| 新树是否悬空/穿地 | **未见**：树底均在地面/土带基准（校内 y=0、外侧 y=-0.07），截图无悬浮或明显穿地。 |
| 是否挡主路/门口/湖面/操场 | **未挡**：`|x|≤6` 走廊、校门/门卫室、楼体 footprint、操场/跑道、湖 r<19、停车场/广场均在保留区；04/07/09/10 门口与动线净空。 |
| 与既有树/花/草/石/长椅/路灯/电池/公告板是否重叠 | **未压占**：454 个既有占据点参与让位（见 §3 偏离 3）；既有 TreeKitV2 14 处含 collision 树干全部避让。 |
| 实例重复/同款连排 | **无连续同款**：4 树种按簇轮转，树线 A/B 交替。 |
| 树池落地 | 18 个树池套在靠道路/广场边缘的树根，边缘与草地/铺装相接，无明显悬空。 |

---

## 10. 临时工具清理确认

- 已删 `devtools/V1cProbe.cs`、`devtools/V1cShot.cs` 及各自 `.uid`；`Get-ChildItem devtools -Filter 'V1c*'` 为空。
- `devtools/DevToolsEntry.cs` 已从 `%TEMP%/v1c_DevToolsEntry.cs.bak` 还原：SHA256 `0ea4e4a9…fe18e6` 与改前一致，`git diff` 该文件为空。
- 清理后重编译：**0 错 / 30 警**（`build-after-cleanup.log`）；`--audit` 复核仍 **checks=224 failures=0**（`audit-after-cleanup.log`）。
- 无残留 Godot 进程（`Get-Process *odot*` 为空）。
- TEMP 中间件已删：格网估算脚本、gdUnit4 缓存备份 zip/lock；`%TEMP%` 下遗留 3 个空目录（`v1c_gdunit4_cache*`），未递归删除。
- 运行期探针/截图在**清理前**完成并 PASS；工具删除后无法复跑（证据以归档日志为准）。

---

## 11. 本批涉及文件

**新增**
- `art/tools/build_v1_tree_kit_s75.py`
- `art/src/veg/v1_tree_kit_s75.blend`
- `assets/art/models/veg/v1_tree_kit_s75.glb`（+`.glb.import`）
- `assets/art/models/veg/v1_tree_kit_s75.colliders.json`
- `reports/archive/blender-migration/V1c-campus-trees.md`
- `reports/archive/blender-migration/v1c/{build,xunit,gdunit4-cold,gdunit4,check_no_code_geom,audit_code_geometry,check_local_paths,spike,audit,p22-perf-1..3,check_glb,probe-headless,shot,lawn-grid,placements.json,build-after-cleanup,audit-after-cleanup,p22-perf-aabb,p22-perf-noshadow,p22-perf-merged}.log|json|md`
- `reports/archive/blender-migration/v1c/after/*.png`（8 张）

**修改**
- `src/World/V1Environment.cs`：新增 `BuildV1CampusTrees` 及摆放/让位/摆放账（未改 V1a/V1b 既有节点与资产）。
- `devtools/Audit/SceneWiringAudit.cs`：仅新增 AUD-803。
- `src/CampusSpike.cs`：仅 `TreeV2_Plane_04` 坐标文本（行数不变）。
- `devtools/DevToolsEntry.cs`：临时改过，**已还原（diff=0）**。

**已删临时工具**：`devtools/V1cProbe.cs`、`devtools/V1cShot.cs`（含 `.uid`）。

---

## 12. 遗留风险

1. **dc=683 触顶**：本批 +13 恰等于预算上限；后续 V1d/V1e 再加独立批次会立即超限，需合批/复用既有批次或重估预算。
2. **近景树未投影**：统一 CastShadow=Off，近景立体感弱于「10–15 棵可投影」的理想口径（预算所迫，见 §3 偏离 2）。
3. **全校园空草坪仍 54.5%**：五片指定草坪达标（23.6%），但 50–60 棵的密度无法覆盖全部草坪；若要继续压低需加树（受 dc/prim 预算与间距约束限制）。
4. **CustomAabb 为实例实际盒**：与工单「并集」字面不同（并集实测 dc 695 超标）；若验收坚持并集口径，dc 会破 683。
5. **headless 无法回读 MMI 实例变换**：审计/探针依赖装配期静态摆放账；若后续有人在运行期改写实例，账本不会同步（当前无此路径）。
6. **树线语义**：工单「南墙两侧远端」按 W/E 外侧土带延伸至 z=44 处理，未在南墙外新增一排（南墙外为 SouthEdgeShelf/Berm 与校门视野，V1b 刻意留白）。
7. **测量口径敏感**：`--p22-perf` 必须固定 1564×1021；其它窗口会因 UI 增量使 dc/frame 漂移（V1b 已证 +27dc/~32ms）。
8. **gdUnit4Net 冷缓存**：仅做了「移走 gdunit4 归档」的首跑（4/4），未清 Godot imported/mono 全量缓存，不能声称全冷口径。
9. **工作区未提交**：B0–B6 + V1a + V1b + V1c 全部改动原样保留，未 commit / 未 push。
