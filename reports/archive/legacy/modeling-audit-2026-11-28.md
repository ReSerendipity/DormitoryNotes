# 建模资产审查（2026-11-28）

> 触发：教室样板间五机位图"粗糙简陋"；定调——**此后所有建模必须走 Blender，代码不再拼视觉几何**。
> 本文只做盘点与迁移口径，不含改造实现。数字口径：`git ls-files` 实测 + 源码逐函数统计 + `SPIKE_PASS built=`。

## 0. 一句话结论

全场景 **1979 个运行期 mesh 里，只有 7 个 GLB / 20 个 FBX 是资产**（玩家头像、校门、主楼、12 款学生、5 种树），
其余全部由 `GeometryKit.Box` 在代码里拼出来——**436 处调用点**（401 次 `Box` + 35 次 `StaticBox`），
外加 `ArrayMesh`/`SurfaceTool` 自建三角面（墙体、花卡、草簇、校服 ribbon）。
贴图侧 11 张表面材质里 **10 张是代码生成的 512² 噪声**，只有 `T_Terrazzo` 一张有 Blender PNG 覆盖。
仓库 **0 个 `.blend`**，现有 GLB 无法复现、无法改。

## 1. 已经是资产的部分（保留，不动）

| 类别 | 文件 | 数量 | 来源 |
|---|---|---|---|
| 玩家头像 | `assets/art/ai_avatar_v2_{uni,walk,texwalk}.glb`、`avatar_ai.glb`、`avatar_mvp.glb` | 5 | Blender（Tripo 基座 + 绑定） |
| 校门 | `assets/art/gate_campus.glb` | 1 | Blender（含布尔刻字），P22 样板 |
| 主楼 | `assets/art/mainblock_campus.glb` | 1 | Blender，**当前未挂载**（`BuildMainBlock` 保留待用） |
| 学生 NPC | `assets/art/models/students/character-{a,b,d,e,f,g,j,k,m,o,q,r}.fbx` | 12 | Kenney Blocky（第三方，非本仓 Blender） |
| 植被 | `assets/art/models/nature/{CommonTree_1,Pine_1,DeadTree_1,TwistedTree_1,Bush_Common}.fbx` | 5 | CC0 外部包 |

注意两点：学生是第三方 FBX，**不是我们自己的 Blender 资产**；校服靠运行期重建 `ArrayMesh` 第 4 个 surface 做裤侧白条（`src/NPC/UniformVariants.cs`），属于"代码建模贴在资产上"，按新规也要废掉。

## 2. 代码生成的清单（要迁的）

调用点计数是"源码里 `GeometryKit.Box(` 出现次数"，实际 mesh 数更多（`Building()`/`Pillar()`/`Lamp()` 这类 helper 一次调用出多件）。

