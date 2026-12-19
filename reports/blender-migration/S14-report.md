# S14 · 植被 Blender 化 + 集成 报告

> 批次：S14（对应派工单 `prompts/S14-vegetation.md`）。
> 口径：**视觉几何一律 Blender 建 GLB，代码只做碰撞/语义/合批**。
> 结论：**S14 验收通过**。四门禁全绿，十件 GLB 已建已导已集成，四机位取证成立。
> 返工轮次：3 轮（叶材质全挂成树皮 / 树冠像大纸花 / 景石成"绿饼"+两处机位拍空）。

## 一、产出

| 类别 | 内容 | 数量/量级 |
|---|---|---|
| 模型 | `assets/art/models/veg/*.glb` | 10 件，合计 **7,524 三角面** |
| 源头 | `art/src/veg/veg.blend`、`art/tools/build_veg.py`、`art/tools/export_veg.py` | 全部可重跑 |
| 集成 | `src/CampusSpike.cs`：`VegAssetDir`、`InstantiateVegAsset`、`ApplyVegSurfaceMaterials`、`LoadVegMesh`、`VegBark/VegLeaves/VegPineLeaves`，重写 `BuildTree`/`BuildCc0Nature`/`BuildCc0Pines`/`BuildCc0Rocks`，花/草改读 glb；删 `BuildFlowerCardMesh`/`AddFlowerQuad`/`AddFlowerVertex`/`BuildGrassTuftMesh`/`AddGrassVertex` | 约 330 行新/改 |
| 审计 | `src/Cc0SurfaceTextures.cs` 增 `Def.Retired`；`src/Audit/SceneWiringAudit.cs` AUD-402/551/552 对 Retired 项只核磁盘账 | 2 处 |
| 取证 | `src/P1SiteShot.cs` 增 `--p1veg-shot` | 4 机位 / 4 张 1920×1080 |

面数 / 包围盒（`reports/_probe_vegab.gd` 实测，pivot＝根部地面点）：

```
veg_tree_campus_a 1554 tri  x -2.229…2.360  y -0.011…6.801  z -2.238…1.969   2 surface
veg_tree_campus_b 1454 tri  x -2.889…2.927  y -0.004…7.521  z -3.039…2.934   2 surface
veg_tree_pine      172 tri  x -2.546…2.522  y -0.006…6.850  z -2.573…2.588   2 surface
veg_tree_dead      220 tri  x -1.506…1.276  y -0.011…5.401  z -1.263…1.346   1 surface
veg_tree_bush      310 tri  x -0.660…0.646  y -0.010…0.987  z -0.563…0.639   2 surface
veg_rock_a         320 tri  x -0.467…0.510  y  0.000…0.545  z -0.584…0.532   1 surface
veg_rock_b         320 tri  x -0.352…0.386  y  0.000…0.481  z -0.469…0.425   1 surface
veg_rock_c         320 tri  x -0.307…0.334  y  0.000…0.377  z -0.367…0.331   1 surface
veg_flower_card      6 tri  x -0.285…0.201  y  0.000…0.543  z -0.218…0.232   1 surface
veg_grass_tuft       72 tri  x -0.137…0.178  y  0.000…0.400  z -0.164…0.143   1 surface
```

## 二、贴图：复用 CC0 nature，不新造 veg_atlas（关键取舍）

新造 atlas 会把三条审计打红：AUD-719 判 `Cc0_Nature` 叶材质**名含 "Leaves" + AlphaScissor**、AUD-721 判松树皮**必须带 NormalTexture**、AUD-722 判石/草/花材质**指向指定 CC0 贴图**。所以几何 100% 本批新造、贴图按族复用：

| 用途 | 贴图 | 尺寸 |
|---|---|---|
| 活树/枯树树皮 | `Bark_NormalTree.png` + `_Normal`、`Bark_DeadTree.png` + `_Normal` | 2048² |
| 阔叶叶卡（香樟/梧桐/灌木共用） | `Leaves_NormalTree_C.png` | 1024² RGBA 莲座 |
| 松针枝卡 | `Leaf_Pine_C.png` | 2048² |
| 花卡 | `Flowers.png` | 1008×981 |
| 草叶 | `Grass.png`（四条色带 u=0.030/0.085/0.140/0.196） | 512² |
| 景石 | `PathRocks_Diffuse.png`（单块石头窗口） | 1024² |

`Leaves_TwistedTree_C.png` 是**红叶**，C# 侧冷绿 AlbedoColor 乘上去会发褐，故 B 型树也用绿色莲座图，靠**主干直/弯 + 冠幅宽/窄 + tint 深浅**区分香樟与梧桐。

### `Retired` 机制

