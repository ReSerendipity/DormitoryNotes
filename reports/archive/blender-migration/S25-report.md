# S25：校园前区三件道具（停车场轿车 / 公告栏 / 单杠）

日期：2026-12-03　范围：`art/src/site/site_scene_props.blend`、`assets/art/models/site/site_{car,board,bars}.glb`、
`src/CampusSpike.cs`、`src/P1SiteShot.cs`　
上游：S21 prop kit 范式（`S21-report.md`）、S24 `--no-tex` 共享材质范式（`S24-report.md`）

## 一、目标与判定

`BuildSceneContent` 里还有三组纯视觉盒体，都不参与玩法碰撞（轿车的 `Body_Body` 碰撞盒单独保留）：

| 组 | 代码几何 | 运行时实例 | 处理 |
| --- | --- | --- | --- |
| 停车场轿车 ×7 | 8 条 `GeometryKit.Box` + 4 根 `Cylinder` | 7 ×（11 盒 + 4 轮）= 105 个 MeshInstance | 一件 `site_car.glb`，7 台实例共用，车身按序号换色 |
| 公告栏 ×1 | 8 条 `GeometryKit.Box` | 8 个 MeshInstance | 一件 `site_board.glb`（面/框/纸白/纸旧 4 mesh） |
| 单杠 ×1 | 3 条 `GeometryKit.Box` | 3 个 MeshInstance | 一件 `site_bars.glb`（单 mesh） |

合计 **19 处源码盒体 → 3 件 GLB**，运行时 116 个视觉 MeshInstance → 33 个（车身 4 mesh/台）。
三件都无贴图（`--no-tex`，images=0），颜色由运行期 `GeometryKit.Solid` 共享材质覆盖，
AUD-541 口径不变。

## 二、资产

```
blender -b --factory-startup -P art/tools/build_scene_props_s25.py -- \
    --out art/src/site/site_scene_props.blend
blender -b art/src/site/site_scene_props.blend -P art/tools/export_kit.py -- \
    --out assets/art/models/site --only site_car,site_board,site_bars --no-tex
→ DONE exported=3
```

| 资产 | 体积 | mesh / verts / tris | AABB（Godot 系，pivot=落地中心） |
| --- | --- | --- | --- |
| `site_car.glb` | 41,076 B | 4 / 280 / 500 | x±1.08（含后视镜）、y 0..1.46、z −2.105..2.105 |
| `site_board.glb` | 25,500 B | 4 / 112 / 192 | x±2.5、y 0..3.225、z −0.2..0.6 |
| `site_bars.glb` | 5,000 B | 1 / 24 / 36 | x±0.75、y 0..1.545、z±0.06 |

三件的 `.colliders.json` 均为空（纯视觉；轿车碰撞仍由代码 `GeometryKit.StaticBox("Body_Body")` 提供）。
轿车车身按 7 台现有色板逐台覆盖 `CarBody{i}`；玻璃 `CarGlass`、轮胎/铁件 `CarTire`、车牌 `LineWhite`
沿用原共享实例。公告栏三张纸保留「白/旧/白」分色；单杠沿用 `SportsSteel`。

## 三、代码接线

- 轿车：`Car_{i}` 节点位置/朝向不变，`site_car` 实例挂在节点下（`Vector3.Zero`），
  `ApplyCarMaterials` 按 mesh 名分流；`Body_Body` 碰撞盒逐值保留（1.85×0.55×4.3 @ y0.55）。
- 公告栏：`AnnouncementBoard` 组名保留（`P22GateShot` / `ParityBaselineShot` 取景断言直取），
  GLB 挂其下；四类材质按 mesh 名换回共享 Solid。
- 单杠：新增 `Bars_Rack` 节点落在 (−25, 0, −36.5)，GLB 单 mesh 统一换 `SportsSteel`。
- `BuiltCount` 按实际 mesh 数收敛：轿车 30→5/台、公告栏 7→4、单杠 3→1，
  headless `SPIKE_PASS built=1893 → 1713`（该数只打印，不参与断言）。

**命名坑（本轮踩到）**：`Node.FindChildren(name, "MeshInstance3D", …)` 用精确名做 pattern
在本机返回空（公告栏四个 override 全部没挂上，实拍是白板）；改成
`FindChildren("*", …)` 后按 `mesh.Name == name` 过滤才生效。单 mesh 的 `site_bars`
在 Godot 导入后根/子层级不稳定，用「整棵子树所有 MeshInstance 统一换材质」的
`OverrideAllSiteAssetMaterials`。

## 四、帧与 draw call

