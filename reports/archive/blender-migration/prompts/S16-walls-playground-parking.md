# S16 · 围墙/操场/停车场（先读 `PIPELINE.md`）

## 目标

围墙、操场、停车场资产化。三处都是"大量重复件"，重点是把合批口径做对。

## 前置

S15 完成（`site.blend` 与模块化网格约定已立）。开工 `git pull --rebase` + 基线门禁。

## 一、造型

在 `art/src/site/site.blend` 继续加：

| 文件 | 说明 | 上限 |
|---|---|---|
| `site_wall_seg.glb` | 围墙标准段 3 m（墙身+压顶+勒脚+分缝） | 1.2k |
| `site_wall_pillar.glb` | 墙柱（柱帽/柱身/灯座） | 0.8k |
| `site_wall_breach.glb` | 翻墙缺口段（破损边，供 E2 路径） | 1.5k |
| `site_hoop.glb` | 篮球架（篮板/圈/立柱/底座） | 1.8k |
| `site_goal.glb` | 足球门（3 段管+网钩） | 1.2k |
| `site_track_line.glb` | 跑道道牙+白线模块 | 0.3k |
| `site_parking_stall.glb` | 车位线+挡车器 | 0.4k |

- 围墙破损段要"真破"：缺角+露砖，不靠贴图。
- 操场跑道用现有材质参数（颜色/粗糙度）照搬，别改配色。

## 二、集成

1. `BuildPerimeterWalls` / `AddWallSegment` / `BuildWallPillars` / `BuildBreachPair`：视觉换 glb，**翻墙缺口的碰撞与锚点不动**（E2 路径靠它）。
2. `BuildPlayground` / `BuildParkingLot`：器械与标线换 glb；重复件走 MultiMesh。
3. 围墙段数、缺口位置、操场尺寸、车位数与旧代码逐项对账（写进报告，差一件都要说明）。
4. `BuiltCount` 重算；`S16-report.md`：对账表、面数、draw、门禁、旧/新图（围墙缺口/操场/停车场）。

## 验收

```powershell
dotnet build DormitoryNotesGodot.csproj            # 0 error
dotnet test tests\DormitoryNotesGodot.Tests.csproj # 全绿
& $godot --headless --path . --quit-after 30000     # P1A_PASS / SPIKE_PASS（E2 翻墙路径相关断言必过）
& $godot --headless --path . -- --audit            # failures=0 groups=48/48 na=1
```

## 禁止

- 改翻墙缺口的尺寸/位置（E2 实机路径依赖）。
- 减少车位数或跑道长度。
- 用贴图代替破损/标线几何（近景要能看出厚度）。
