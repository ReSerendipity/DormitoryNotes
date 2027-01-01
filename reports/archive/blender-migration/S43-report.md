# S43：203 房 + 水房墙壳资产化（代码几何 57 → 47）

日期：2026-12-05
分支：`main`（起点 `0129559`）
范围：P1-2 剩余 57 处里的「203/水房墙体」一组，共 10 个源码调用点。

## 一、目标与边界

- **做**：把 `CampusSpike.BuildDormRoom203` 的 6 段墙（WA/WB/WN/WS_P0/WS_P1/WS_Lintel）
  和 `BuildDormWaterRoom` 的 4 段墙（WA/WS_P0/WS_P1/WS_Lintel）的**视觉盒**换成 Blender GLB。
- **不做**：碰撞体（10 个 `*_Body` `StaticBox` 原样保留，尺寸/位置逐值未改）、门套、
  踢脚、墙裙、瓷砖、地面薄板、亮窗玻璃、`PlayerAvatar.Box()`。
- 判据（门洞净宽 1.0 / 净高 2.1，水房 1.8×2.4）**一条未放宽**，只把取值方式从
  `BoxMesh.Size` 换成 `Mesh.GetAabb().Size`。

## 二、资产表

| 文件 | 内容 | 字节 | mesh |
|---|---|---:|---:|
| `assets/art/models/dorm/dorm_room203_shell.glb` | 203 房 6 段墙壳 | 12,712 | 6 |
| `assets/art/models/dorm/dorm_water_shell.glb` | 水房 4 段墙壳 | 8,728 | 4 |
| `art/src/dorm/dorm_s43_shell.blend` | 源（两个 collection） | — | — |
| `art/tools/build_dorm_shell_s43.py` | 构建脚本 | — | — |

- 节点名与代码原名逐字一致（`Dorm2F_RoomL0_WA` … `Dorm2F_Water_WS_Lintel`），
  glTF 节点 `translation` 保留世界位移（只应用 scale），P1a 才能用
  `GlobalPosition ± AABB/2` 复算门洞。
- 导出走 `export_kit.py --no-tex`（无新贴图），运行期按名换回既有共享材质
  `DormWall2F`（`SurfaceTextures.Plaster`，UV scale 2×2），与资产化前同一份材质实例。
- 未新增贴图、未改 `assets/art/surfaces/AC_*`。

## 三、接线

1. `CampusSpike.BuildDormRoom203` / `BuildDormWaterRoom`：
   `GeometryKit.Box(...)` ×10 → `InstantiateDormAsset("dorm_room203_shell" / "dorm_water_shell")`
   + `AdoptDormShell(...)`。
2. `DormAssetKit.AdoptDormShell`（新增）：把 GLB 的 mesh 子节点**提升为 room 的直接子级**
   （P1a 用 `<room>/<Name>` 直接路径取值），移动前后保存/恢复 `GlobalTransform`，
   再 `QueueFree` 空根；每件按名覆盖为传入的共享材质。
3. `_Body` 碰撞盒全部留在代码，调用顺序与参数未变。

## 四、计数

| 项 | 资产化前 | 资产化后 |
|---|---:|---:|
| `check_no_code_geom.py` hits | 57 | **47** |
| `src/CampusSpike.cs` | 56 | **46** |
| 本组源码调用点 | 10 | 0 |
| 运行时视觉盒 | 10 | 10（在 GLB 内） |
| 运行时碰撞盒 | 10 | 10（代码，未动） |
| `SPIKE_PASS built` | 1699 | 1699（墙件本来不计入 BuiltCount） |

## 五、等价证据（无像素 A/B）

203 与水房都是**室内**，夜间主路机位被楼体挡住，按 `.trae/skills/p1-2-geom-batch` §4
的既定做法改用逐值核对，不做像素对比：

- `P1a_PASS checks=1102`，其中 `TestDorm2FRoom203Bed` 用
  `GlobalPosition ± GetAabb().Size/2` 反算：净宽 **1.00 m**、净高 **2.10 m**（容差 0.001）。
- `DORM2F_WALK 4/4`、`DORM2F_ROOM_WALK 2/2`、`DORM2F_WATER_WALK 2/2`，全部 `fell=False`，
  终点与资产化前一致（走廊→穿门→房心/水房心）。
- 10 个 `*_Body` 的 `BoxShape3D.Size` 与位置未改一行，门洞通行行为不变。

## 六、门禁

| 门禁 | 结果 |
|---|---|
| `dotnet build` | 0 error（38 警告为基线） |
| `dotnet test` | 605/605 |
| `SPIKE_PASS` | `built=1699 waypoints=5 walked=101.3m` |
| `P1A_PASS` | `checks=1102` |
| `SCENE_AUDIT_PASS` | `checks=219 na=1 failures=0 groups=48/48` |
| `CHECK_NO_CODE_GEOM_PASS` | `hits=47 baseline=47`（`--update` 只下调） |
| 性能门禁 | **红**：median 35.7–39.1 ms vs 基线 30.96 ms（见下） |

### 性能：判为机器漂移，未改基线

- 本批后：38.10 / 35.12 / 39.90 / 35.74 / 34.09 / 36.55 / 39.08 ms。
- **对照**（`git stash` 撤回本批三个源码文件后重建同机重测）：**34.14 / 37.57 ms**，
  与本批读数同一区间。
- `dc` 在对照与本批里都在 **1188 ↔ 1189** 之间跳，`prim` 在 1,789,424 ↔ 1,785,212 之间跳，
  `vram` 恒为 1726 MB —— 说明这两个数的抖动来自场景本身，与本批无关。
- 结论：今晚机器（Intel Arc 集显、平衡电源、AC 97%）比 23:31 取基线时慢 15–25%，
  **不是本批回归**。基线仍保留 30.96 ms，等机器回到取基线时的状态再复跑；
  按纪律「判断是漂移就不 `-UpdateBaseline`」，本轮未改 `tools/perf_baseline.json`。

## 七、风险与坑

1. **重导/改名后必须重跑 `godot --headless --import`**：本轮改 collection 名后漏了一次，
   运行时 `GD.Load` 返回 null，表现为「房壳 6 段墙件在树」直接红、门洞净宽 0.00。
   报错行是 `No loader found for resource: ...dorm_room203_shell.glb`。
2. **不要把位置烘焙进顶点**：`build_dorm_shell_s43.py` 只 `transform_apply(scale)`，
   一旦改成 `location=True`，P1a 的 `GlobalPosition` 反算全归零。
3. **`AdoptDormShell` 只搬名单内的 mesh**：其余子节点随根释放；新增墙件时名单要同步。
4. 室内件没有像素证据，验收依赖 P1a 的 AABB 断言与三条行走；这是本仓既定口径，
   报告不声称做过像素 A/B。
5. `godot --headless --import` 本轮出现过一次进程收工后不退出（CPU 0.08s 空转），
   但 `.import`/`.scn` 已落盘，结束进程后重跑自检正常；不是资产问题。

## 八、本批文件

- 代码：`src/CampusSpike.cs`、`src/P1aSelfTest.cs`、`src/World/DormAssetKit.cs`
- 资产：`assets/art/models/dorm/dorm_room203_shell.{glb,glb.import,colliders.json}`、
  `dorm_water_shell.{glb,glb.import,colliders.json}`
- 源与工具：`art/src/dorm/dorm_s43_shell.blend`、`art/tools/build_dorm_shell_s43.py`
- 基线：`art/tools/code_geom_baseline.json`（57 → 47）
- 文档：本文件、`FINAL.md`、`NEXT-SESSION-PROMPT.md`
