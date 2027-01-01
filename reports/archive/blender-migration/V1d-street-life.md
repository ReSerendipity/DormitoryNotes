# V1d · 街具与生活道具 + 停车场绿化（v1_street_kit_s76）收尾报告

> 日期：2026-12-25 ｜ 仓库：C:/Users/<user>/repo/DormitoryNotes ｜ 分支 `main` ｜ HEAD `634a3d8`
> 状态：**DONE（门禁全绿；含 4 处对工单字面口径的偏离/降级，已全部如实记录，详见 §3、§9；
> 另经主 Agent 验收后返工 #1 修 3 处截图证据问题，见 §12）**
> 口径提醒：**门禁通过 ≠ 画面完成**。本批交付街具底层与停车场绿化，不是整体美术升级；
> 固定机位 18 的近景可见性有一项未达（§8.2）。

---

## 0. 摘要

- **资产**：新增 `assets/art/models/prop/v1_street_kit_s76.glb`（10 mesh / 1,092 tris /
  10 材质名 / images=0 / textures=0 / animations=0 / skins=0 / cameras=0 / lights=0；
  碰撞表空 `{"units":"m","boxes":[]}`）。`check_glb.py` **RESULT PASS**（ROOT/CAMERA/LIGHT/MESH/
  TRIS/MATERIAL/PIVOT/ORIENT 全 PASS；PIVOT 因逐件归一化而 PASS，与工单预期的“多件套件 FAIL”不同，如实记）。
- **代码**：`src/World/V1Environment.cs` 追加 `BuildV1StreetLife`（组 `Campus/V1_Street` +
  12 个 MultiMesh）；`SceneWiringAudit` 新增 **AUD-804**，checks **224 → 225**。
  `src/CampusSpike.cs` **未修改**（行数保持 8,762）。`BuiltCount` 不变（SPIKE_BUILT nodes=1818）。
- **摆放**：停车树 10（中央绿岛 3 + 外缘 7）、树池 10、灌木 12、单车 14、车架 4、车棚 2、
  宣传栏 3、横幅 6、路桩 16、垃圾箱 6、配电箱 3、货箱 12；树-树最小 6.000m、
  灌木-灌木 4.405m、树池-树池 6.000m、路桩-路桩 1.500m（均 ≥ 阈值）。
- **门禁**：Rebuild 0 错/30 警；xUnit 772/772；gdUnit4Net 冷/热各 4/4；静态三项 PASS；
  headless SPIKE/P1A 全过；`--audit` checks=225 failures=0；探针 V1D_PROBE_RESULT PASS；
  perf ×3：dc 693/693/692、frame 中位 26.19ms。
- **视觉**：01/04/07/09/12/13 均可见新增街具或停车绿化；**18 号停车场近景未能同时清晰呈现
  单车棚/车架/单车**（被近处停车排与中景树冠遮挡），见 §8.2。

---

## 1. 范围与不做项

### 1.1 本批做（仅 V1d）

1. Blender 建模导出 `v1_street_kit_s76.glb`（10 mesh / ≤3000 tris / 零碰撞）。
2. `BuildV1StreetLife` 接入：12 个 MultiMesh + 共享材质 + 确定性摆放 + 让位判据 + 摆放账。
3. `SceneWiringAudit` 新增 AUD-804（只增不改旧断言）。
4. 固定机位 after 复拍 **8 张**（final-tour 同机位 6 + 停车场近景 18 + 单车棚近景 19）。
5. 全量门禁归档 `reports/archive/blender-migration/v1d/`。

### 1.2 不做（硬约束遵守）

- 不做 V1e / V2–V5；不改碰撞、导航、剧情、存档、`BuiltCount`、雾/天空/光照/DayNight。
- 不改 8 个冻结 content_sites、B5d 行为、既有 AUD/P1a 断言；不改既有 GLB/.blend/CC0 文件与哈希。
- 不改 final-tour 原图；不 commit / 不 push。
- **未修改 `src/CampusSpike.cs`**（行数 8,762；曾临时加过截图门控参数，已回滚，`git diff` 仅剩本批之前的既有改动）。

