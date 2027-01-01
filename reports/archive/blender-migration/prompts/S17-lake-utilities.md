# S17 · 湖/市政（路灯/电线杆/标线）（先读 `PIPELINE.md`）

## 目标

收掉最后一批代码几何：湖岸、路灯、电线杆与电线、道路标线与风化。

## 前置

S15 完成。开工 `git pull --rebase` + 基线门禁。

## 一、造型

| 文件 | 说明 | 上限 |
|---|---|---|
| `site_lake_bank.glb` | 湖岸模块 4 m（驳岸石+草坡过渡+水位线） | 3k |
| `site_lake_bed.glb` | 湖底（单面，低模） | 1k |
| `site_street_lamp.glb` | 路灯（灯杆/灯臂/灯具/检修门），发光面单材质 | 1.5k |
| `site_utility_pole.glb` | 电线杆（杆身/横担/绝缘子/拉线） | 1.2k |
| `site_wire.glb` | 电线单跨（悬链线，可缩放拼接） | 0.2k |
| `site_road_mark.glb` | 标线模块（实线/虚线/箭头/斑马） | 0.3k |

- 电线用**几何悬链**而不是贴图；下垂量按跨距 3%。
- 路灯发光面单独 surface，Godot 侧替换为现有发光材质实例（夜间亮灯逻辑不动）。
- 湖岸石做不规则倒角，重复 3 个变体避免节奏感。

## 二、集成

1. `BuildLake`：岸线/湖底换 glb；水面仍用现有 `ShaderMaterial`（不动 shader）。
2. `BuildLightingProps` + `Lamp`、`BuildUtilityPoles` + `AddWireSegment`：换 glb；**灯光节点（OmniLight3D）与开关时段不动**，只换视觉。
3. `BuildRoadMarkings` / `BuildRoadWeathering`：换 glb；标线厚度 2 mm 抬离地面防 z-fighting。
4. `BuiltCount` 重算；`S17-report.md`：盏数/杆数/跨数对账、面数、draw、门禁、旧/新图（湖岸/路灯夜景/电线）。

## 验收

```powershell
dotnet build DormitoryNotesGodot.csproj            # 0 error
dotnet test tests\DormitoryNotesGodot.Tests.csproj # 全绿
& $godot --headless --path . --quit-after 30000     # P1A_PASS / SPIKE_PASS
& $godot --headless --path . -- --audit            # failures=0 groups=48/48 na=1
```

## 禁止

- 改夜间灯光时段/亮度（`DayNightLighting` 不动）。
- 改湖面 shader、水位高度。
- 灯/杆数量与落位与旧表不一致（要逐盏对账）。
