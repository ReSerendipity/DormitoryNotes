# V1e · 湖岸与草坪地被（v1_shore_kit_s77）收尾报告

> 日期：2026-12-25 ｜ 仓库：C:/Users/<user>/repo/DormitoryNotes ｜ 分支 `main` ｜ HEAD `634a3d8`
> 状态：**DONE（门禁全绿；含 1 处按工单预案的降级：花丛 3 色 → 2 色，见 §3.1）**
> 口径提醒：**门禁通过 ≠ 画面完成**。本批只交付湖岸/草坪地被底层，不是整体美术升级；
> 固定机位 12/13 画幅内看不到湖面（与 before 同口径），湖岸丰富度主要由 10/11 承担（§8）。

---

## 0. 摘要

- **资产**：新增 `assets/art/models/veg/v1_shore_kit_s77.glb`（3 mesh / 412 tris / 3 材质名 /
  images=0 / textures=0 / animations=0 / skins=0 / cameras=0 / lights=0；碰撞表空
  `{"units":"m","boxes":[]}`）。`check_glb.py --max-tris 900` **RESULT PASS**（ROOT/CAMERA/
  LIGHT/MESH/TRIS/MATERIAL/PIVOT/ORIENT 全 PASS；PIVOT 因逐件归一化而 PASS）。
- **代码**：`src/World/V1Environment.cs` 追加 `BuildV1ShoreDetail`（组 `Campus/V1_Shore` +
  5 个 MultiMesh）；`SceneWiringAudit` 新增 **AUD-805**，checks **225 → 226**。
  `src/CampusSpike.cs` **未修改**（行数保持 8,762）。`BuiltCount` 不变（SPIKE_BUILT nodes=1818）。
- **摆放**：芦苇 68 簇（r 16.2–17.6，弧段斑块 3–8 簇/丛）、卵石 47 组（r 16.6–18.8）、
  花 34 簇（cream/pink 17/17）、草 115 簇（r 17–20 + 少量草坪边）；
  自间距 芦苇 0.603 / 卵石 1.003 / 花 1.572 / 草 0.350，跨类最小 芦苇-卵石 0.851、
  芦苇-花 1.951、卵石-花 0.853、草-既有占据点 1.696（均达标）。
- **门禁**：Rebuild 0 错/30 警；xUnit 772/772；gdUnit4Net 冷 4/4（934ms）/ 热 4/4（872ms）；
  静态三项 PASS；headless SPIKE/P1A 全过；`--audit` checks=226 failures=0；探针
  V1E_PROBE_RESULT PASS；perf ×3：dc 698/697/698、frame 中位 25.38ms。
- **视觉**：10/11 可见湖岸芦苇带 / 卵石群 / 花丛 / 草簇层次（岸边由秃变丰富）；
  09 不被新件挡镜；12/13 与 before 同构图（画面内无湖）。未见悬空/穿地/漂浮。

---

## 1. 范围与不做项

### 1.1 本批做（仅 V1e）

1. Blender 建模导出 `v1_shore_kit_s77.glb`（3 mesh / ≤900 tris / 零碰撞）。
2. `BuildV1ShoreDetail` 接入：5 个 MultiMesh + 共享材质 + 确定性摆放 + 让位判据 + 摆放账。
3. `SceneWiringAudit` 新增 AUD-805（只增不改旧断言）。
4. 固定机位 after 复拍 **5 张**（10/11/12/13/09）。
5. 全量门禁归档 `reports/archive/blender-migration/v1e/`。

### 1.2 不做（硬约束遵守）

- 不做 V2–V5；不改碰撞、导航、剧情、存档、`BuiltCount`、雾/天空/光照/DayNight。
- 不改 8 个冻结 content_sites、B5d 行为、既有 AUD/P1a 断言；不改既有 GLB/.blend/CC0 文件与哈希。
- 不改 final-tour 原图；不 commit / 不 push。
- **未修改 `src/CampusSpike.cs`**（行数 8,762）。
- 未把新草簇挂进 `Cc0_NatureDetail`、未改既有草簇数量/节点名（AUD-722 计数口径不变）。

---

## 2. 资产

