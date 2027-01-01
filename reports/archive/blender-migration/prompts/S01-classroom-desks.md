# S01 · 教室·桌椅（先读 `PIPELINE.md`）

## 目标

建教室 kit 的第一批资产：学生课桌、学生椅、教师桌、教师椅。**只出资产，不集成**。

## 前置

S00 已完成（`export_kit.py` / `check_glb.py` / `PropColliders` 可用）。开工先 `git pull --rebase`。

## 尺寸口径（以代码为准，先读再建）

先读 `src/World/ClassroomPilot.cs` 的常量段与桌椅盒体构造段，**按现有尺寸 1:1 建**：

- 学生桌 `ClassroomDeskWidth/Depth/Height = 0.75 / 0.5 / 0.76`，桌面厚 0.04，桌斗下净空 ≥0.62。
- 学生椅：座面 0.40×0.38、座高 0.44、靠背顶 0.86、后倾 6°；`ClassroomChairOffsetZ = 0.55` 由代码摆放，资产原点仍在自身中心。
- 教师桌 1.20×0.60×0.76；教师椅同学生椅但靠背高 0.92。
- 列/排间距 `ClassroomDeskColumnsX / ClassroomDeskRowsZ` 不改，由代码摆 24 套。

## 资产清单

| 文件 | 说明 | 上限 |
|---|---|---|
| `cls_desk_student_a.glb` | 钢架+木面，桌斗带挡板 | 1.5k tris |
| `cls_desk_student_b.glb` | 同尺寸变体（旧式全木，供抽样） | 1.5k |
| `cls_chair_student.glb` | 管腿+靠背弧 | 1.2k |
| `cls_desk_teacher.glb` | 带侧板与抽屉面 | 1.5k |
| `cls_chair_teacher.glb` | 靠背 0.92 | 1.2k |

- 一个 kit 共用 `assets/art/textures/cls/cls_trim.png`（2K）+ `cls_orm.png`；木/钢/漆三区 UV 不重叠。
- 倒角 0.008–0.012，钢管腿 12 段，焊缝用倒角表现。
- 每件出 `.colliders.json`（桌：1 个整体盒；椅：座+背两盒）。

## 交付

- `art/src/cls/cls.blend`（含 5 个 collection）、`art/tools/export_cls.py`。
- 5 个 glb + colliders + 贴图，全部入库。
- 预览图 3 视角/件 → `reports/archive/blender-migration/previews/S01/`。
- `reports/archive/blender-migration/S01-report.md`：面数表、包围盒实测、与代码尺寸的偏差。

## 验收

`check_glb.py` 对 5 件全 PASS；`dotnet build` 0 error（本会话不改 C#，但要确认没编译产物污染）。

## 禁止

- 改 `ClassroomPilot.cs` 或任何场景节点（集成是 S04）。
- 改桌椅间距/数量。
- 只交 glb 不交 blend。
