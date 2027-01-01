# B1 · 宿舍垂直切片（外壳 / 屋面 / 2F 楼板与踏步 / 1F 地板）真模迁移报告

> 日期：2026-12-22 · 批次：第 1 批（建筑迁移试点）· 基线：B0（`B0-visual-geometry-baseline.md` / `B0-audit-locks.md` / `B0-acceptance-plan.md`）
> 范围：任务 A 宿舍外立面真模壳 + 屋顶薄板；任务 B 2F 楼板 4 块 + 11 级踏步；任务 C 1F 地板 2 块。
> 红线遵守：碰撞三角面（`DormitoryBuilding_Collider`）/ `_Body` StaticBox / `Dorm2F_StairRamp` / 导航 / 剧情 / 存档一律未改；
> 节点名、材质共享身份、BuiltCount 口径保持；未 commit / 未 push。

## 1. 门禁实测（B0 开工基线 → B1 收口）

| 门禁 | 开工基线（B0 实测） | B1 收口实测 | 日志 |
|---|---|---|---|
| `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` | 0 错 / 30 警 | **0 错 / 30 警** | `b1/final-rebuild.log` |
| `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | 772/772 | **772/772（失败 0）** | `b1/final-xunit.log` |
| gdUnit4Net（需 `GODOT_BIN`） | 4/4 | **4/4** | `b1/final-gdunit4.log` |
| `python art\tools\check_no_code_geom.py` | PASS hits=44 baseline=44 | **PASS hits=39 baseline=39**（CampusSpike 43→38，PlayerAvatar 1） | `b1/final-check_no_code_geom.log` |
| `python art\tools\audit_code_geometry.py --check` | PASS content_sites=101 baseline=101 | **PASS content_sites=96 baseline=96**（0 stale / 0 unclassified） | `b1/final-audit_code_geometry.log` |
| `python tools\check_local_paths.py` | PASS files=2665 | **PASS files=2665** | `b1/final-check_local_paths.log` |
| headless `--quit-after 30000` | `SPIKE_PASS built=1818 waypoints=5 walked=101.4m on_floor=True` / `DORM2F_WALK 4/4 fell=False` / `P1A_PASS checks=1331` | **`SPIKE_PASS built=1818 waypoints=5 walked=101.4m on_floor=True` / `DORM2F_WALK start=(8.00,0.90,-80.80) end=(20.28,3.85,-83.15) max_y=3.85 waypoints=4/4 fell=False` / `P1A_PASS checks=1332`** | `b1/final-headless.log` |
| `--audit` | `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0` | **`SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0`** | `b1/final-audit.log` |

- `P1A_PASS checks` 1331 → **1332**（仅新增 1 条「教学楼 1F 地板 Terrazzo 共享材质 + tint」判据；原 2 条 `BoxMesh` 判据换成同数量 AABB 判据，未删断言）。
- `SPIKE_PASS built=1818` **保持不变**：`BuildingWithDoor` 真模外壳口径仍 `BuiltCount += 2`（Mesh + 碰撞），`DormitoryBuilding_RoofTrim` 真模件 `BuiltCount++`（1），合计 3 同旧代码（壳+碰撞+RoofTrim）；楼板/踏步/地板沿用原计数增量（slabs `BuiltCount++`、stair `+=7`、1F 地板随 `BuildGroundFloorInterior` 的 `+=6`）。
- 本次中途一次 gdUnit4 3/4 失败系本会话一条后台 `--import` 卡住（被测试适配器 120s 导入超时判死）所致，非代码问题；重跑导入与 gdUnit4 后 4/4 通过。开工基线时 headless 日志中 `P1fStepWalker` 的 `Camera3D not found` 噪声为既有基线噪声，与 B1 无关。

## 2. 新增 / 修改资产与生成脚本

| 项 | 路径 | 说明 |
|---|---|---|
| Blender 源文件（新增） | `art/src/dorm/dorm_shell_real_s57.blend`（209,723 B） | 内含 2 个 collection：`dorm_shell_real_s57`（2 mesh）、`dorm_floor_stairs_real_s57`（17 mesh）；不改 S56 的 `dorm_interior_real_s56.blend` |
| 生成脚本（新增） | `art/tools/build_dorm_shell_s57.py`（14,356 B） | 沿用 S56 管线（bmesh 倒角 + 38° 锐边平滑 + 世界尺度 2m UV + `export_kit.py --no-tex`）；未覆盖任何 S56 资产 |
| 导出 GLB（新增） | `assets/art/models/dorm/dorm_shell_real_s57.glb`（31,584 B） | `DormitoryBuilding` 132 tris；`DormitoryBuilding_RoofTrim` 324 tris；**合计 456 tris**；1 材质槽；images=0；`.colliders.json` boxes=[]；`.glb.import` 已随导入生成 |
| 导出 GLB（新增） | `assets/art/models/dorm/dorm_floor_stairs_real_s57.glb`（1,033,512 B） | 17 mesh / **合计 15,824 tris**：`Dorm2F_Slab_N` 1,860；`Dorm2F_Slab_S` 1,420；`Dorm2F_Slab_W` 628；`Dorm2F_Slab_E` 804；`Step_1..Step_11` 各 384（4,224）；`Dorm1F_Floor` 3,180；`Teach1F_Floor` 3,708；1 材质槽；images=0；`.colliders.json` boxes=[] |
| 贴图/图集 | 无新增 | `--no-tex`；运行期按名覆写 GeometryKit 共享材质（见 §3） |

**导出校验**（`python art\tools\check_glb.py ...`）：
- 两件 `ROOT 单根 / 无相机 / 无灯光 / 必需 mesh / TRIS ≤ 上限 / 材质槽=1 / 根无旋转` 全 PASS；
- `PIVOT 底面中心` 为预期 FAIL（世界坐标/多件套件口径，与既有 `dorm_upper_floors.glb` / `dorm_hall_trim.glb` 相同，不是单件 pivot 资产，不按 pivot 判）；
- AABB 逐件复核（glTF accessor min/max + node translation，4 位小数）：

| 节点 | translation | 局部 AABB size | 世界足迹 | 判据对账 |
|---|---|---|---|---|
| `DormitoryBuilding` | (0,0,0) | (20,12,12) | x[6,26] y[0,12] z[-91,-79] | AUD-731 净空口径与旧 SurfaceTool 网格完全一致（节点 Position 保持 (0,0,0)，顶点=世界坐标；`BuildingWithDoor` basePos 仍为 (16,0,-85)） |
| `DormitoryBuilding_RoofTrim` | (16,12.3,-85) | (21.6,0.6,13.6) | x[5.2,26.8] y[12,12.6] z[-91.8,-78.2] | 板顶 y=12.6=女儿墙底；AABB 高 0.6（AUD-430 新判据） |
| `Dorm2F_Slab_N` | (16,2.9,-87.35) | (19.4,0.2,6.7) | x[6.3,25.7] y[2.8,3.0] z[-90.7,-84.0] | = 旧盒 & `_Body` |
| `Dorm2F_Slab_S` | (16,2.9,-80.95) | (19.4,0.2,3.3) | z[-82.6,-79.3] | = 旧盒 & `_Body` |
| `Dorm2F_Slab_W` | (7.95,2.9,-83.3) | (3.3,0.2,1.4) | x[6.3,9.6] z[-84,-82.6] | = 旧盒 & `_Body` |
| `Dorm2F_Slab_E` | (19.19,2.9,-83.3) | (13.02,0.2,1.4) | x[12.68,25.7] z[-84,-82.6] | = 旧盒 & `_Body`；楼梯井开口 x9.6~12.68(3.08) × z-84~-82.6(1.4) |
| `Step_i` (i=1..11) | (9.6+(i-0.5)·0.28, 0.125·i, -83.3) | (0.28, 0.25·i, 1.2) | 第 11 级顶 y=2.75 | = 旧盒（run 0.28 / 宽 1.2 / 顶 2.75） |
| `Dorm1F_Floor` | (16,-0.04,-85) | (19.4,0.1,11.4) | x[6.3,25.7] y[-0.09,0.01] z[-90.7,-79.3] | = 旧盒；板顶 y=0.01 |
| `Teach1F_Floor` | (-14,-0.04,-60) | (23.4,0.1,11.4) | x[-25.7,-2.3] y[-0.09,0.01] z[-65.7,-54.3] | = 旧盒；板顶 y=0.01（挂 `TeachingScaleRoot`，当前单位阵） |

**建模要点**：
- 外壳：墙厚 0.3 的闭合实体墙（东西山墙通长 + 南北墙夹在中间 + 顶板 y11.7..12 四边咬入 0.1 + 门厅隔墙 z[-82.5,-82.2]）；南立面 1.2×2.4 门洞 x∈[15.4,16.6]（中心 x=16）；1F 隔墙门洞 x∈[7.4,8.6]×y<2.4；2F 以上左段延到 x=20.35（咬入水房 `Dorm2F_Water_WA` 墙 x20.30..20.40 5cm，收掉原来 2F 开口端与 WA 墙之间的角缝/z-fighting），顶到 y=11.75 咬入顶板；几何全部在旧 AABB 内且相邻实体靠体积咬合避免共面。
- 屋面板：板体 21.52×0.44×13.52 + 檐口线 21.6×0.14×13.6 + 顶面台 21.6×0.10×13.6（y -0.30..+0.30），**未重复建女儿墙**；与 `facade_parapets.glb` 无重叠：女儿墙底 y=12.6 正好落在顶面台上，`Parapet_`=8 / `ParapetCap_`=8 节点与 translation 一个未动（未改 B5 的 facade_parapets 升级）。
- 2F 楼板：倒角板体（高 0.184）+ 四周收边压条（高 0.016，顶=+0.10）+ 内嵌 2m 分格板面（高 0.012，顶=+0.096，缝宽 8mm、缝深 4mm 露板体），板底同样倒角。
- 2F 踏步：踢面体（x -0.13..0.14，退前口 1cm 形成踏板下阴影线）+ 悬挑踏板（x -0.14..0.14，厚 0.025，3 段圆鼻倒角）+ 双防滑条（顶面齐 h/2，收在 AABB 内）——保持旧「从楼面砌到踏面」的实心梯段观感（不会出现 3F/4F 薄踏板那种梯下透空）。
- 1F 地板：0.1m 薄板 = 板体（高 0.09）+ 0.12m 收边边框（顶=+0.05）+ 内嵌 2m 分格（顶=+0.046，缝深 4mm）。
- UV：楼板/踏步/1F 地板按世界尺度 2m 一铺，顶面相位对齐旧 `BoxMesh + Uv1Scale((size.X/2, size.Z/2,1))` 的 `(world-min)/2`（与水磨石 `T_Terrazzo.MetresPerTile=2` 一致）；运行期材质 `Uv1Scale` 收为 `Vector3.One`（材质名/def/tint 不变）。

## 3. C# 改动点

| 文件:行 | 改动 |
|---|---|
| `src/World/DormAssetKit.cs:96-158` | 新增 `InstantiateDormKit`（实例化多 mesh GLB 为临时 kit 根）、`AdoptDormKitMesh`（按名摘 mesh 到目标父级、保持全局变换、可重钉 Position、换共享材质覆盖）、`ReleaseDormKit`（摘除并释放空壳根，不留在树里不参与前缀计数） |
| `src/CampusSpike.cs:958-987` | `BuildCampus` 宿舍段：实例化 `dorm_shell_real_s57`，取 `DormitoryBuilding` mesh 经 `visualShellMesh` 传入 `BuildingWithDoor`；`AdoptDormKitMesh` 落 `DormitoryBuilding_RoofTrim` 到 `campus`（共享 `GeometryKit.Solid("RoofTrim", …)`），`BuiltCount++`；`DormitoryBuilding` 节点仍为有效 `MeshInstance3D`，`MaterialOverride = dormWall`（共享 `BuildingWall` ShaderMaterial），`DormitoryBuilding_Collider` 碰撞三角面不变 |
| `src/CampusSpike.cs:6769-6800` | `BuildingWithDoor` 签名末尾加可选参数 `Mesh? visualShellMesh = null`（默认 null，其他调用不受影响） |
| `src/CampusSpike.cs:6890-6913` | 新增 `visualShellMesh != null` 分支：直接挂真模 Mesh（不再生成零三角占位、不走 SurfaceTool）；`visualFromAsset` 分支（教学楼）与 SurfaceTool 分支（教学楼二/三）保持原样 |
| `src/CampusSpike.cs:6940-6952` | RoofTrim 代码分支条件改为 `!visualFromAsset && visualShellMesh == null`：宿舍不再建代码 `DormitoryBuilding_RoofTrim`；教学楼二/三仍走代码（`BuildingWithDoor` 非资产分支保留）；`BuiltCount += 2` 注释同步 |
| `src/CampusSpike.cs:7147-7165` | `BuildDormInterior` 4 块楼板：`GeometryKit.Textured(name+"_Mat", Terrazzo, Vector3.One, slabTint)` 共享材质（tint 0.92/0.90/0.86 不变）+ `AdoptDormKitMesh(floorKit, name, interior, slabMat, pos)` 摘为 `Dorm2F_Interior` 直接子级；`*_Body` StaticBox 原样保留 |
| `src/CampusSpike.cs:7202-7214` | 11 级踏步：`AdoptDormKitMesh(floorKit, $"Step_{i}", stair, stairMat, stepPos)` 摘为 `Dorm2F_Stair` 直接子级（共享 `DormStair`）；`StairStepBody_i` 碰撞盒原样；`ReleaseDormKit(floorKit)` |
| `src/CampusSpike.cs:7229-7230` | 删除 `StairRampVis`（原 `GeometryKit.Box` + `Visible=false` 的纯视觉占位），保留 `Dorm2F_StairRamp`（StaticBody3D 斜面碰撞）不动 |
| `src/CampusSpike.cs:7853-7869` | `BuildGroundFloorInterior`：`Dorm1F_Floor`（`campus` 直接子级，Position (16,-0.04,-85)）与 `Teach1F_Floor`（`_teachingScaleRoot` 直接子级，Position (-14,-0.04,-60)）改 `AdoptDormKitMesh`；材质仍 `GeometryKit.Textured("Dorm1FFloor"/"Teach1FFloor", Terrazzo, Vector3.One, floorTint)` 共享缓存（共享身份 + tint 0.92/0.90/0.86）；零碰撞不变 |

**未改的项**：`DormitoryBuilding_Collider` 三角面、`Dorm2F_Slab_*_Body`、`StairStepBody_1..11`、`Dorm2F_StairRamp`、`Dorm2F_Rail_*_Body`、`Dorm1F_Vestibule_*_Body`、`AreaVolume`、灯光、`DayNightLighting`、`VisualMeshBatcher`、`facade_parapets` / `dorm_window_real` / `dorm_dressing` / `dorm_plinth_lintel` 等既有资产。

## 4. 移除的可见代码几何（函数 + 节点名 + 行号）

> 行号为 B0 基线（HEAD `634a3d8`）与 B1 后当前文件对照。

| B0 行号 | 函数 | 节点名 / 实例 | B1 处置 |
|---|---|---|---|
| `src/CampusSpike.cs:6876`（B1 后移到 6915） | `BuildingWithDoor` | `DormitoryBuilding` 的 SurfaceTool 三角面分支 | 宿舍改走 `visualShellMesh` 真模 Mesh；该 `new SurfaceTool()` 静态站点保留给 `TeachingBuilding2/3`（`BuildTeachingShell`，两栋非资产调用）→ 审计条目改归 B2「TeachingBuilding2/3（外壳三角面 ArrayMesh）」，runtime=2 |
| `src/CampusSpike.cs:6905`（B1 后 6946） | `BuildingWithDoor` | `DormitoryBuilding_RoofTrim`（`GeometryKit.Box`） | 宿舍不再建代码薄板，换 `dorm_shell_real_s57` 的 `DormitoryBuilding_RoofTrim` 真模；该 `GeometryKit.Box` 行保留给教学楼二/三 `TeachingBuilding2/3_RoofTrim` → 审计条目改归 B2 visible_model，runtime=2 |
| `src/CampusSpike.cs:7114` | `BuildDormInterior` | `Dorm2F_Slab_N/S/W/E`（`GeometryKit.Box` ×4 运行时实例） | 删除代码盒，换 `dorm_floor_stairs_real_s57` 真模；审计锚点删除（content −1 site，runtime −4） |
| `src/CampusSpike.cs:7157` | `BuildDormInterior` | `Step_1..Step_11`（`GeometryKit.Box` ×11） | 删除代码盒，换真模；审计锚点删除（content −1 site，runtime −11） |
| `src/CampusSpike.cs:7181` | `BuildDormInterior` | `StairRampVis`（`GeometryKit.Box`，`Visible=false`） | 删除；碰撞 `Dorm2F_StairRamp` 保留；审计锚点删除（content −1 site） |
| `src/CampusSpike.cs:7808` | `BuildGroundFloorInterior` | `Dorm1F_Floor`（`GeometryKit.Box`） | 删除代码盒，换真模；审计锚点删除（content −1 site） |
| `src/CampusSpike.cs:7815` | `BuildGroundFloorInterior` | `Teach1F_Floor`（`GeometryKit.Box`） | 删除代码盒，换真模；审计锚点删除（content −1 site） |

**旧护栏口径**（`GeometryKit.Box(` 文本命中）：`src/CampusSpike.cs` 43→38（−5：slabs/step/rampVis/Dorm1F/Teach1F），`src/PlayerAvatar.cs` 1 不变，总 44→**39**（`art/tools/code_geom_baseline.json` 已 `--update`）。
**新护栏 v2**：扫描 173→**168**；非碰撞 107→**102**；内容/锁定/兜底 101→**96**＝visible_model 63（−StairRampVis +2 教学楼分支重分类）+ audit_locked 11（−5）+ intentional_effect 8 + fallback 14；CS 文件 audit_locked 16→11、visible_model 61、collision_aux 65、excluded_infra 2。`art/tools/audit_code_geometry.py` 已同步：85 条 CampusSpike 锚点随行号重定位、5 条已删构造点锚点删除、6915/6946 两条改 B2 visible_model 并更新说明、文件头补 B1 注释；`--update-baseline` 重冻 `art/tools/code_geometry_baseline_v2.json`。

## 5. 同步修改的审计断言与测试（旧判据 → 新判据 → 实测值）

| 位置（B1 后行号） | 旧判据 | 新判据 | 实测 / 原因 |
|---|---|---|---|
| `devtools/Audit/SceneWiringAudit.cs:878-896`（AUD-282） | `(vis?.Mesh as BoxMesh)?.Size` 与 `_Body` BoxShape 相等；板面 `vis.GlobalPosition.Y + size.Y/2 == 3.0` | `vis.Mesh.GetAabb().Size` 与 `_Body` BoxShape 相等；板面 `GlobalPosition.Y + aabb.Position.Y + aabb.Size.Y == 3.0` | 4 块真模 AABB = (19.4,0.2,6.7)/(19.4,0.2,3.3)/(3.3,0.2,1.4)/(13.02,0.2,1.4)＝碰撞尺寸，板面 3.0 |
| `devtools/Audit/SceneWiringAudit.cs:898-909`（AUD-283） | `Step_1/Step_11` 的 `BoxMesh.Size`：`Step_1` X=0.28/Z=1.2，`Step_11` 顶 `pos.Y+size.Y/2==2.75` | `Mesh.GetAabb().Size`：`Step_1` 与 `Step_11` 均校验 X=0.28/Z=1.2（新增 Step_11 尺寸校验，加严），`Step_11` 顶 `pos.Y+aabb.Position.Y+aabb.Size.Y==2.75`；`CountByPrefix("Step_")==11` 保留 | Step_1 AABB=(0.28,0.25,1.2)，Step_11 AABB=(0.28,2.75,1.2)，顶 2.75；前缀数 11 |
| `devtools/Audit/SceneWiringAudit.cs:911-931`（AUD-284） | 读 4 块楼板 `BoxMesh.Size` 反算开口；ramp 角度 40–45° | 新增 `MeshWorldAabb(GlobalTransform × Mesh.GetAabb())` 反算：`W.maxX=9.6 / E.minX=12.68 / N.maxZ=-84.0 / S.minZ=-82.6`，开口 3.08×1.4；`Dorm2F_StairRamp` 角度 41.6° 判据保留 | 3.08×1.4、41.6° 均通过 |
| `devtools/Audit/SceneWiringAudit.cs:952-972`（AUD-286） | 读 `slabEBox/slabSBox` 的 `BoxMesh.Size` 校验走廊沿南墙无缺口（E 板 x≤12.69 / x≥24.99，E 底 z=-84，S 底 z=-82.6） | 同口径改读 `MeshWorldAabb` 的 `Position/End` | E: x 12.68..25.70、z -84.0..-82.6；S: z -82.6 起，通过 |
| `devtools/Audit/SceneWiringAudit.cs:1690-1711`（AUD-430） | `slab?.Mesh is not BoxMesh || slabMesh.Size.Y > 0.7f`；`cap.Position.Y + 0.03 <= slab.Position.Y + slabMesh.Size.Y*0.5` | 类型无关：`slab?.Mesh?.GetAabb()` 非空且 `Size.Y ≤ 0.7`；板顶 `slab.Position.Y + aabb.Position.Y + aabb.Size.Y`（世界=局部因节点在原点）与 `cap.Position.Y + 0.03` 比较；教学 `Teach1F_ShellSlabEdges` 资产在位判据保留；`Canteen_RoofTrim` 代码未动（AABB 高 0.6 同过） | Dorm RoofTrim AABB 高 0.6、板顶 12.3-0.3+0.6=12.6；`ParapetCap_Dorm_F.Position.Y=13.33`，+0.03=13.36 > 12.6 ✓；Canteen 板顶 4.8 < 5.56 ✓ |
| `devtools/Audit/SceneWiringAudit.cs:3494-3499` | — | 新增私有 helper `MeshWorldAabb(MeshInstance3D?)` | 供 AUD-284/286 用 |
| `devtools/P1aSelfTest.cs:6301-6310`（复验#6 节点在位） | `dormFloor.Mesh is BoxMesh` / `teachFloor.Mesh is BoxMesh` | `Mesh != null` 且 `Mesh.GetAabb().Size` == (19.4,0.1,11.4) / (23.4,0.1,11.4)（±0.01） | 两件实测 AABB 精确匹配；顶面 y=0.01 断言保留 |
| `devtools/P1aSelfTest.cs:6330-6337`（复验#6 材质） | 仅 `Dorm1FFloor` 在 `GeometryKit.TexturedMaterials` 且为 Terrazzo + 共享材质 | 保留并加 `IsTerrazzoFloor(dormFloor,"Dorm1FFloor")`（校验共享 + Terrazzo + AlbedoColor 0.92/0.90/0.86），新增一条 `IsTerrazzoFloor(teachFloor,"Teach1FFloor")` | 两件均通过；P1a checks 1331→1332 |
| `devtools/P1aSelfTest.cs:6373-6392`（`FloorTop` / `FloorCovers`） | 读 `floor.Mesh is BoxMesh box` 的 `box.Size` | 读 `Mesh.GetAabb()`：`FloorTop = GlobalPosition.Y + aabb.Position.Y + aabb.Size.Y`；`FloorCovers` 用世界 AABB 足迹（±0.01 容差）；复验#7 四处楼板检查经同一 helper 自动切到 AABB 口径（判据未放宽） | 2F 四块楼板 4 个覆盖点 + 板面 3.0 + `IsTerrazzoFloor("Dorm2F_Slab_*_Mat")` 全过 |
| `devtools/P1aSelfTest.cs` 复验#7 与 DORM2F_WALK（原行号附近） | 不变 | 未改判据；真模件节点名/直接路径/前缀/`Dorm2F_Slab_E_Body`/`Dorm2F_StairRamp` 保持，真实物理走点 4/4 | `DORM2F_WALK waypoints=4/4 fell=False max_y=3.85` |

## 6. 截图对比（before / after）

> 出图均为仓库既有 GUI 门控（`--p2w-shot` / `--p1h-hall` / `--p1final-shot` / `--p1t-teach` / `--p1g-shot` / `--p1s27-shot`）。
> 输出全部归档在 `reports/archive/blender-migration/b1/before/`、`.../b1/after/`（另有 1100px JPEG 预览 `.../b1/view/`；该目录被 `.gitignore` 的 `reports/**/*.png` 忽略，仅本机留证）。
> 会覆盖已入库图片的三个门控（`--p1final-shot` 的 `final/s18-*.png`、`--p1g-shot` 的 `p1g-g*.png`、`--p1s27-shot` 的 `s27-*.png`）均已先备份到 `b1/before/`、新图复制到 `b1/after/` 后用 `git checkout --` 还原，`git status` 确认已入库图片零改动。

| 视角 | before | after | 检查结论 |
|---|---|---|---|
| 宿舍南立面（09:00，`--p1final-shot` 机位 (22,0.2,-70) yaw0 pitch0.10） | `b1/before/s18-dorm-0900.png` | `b1/after/s18-dorm-0900.png` | 与旧代码外壳像素级观感一致（同墙平面/同 shader），20 樘窗 / 石材门套 / 雨棚 / 女儿墙贴合，无浮空/漏缝/z-fighting |
| 宿舍正立面 + 入口近景（`--p2w-shot`） | `b1/before/p2w-npc-dormfront-screenshot.png`、`p2w-dorm-entry-closeup-screenshot.png` | `b1/after/…同名` | 门洞/门框/台阶/线槽/管件与墙面贴合；窗模块背唇嵌入墙面 1–3cm，无共面闪烁 |
| 宿舍屋顶（`--p1s27-shot`，俯视女儿墙+屋顶水箱） | `b1/before/s27-dorm-roof-0900.png` | `b1/after/s27-dorm-roof-0900.png` | 新屋面板顶 y=12.6 与女儿墙底齐平、屋面无破面/悬空；檐口线在女儿墙外侧可见 |
| 全校鸟瞰（`--p1final-shot` 15:00） | `b1/before/s18-aerial-1500.png` | `b1/after/s18-aerial-1500.png` | 宿舍体量/屋面/女儿墙与周边关系正常 |
| 1F 门厅隔墙/信箱/消防栓 + 1F 地板（`--p1h-hall` h4，09:28） | `b1/before/p1h-h4-hall-props-0928.png` | `b1/after/p1h-h4-hall-props-0928.png` | `Dorm1F_Floor` 真模地板：2m 拼缝 + 0.12m 收边，贴墙无缝隙/无 z-fighting；隔墙门洞上方墙体完整无漏光 |
| 2F 走廊/楼板（`--p1h-hall` h2；`--p2w-shot` corridor） | `b1/before/p1h-h2-corridor-board-0922.png`、`p2w-dorm-2f-corridor-closeup.png` | `b1/after/…同名` | 2F 楼板（E/S/N/W）拼缝/收边可见，走廊与 203/水房地面连续，无缺口；楼板与踢脚/门套贴合 |
| 2F 楼梯/栏杆（`--p2w-shot` vestibule 从 1F 前室看 2F 梯段；`--p1h-hall` h3 从 2F 看梯井） | `b1/before/p2w-dorm-vestibule-closeup.png`、`p1h-h3-stair-rails-1500.png` | `b1/after/…同名` | 11 级实心踏步 + 悬挑圆鼻踏板 + 防滑条；双侧栏板/扶手位置不变；梯顶与 2F 板边衔接正常（原代码即有的 2.75→2.8 5cm 竖缝观感未变，见 §8） |
| 水房/203 房内楼板（`--p2w-shot` water/room203） | `b1/before/p2w-dorm-water-room-closeup.png`、`p2w-dorm-room203-closeup.png` | `b1/after/…同名` | 2F 水磨石楼板/分格缝正常，墙脚无缝、门套/盥洗台无穿模 |
| 教学楼 1F 门厅/走廊地板（`--p1t-teach`） | `b1/before/s10-hall-interior-0900.png`、`s10-corridor-interior-0900.png` | `b1/after/…同名` | `Teach1F_Floor` 真模地板可见，与世界尺度水磨石拼缝一致，无浮空/破面 |
| 教室地板（`--p1g-shot` g1/g4 等） | `b1/before/p1g-g1-door-0910.png`、`p1g-g4-window-1200.png` | `b1/after/p1g-g1-door-0910.png`、`p1g-g4-window-1200.png`（+g2/g3/g5） | 课桌下地板水磨石纹理/拼缝正常，无丢失材质、无 z-fighting |

**检查结论**：未发现悬空、穿模、漏光、z-fighting、材质丢失（全件 `MaterialOverride` 走 `GeometryKit.IsSharedMaterial` 共享缓存，AUD-541/706 通过）。`dorm_window_real.glb` 20 樘窗保持贴墙安装：真模壳未开窗洞——窗模块自身是封闭环+不透明玻璃（主框环局部 z -0.02..0.085、玻璃 z≈0.066），且 2F 上层窗（y=6.4，洞高 1.4 → 5.7..7.1）若开 0.3m 厚真洞会切进 3F 南侧楼板（y 5.8..6.0 贴 z=-79.3 内墙面）并暴露未建模室内；保持实墙平面 z=-79.0 / x=6.0 / x=26.0 精确不动，窗框背唇嵌入 1–3cm，无共面、无浮空、无缝隙（截图核验）。

## 7. 性能（`--p22-perf`，同机 A/B）

| 项 | before（HEAD `634a3d8` 几何，同机复测） | after（B1 真模） | 变化 |
|---|---|---|---|
| `P22_PERF frame_ms` | 28.34 ms | 25.29 ms | 同机噪声范围（段序去漂移残差 ±0.48ms；单次测量，不作为提速结论） |
| `lows` | avg 28.34 / p1 31.05 / worst 31.05 ms | avg 25.29 / p1 33.56 / worst 33.56 ms | 噪声 |
| `dc` | 676 | **676** | **0**（1 个 MeshInstance 换 1 个；删 1 个不可见 StairRampVis、增 1 个 RoofTrim 真模件，净持平） |
| `prim` | 1,272,820 | **1,286,314** | **+13,494（+1.06%）**：真模 16,280 tris 替换代码盒 ~360 tris（含场景裁剪） |
| `vram_mb` | 1749 | **1750** | +1 MB（无新增贴图，仅网格缓冲；`--no-tex` + 共享材质） |
| 去漂移 A/B | slope −0.310 ms/段，delta +0.96 ms | slope +0.518 ms/段，delta +0.92 ms | 探针 8 段交替（预热 60 帧后）运行正常 |

日志：`reports/archive/blender-migration/b1/p22-perf-before.log`、`b1/p22-perf-after.log`。基准参照（B0 文档）：`README.md:19` ART-01 后参考 17.96/18.26ms、dc 557、prim 1,134,034、VRAM 1797MB（不同提交/桌面环境，仅参考）。

## 8. 遗留风险与备注

1. **AUD-731 的节点原点口径**：`DormitoryBuilding` 节点 `Position` 保持 (0,0,0)（与改前一致：mesh 顶点即世界坐标），局部 mesh AABB=(6,0,-91)+(20,12,12)，`GlobalPosition + AABB` = x[6,26] y[0,12] z[-91,-79]；`BuildingWithDoor` 的 basePos 仍为 (16,0,-85)。未改碰撞/未伪造 AABB，AUD-731 净空判据通过。
2. **`StairRampVis` 已删除**：B0 已归 `visible_model` 且注释建议随楼梯资产化清理；全仓 grep 仅剩注释，P1a/AUD 无引用；`Dorm2F_StairRamp` 碰撞保留。
3. **2F 梯顶既有 5cm 竖缝**：旧代码 Step_11 顶 2.75、2F 板底 2.8，两者在 x=12.68 之间原有 5cm 未封闭（碰撞由斜面连续承担，只影响视觉）；本批按「与旧盒 AABB 逐值一致（Step_11 顶=2.75）」保留原口径，未私自加件。如果观感需要，可后续在 `Step_11` 后加一块不参与 AABB 判定的封板（需同步改 AUD-283 口径）。
4. **楼板接缝处倒角 V 槽**：相邻真模楼板各自倒角，在板缝处形成浅 V 槽（读作分格缝），槽底存在两板接触面共面（被板体遮挡、截图中未见闪烁）；如后续出现角度相关问题，可把接触侧边改为不参与倒角。
5. **窗洞**：20 樘窗仍贴墙安装（理由见 §6）；若后续 B2/B5 要做真窗洞，须同时给 `dorm_window_real.glb` 补内洞口收边/内框，并避开 3F 南侧楼板边缘与室内未建模区。
6. **3F/4F 步梯与 2F 步梯观感差异**：2F 沿用实心踏步体（与原代码轮廓/碰撞口径一致），3F/4F 为 S56 薄踏板（`dorm_stair_flight.glb`）；未改 S56 资产。两者颜色同走 `DormStair`/HouseAtlas 分区，未在本批扩范围统一。
7. **性能为单次桌面 A/B**（`--p22-perf`，预热 60 帧 + 8 段交替去漂移）；未做真机（移动端）Thermal 复测（B0 归非本批）。`dc` 持平、`prim +1.06%`、`vram +1MB` 在容差内。
8. **可重现命令**（Blender 5.3）：
   ```powershell
   & "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup `
       -P art\tools\build_dorm_shell_s57.py -- --out art\src\dorm\dorm_shell_real_s57.blend
   & "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b art\src\dorm\dorm_shell_real_s57.blend `
       -P art\tools\export_kit.py -- --out assets\art\models\dorm `
       --only dorm_shell_real_s57,dorm_floor_stairs_real_s57 --no-tex
   ```