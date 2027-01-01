# S05 · 宿舍 203·家具 A（先读 `PIPELINE.md`）

## 目标

宿舍 kit 第一批：床、书桌、椅、床头柜。**只出资产，不集成**（集成在 S06）。

## 前置

S00 完成。先读 `src/CampusSpike.cs` 的 `BuildDormRoom203`（约 5740 行）与 `BuildDormInterior`，把每件家具的**世界尺寸与落位**抄成一张表再动手。

## 资产清单

| 文件 | 说明 | 上限 |
|---|---|---|
| `dorm_bed_single.glb` | 单人床：床架+床板+床头/尾板+护栏，1.9×0.9 | 1.8k |
| `dorm_bed_bunk.glb` | 上下铺（若代码里是上下铺则只建这件，单床跳过） | 2.5k |
| `dorm_desk_student.glb` | 宿舍书桌：0.9×0.55×0.74，带二层书架 | 1.5k |
| `dorm_chair.glb` | 木椅（区别于教室钢架椅） | 1.2k |
| `dorm_nightstand.glb` | 床头柜 0.45×0.40×0.55，单抽+柜门 | 0.8k |

- 尺寸以代码为准；**床垫/被褥单独 collection**（`dorm_bed_mattress`、`dorm_bed_quilt`），导出为同名 glb，便于后续换季/换色。
- kit 共用 `assets/art/textures/dorm/dorm_trim.png`（2K）+ ORM。
- 倒角 0.008–0.012；木质纹理方向沿长边，UV 不旋转。

## 交付

- `art/src/dorm/dorm.blend` + `art/tools/export_dorm.py`。
- glb + colliders（床/桌/柜整体盒，椅座+背两盒）。
- 预览图 → `reports/archive/blender-migration/previews/S05/`。
- `S05-report.md`：尺寸表（代码值 vs 资产值）、面数、贴图分区。

## 验收

`check_glb.py` 全 PASS；尺寸偏差 ≤5 mm；床/桌/柜的包围盒能塞进 203 房现有净空（拿代码里的房间尺寸核对，写进报告）。

## 禁止

- 改场景、改 `CampusSpike.cs`（S06 集成）。
- 建代码里没有的家具（不加戏）。
- 只交 glb 不交 blend。