| 项 | 路径 / 值 |
|---|---|
| Blender 脚本 | `art/tools/build_v1_shore_kit_s77.py` |
| `.blend` | `art/src/veg/v1_shore_kit_s77.blend`（SHA256 `f74fb747…1cb0`） |
| GLB | `assets/art/models/veg/v1_shore_kit_s77.glb`（SHA256 `2f4f2764…4bba`）+ `.glb.import` |
| 碰撞表 | `assets/art/models/veg/v1_shore_kit_s77.colliders.json` = `{"units":"m","boxes":[]}` |

Godot 坐标语义建模（Blender x,-z,y），逐件 pivot 归一到「落地底面中心」；单 root、无相机/灯。

| Mesh | tris | 尺寸 长×高×深 (m) | GLB 材质名（运行期共享材质替换） | 规格区间 |
|---|---:|---|---|---|
| `ReedClump_A` | 220 | 0.79 × 1.49 × 0.76 | `V1ShoreReed` | 180–240 ✓ / 高 1.0–1.5 ✓ / 冠幅 0.5–0.8 ✓ |
| `PebbleCluster_A` | 144 | 0.86 × 0.24 × 0.70 | `V1ShorePebble` | 120–160 ✓ / 宽 0.5–1.0 ✓ / 高 0.15–0.3 ✓ |
| `FlowerBed_A` | 48 | 0.56 × 0.50 × 0.60 | `V1ShoreFlowerCream`（运行期分色） | 40–60 ✓ / 宽 0.5–0.8 ✓ / 高 0.3–0.5 ✓ |
| **合计** | **412** | — | 3 材质名 | ≤900 ✓ |

> 贴图/外部素材：0。`--no-tex` 导出，images/textures 均为 0。
> `FlowerBed_A` 为 4 面锥头 + 交叉 quad 花头的低模花丛（5 朵 + 叶座）。

---

## 3. 与工单字面口径的偏离 / 降级（如实记录）

### 3.1 dc 触顶 → 花丛 3 色降 2 色（工单预案，-1 批）

- 工单原计划：花丛 **3 色**（Cream/Pink/Yellow）→ Σsurface=6（绝对上限）、6 个 MultiMesh 节点。
- 首测（3 色）`--p22-perf` ×3：**dc 699 / 698 / 698**（frame 24.39 / 26.26 / 26.06）。
  最大读数命中工单「实测 dc ≥699 → 先把花丛从 3 色砍到 2 色（-1）」的预案条件；
  且真实值 ≈698 无抖动余量（V1d 曾记 +2 抖动，足以破 699）。
- 执行：去掉 `V1_Shore_Flowers_Yellow` 节点与 `V1ShoreFlowerYellow*` 账本字段，
  保留 Cream/Pink 两色轮转；Σsurface 6 → **5**，节点 6 → **5**；花总数不变（34）。
- `FlowerBed_A` mesh 仍在 GLB 内（资产门禁过）；AUD-805 同步改为 5 节点 / 2 色（只增不改旧断言）。
- 复测：dc 698 / 697 / 698（frame 24.52 / 25.38 / 25.79），详见 §7。

### 3.2 其它说明（非偏离，仅口径澄清）

- **`check_glb` PIVOT 实际 PASS**：建模脚本对每件 mesh 单独做了 pivot 归一，多件套件的全局
  包围盒中心恰在原点；如实记为 PASS，未写成「预期 FAIL」。
- **12/13 画幅内无湖**：两机位沿用 final-tour 固定口径（12 看主路—教学楼，13 自南向北看
  主区），湖在画外；与 before 一致，非本批引入的回归。
- **pebbles 目标 48 实测 47**：扫描 24,000 次后落到 47（区间 40–55 内），未强凑整数。

---

## 4. C# 接入与节点清单

`BuildV1Environment` 末尾追加 `BuildV1ShoreDetail(campus)`（在 `BuildV1StreetLife` 之后，
复用其静态摆放账 `V1TreePoints/V1ShrubPoints/V1PitPoints/V1Street*Points`）。全部走
`InstantiateKitAsset + FindKitMesh + ReleaseKitRoot`；缺资产只 `GD.PushError`，不回退代码几何。

| # | 节点 | mesh 来源 | surface | 实例数 |
|---|---|---|---:|---:|
| 1 | `V1_Shore_Reeds` | ReedClump_A | 1 | 68 |
| 2 | `V1_Shore_Pebbles` | PebbleCluster_A | 1 | 47 |
| 3 | `V1_Shore_Flowers_Cream` | FlowerBed_A | 1 | 17 |
| 4 | `V1_Shore_Flowers_Pink` | FlowerBed_A（同 mesh，换共享材质） | 1 | 17 |
| 5 | `V1_Shore_Grass` | 复用 `veg_grass_tuft`（slots=1） | 1 | 115 |
| | **Σ surface** | | **5** | |