---

## 2. 资产

| 项 | 路径 / 值 |
|---|---|
| Blender 脚本 | `art/tools/build_v1_street_kit_s76.py` |
| `.blend` | `art/src/prop/v1_street_kit_s76.blend`（SHA256 `ee863024…9b1562`） |
| GLB | `assets/art/models/prop/v1_street_kit_s76.glb`（SHA256 `451d7eac…90fa9`）+ `.glb.import` |
| 碰撞表 | `assets/art/models/prop/v1_street_kit_s76.colliders.json` = `{"units":"m","boxes":[]}` |

Godot 坐标语义建模（Blender x,-z,y），逐件 pivot 归一到“落地底面中心”；单 root、无相机/灯。

| Mesh | tris | 尺寸 长×高×深 (m) | GLB 材质名（运行时共享材质替换） | 规格区间 |
|---|---:|---|---|---|
| `Bike_A` | 172 | 1.84 × 1.05 × 0.44 | `V1StreetBikeA` | 120–200 ✓ / 1.7–1.9 ✓ |
| `Bike_B` | 172 | 1.78 × 0.99 × 0.42 | `V1StreetBikeB`（运行期未实例化） | 120–200 ✓ |
| `BikeRack` | 108 | 2.00 × 0.92 × 0.10 | `V1StreetRackMetal` | 80–140 ✓ |
| `BikeShelter` | 164 | 3.60 × 2.26 × 2.20 | `V1StreetShelterMetal` | 150–280 ✓ |
| `NoticeBoard_V1` | 112 | 2.40 × 2.30 × 0.50 | `V1StreetBoard` | 80–140 ✓ |
| `BannerFrame` | 96 | 3.62 × 4.00 × 0.22 | `V1StreetBanner` | 50–100 ✓ / 挂高 3.0–3.3 ✓ |
| `Bollard` | 40 | Ø0.23 × 0.76 | `V1StreetBollard` | 30–60 ✓ |
| `TrashBin_V1` | 84 | 0.50 × 0.90 × 0.50 | `V1StreetBin` | 50–100 ✓ |
| `UtilityBox` | 72 | 0.98 × 1.46 × 0.48 | `V1StreetUtility` | 40–90 ✓ |
| `Crate_A` | 72 | 0.58 × 0.58 × 0.58 | `V1StreetCrate` | 40–90 ✓ |
| **合计** | **1,092** | — | 10 材质名 | ≤3000 ✓ |

> 贴图/外部素材：0。`--no-tex` 导出，images/textures 均为 0。

---

## 3. 与工单字面口径的偏离 / 降级（如实记录）

1. **dc 触顶，合并两个批次**：动手前批次预算表 Σsurface=16 > 预算 10（见 `budget.md`）。
   实测首轮 dc=694（超 693）后按预案合并：
   - 去掉 `V1_Street_Bikes_B`，14 辆单车全部用 `Bike_A`（数量仍在 14–18）；
   - 去掉 `V1_Street_Shrubs_B`，12 团灌木全部用 `Shrub_A`（数量仍在 8–14）。
   最终 Σsurface=13，实测 dc 稳定 692–693。`Bike_B` / `Shrub_B` mesh 仍保留在各自 GLB
   （资产门禁 --require-mesh 不受影响），运行期不实例化。
2. **AUD-804 节点清单随之调整**：约定 12 个 MultiMesh 节点（工单“建议”清单去掉
   `V1_Street_Bikes_B` / `V1_Street_Shrubs_B`），AUD-804 与探针按此锁定。
3. **宣传栏第 3 座落点**：原计划“教学楼入口侧”，因主路 |x|≤6.5 走廊、06 视线锥与既有
   公告栏/树木让位，落在**停车场北缘**（22,-36.2），仍在 2–3 座范围内。
4. **单车棚/车架/单车第二组**：落点在**食堂西南侧、停车场西缘外**（棚 16,-39；架 12.0/12.8；
   车 16,-38.3…-39.5），以保证 18 号固定机位可视；宿舍侧车棚仍在 (28.5,-84)。
