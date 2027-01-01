# V1d 批次 dc 预算表与实测（动手前预估 → 实测收口）

口径：V1a/V1b/V1c 三批实测均满足「dc 增量 = 新增可见批次 Σ surface 数」：
V1a +6、V1b +5、V1c +13。V1c 基线 dc=683；本批红线 dc ≤ 693（+10）。

## 批次表面账（实测落定）

| # | 节点 | mesh 来源 | surface | 实例数 |
|---|---|---|---:|---:|
| 1 | V1_Street_Bikes_A | Bike_A | 1 | 14 |
| 2 | V1_Street_BikeRacks | BikeRack | 1 | 4 |
| 3 | V1_Street_BikeShelters | BikeShelter | 1 | 2 |
| 4 | V1_Street_NoticeBoards | NoticeBoard_V1 | 1 | 3 |
| 5 | V1_Street_Banners | BannerFrame | 1 | 6 |
| 6 | V1_Street_Bollards | Bollard | 1 | 16 |
| 7 | V1_Street_TrashBins | TrashBin_V1 | 1 | 6 |
| 8 | V1_Street_UtilityBoxes | UtilityBox | 1 | 3 |
| 9 | V1_Street_Crates | Crate_A | 1 | 12 |
| 10 | V1_Street_Trees_Plane_B | 复用 Tree_Plane_B | 2 | 10 |
| 11 | V1_Street_Pits | 复用 TreePit_A | 1 | 10 |
| 12 | V1_Street_Shrubs_A | 复用 Shrub_A | 1 | 12 |
| | **Σ surface** | | **13** | |

## 实测（--p22-perf ×3，固定窗口 1564×1021，Medium）

| 次 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| 1 | 24.11 | 693 | 884,441 | 1757 |
| 2 | 26.19 | 693 | 884,441 | 1757 |
| 3 | 26.21 | 692 | 883,038 | 1757 |

中位 frame_ms = 26.19；dc 最大 693（触顶未超）。

## 与动手前预估的差异（如实）

- 动手前预估 Σ=16、并预列合并预案。实际为把预算压到 ≤693：
  1. 去掉 V1_Street_Bikes_B 批次（14 辆全用 Bike_A）；
  2. 去掉 V1_Street_Shrubs_B 批次（12 团全用 Shrub_A）；
  最终 Σ=13，实测 dc 稳定在 692–693。
- Bike_B / Shrub_B mesh 仍保留在各自 GLB 内（资产门禁过），运行期不实例化。
- dc 无余量是结构性的：--p22-perf 读数在 692–694 间有 ±1 抖动，本批真实值约 692.7。

## 返工 #1 后复测（2026-12-25，宣传栏挪位后）

| 次 | frame_ms | dc | prim | vram_mb |
|---|---:|---:|---:|---:|
| 1 | 26.23 | 692 | 883,038 | 1757 |
| 2 | 26.24 | 692 | 883,038 | 1757 |
| 3 | 26.21 | 692 | 883,038 | 1757 |

中位 frame_ms = 26.23；dc 稳定 692 ≤693。日志 `rew1-p22-perf-1..3.log`。