- 材质全部 `GeometryKit` 共享缓存（`IsSharedMaterial=true`）：
  `V1ShoreReed`(0.40,0.46,0.24)、`V1ShorePebble`(0.46,0.46,0.47)、
  `V1ShoreFlowerCream`(0.88,0.84,0.66)、`V1ShoreFlowerPink`(0.86,0.52,0.58)；
  草复用既有 `Cc0GrassTufts`（ShaderCache 同一实例，探针验证 `mats_shared=True`）。
- 全部 `CastShadow=Off`；`CustomAabb` = 每批实例实际包围盒（`V1BatchBounds`，含 2m 余量），
  不并入全校园大盒。
- 让位：`V1ShoreSpotAllowed`（主路 |x|≤6.5、V1d 建筑/操场/停车场/校门保留矩形、
  宿舍前广场 r≤11、湖心水面 r<16 不放）+ 既有公式占据点（`CollectV1Occupied`）
  + V1c 树/灌/池账 + V1d 街具账。摆放顺序 芦苇 → 卵石 → 花 → 草，后者让前者。
- 摆放账（供 AUD-805 / 探针实算）：`V1Shore{Reed,Pebble,FlowerCream,FlowerPink,Grass}Points`
  及计数/最小间距/跨类净距字段；锚点 + 哈希抖动、无 `Random`。

---

## 5. 审计影响

- 新增 **AUD-805**（只增不改）：`V1_Shore` 组在树、5 个 MultiMesh 齐备、组内零碰撞、
  逐表面共享材质、CastShadow Off、实例数区间（芦苇 60–75 / 卵石 40–55 / 花 30–38 / 草 100–130）、
  间距（芦苇自 ≥0.5、卵石自 ≥1.0、花自 ≥1.5、草自 ≥0.35、草-既有占据点 ≥0.5、
  芦苇-卵石 / 芦苇-花 / 卵石-花 ≥0.6，装配期静态摆放账实算）。
- `--audit` 读数：**checks 225 → 226，na=1 failures=0 groups=48/48 unimplemented=0**
  （`audit.log`；清理后 `audit-after-cleanup.log` 同值）。
- `audit_code_geometry.py --check`：**PASS content_sites=8 baseline=8**（0 stale / 0 unclassified）。
  `check_no_code_geom.py`：**PASS files=1 hits=1 baseline=1**。

---

## 6. 门禁实测（日志在 `reports/archive/blender-migration/v1e/`）

| # | 命令 | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build ... -t:Rebuild` | **0 错 / 30 警** | `build.log`；清理后 `build-after-cleanup.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj` | **已通过 772 / 总计 772，失败 0** | `xunit.log` |
| 3 | gdUnit4Net（移走 gdunit4 zip/lock 首跑） | **4 / 4，失败 0**（934ms） | `gdunit4-cold.log` |
| 4 | gdUnit4Net（热缓存） | **4 / 4，失败 0**（872ms） | `gdunit4.log` |
| 5 | `check_no_code_geom.py` | **PASS files=1 hits=1 baseline=1** | `check_no_code_geom.log` |
| 6 | `audit_code_geometry.py --check` | **PASS content_sites=8 baseline=8** | `audit_code_geometry.log` |
| 7 | `check_local_paths.py` | **PASS files=2665** | `check_local_paths.log` |
| 8 | `godot --headless --path . --quit-after 30000` | **SPIKE_BUILT nodes=1818**；`SPIKE_PASS built=1818 waypoints=5 walked=101.4m on_floor=True`；`DORM2F_WALK 4/4 fell=False`；`P1A_PASS checks=1332`；既有噪声 `Node not found: "Camera3D"` | `spike.log`、`spike-after-cleanup.log` |
| 9 | `godot --headless --path . -- --audit` | **SCENE_AUDIT_PASS checks=226 na=1 failures=0 groups=48/48 unimplemented=0** | `audit.log`、`audit-after-cleanup.log` |
| 10 | `godot --headless --path . -- --v1e-probe` | **V1E_PROBE_RESULT PASS failures=0**（reeds=68 pebbles=47 flowers=34(cream=17/pink=17) grass=115；colliders=0；built=1818；mats_shared=True；shadow_off=True） | `probe-headless.log` |
| 11 | `check_glb.py --max-tris 900 --require-mesh ×3` | ROOT/CAMERA/LIGHT/MESH/TRIS/MATERIAL/PIVOT/ORIENT **全 PASS**，**RESULT PASS** | `check_glb.log` |
| 12 | `--p22-perf --quality=Medium`（固定 1564×1021）×3 | 见 §7 | `p22-perf-1/2/3.log` |
| 13 | `godot --path . --resolution 1564x1021 -- --v1e-shot --quality=Medium` | 5 张 1564×1021 全部保存 | `shot.log` |

