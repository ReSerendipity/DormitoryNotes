# S15 · 场地 / 道路 Blender 化 + 集成 报告

> 批次：S15（`prompts/S15-ground-road.md`）
> 口径：视觉几何一律 Blender 建 GLB；代码只做碰撞 / 语义 / 合批。
> 结果：**四门禁全绿**，`--p1ground-shot` 四张取证图定版。

## 一、产出

`art/src/site/site.blend` + `art/tools/build_site.py` + `art/tools/gen_ground_textures.py`
+ `art/tools/export_site.py --kit ground`，导出 7 件到 `assets/art/models/site/`：

| 资产 | 尺寸 (m) | tri | UV 区 | 说明 |
|---|---|---|---|---|
| `site_ground_tile` | 4×4×0.18 | 80 | concrete | 4×4 网格 + 起拱 4mm + 边降 6mm，铺 120×170 |
| `site_road_straight` | 6×6×0.10 | 456 | asphalt | 起拱 5mm + 双侧 3mm 轮迹凹陷 + 0.30m 排水槽（joint 区） |
| `site_road_corner` | 1/4 环 r3→r9 | 72 | asphalt | 12 段扇环，留给 S16 停车场，本批未落位 |
| `site_pave_walk` | 2.5×2×0.08 | 268 | brick | 0.25m 分格缝下压 4mm + 5mm 板缝内缩 |
| `site_plaza_slab` | 2×2×0.05 | 80 | wetstone | 8mm 板缝内缩（真板缝）+ 起拱 1mm |
| `site_curb` | 1×0.30×0.15 | 20 | granite | 顶棱 15mm 双倒角 |
| `site_drain_grate` | 0.6×0.4×0.03 | 156 | iron + joint | 外框 + 6 条格栅 + 槽底 |

每件 glb 内嵌 2048² atlas（PIPELINE §5：最大边 >1.5m 用 2048²），单件约 2.5MB。

## 二、atlas：一张 2K 九区，而非九个材质

`assets/art/textures/site/site_ground_{trim,orm,normal}.png`（2048²，`gen_ground_textures.py`，种子 20261130）：

```
brick(透水砖)   terrazzo(水磨石)  granite(花岗岩)
iron(铸铁)      asphalt(沥青)     concrete(混凝土)
joint(勾缝砂)   wetstone(湿石板)  turf(草皮)
```

- 3×3 等分，UV 2% 内缩防 mip 出血；`build_site.py` 的 `ZONE` 表与生成器逐值一致。
- ORM：R=AO（全 1）/ G=roughness / B=metallic；normal 由各区高度场 Sobel 求梯度。
- 反面教材（本批踩过）：第一版 atlas 把 `wood` 与 `roofdark` 写成同一矩形（S13 的教训）在本批以
  「九区各自独立矩形」规避；`zone_uv()` 负责把模块局部 uv 映射进窗口。

## 三、铺装口径：`src/World/SiteTiles.cs`

- 模块 **pivot = 顶面中心**（Blender 里顶面 z=0、厚度向下），所以落位参数就是「顶面 y」，
  与既有高差一一对应，不改任何地面高度。
- `Field(parent, name, module, area, topY, cellX, cellZ, mat, castShadow, colorJitter)`：
  按 `cols=round(w/cellX)`、`rows=round(d/cellZ)` 铺满 `area`，末行末列按 `step/cell` 非等比缩放
  → 总覆盖与旧 Box **严格等长**（主路 89m ÷ 6m = 14 段 + 5.93m 收尾）。
- `CustomAabb` 显式给出（`MultiMeshInstance3D.GetAabb()` 返回 0，审计只能读 `Multimesh.CustomAabb`）。
- `colorJitter`：逐件明度微差（±k），打散同一模块的平铺重复感；`UseColors` 必须在
  `InstanceCount == 0` 时切换，否则 Godot 直接报 `Instance count must be 0 to toggle whether colors are used`。
- `Row` 走同一 MultiMesh；`Along(list, from, to, topY, step)` 按 1m 一件摆路缘石。

## 四、集成落位（`src/CampusSpike.cs`）

