# S02 · 教室·讲台/黑板/柜（先读 `PIPELINE.md`）

## 目标

教室 kit 第二批：讲台、黑板（含木框与粉笔槽）、三类柜体。**只出资产，不集成**。

## 前置

S00 完成；S01 已建 `art/src/cls/cls.blend` 与 `export_cls.py`——本会话在**同一个 blend 里加 collection**，不要另起文件（避免两套材质/atlas）。

## 尺寸口径

读 `src/World/ClassroomPilot.cs` 里讲台、黑板、柜体的构造段，按现有尺寸 1:1；黑板板书贴图区（`PixelSize` 0.0032 的板书）位置由代码生成，资产只提供**板面凹槽 + 木框 + 粉笔槽**，板面留 4.2×1.25 的干净矩形便于贴字。

## 资产清单

| 文件 | 说明 | 上限 |
|---|---|---|
| `cls_podium.glb` | 讲台：台体+踏脚+侧板，含抽屉缝与拉手 | 1.0k |
| `cls_blackboard.glb` | 黑板：木框+板面+粉笔槽+挂图钩 | 0.8k |
| `cls_cabinet_book.glb` | 窗下书包柜（分格+柜门缝+编号牌位） | 1.0k |
| `cls_cabinet_teacher.glb` | 教师柜（双门+顶柜） | 1.0k |
| `cls_cabinet_clean.glb` | 清扫柜（百叶门） | 1.0k |

- 柜门缝隙用 2 mm 内凹表现，不要贴图假装；拉手独立倒角。
- 讲台抽屉做成**可动件**：单独 collection `cls_podium_drawer`，导出 `cls_podium_drawer.glb`（S04 里做交互用），pivot 在滑轨方向原点。
- 全部共用 S01 的 `cls_trim.png`，新增区域在 atlas 里扩，不新建第二张。

## 交付

- blend 内新增 6 个 collection；`export_cls.py` 支持 `--only` 列出它们。
- 6 个 glb + colliders（柜体按整体盒，抽屉单盒）。
- 预览图 → `reports/archive/blender-migration/previews/S02/`；`S02-report.md` 记面数与尺寸偏差。

## 验收

`check_glb.py` 全 PASS；黑板板面尺寸与代码 `ClassroomBoard` 段落一致（±5 mm）。

## 禁止

- 改场景、改 `ClassroomPilot.cs`（S04 集成）。
- 在资产里做文字/板书（文字仍由代码生成）。
- 新建第二张 atlas。