> gdUnit4Net 冷缓存口径：把 `tests/Integration/.godot/gdunit4/*.zip`+`*.lock` 移到 `%TEMP%`
> 后首跑即 4/4，未清 Godot imported/mono 全量缓存；两份日志都归档，**不写「首次即绿」以外的更强结论**。
> 临时工具在清理前完成并 PASS/出图；工具删除后不再复跑（证据以归档日志为准）。

---

## 7. 性能（`--p22-perf` ×3，GUI 前台，固定窗口 1564×1021，Medium）

| 次 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| 1 | 24.52 | 698 | 884,973 | 1757 |
| 2 | 25.38 | 697 | 883,570 | 1757 |
| 3 | 25.79 | 698 | 884,973 | 1757 |

**中位 frame_ms = 25.38 ms。**

预算对照（相对 V1d rew1 基线 dc=692 / prim=883,038 / vram=1757 / frame 中位 26.23）：

| 指标 | 本批预算 | 实测 | 结论 |
|---|---:|---|---|
| dc | ≤ +6（总 ≤698） | 最大 698（698/697/698） | **触顶但未超**；真实值 ≈697.5，±1 抖动，无余量 |
| prim | ≤ +30k（总 ≤913,038） | +1,935（884,973） | 通过 |
| vram | ≤1800 MB | 1757 MB（+0） | 通过 |
| frame_ms 中位 | ≤27.5 ms | 25.38 ms | 通过 |

> 3 色版本（已废弃）读数 699/698/698 见 §3.1 与 `budget.md`。未固定窗口时 UI 增量会使
> dc/frame 漂移（V1b 已证），本表一律按 1564×1021 口径。

---

## 8. 固定机位前后对照

before = `reports/archive/blender-migration/final-tour/` 原图（未改动）；after = `reports/archive/blender-migration/v1e/after/`。

| # | 时刻 | 机位（位置 / yaw / pitch） | after |
|---|---|---|---|
| 10 | 13:00 | `(-14,1.65,-84)` yaw −24° pitch 0.08 | `v1e/after/10-lake-wide-1300.png` |
| 11 | 13:00 | `(-18.7,1.65,-89.3)` yaw −50° pitch −0.12 | `v1e/after/11-lake-bank-1300.png` |
| 09 | 13:00 | `(28,2.0,-63.5)` 看向 (16,2.2,-71) yaw 57.99° pitch 0.014 | `v1e/after/09-plaza-terrazzo-1300.png` |
| 12 | 15:00（拍瞬间关雾，拍完还原） | `(42,36,8)` yaw 47° pitch −0.60 | `v1e/after/12-aerial-campus-1500.png` |
| 13 | 15:00（拍瞬间关雾，拍完还原） | `(0,50,72)` yaw 0° pitch −0.464 | `v1e/after/13-aerial-ring-1500.png` |

- 截图口径：`--quality=Medium`、独立自由相机（`TopLevel=true`/`Current=true`、Fov=70、
  KeepAspect=Height），隐藏玩家可视子树与 UI CanvasLayer；窗口显式 1564×1021。
- 12/13 关雾按 V1d 返工 #1 双保险：世界 env 去雾 + 相机级 `Environment` 复制去雾，
  出图后清空相机环境并还原世界 env（出图通透，日志无残留报错）。

### 8.1 可见性核对