| 节点 | 旧 | 新 | 顶面 y |
|---|---|---|---|
| `Ground` | 120×170 Box + 草地 shader | `site_ground_tile` 30×42=1260 件（保留 `Ground_Collider`） | 0.00 |
| `MainRoad` | 6×89 Box + 沥青 shader | `site_road_straight` 15 件（保留 `MainRoad_Collider`） | 0.06 |
| `Path_Teaching` | 20×4 Box | `site_pave_walk` 8×2=16 件 | 0.03 |
| `Vis_WetForecourt` | 34×70 湿沥青板 + 4m/2m 假缝 | `site_plaza_slab` 17×34=578 件；假缝整组删除 | 0.022 |
| `Site_CurbLine`（新） | — | `site_curb` 178 件（x=±3.15，z 2→-87，1m/件） | 0.075 |
| `Site_DrainGrates`（新） | — | `site_drain_grate` 16 件（8 段 ×2 侧，z=-2-12i，x=±2.78，不投影） | 0.061 |

**前庭高度是被打回来的**：第一版按「比 Ground 高 5.2cm」写成 0.052，结果它比步道 0.03 高，
把 20×4 步道的北半条盖死了（Q3 怎么拍都是广场）。回落到 0.022（旧湿沥青板同高）+ 北缘收到
z=-50（正好接步道南缘），前庭才不盖步道；路面 6cm 与前庭 2.2cm 的 3.8cm 高差由 x=±3.15 的
路缘石（0.30m 宽，罩住 x=3.0..3.3）收口。

## 五、审计改写（跟 S13/S14 同一手法：判据跟着几何形态走，不降标准）

| 条目 | 旧判据 | 新判据 |
|---|---|---|
| AUD-715 | `Ground`/`MainRoad` 是 `MeshInstance3D` + 共享 shader | 收 `GeometryInstance3D`，并要求 MultiMesh 实例非空（shader/贴图/noise 绑定不变） |
| AUD-402 | `CollectUsedMaterials` 只收 `MeshInstance3D` | 增 MultiMesh 分支，否则 `GroundAsphalt` 会被判「建了材质不用」 |
| AUD-451 / 452 | 读 `BoxMesh.Size` 判路宽/步道尺寸 | 改读 `Multimesh.CustomAabb` + 实例数 |
| AUD-704 | 主路北端 = `GlobalPosition.Z - BoxMesh.Size.Z/2` | 改读 `CustomAabb.Position.Z`（模块无节点偏移） |
| **AUD-724**（新） | — | 六节点都是 MultiMesh 且实例数 1260/15/16/578/178/16，步道/广场/缘石/篦子共用 `SiteGroundTrim` |
| **AUD-725**（新） | — | 顶面 0.00/0.06/0.03/0.022；前庭不盖步道；前庭 34×68、主路 z-87 起 89m |
| **AUD-726**（新） | — | 四个视觉节点无 BoxMesh 残留、`Vis_ForecourtJoints` 已删、两个 Collider 仍在 |

`SCENE_AUDIT_PASS checks=211 → 214 na=1 failures=0 groups=48/48`。

## 六、本批打回的四个真 bug

1. **路缘石横躺在路上**：`SiteTiles.Along` 的 yaw 写成 `atan2(dir.X, dir.Y)`，比正解多转 90°，
   1m 缘石全部横跨车道、看起来像「一排浮在路上的白板」。改为 `atan2(-dir.Y, dir.X)`
   （绕 Up 转 θ 后 +x → `(cosθ, 0, -sinθ)`，要它等于走向）。
2. **前庭读成「糊掉的水洼」**：`wetstone` 区的水痕用 `smooth_noise(…,12)` 生成，12 格 = 十几厘米级
   低频斑，2m 模块平铺后是可数的重复云团。改成 70 格中频 + 300 格细麻点 + 2% 麻石黑点，
   albedo 0.40→0.315（湿石板该比混凝土暗），roughness 0.25→0.32±0.10。
3. **板缝根本没做出来**：`grid_slab(inset=…)` 的形参一直在签名里但**函数体没用过**，所谓「3mm 板缝」
   只是边降 5mm 的倒角，2m 广场板看起来是一整张无缝灰皮。实现成真内缩：顶面（含四边裙）整体
   缩 `inset`，相邻模块留 2×inset 的凹槽（下面 5cm 是 Ground），广场 8mm、步道 5mm。
   代价：两件 glb 重导（`--only site_plaza_slab,site_pave_walk`）。
4. **贴图改了但没生效**：`gen_ground_textures.py` 覆盖 png 后直接跑游戏，Godot **不会**在
   `--path .` 非编辑器启动时重导入，`.godot/imported/*.ctex` 还是旧的（2:07 vs png 2:15）。
   必须 `--headless --import` 一次，或看 mtime。