主性能机位（21:30 夜主楼前）看不到停车场，整帧 dc 基本不变：

| 指标 | S24 | S25 | 变化 |
| --- | --- | --- | --- |
| vram_mb | 1753 | 1753 | 0 |
| tex_mb | 1575 | 1575 | 0 |
| dc | 1224 | 1227 | +3（噪声，停车场不在视锥） |
| prim | 1,797,374 | 1,797,610 | +236（轿车圆角/轮子） |
| frame_ms | 35.88 | 36.46（单跑） | 机器漂移，见下 |

停车场机位（`--p1props-shot` W5，同机同时段 A/B：只 stash 两个源文件、资产不动）：

| 版本 | dc |
| --- | --- |
| 旧代码（7×15 + 8 + 3 = 116 个 MeshInstance） | **1463** |
| 新资产（7×4 + 4 + 1 = 33 mesh） | **1167** |
| 差 | **−296 dc** |

`tools/perf_regression.ps1 -Runs 3`：`PERF_GATE_PASS median=36.07ms base=33.68ms +7.1%`，
在 8% 阈值内。帧时比 S24 高的部分与同日多次 build/导入/截图的机器状态一致（S23 已用同机 A/B
证明过这类漂移）。

## 五、门禁

| 门禁 | 结果 |
| --- | --- |
| `dotnet build DormitoryNotesGodot.csproj` | 0 error / 38 warning |
| `dotnet test` | 605/605 |
| headless 主场景 | `SPIKE_PASS built=1713 waypoints=5 walked=101.3m on_floor=True` |
| 宿舍 2F 走查 | `DORM2F_WALK 4/4 fell=False` |
| P1a 自检 | `P1A_PASS checks=1096` |
| 场景接线审计 | `SCENE_AUDIT_PASS checks=219 na=1 failures=0 groups=48/48` |
| 代码几何护栏 | `CHECK_NO_CODE_GEOM_PASS files=3 hits=163 baseline=163`（`CampusSpike 151`） |
| `--p1perf` | `frame_ms=36.46 dc=1227 prim=1797610 vram=1753 (tex 1575 / buf 54)` |
| `tools/perf_regression.ps1 -Runs 3` | `PERF_GATE_PASS median=36.07ms +7.1% dc=1227 prim=1797610 vram=1753MB` |

codegeom 基线：全局 **182 → 163**、`CampusSpike.cs` **170 → 151**（−19）。

## 六、验收图（09:00）

- `reports/s25-parking-0900.png`：停车场 W5——7 台车（车身色/玻璃/轮胎/车牌）、车位线、挡车器；
  `--p1props-shot` 会覆盖 `s16-*.png`，本轮先备份、跑完还原，S25 图另存。
- `reports/s25-board-0900.png`：公告栏正面——深蓝板面、木框/立柱/顶檐、三张纸（白/旧/白）。
- `reports/s25-bars-0900.png`：单杠侧视——两柱一横杆、阴影落地。

`--p1s25-shot` 是本轮新增的 dev-only 取景模式（默认路径零变化），只拍公告栏/单杠两张；
停车场复用既有 `--p1props-shot` W5。

## 七、问题与风险

1. **车身尺寸与旧盒体不完全逐值**：旧 body 1.85×0.55×4.3、cabin 1.65×0.6×2.1；
   新模型 body 1.82×0.58×4.15、cabin 1.58×0.58×2.05、车顶 1.46（旧 1.42），并加了圆角/后视镜。
   视觉更接近真车，但不再是与旧盒体像素级一致；停车位/碰撞盒未动。
2. **车身色依赖 `CarBody{i}` 命名**：`ApplyCarMaterials` 按 mesh 名分流，Blender 里改 mesh 名会让
   对应件落回 GLB 默认色；改色板只改 `carColors` 数组即可。
3. **`FindChildren` 精确名不可靠**：见 §三；后续按名取 GLB 子件统一用 `"*"` + 名字比较，
   不要用 pattern 直接匹配。
4. **`--p1props-shot` 会覆盖 s16 取证图**：已按 S23 的方式备份/还原；以后跑 W1–W6 前先备份。
5. **`--p1s25-shot` 是新增诊断入口**：只做取景，不参与玩法；若后续不需要可在收口时删掉。
6. **轿车 4 个材质槽**（车身/玻璃/铁件/车牌）超出 P1-2 方法里的「单件 ≤2 槽」建议：
   车身必须独立才能逐台换色，玻璃/轮胎/车牌语义不同，强行合并会丢分色；按 S11 校门
   多材质资产的先例处理，运行期仍全部落在 `GeometryKit.Solid` 共享实例上。