| 机位 | 结论 |
|---|---|
| 10 | 前景新增芦苇簇（含穗）+ 花丛，对岸湖堤线出现连续植被带；湖面主体未被遮。 |
| 11 | 远岸由「光秃一条」变为草簇 + 芦苇连续带；右下前景卵石群、下方花丛可读。 |
| 09 | 宿舍前广场/三水磨石层干净，新件未挡镜、未挡宿舍入口。 |
| 12 | 与 before 同构图；停车/草坪区绿量可读（湖在画外）。 |
| 13 | 与 before 同构图；环带/草坪绿化可读（湖在画外）。 |

### 8.2 未达项 / 限制（如实）

- **12/13 画幅内看不到湖面**：沿用 fixed 机位，湖在画外；「鸟瞰湖岸环带不秃」在该两机位
  无法直接核验，只能由 10/11 近景与 12/13 的草坪绿量间接佐证。若验收要求鸟瞰直接看到湖岸，
  需另加机位（超出本批固定口径）。
- **dc 触顶**：Σsurface=5 实测 697–698，无余量（见 §7）。后续 V2+ 再加独立批次会立即超限，
  需合批/复用既有批次或重估预算。

---

## 9. 临时工具清理确认

- 已删 `devtools/V1eProbe.cs`、`devtools/V1eShot.cs` 及各自 `.uid`；`devtools` 下无 `V1e*` 残留。
- `devtools/DevToolsEntry.cs` 已从 `%TEMP%/v1e_DevToolsEntry.cs.bak` 还原：SHA256
  `0ea4e4a9…fe18e6` 与改前一致，`git diff` 该文件为空。
- 清理后重编译：**0 错 / 30 警**（`build-after-cleanup.log`）；`--audit` 复核仍
  **checks=226 failures=0**（`audit-after-cleanup.log`）；headless SPIKE/P1A 复跑同值
  （`spike-after-cleanup.log`）。
- `src/CampusSpike.cs`：行数 8,762，本批未改。
- 无残留 Godot 进程；`%TEMP%` 中间件（DevToolsEntry 备份、gdunit4 冷缓存备份）按需保留，
  未递归删除。

---

## 10. 本批涉及文件

**新增**
- `art/tools/build_v1_shore_kit_s77.py`
- `art/src/veg/v1_shore_kit_s77.blend`
- `assets/art/models/veg/v1_shore_kit_s77.glb`（+`.glb.import`）
- `assets/art/models/veg/v1_shore_kit_s77.colliders.json`
- `reports/archive/blender-migration/V1e-shore-detail.md`
- `reports/archive/blender-migration/v1e/{budget.md, build.log, xunit.log, gdunit4-cold.log,
  gdunit4.log, check_no_code_geom.log, audit_code_geometry.log, check_local_paths.log,
  spike.log, audit.log, probe-headless.log, p22-perf-1..3.log, check_glb.log, shot.log,
  build-after-cleanup.log, audit-after-cleanup.log, spike-after-cleanup.log}`
- `reports/archive/blender-migration/v1e/after/*.png`（5 张，1564×1021）

**修改**
- `src/World/V1Environment.cs`：新增 `BuildV1ShoreDetail` 及让位/摆放账（未改 V1a–V1d 既有节点与资产）。
- `devtools/Audit/SceneWiringAudit.cs`：仅新增 AUD-805。
- `devtools/DevToolsEntry.cs`：临时改过，**已还原（diff=0）**。
- `src/CampusSpike.cs`：**未改**（行数 8,762）。

**已删临时工具**：`devtools/V1eProbe.cs`、`devtools/V1eShot.cs`（含 `.uid`）。

---

## 11. 遗留风险

1. **dc 无余量**：Σsurface=5，实测 697–698（预算 ≤698，红线 699）。后续批次再增加独立
   可见批次会立即超限；读数存在 ±1 抖动。花丛已从 3 色降到 2 色，进一步压缩需动到芦苇/
   卵石/草批次或复用既有批次。
2. **12/13 机位看不到湖**（§8.2）：湖岸鸟瞰只能在 10/11 近景核验。
3. **headless 无法回读 MMI 实例变换**：审计/探针依赖装配期静态摆放账；若后续有人在运行期
   改写实例，账本不会同步（当前无此路径）。
4. **测量口径敏感**：`--p22-perf` 必须固定 1564×1021，其它窗口 dc/frame 会漂移。
5. **工作区未提交**：B0–B6 + V1a + V1b + V1c + V1d 全部改动原样保留，未 commit / 未 push。