`BuildTree` 从"圆柱 + 4 球"换成 glb 后，`AC_Bark004_Diffuse.jpg` 失去最后使用者（原 `TreeBark` 材质随之消失）。AUD-402/552 原本要求"6 张 CC0 贴图全部在盘且**真的被用**"，S14 给 `Cc0SurfaceTextures.Def` 加了 `Retired` 字段，把 `Bark004` 标退休：**只核磁盘账/import 规格，跳过材质与使用项**。审计仍 211 项、0 failures。

## 三、批次一的真 bug：叶材质全挂成树皮

出图首版 `s14-avenue-north` 里近景树整棵渲成"棕色木板卡片"。`reports/_probe_vegrt.gd` 读运行期 `Vis_Tree_00/01/03`：两个 surface 全是 `VegBarkLive`、albedo 全是 `Bark_NormalTree.png`；而 `_probe_vegmat.gd` 离线读 glb 明明拿到 `["veg_bark","veg_leaf"]`。

根因不是判名写错，是**判名不幂等**：同一个 glb 的 `Mesh` 资源在所有实例间共享，第一个实例把 surface1 换成 `VegLeavesCamphor` 之后，第二个实例进来读到的是"已替换后的名字"，而 `Contains("leaf")` 匹配不到 `Leaves`（`leave` ≠ `leaf`）→ 落回 bark，并把共享 Mesh 的 surface1 一起改坏，后面全传染。

修法（`ApplyVegSurfaceMaterials`）：先认 bark，再认 `leaf`/`leaves`/`flower`/`grass`，对"原始 glTF 名"和"替换后名"都成立且幂等。修完运行期实测：`Vis_Tree_00 surf1 = VegLeavesCamphor / Leaves_NormalTree_C.png`、`Vis_Tree_01 surf1 = VegLeavesPlane`（tint 0.50/0.58/0.37）。

> 教训：任何"按资源名判类型"的映射，只要目标是共享资源，就必须假设自己会被重复执行。

## 四、批次二：树冠从"大纸花"改成真树冠

首版每团 4~15 张、`size_mul` 0.60~0.72（6 m 树单卡近 2 m）。莲座图是 10 片大叶，摊到 2 m 卡上单叶 ≈0.5 m，出图是几张大纸花。二改：

- 单卡 `size_mul` 0.15（香樟）/0.18（梧桐）/0.20（灌木），单叶 ≈0.15~0.18 m；
- 每团张数 ×7（`clump()` 里 `count × 7.0`），冠内互相压边；
- 叶材质加 `BacklightEnabled`（香樟 0.30/0.34/0.20、松 0.26/0.32/0.20）+ tint 提亮，背光面不再黑成剪影；
- 面数代价：campus_a 486→1554、campus_b 386→1454、bush 70→310，全场景植被仍在 3 万三角面内。

## 五、景石与草花

- 景石：首版按球面 UV 铺满整张 `PathRocks_Diffuse`——那是"石板 + 缝隙草"拼块，铺满等于把草区也贴上石头，出图三块**绿饼**。二改只取图里一块石头（uv_center A=(0.60,0.43)/B=(0.44,0.63)/C=(0.33,0.86)，窗口 0.13）→ 石面灰岩、边缘带一点草痕；同时压扁系数 0.62→0.76、C# `sy` 0.55→0.74，不再是薄饼。
- 石批仍是 3 个 MultiMesh（`Cc0_RockBatch_A/B/C`，每批 8 实例、共 24，材质 `Cc0PathRock`）——AUD-722 的"24 实例 + 指向 PathRocks_Diffuse.png"不变。
- 草：`veg_grass_tuft` 从 16 片加到 24 片、叶高 0.24~0.40；实例数与落位不动（110）。
- 花：3 张交叉卡（0.50/0.42/0.34，高低错落），仍 3 批 × 12 = 36，UV 变体口径不变。

## 六、树种映射与落位对账（数量/落位全不变）

| 源仓件 | 现资产 | 落位 | 说明 |
|---|---|---|---|
| `CommonTree_1` ×2 | `veg_tree_campus_a` | (-26,-88) 7.0 / (11.5,-60) 6.4 | 香樟型，按 `Height / AABB 高` 定比例 |
| `TwistedTree_1` ×2 | `veg_tree_campus_b` | (-30,-118) 8.0 / (30,-100) 7.2 | 梧桐型 |
| `DeadTree_1` ×1 | `veg_tree_dead` | (-52,-84) 5.6 | 1 surface |
| `Bush_Common` ×2 | `veg_tree_bush` | (6.2,-27.5) 1.5 / (-24,-84) 1.35 | 叶卡夹平到 z≥0 |
| `Pine_1` ×3 | `veg_tree_pine` | (-38,-100) 7.8 / (36,-112) 8.6 / (42,-64) 7.2 | 6 层放射枝卡 |
| 代码树 `Vis_Tree_*` ×10 | campus_a/b | 原位不变 | `TreeLeafMid`→梧桐，其余→香樟；yaw=`x*7.3+z*3.1`；保留 `TrunkBody` 0.3×2.2×0.3 @ y1.1 |