5. **`check_glb` PIVOT 实际 PASS**：因建模脚本对每件 mesh 单独做了 pivot 归一，
   多件套件的全局包围盒中心恰在原点；与工单“PIVOT FAIL 属多件套件预期”的预期不同，
   如实记录为 PASS，未写成“预期 FAIL”。
6. **性能读数 ±1 抖动**：`--p22-perf` dc 在同一代码下出现过 692/693/694，最终 3 次为
   693/693/692。dc 无余量是结构性的。

---

## 4. C# 接入与节点清单

`BuildV1Environment` 追加 `BuildV1StreetLife(campus)`（在 `BuildV1CampusTrees` 之后，
复用其静态摆放账 `V1TreePoints/V1ShrubPoints/V1PitPoints`）。全部走
`InstantiateKitAsset + FindKitMesh + ReleaseKitRoot`；缺资产只 `GD.PushError`，不回退代码几何。

| # | 节点 | mesh 来源 | surface | 实例数 |
|---|---|---|---:|---:|
| 1 | `V1_Street_Bikes_A` | Bike_A | 1 | 14 |
| 2 | `V1_Street_BikeRacks` | BikeRack | 1 | 4 |
| 3 | `V1_Street_BikeShelters` | BikeShelter | 1 | 2 |
| 4 | `V1_Street_NoticeBoards` | NoticeBoard_V1 | 1 | 3 |
| 5 | `V1_Street_Banners` | BannerFrame | 1 | 6 |
| 6 | `V1_Street_Bollards` | Bollard | 1 | 16 |
| 7 | `V1_Street_TrashBins` | TrashBin_V1 | 1 | 6 |
| 8 | `V1_Street_UtilityBoxes` | UtilityBox | 1 | 3 |
| 9 | `V1_Street_Crates` | Crate_A | 1 | 12 |
| 10 | `V1_Street_Trees_Plane_B` | 复用 v1_tree_kit_s75 `Tree_Plane_B` | 2 | 10 |
| 11 | `V1_Street_Pits` | 复用 v1_tree_kit_s75 `TreePit_A` | 1 | 10 |
| 12 | `V1_Street_Shrubs_A` | 复用 v1_hedge_kit_s74 `Shrub_A` | 1 | 12 |
| | **Σ surface** | | **13** | |

- 材质全部 `GeometryKit` 共享缓存（`IsSharedMaterial=true`）：
  `V1StreetBikeA`(0.16,0.18,0.22)、`V1StreetRackMetal`(0.30,0.32,0.35)、
  `V1StreetShelterMetal`(0.24,0.30,0.28)、`V1StreetBoard`(0.24,0.30,0.26)、
  `V1StreetBanner`(0.52,0.14,0.12)、`V1StreetBollard`(0.34,0.36,0.38)、
  `V1StreetBin`(0.18,0.32,0.22)、`V1StreetUtility`(0.44,0.46,0.42)、
  `V1StreetCrate`(0.40,0.28,0.16)；树/树池/灌木分别复用 V1c 同名缓存
  `TreeV2BarkNormal` / `TreeV2LeafPlane` / `V1TreePit` / `V1ShrubLeafA`（同一实例，探针验证）。
- 全部 `CastShadow=Off`；`CustomAabb` = 每批实例实际包围盒（`V1BatchBounds`，含 2m 余量），
  不并入全校园大盒（V1c 口径）。
- 让位：`V1StreetSpotAllowed`（主路 |x|≤6.5、建筑 footprint、校门/门卫室、操场、
  停车场两排车位、广场 r≤11、湖 r≤19、既有 7 辆车 r2.6）+ 既有占据点
  （长椅/路灯/电池/公告板/树/花/草/石/芦苇公式点）+ V1c 摆放账。
  中央车道 z[-29.7,-18.3] 允许绿岛。