另有两个坑记在这里：`MultiMesh.UseColors` 必须在 `InstanceCount==0` 时设置；改
`--p1ground-shot` 机位时 yaw 0 = 北、180 = 南、270 = 东（S14 记的 184°「南望」同口径）。

## 七、取证（`--p1ground-shot`，09:00，cam = player 上方 1.45m）

| 图 | 机位 | yaw/pitch | dc |
|---|---|---|---|
| `reports/s15-forecourt-0900.png` | (1.4, -3.0) | 4° / 0.02 | 1492 |
| `reports/s15-road-0900.png` | (0.4, -30.0) | 1° / 0.03 | 1930 |
| `reports/s15-walk-0900.png` | (-18.0, -44.0) | 8° / 0.24 | 1440 |
| `reports/s15-corner-0900.png` | (9.5, -8.0) | 312° / 0.04 | 1624 |

四张各自要证的东西：Q1 前庭板缝 + 主路起点 + 双侧缘石贯通；Q2 沥青面 / 排水槽 / 篦子 / 缘石线；
Q3 2.5×2 透水砖贴教学楼基座（0.25m 分格缝可数）；Q4 广场板 2m 视距下的板缝与湿面反光。

Q3 一共摆了四版才成：(-14,-46.5)/0° 顶在门厅台阶上、(-9,-44.2)/200° 只拍到广场、
(-20.5,-45)/186° 站进了操场跑道、(-23,-51.4)/268° 被楼名匾立柱挡死；终版退到
(-18,-44)/8° 才同时有砖带与楼基。

## 八、门禁

```
dotnet build DormitoryNotesGodot.csproj          0 error（36 警告为 addons 既有）
dotnet test  tests\DormitoryNotesGodot.Tests     Passed 605 / Failed 0
godot --path . --headless                        SPIKE_PASS built=1967 waypoints=5 walked=101.4m on_floor=True
                                                 P1A_PASS checks=1094
godot --path . --headless -- --audit             SCENE_AUDIT_PASS checks=214 na=1 failures=0 groups=48/48
```

跑门禁前照例：杀残留 Godot、清 `%APPDATA%\Godot\app_userdata\DormitoryNotes\p2i-modal-save\*`、
设 `DOTNET_ROOT`。

## 九、遗留（交 S16/S17/S18，本批不动）

1. `BuildOutsideRing`（土带 / 踩踏路 / 散水 / 120 簇杂草）、`BuildPlazaTerrazzo`（(16,-70) r9 三层圆盘）、
   `ParkingPad` 仍是代码 Box/Cylinder，未模块化 —— 圆盘需要扇形模块，归 S16。
2. `site_road_corner.glb` 已导出但场景里没落位（本批无转弯需求），留给 S16 停车场出入口。
3. `Ground` 仍是世界空间 `GroundGrass` shader（AUD-715 锁死），模块自带的 `turf` 区实际没被采样；
   草地观感与 S14 一致，未改。若 S18 想统一，需要同时改 AUD-715 与 `SurfaceTextures.Grass` 口径。
4. 7 件 glb 各自内嵌 2048 atlas → 共 18MB。可选方案：glb 里压到 512 占位 + C# 侧共享 2K atlas
   （材质已 `MaterialOverride`，视觉不依赖内嵌贴图，只是体积）。
5. 前庭石板 2m 一块、步道 2.5×2m 一块，尺度是「大板」口径；若要 600mm 花岗岩，需要把板缝做进
   atlas 或在 Blender 里再切分。

## 十、可重跑命令

```powershell
# atlas（系统 python，PIL+numpy）
python art\tools\gen_ground_textures.py

# 建模（绝对路径！）
& $blender -b --factory-startup -P art\tools\build_site.py -- `
    --out "$PWD\art\src\site\site.blend" --textures "$PWD\assets\art\textures\site"

# 导出（--only 逗号分隔，不是重复传参）
& $blender -b art\src\site\site.blend -P art\tools\export_site.py -- `
    --kit ground --out "$PWD\assets\art\models\site" [--only site_plaza_slab,site_pave_walk]

godot --path . --headless --import      # 新 glb / 新贴图必须先导入
godot --path . -- --p1ground-shot       # 四张取证图（需 GUI）
```
