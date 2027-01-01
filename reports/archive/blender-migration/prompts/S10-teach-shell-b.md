# S10 · 教学楼外壳 B + 集成（先读 `PIPELINE.md`）

## 目标

补内隔墙/楼梯/门厅视觉，并把 S09+S10 的外壳接进场景：**视觉换 GLB，碰撞仍由代码生成**，撤掉 1.25× 缩放根，门禁全绿。

## 前置

S09 已入库。开工 `git pull --rebase`，跑基线：`built=1979 / P1A 1091 / audit 210·48 na=1`。

## 一、造型

`art/src/teach/teach.blend` 继续加：

| 文件 | 说明 | 上限 |
|---|---|---|
| `teach_partition.glb` | 1F 门厅/教室隔墙（含 `hallPartitionFromX=-16.8` 那道、教室三面墙） | 6k |
| `teach_stairs.glb` | 主楼梯：踏步+踢面+休息平台+栏板基座（扶手 S07 已有可复用） | 10k |
| `teach_hall_ceiling.glb` | 门厅吊顶+灯具开孔+管道包覆 | 4k |

- 隔墙开洞（教室门 1.0×2.1、走廊门洞）位置与代码常量一致；**洞口边缘倒角**。
- 楼梯踏步做 3 mm 前缘倒角 + 防滑条凹槽。

## 二、集成（高风险，按顺序做）

1. `BuildingWithDoor` 增 `bool visualFromAsset = false`：为 true 时**跳过视觉三角面生成，只保留碰撞三角面**（`AddFrontWallSpan` 的碰撞那半）。
2. 教学楼调用改为 `visualFromAsset: true`，并在原位置实例 `teach_shell_*.glb`；节点名保持 `Teach1F_*` / `Building_Teach*` 系列不变（审计按名找）。
3. **撤缩放根**：`_teachingScaleRoot` 的 1.25× 去掉；所有依赖 `TeachWorldX/Y` 换算的子件（立面窗阵、道具、走廊体积、门卫）改为真实坐标。改完必须重跑 P1a 的 `CLASSROOM_WALK` 与窗洞射线——它们会立刻暴露坐标漂移。
4. 碰撞不动：`AddFrontWallSpan` 的碰撞三角面保持原尺寸；若视觉洞与碰撞边不齐，**以碰撞为准改资产**（不许改碰撞迁就视觉）。
5. `BuiltCount` 重算；`reports/archive/blender-migration/S10-report.md` 记：撤缩放前后的坐标对照、P1a 各项数字、面数、draw。
6. 出图：教学楼南立面 09:00、门厅内、走廊内各一张（复用现有 `--p1g-shot` 或补 `--p1t-teach`），旧图存 `reports/_before/`。

## 验收

```powershell
dotnet build DormitoryNotesGodot.csproj            # 0 error
dotnet test tests\DormitoryNotesGodot.Tests.csproj # 全绿
& $godot --headless --path . --quit-after 30000     # P1A_PASS（WALK 3/3、窗洞射线必过）
& $godot --headless --path . -- --audit            # failures=0 groups=48/48 na=1
```

## 禁止

- 改碰撞几何去迁就视觉。
- 保留 1.25× 缩放根（必须撤）。
- 改教室/门厅的语义区、锚点、灯光位置。
- P1a 射线不过就调断言。