- 摆放账（供 AUD-804 / 探针实算）：`V1Street{Tree,Shrub,Pit,Bike,Rack,Shelter,Board,Banner,
  Bollard,Bin,Box,Crate}Points` 及各类计数与最小间距字段；锚点 + 哈希抖动、无 `Random`。

---

## 5. 审计影响

- 新增 **AUD-804**（只增不改）：`V1_Street` 组在树、12 个 MultiMesh 齐备、组内零碰撞、
  逐表面共享材质、CastShadow Off、实例数区间（单车 14–18 / 车架 2–4 / 车棚 2 / 宣传栏 2–3 /
  横幅 4–6 / 路桩 16–24 / 垃圾箱 6–8 / 配电箱 2–3 / 货箱 12–18 / 停车树 8–12 / 树池 8–12 /
  灌木 8–14）、间距（树≥3.5、灌木≥1.2、树池≥2.2、路桩≥1.2；跨批 新树-V1c 树≥3.5、
  新灌木-V1c 灌木≥1.2、新树池-V1c 树池≥2.2、树-灌≥1.2）。
- `--audit` 读数：**checks 224 → 225，na=1 failures=0 groups=48/48 unimplemented=0**
  （`audit.log`；清理后 `audit-after-cleanup.log` 同值）。
- `audit_code_geometry.py --check`：**PASS content_sites=8 baseline=8**（0 stale / 0 unclassified）。
  `check_no_code_geom.py`：**PASS files=1 hits=1 baseline=1**。

---

## 6. 门禁实测（日志在 `reports/archive/blender-migration/v1d/`）

| # | 命令 | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build ... -t:Rebuild` | **0 错 / 30 警** | `build.log`；清理后 `build-after-cleanup.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj` | **已通过 772 / 总计 772，失败 0** | `xunit.log` |
| 3 | gdUnit4Net（移走 gdunit4 zip/lock 首跑） | **4 / 4，失败 0**（889ms） | `gdunit4-cold.log` |
| 4 | gdUnit4Net（热缓存） | **4 / 4，失败 0**（897ms） | `gdunit4.log` |
| 5 | `check_no_code_geom.py` | **PASS files=1 hits=1 baseline=1** | `check_no_code_geom.log` |
| 6 | `audit_code_geometry.py --check` | **PASS content_sites=8 baseline=8** | `audit_code_geometry.log` |
| 7 | `check_local_paths.py` | **PASS files=2665** | `check_local_paths.log` |
| 8 | `godot --headless --path . --quit-after 30000` | **SPIKE_BUILT nodes=1818**；`SPIKE_PASS built=1818 waypoints=5 walked=101.4m on_floor=True`；`DORM2F_WALK 4/4 fell=False`；`P1A_PASS checks=1332`；既有噪声 `Node not found: "Camera3D"` | `spike.log`、`spike-after-cleanup.log` |
| 9 | `godot --headless --path . -- --audit` | **SCENE_AUDIT_PASS checks=225 na=1 failures=0 groups=48/48 unimplemented=0** | `audit.log`、`audit-after-cleanup.log` |
| 10 | `godot --headless --path . -- --v1d-probe` | **V1D_PROBE_RESULT PASS failures=0**（trees=10 pits=10 shrubs=12 bikes=14 racks=4 shelters=2 boards=3 banners=6 bollards=16 bins=6 boxes=3 crates=12；colliders=0；built=1818；mats_shared=True；shadow_off=True） | `probe-headless.log` |
| 11 | `check_glb.py --max-tris 3000 --require-mesh ×10` | ROOT/CAMERA/LIGHT/MESH/TRIS/MATERIAL/PIVOT/ORIENT **全 PASS**，**RESULT PASS** | `check_glb.log` |
| 12 | `--p22-perf --quality=Medium`（固定 1564×1021）×3 | 见 §7 | `p22-perf-1/2/3.log` |
| 13 | `godot --path . --resolution 1564x1021 -- --v1d-shot --quality=Medium` | 7 张 1564×1021 全部保存 | `shot.log` |