| # | 区域 | 生成函数（文件:行） | 手法 | 调用点 | 优先级 |
|---|---|---|---|---|---|
| 1 | 教学楼外壳/门厅/走廊/教室隔墙 | `BuildingWithDoor` CampusSpike.cs:5434、`AddFrontWallSpan`:6178、`AddBoxTris`:6146 | ArrayMesh 三角面自建，**视觉与碰撞同一组面** | 0（全自建） | P1 |
| 2 | 立面窗阵 | `BuildFacadeWindows`:4596 + `AddWindowBatch`:4810 | MultiMesh 三批：玻璃 109 / 框 666 / 台 111 | 2 | P1 |
| 3 | 立面装饰（压梁/腰线/檐口/壁柱/钟/空调） | `BuildFacadeTrim`:2248、`BuildTeachingFacadeProps`:4957、`BuildFacadeEquipment`:4843 | 直角盒拼条 | 32+53+2 | P2 |
| 4 | **教室样板间（全间）** | `src/World/ClassroomPilot.cs`（62 Box + 3 StaticBox，`BuiltCount += 106`） | 桌/椅/讲台/黑板/柜/门/窗/灯全是盒 | 65 | **P0** |
| 5 | 宿舍 203 | `BuildDormRoom203`:5740 | 床/柜/桌/椅盒拼 | 40+11 | P1 |
| 6 | 水房 | `BuildDormWaterRoom`:5993 | 水池/龙头/管 | 18+5 | P1 |
| 7 | 宿舍公共区/一层室内 | `BuildDormInterior`:5566、`BuildGroundFloorInterior`:5707 | 盒拼 | 10+5 / 2 | P1 |
| 8 | 图书馆 | `BuildLibrary`:3792 | 盒拼（书架/台/窗） | 23 | P2 |
| 9 | 校门剩余件 | `BuildSchoolGate`:4124、`BuildGateLamps`:4180、`BuildGateApron`:4212 | GLB 之外的门柱/坡道/灯 | 10+2+3 | P2 |
| 10 | 门卫室 | `BuildGatehouse`:3480 | 盒拼 | 10 | P2 |
| 11 | 食堂窗口 | `BuildCanteenWindow`:1076 | 盒拼 | 5 | P2 |
| 12 | 长椅/垃圾桶/旗杆 | `BuildBenches`:1145、`BuildTrashCans`:1204、`BuildFlagpole`:1240 | 盒拼（长椅 8 条板+2 腿） | 8+1 / 5+1 / 2 | **P0**（小件性价比最高） |
| 13 | 路灯/电线杆/电线 | `BuildLightingProps`:2107 + `Lamp`:6245、`BuildUtilityPoles`:2660 + `AddWireSegment`:2704 | 盒 + 圆柱 + 线段 | 4(+3/盏) / 0 | P2 |
| 14 | 场地：地面/路/广场/湖/湿地/操场/停车场/围墙/标线 | `BuildCampus`:452、`BuildOutsideRing`:2480、`BuildPerimeterWalls`:3944+`AddWallSegment`:4000、`BuildPlazaTerrazzo`:2727、`BuildLake`:2762、`BuildWetForecourt`:3571、`BuildPlayground`:3648、`BuildParkingLot`:3728、`BuildRoadMarkings`:4522、`BuildRoadWeathering`:4550 | 薄盒 + 大平面 + 程序化贴图 | 11+2 / 9 / 3+1 / 0 / 5 / 5 / 11 / 11 / 2 / 1 | P3 |
| 15 | 植被 | `BuildCampusTrees`→`BuildTree`:3427（代码树干+冠）、`BuildCc0Nature`:2943（FBX）、`BuildCc0Pines/Rocks/Flowers/Grass`、`BuildFlowerCardMesh`:3341、`BuildGrassTuftMesh`:3377 | FBX + ArrayMesh 卡片 + MultiMesh | 2/棵 | P2 |
| 16 | 学生 NPC 校服 | `src/NPC/UniformVariants.cs`（6 处 ArrayMesh） | 运行期重建 surf 4 做 ribbon | — | P1 |
| 17 | 场景内容件 | `BuildSceneContent`:1346、`BuildEnvironmentClues`:56、`BuildErrandSources`:779 | 盒拼（车辆/宣传栏/单杠/电池） | 21+1 | P2 |

辅助但必须一起改的：`src/GeometryKit.cs`（`Solid` 只给 albedo、`Box` 造 6 面直角盒）、`src/SurfaceTextures.cs`（11 张程序化，1 张覆盖）、`src/VisualMeshBatcher.cs`（合批，资产化后仍要能用）。

## 3. 贴图与材质现状

