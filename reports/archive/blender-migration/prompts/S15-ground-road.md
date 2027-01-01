# S15 · 场地地面/道路/广场（先读 `PIPELINE.md`）

## 目标

场地基础层资产化：地面、车行道、步道、广场、湿地前庭。这是面积最大、最容易翻车的一批，**分批导入、每批跑门禁**。

## 前置

S00 完成。先读 `BuildCampus`（452）、`BuildOutsideRing`（2480）、`BuildTeachingPath`（3557）、`BuildPlazaTerrazzo`（2727）、`BuildWetForecourt`（3571），把路网走向与高差抄成平面草图。

## 一、造型

新建 `art/src/site/site.blend` + `art/tools/export_site.py`：

| 文件 | 说明 | 上限 |
|---|---|---|
| `site_ground_tile.glb` | 4×4 m 地面模块（草地/土/水泥三变体，接缝对齐） | 0.5k |
| `site_road_straight.glb` | 6 m 直段（沥青+路缘石+排水沟） | 2k |
| `site_road_corner.glb` | 转弯段（半径 6 m） | 2k |
| `site_pave_walk.glb` | 人行道 3×1.5 m 模块（透水砖缝） | 1k |
| `site_plaza_slab.glb` | 广场水磨石板块 2×2 m（含分格缝） | 1k |
| `site_curb.glb` | 路缘石 1 m（倒角+倒角缺口） | 0.3k |
| `site_drain_grate.glb` | 雨水篦子 0.4×0.6 | 0.4k |

- **模块化**：所有地块按 1 m 网格对齐，pivot 在角点，便于代码按网格铺。
- 水磨石/沥青/透水砖的材质分区在 `site_trim.png` 2K 里；**湿前庭的高光靠材质 roughness（0.25）+ 现有 ReflectionProbe**，不要烘镜面。
- 路面做 5 mm 起拱与 3 mm 轮迹凹陷（近景可见）。

## 二、集成

1. 新建 `src/World/SiteTiles.cs`：按网格铺 `site_*.glb`，节点名沿用 `Path_TB2/Path_TB3/Ground_*/Plaza_*` 的旧名（审计按名找）。
2. `BuildCampus`/`BuildOutsideRing`/`BuildTeachingPath`/`BuildPlazaTerrazzo`/`BuildWetForecourt` 的视觉改读资产；原有高差、边界、碰撞（地面碰撞仍由代码平面生成）不动。
3. 湿前庭的 `ReflectionProbe` 参数不动；只换地面视觉。
4. `BuiltCount` 重算；`S15-report.md`：模块数、面数、draw、门禁、旧/新图（校门鸟瞰/前庭/教学楼前步道）。

## 验收

```powershell
dotnet build DormitoryNotesGodot.csproj            # 0 error
dotnet test tests\DormitoryNotesGodot.Tests.csproj # 全绿
& $godot --headless --path . --quit-after 30000     # P1A_PASS（行走 3/3 不许掉地）
& $godot --headless --path . -- --audit            # failures=0 groups=48/48 na=1
```

## 禁止

- 改地面高度、路网走向、碰撞平面（改了 P1a 行走必红）。
- 用一张大平面糊完（必须是可复用模块，否则 S16/S17 没法接）。
- 一次全铺完才跑门禁（按"地面→步道→广场→前庭"四批，每批跑）。