> gdUnit4Net 冷缓存口径：把 `tests/Integration/.godot/gdunit4/*.zip`+`*.lock` 移到 `%TEMP%`
> 后首跑即 4/4，未清 Godot imported/mono 全量缓存，故**不写“全冷”结论**。

---

## 7. 性能（`--p22-perf` ×3，GUI 前台，固定窗口 1564×1021，Medium）

| 次 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| 1 | 24.11 | 693 | 884,441 | 1757 |
| 2 | 26.19 | 693 | 884,441 | 1757 |
| 3 | 26.21 | 692 | 883,038 | 1757 |

**中位 frame_ms = 26.19 ms。**

预算对照（相对 V1c 基线 dc=683 / prim=881,134 / vram=1757 / frame 中位 26.06）：

| 指标 | 本批预算 | 实测 | 结论 |
|---|---|---|---|
| dc | ≤ +10（总 ≤693） | 最大 693（693/693/692） | **触顶但未超**；±1 抖动，无余量 |
| prim | ≤ +30k（总 ≤912,537） | +3,307（884,441） | 通过 |
| vram | ≤1800 MB | 1757 MB（+0） | 通过 |
| frame_ms 中位 | ≤27.5 ms | 26.19 ms | 通过 |

> 未固定窗口时 UI 增量会使 dc/frame 漂移（V1b 已证 +27dc/~32ms），本表一律按 1564×1021 口径。

---

## 8. 固定机位前后对照

before = `reports/archive/blender-migration/final-tour/` 原图（未改动）；after = `reports/archive/blender-migration/v1d/after/`。

| # | 时刻 | 机位（位置 / yaw / pitch） | after |
|---|---|---|---|
| 01 | 09:00 | `(0,1.65,13)` yaw 0° pitch 0.03 | `v1d/after/01-gate-campus-0900.png` |
| 04 | 09:00 | `(3,1.65,-33)` yaw -50° pitch 0.07 | `v1d/after/04-canteen-breakfast-0900.png` |
| 07 | 09:00 | `(-18,1.65,-31.5)` yaw 122° pitch 0.02 | `v1d/after/07-playground-track-0900.png` |
| 09 | 13:00 | `(28,2.0,-63.5)` yaw 57.99° pitch 0.014 | `v1d/after/09-plaza-terrazzo-1300.png` |
| 12 | 15:00（拍瞬间关雾，拍完还原） | `(42,36,8)` yaw 47° pitch -0.60 | `v1d/after/12-aerial-campus-1500.png` |
| 13 | 15:00（拍瞬间关雾，拍完还原） | `(0,50,72)` yaw 0° pitch -0.464 | `v1d/after/13-aerial-ring-1500.png` |
| 18（新增） | 09:00 | `(36,1.65,-8)` yaw 0° pitch 0.16 | `v1d/after/18-parking-green-0900.png` |

### 8.1 可见性核对

| 机位 | 结论 |
|---|---|
| 01 | 主路两侧红色横幅架、深绿色垃圾箱可见，融入不突兀。 |
| 04 | 食堂旁货箱/配电箱可见（右侧棕箱、白/灰箱），未挡早餐窗口与长椅动线。 |
| 07 | 远景右中有新增红色横幅架（较小），画面主体仍是操场器械。 |
| 09 | 宿舍楼前绿色宣传栏清晰可见，未挡宿舍入口与立面。 |
| 12 | 停车场中央绿岛乔/灌/树池与主路横幅可辨。 |
| 13 | 停车场绿化与横幅沿主路可见。 |
| 18 | 中央绿岛 1 株前景树 + 树池 + 两团灌木清晰；三处绿岛树因视角重叠/距离依次变小。 |

### 8.2 未达项（如实；返工 #1 后更新）

- **18 号停车场近景不呈现“单车棚/车架/单车”**：固定机位 (36,1.65,-8) 视锥内，
  车棚/车架/单车位于宿舍侧 (28.5,-84) 与食堂西南侧 (16,-39)，被近处两排停车与
  中景树冠遮挡，且体量小。**该子项改由新增的 19 号专用近景承担**
  （`v1d/after/19-bike-shelter-0900.png`，见 §12 返工记录）；18 号本身保持
  “中央绿岛树池+灌木+停车位”的既定构图，不再强求棚/架/车同框。