- `SurfaceTextures`：11 张 `512×512` 运行期噪声（Terrazzo/Plaster/GreenPaint/Cement/Wood/IronPaint/Water/Grass/Asphalt/WindowGlass/Dirt），固定种子、四方连续、**不落盘**。
- 覆盖机制已存在但只用了 1 张：`FileOverrides = { "T_Terrazzo": "res://assets/art/surfaces/GEN_Terrazzo_512.png" }`。
- `GeometryKit.Solid(name,color)` = 仅 `AlbedoColor`，粗糙度默认、无金属/法线；共享实例（AUD-541 强制）。
- 结果：木/铁/布同一个"漫反射塑料"响应，倒角为零，接触阴影被 SSAO 半径 1.2m 稀释——这就是图上"简陋"的三个直接来源。

## 4. 迁移硬约束（先定死，免得返工）

1. **源文件入库**：`art/src/<category>/<name>.blend` 必须进仓（现 0 个），导出脚本 `art/tools/export_<category>.py` 一并入库；只进 GLB 视为不可交付。
2. **单位与朝向**：Blender 1 unit = 1 m；导出 glTF `+Y up`；pivot 统一在**底面中心**、正面朝 `-Z`；**禁止非均匀缩放**——现教学楼靠 `_teachingScaleRoot` 拉 1.25×，资产化时在 Blender 内建实际尺寸，缩放根撤掉。
3. **材质**：glTF PBR 一套（albedo/normal/roughness/metallic/AO），单件 ≤2 个材质槽，材质实例共享（AUD-541 不许逐实例克隆）；贴图 1K–2K，按 trim sheet 组织。
4. **碰撞**：视觉换 GLB，**碰撞仍由代码生成**（包围盒/凸包表驱动 `StaticBody3D`），不用 trimesh——性能与审计计数都稳。
5. **合批**：桌椅/窗/栏杆这类重复件走 MultiMesh，资产必须"单 mesh + 单材质"；做不到就不合批，不许偷偷逐件克隆材质。
6. **审计同步**：AUD 的计数判据（如 AUD-707 玻璃 109/框 666/台 111、AUD-501 门卫 6 名）在对应批次里按实测改口径并在文案写实测值，不允许 skip 或放宽。
7. **面数预算**：桌椅 ≤1.5k tris/件、门窗 ≤2k、建筑单体 ≤40k；教室整间 draw call ≤60（当前合批后 2 draw 的桌椅不能退化）。

## 5. 分批计划

| 批次 | 范围 | 产出 | 验收 |
|---|---|---|---|
| **P0** | 教室八件套（课桌/椅/讲台/黑板/柜/门/窗/吊灯）+ 长椅/垃圾桶/旗杆 | `art/src/classroom/*.blend` + GLB | 五机位重渲对比；面数/draw 报表 |
| P1 | 宿舍 203 / 水房 / 门厅走廊 / 学生校服（废 ribbon，Blender 建制服） | 室内套件 + 角色换装 | 203 房四机位 + NPC 行走图 |
| P2 | 教学楼外壳与立面构件 / 图书馆 / 食堂 / 门卫 / 校门剩余 / 植被 | 建筑单体 GLB + 立面模块 | 教学楼正视/侧视 + 性能复跑 |
| P3 | 场地与市政（地面/路/围墙/湖/操场/停车场/电线杆） | 地形与道路模块 | 全场景鸟瞰 + 真机帧率 |

先做 P0 的理由：教室是刚立的样板间、判据最全（1091 条自检、五机位、窗洞射线、行走），换资产能立刻用同一套门禁量出"提升多少"，而且不牵动全校审计。

## 6. 数字附录

- 资产：`.glb` 7、`.fbx` 20、`.png` 34、`.jpg` 18、`.blend` **0**（`git ls-files`，不含 `.import`）。
- 代码：222 个 `.cs`；`GeometryKit.Box(` 401 处、`StaticBox(` 35 处；`new BoxMesh/CylinderMesh/SphereMesh/PrismMesh/PlaneMesh/QuadMesh` 51 处；`ArrayMesh/SurfaceTool` 21 处。
- 运行期：`SPIKE_PASS built=1979`（Batches 后 mesh 实例数）。
- 贴图：程序化 11 张，磁盘覆盖 1 张。
