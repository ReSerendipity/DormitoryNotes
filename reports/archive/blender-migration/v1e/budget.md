# V1e 批次 dc 预算表（动手前预估 → 实测收口）

口径：V1a/V1b/V1c/V1d 四批实测「dc 增量 = 视锥内新增可见批次 Σ surface 数」。
本批相对基线 = **V1d 返工 #1 后**：`rew1-p22-perf-1..3` → frame 26.23/26.24/26.21（中位 26.23）、
**dc=692/692/692**、prim=883,038、vram=1757MB（1564×1021 固定窗口、Medium）。

## 红线与本批预算

| 指标 | V1 总红线 | 本批预算（相对 V1d rew1 基线） |
|---|---:|---:|
| dc | ≤699（+40） | **≤ +6（总 ≤698）**；绝对红线 699，破 700 即停 |
| prim | ≤ +180k | ≤ +30k（总 ≤913,038） |
| vram | ≤1800 MB | ≤1800 MB |
| frame_ms 中位 | ≤27.5 ms | 3 次中位 ≤27.5 ms |

> dc 只剩最后一格：692 + 6 = 698；±1 抖动 → 699（仍 ≤ 绝对红线），+2 → 700 破线。

## 批次表面账（实测落定）

| # | 节点 | mesh 来源 | surface | 实例数 |
|---|---|---|---:|---:|
| 1 | `V1_Shore_Reeds` | ReedClump_A（新 kit） | 1 | 68 |
| 2 | `V1_Shore_Pebbles` | PebbleCluster_A（新 kit） | 1 | 47 |
| 3 | `V1_Shore_Flowers_Cream` | FlowerBed_A（新 kit） | 1 | 17 |
| 4 | `V1_Shore_Flowers_Pink` | FlowerBed_A（同 mesh，换共享材质） | 1 | 17 |
| 5 | `V1_Shore_Grass` | 复用 `veg_grass_tuft`（单 surface 已验） | 1 | 115 |
| | **Σ surface** | | **5** | |

- 每个 mesh 单材质单 surface（`check_glb --max-tris 900` PASS；运行时逐面替换共享材质）。
- `veg_grass_tuft.glb` 实测 slots=1（`check_glb.py` MATERIAL PASS），运行期用既有共享
  `GeometryKit.Cc0KeyedFoliage("Cc0GrassTufts", …)`（与既有 `Cc0_GrassBatch` 同一缓存实例）。

## 降级记录（预案触发，如实）

- 工单原计划花丛 **3 色**（Cream/Pink/Yellow）→ Σsurface=6（绝对上限），节点 6 个。
- 首测（3 色）`--p22-perf` ×3：**dc 699 / 698 / 698**（frame 24.39/26.26/26.06，
  prim 885,021/883,618/883,618）——最大读数命中「实测 dc ≥699」预案条件，
  且真实值 ≈698 无抖动余量（V1d 曾见 +2 抖动）。
- 按预案把花丛 **3 色砍到 2 色**（去掉 `V1_Shore_Flowers_Yellow`，-1 批），
  Σsurface 6 → 5，节点 6 → 5；花总数不变（34，两色轮转 17/17）。
- `FlowerBed_A` mesh 仍在 GLB 内（资产门禁过）；`V1ShoreFlowerYellow*` 账本字段
  与 `V1_Shore_Flowers_Yellow` 节点不再创建（AUD-805 同步改为 5 节点 / 2 色）。

## 实测（`--p22-perf` ×3，GUI 前台，固定窗口 1564×1021，Medium）

| 次 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| 1 | 24.52 | 698 | 884,973 | 1757 |
| 2 | 25.38 | 697 | 883,570 | 1757 |
| 3 | 25.79 | 698 | 884,973 | 1757 |

**中位 frame_ms = 25.38 ms；dc 最大 698。**

| 指标 | 本批预算 | 实测 | 结论 |
|---|---:|---:|---|
| dc | ≤ +6（总 ≤698） | 最大 698（698/697/698） | **触顶但未超**；真实值 ≈697.5，±1 抖动 |
| prim | ≤ +30k（总 ≤913,038） | +1,935（884,973） | 通过 |
| vram | ≤1800 MB | 1757 MB（+0） | 通过 |
| frame_ms 中位 | ≤27.5 ms | 25.38 ms | 通过 |

日志：`p22-perf-1/2/3.log`。