`BuildCampusTrees`/`BuildTree` 的"圆柱 + 4 个球"代码路径已删，`BuildFlowerCardMesh`/`BuildGrassTuftMesh` 等 5 个建网格函数一并删除；`AddFoliageBatch` 的 MultiMesh 批（花 3 批、草 110）原样保留。

## 七、AUD-719 贴地与叶卡夹平

灌木团心在 0.48~0.72 m、卡半径最大 0.52 m，随机 pitch 会把卡角兜到地面以下，审计报"贴地 5/7、Cc0_Bush_00 底部 y=-0.183"。修法在 `build_veg.py` 的 `card()`：所有卡顶点 `z = max(0, z)` 夹平——视觉上等于叶贴着地面长，审计的 ±5 cm 贴地判据同时满足。

## 八、取证（`--p1veg-shot`，09:00，cam=player 上方 1.45）

| 机位 | 位置 / yaw / pitch | 文件 | dc |
|---|---|---|---|
| V1 主路林荫道北望 | (4.2, -6) / -6° / 0.05 | `s14-avenue-north-0900.png` | 1560 |
| V2 主路南望（校门） | (1.0, -28) / 184° / 0.04 | `s14-avenue-south-0900.png` | 850 |
| V3 教学楼前近景（Vis_Tree_00） | (-7, -6) / 51.4° / 0.18 | `s14-tree-closeup-0900.png` | 1235 |
| V4 食堂东侧（Vis_Tree_03） | (32, -52.5) / 159° / 0.18 | `s14-canteen-tree-0900.png` | 1756 |

V2 首版落在 (4.2,-32) 被停车场车头挡住、V4 首版 (23,-38.5) 直接顶在食堂北墙上（整幅是墙），已按上表重摆。

## 九、门禁

```
dotnet build DormitoryNotesGodot.csproj       → 0 error / 36 warning
dotnet test  tests\DormitoryNotesGodot.Tests  → 605 通过 / 0 失败
Godot --path . --headless                     → SPIKE_PASS built=1967 waypoints=5 walked=101.4m time=15.7s on_floor=True
                                              → P1A_PASS checks=1094
Godot --path . --headless -- --audit          → SCENE_AUDIT_PASS checks=211 na=1 failures=0 groups=48/48 unimplemented=0
```

跑前清 `%APPDATA%\Godot\app_userdata\DormitoryNotes\p2i-modal-save\*`（否则 P1a 的 `P2i-2b` 假红）。

## 十、遗留（不做，交后续批次）

1. `TreeKitV2` 14 实例（6 梧桐 / 3 松 / 4 灌木 / 1 枯树）仍是 CC0 v2 glb + `TreeLeaf` 风摆 shader，与新 veg kit 并存；近景同框时 v2 的叶卡偏大偏黑 → S18 统一到 veg kit（要连 AUD-541 静态合批口径一起改）。
2. 松树只有 172 tri、6 层枝卡，远看偏"窄柱"；未进四机位，未细调。
3. 花卡近看仍是"纸花"（3 张平面交叉），远看成立；若要立体花头需另建 8~12 tri 的低模花。
4. 草簇沿百米路每 ~2 m 一撮，是原落位口径；铺满需 S15 场地/绿化带一起做。
5. `PathRocks_Diffuse` 单石窗口在球面 UV 的接缝处仍有一条纵向断线，远看不显。
6. 郁闭度/单叶尺寸已按"单叶 0.15~0.18 m"定稿，若用户仍觉稀，只需调 `clump()` 的 7.0 与 `size_mul`，重跑三步（build_veg → export_veg → `--import`）。

## 十一、可重跑命令

```powershell
$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"; $env:PATH="$env:DOTNET_ROOT;$env:PATH"
$blender = "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"
& $blender -b --factory-startup -P art/tools/build_veg.py -- `
    --out "C:\Users\<user>\repo\DormitoryNotes\art\src\veg\veg.blend" `
    --textures "C:\Users\<user>\repo\DormitoryNotes\assets\art\models\nature"
& $blender -b "C:\Users\<user>\repo\DormitoryNotes\art\src\veg\veg.blend" -P art/tools/export_veg.py -- `
    --out "C:\Users\<user>\repo\DormitoryNotes\assets\art\models\veg" --tex-max 512
dotnet build DormitoryNotesGodot.csproj
& $godot --path . --headless --import
& $godot --path . -- --p1veg-shot
```

> `build_veg.py --out/--textures` **必须传绝对路径**，否则 Blender 按 `C:\` 解析；导出会顺带在 veg 目录生成同名贴图副本 + `.colliders.json`（36 字节空表），属正常产物。