---

## 9. 临时工具清理确认

- 已删 `devtools/V1dProbe.cs`、`devtools/V1dShot.cs` 及各自 `.uid`；`Get-ChildItem devtools -Filter 'V1d*'` 为空。
- `devtools/DevToolsEntry.cs` 已从 `%TEMP%/v1d_DevToolsEntry.cs.bak` 还原：SHA256
  `0ea4e4a9…fe18e6` 与改前一致，`git diff` 该文件为空。
- 清理后重编译：**0 错 / 30 警**（`build-after-cleanup.log`）；`--audit` 复核仍
  **checks=225 failures=0**（`audit-after-cleanup.log`）；headless SPIKE/P1A 复跑同值
  （`spike-after-cleanup.log`）。
- `src/CampusSpike.cs`：行数 8,762；本批为截图门控临时加过一行参数，**已回滚**，
  `git diff` 仅剩本批之前既有改动（B4e/V1c 等），本批未改其内容。
- 无残留 Godot 进程；`%TEMP%` 中间件（截图裁剪图、gdunit4 缓存备份）已删/保留为空目录，未递归删除。
- 运行期探针/截图在**清理前**完成并 PASS/出图；工具删除后无法复跑（证据以归档日志为准）。

---

## 10. 本批涉及文件

**新增**
- `art/tools/build_v1_street_kit_s76.py`
- `art/src/prop/v1_street_kit_s76.blend`
- `assets/art/models/prop/v1_street_kit_s76.glb`（+`.glb.import`）
- `assets/art/models/prop/v1_street_kit_s76.colliders.json`
- `reports/archive/blender-migration/V1d-street-life.md`
- `reports/archive/blender-migration/v1d/{budget.md, build.log, xunit.log, gdunit4-cold.log,
  gdunit4.log, check_no_code_geom.log, audit_code_geometry.log, check_local_paths.log,
  spike.log, audit.log, probe-headless.log, p22-perf-1..3.log, check_glb.log, shot.log,
  build-after-cleanup.log, audit-after-cleanup.log, spike-after-cleanup.log}`
- `reports/archive/blender-migration/v1d/after/*.png`（7 张，1564×1021）

**修改**
- `src/World/V1Environment.cs`：新增 `BuildV1StreetLife` 及让位/摆放账（未改 V1a/V1b/V1c 既有节点与资产）。
- `devtools/Audit/SceneWiringAudit.cs`：仅新增 AUD-804（+1 helper `V1MinLedgerGap`）。
- `devtools/DevToolsEntry.cs`：临时改过，**已还原（diff=0）**。
- `src/CampusSpike.cs`：**未改**（行数 8,762）。

**已删临时工具**：`devtools/V1dProbe.cs`、`devtools/V1dShot.cs`（含 `.uid`）。

---

## 11. 遗留风险

1. **dc 无余量**：Σsurface=13，实测 692–693（红线 693）。后续 V1e 再加独立批次会立即超限，
   需合批/复用既有批次或重估预算。读数存在 ±1 抖动，验收复测可能偶发 694。
2. **18 号近景车棚/车架/单车不可读**（§8.2）：固定机位与停放车辆遮挡，未达工单视觉子项；
   如需达标需移动车棚组或调整机位（两者都超出本批固定口径）。
3. **Bike_B / Shrub_B 运行期未实例化**：资产存在但本批不使用；若验收要求“两款单车/两色灌木”
   全部上屏，需另找 dc 余量（当前没有）。
4. **headless 无法回读 MMI 实例变换**：审计/探针依赖装配期静态摆放账；若后续有人在运行期改写
   实例，账本不会同步（当前无此路径）。
5. **测量口径敏感**：`--p22-perf` 必须固定 1564×1021，其它窗口 dc/frame 会漂移。
6. **工作区未提交**：B0–B6 + V1a + V1b + V1c + V1d 全部改动原样保留，未 commit / 未 push。

---

## 12. 返工记录（主 Agent 验收后 #1，2026-12-25）

只修验收提出的 3 处截图证据问题，未扩大范围；V1a–V1c 既有内容未动，未 commit/push。

### 12.1 宣传栏挪位（修 09 挡镜）

- 原落点 **(26,-63)** 紧贴 09 机位 (28,2.0,-63.5)，深色背板占左下约 1/4。
- 新落点 **(20,-55)**（食堂南侧、广场东北缘）：距 09 机位 11.7m，与 09 前向
  （yaw 57.99°）夹角约 **79°**，完全在视锥外；距另两座宣传栏 25.0m / 19.1m（≥12m 间距）；
  让位判据全部通过（不在保留区、不与既有树/路灯/公告栏冲突）。
- 总数仍 **3 座**；批次节点名/数量不变，故 **AUD-804 与探针无需改代码**，账本随装配自动更新。
- 重拍 **09**：左前景恢复干净，仅剩中景绿色宣传栏（宿舍前 27,-79），构图与 V1c 09 相当。

### 12.2 12/13 关雾修复

- 原因：首轮只禁用**世界 Environment** 的雾，等待帧里被 `DayNightLighting`/`EnvironmentManager`
  每帧回写，出图时雾已恢复（12/13 发灰）。
- 修复：`V1dShot` 在 fogOff 时「世界 env 去雾 **+ 相机级 `Environment` 复制去雾**」双保险，
  出图前设置、出图后立即清空相机环境并还原世界 env。
- 重拍 **12/13**：天空与地面通透，与 V1c 12/13 观感一致。

### 12.3 新增 19 号单车棚近景

- 机位 **(32,1.65,-75) yaw 0° pitch 0.10 @09:00**，文件名 `v1d/after/19-bike-shelter-0900.png`。
- 画面含：宿舍侧单车棚 (28.5,-84)、车架 (27.0/29.4,-80.6)、成排单车 (x=28.5，z -82.4…-87.65)；
  无车辆/树冠遮挡。初版 (30,1.7,-74) 被近处宣传栏占左半幅，东移后该宣传栏出画。

### 12.4 返工后门禁读数

| 项 | 读数 | 日志 |
|---|---|---|
| Rebuild | **0 错 / 30 警** | `rew1-build.log`、清理后 `rew1-build-after-cleanup.log` |
| V1dProbe | **PASS failures=0**（boards=3，其余计数同前；built=1818；mats_shared/shadow_off=True） | `rew1-probe.log` |
| `--audit` | **checks=225 na=1 failures=0 groups=48/48** | `rew1-audit.log`、`rew1-audit-after-cleanup.log` |
| 截图 | 8 张 1564×1021（04/09/12/13/01/07/18/19） | `rew1-shot.log` |
| `--p22-perf` ×3 | frame **26.23 / 26.24 / 26.21 ms**（中位 26.23）；dc **692 / 692 / 692**；prim 883,038；vram 1757 | `rew1-p22-perf-1..3.log` |

> dc 读数 693 → 稳定 692（视锥内批次构成随宣传栏挪位变化，且该读数本就有 ±1 抖动），
> 仍 ≤693 红线；prim/vram/帧时全部在预算内。

### 12.5 清理确认（返工后）

- 已删 `devtools/V1dProbe.cs`、`devtools/V1dShot.cs` 及各自 `.uid`；`devtools` 下无 `V1d*` 残留。
- `devtools/DevToolsEntry.cs` 已还原为基线 SHA256 `0ea4e4a9…fe18e6`，`git diff` 为空。
- `src/CampusSpike.cs` **未修改**：行数 8,762，无 `--v1d-shot` 残留参数（本轮未再动它）。
- 清理后 Rebuild **0 错/30 警**、`--audit` **checks=225 failures=0**；无残留 Godot 进程。
- 生产代码唯一改动：`src/World/V1Environment.cs` 宣传栏锚点 (26,-63)→(20,-55)。
