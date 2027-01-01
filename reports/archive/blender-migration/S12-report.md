# S12 · 图书馆 Blender 化 + 集成 报告

> 批次：S12（= 上游 S12a 建模 / S12b 资产收口 + 本批集成与取证）。
> 口径：视觉几何一律 Blender 建 GLB，代码只做碰撞/语义/合批。
> 结论：**S12 验收通过**。四门禁全绿，三张取证图成立，落位冲突已解决。

## 一、产出

| 类别 | 内容 | 数量/量级 |
|---|---|---|
| 模型 | `assets/art/models/lib/*.glb` | 19 件，合计 **12,800 三角面**（最大 `lib_shelf_double` 1,720） |
| 贴图 | `assets/art/textures/lib/lib_{trim,orm,normal}.png` | 2K atlas，六区（wood/book/steel/shade/concrete/roofdark） |
| 源头 | `art/src/lib/lib.blend`、`art/tools/{build_lib,export_lib,gen_lib_textures}.py` | 可重跑 |
| 集成 | `src/CampusSpike.cs` → `BuildLibrary` 全量重写 | 约 4087–4560 行 |

面数清单（供后续批次对标）：

```
lib_shelf_double 1720  lib_shelf_corner 1408  lib_shell_slab 1024  lib_chair_read 960
lib_counter 912  lib_door 912  lib_table_read 824  lib_shelf_single/wall 752×2
lib_window 608  lib_window_frame 584  lib_lamp_desk 468  lib_lamp_pendant 404
lib_shell_east 396  lib_shell_canopy 356  lib_door_frame 324  lib_shell_west 308
lib_shell_north 44  lib_shell_south 44
```

## 二、集成设计：空壳节点 + 全 GLB 视觉

**为什么用 `Node3D` 空壳而不是空 `MeshInstance3D`**：AUD-541 的「应合批集合」按 `MeshInstance3D` 收件，
零面 MeshInstance3D 会被判「非共享材质」造成假红。故审计要的每个名字一律挂 `Node3D`。

保留的审计锚（AUD-619 系列，一个不少）：

- `LibParapet_*` ×4 / `LibCap_*` ×4（AUD-619）
- `DoorLeaf_*` ×2 / `DoorFrame_*` ×3 / `DoorHandle_*` ×2（AUD-619b）
- `Pillar_*` ×2 / `LibWin_*` ×8（AUD-619c）
- `Label3D "LibrarySign"`，`Text=="图书馆"`（AUD-619d）
- 另保留 `Plinth` / `Main` / `Roof` / `LibPipe_*`，维持旧接线与非视觉引用。

新增私有工具：`LibAssetDir`、`InstantiateLibAsset`、`ApplySharedLibMaterial`、`LibCollider`、
`MountLibraryKit`（6 外壳 + 门 + 8 窗）、`MountLibraryInterior`（家具 + 5 盏室内吸顶光）。

**旧实现的一个硬 bug**（本批修掉）：原代码把世界坐标直接塞进已在 `(-40,0,-60)` 的 `lib` 节点，
实测 `Plinth`/`LibWin_*` 落在 `(-80,0.3,-120)` —— 整栋楼被双偏移搬出校园。
现全部子件写**局部坐标**，`lib` 节点自身持世界位。

## 三、落位冲突与西移（本批最大改动）

原落位 `(-40,0,-60)` 与教学楼 M7 系列新增的「左翼」**完全重叠**：

| 物 | 范围 |
|---|---|
| 图书馆（旧） | x −46.5…−32，z −68…−52 |
| 教学左翼 `Wing("L", center=(-34,6.5,-66), width=16, frontZ=-60)` | x −42…−26，z −72…−60 |

证据链：

1. 把整栋 `Library` 隐藏后同机位仍见「白墙 + 两扇 1F 窗 + 灰告示板」→ `reports/_dbg-lib-nolib.png`。
2. `reports/_probe_batch_cloud.gd` 用顶点云定位归属：`TeachingScaleRoot/Vis_TeachFacade/Batch__6|7`
   在 x −41.4…−34、z≈−60 有 672 + 168 个顶点 → 与隐藏后的画面一致。
3. `git show HEAD` 证实左翼已在 HEAD，属**基线**，不是并行未提交批 → **不可回退，图书馆让位**。

候选地块实测（`_probe_sites.gd` / `_probe_sites2.gd`）：

| 候选 | 结果 |
|---|---|
| `(-52,-54)` | 空 ✅ |
| `(34,-60)` / `(34,-44)` / `(44,-44)` | 空，但远离教学区 |
| `(-52,-88)` | 只有 `Cc0_Nature` 植被 |
| `(-52,-102)` | 空，但出校园节奏 |
| `(-40,-44)` | 撞操场跑道（AABB x −52.9…−19.1、z −42.9…−13.1） |

**最终落位 `(-50.5, 0, -54)`**：

- 东墙距左翼西墙 2.4 m（左翼 z≤−60，门所在的 z=−54 处东侧是空草坪，不贴脸）；
- 北缘距操场 3.5 m、西缘距地表边 2.9 m、南距三号楼 6.9 m；
- 门朝 +x，正对教学楼西侧草坪 —— 与源仓「门朝教学楼」同向，语义未变。

`Cx/Cz` 与选址理由已写进代码注释（`CampusSpike.cs:4166`）。

## 四、外立面口径

- 主体：Main 11×9×14（局部），Plinth 12.2×0.6×15.2（y 0…0.6），Roof 12.8×0.6×15.8；
  女儿墙高 0.7 / 厚 0.24，压顶高 0.06 外挑 0.07，落水管 Ø0.08 高 10.05。
- 门：pivot 局部 `(5.5875, 0.3, -1.82)`（世界 −44.9125, 0.3, −55.82），yaw −90，双开（`lib_door` 铰链边在 −X）。
- 窗：8 樘 `lib_window`，局部 x=±5.4（嵌墙，非 S12a 建议的 ±5.56）、y=4.2（底）、
  z = −4.9 / −1.64 / 1.62 / 4.88 —— 只在 2F 开洞（沿用 S12b 洞口表）。
- **楼名匾修正**：原 `(5.9, 5.6, 0)` 离墙 0.4 m 悬空、字宽 1.2 m 撑破 2.1 m 匾；
  改贴墙 `x=5.53`、`y=7.4`（2F 窗顶 6.6 与檐口 9.3 之间的实墙带，原 5.6 正好压在窗带上）、
  `Label3D x=5.57`、`PixelSize 0.0125 → 0.0057`（≈0.55 m 字高，三字 ≈1.65 m，落在 2.1 m 匾内）。

## 五、室内

- 地面标高 **0.6**（基座顶面），与 `lib_shell_slab` 的 `sh_plinth` 对齐。
- 双面书架 x=±1.9，z = −4.8 / −1.6 / 1.0；靠墙书架北墙 z=−6.62；
  借阅台 (4.4,0.6,−5.7)、转角架 (−4.3,0.6,−6.2)；阅览桌 x=±3.6，z=3.2 / 5.6，各配 2 椅 + 台灯。
- 吊灯 6 根，吊杆顶 y=1.92；5 盏 `OmniLight3D` y=2.85，energy 2.8–3.4，range 10–12。

> 「室内看不到天花板 / 能看见 2F 高窗」是**误判**，已排除：
> ① `lib_shell_slab.glb` 在 y≈3.3 处有 28 个面（14 朝上 / 14 朝下），楼板实体存在（`reports/_glb_floor.py`）；
> ② 红/绿标尺方块 + `UnprojectPosition` 投影校准证明渲染与相机一致（`_dbg-lib-marker.png`）；
> ③ 画面里的「云天空」其实是**混凝土吊顶反射天空环境贴图**的错觉，`_dbg-lib-ceiling.png`（pitch 1.4 仰视）确认吊顶在位。

## 六、取证图与机位

`P1LibShot.Shoot()` 原被第三人称相机臂带偏（`P1LIB_CAM` 实测 player(−40.02,0.85,−56.6)、
cam(−39.17,1.30,−53.6)）。按 `P1tTeachS11Shot.Shoot()` 口径改写：`ProbeTeleport` 后
`SetThirdPerson(false)`、隐藏玩家可视子树、等两帧再 `SaveShot`，相机与玩家同点、眼高 1.45。

| 图 | 机位 | draw calls |
|---|---|---|
| `reports/s12-lib-front-0900.png` | (−30.0, 0.2, −44.0) yaw 56° pitch 0.12（距门 18 m） | 551 |
| `reports/s12-lib-interior-0900.png` | (−50.5, 0.62, −50.6) yaw 0° pitch 0.02 | 1020 |
| `reports/s12-lib-interior-back-0900.png` | (−50.5, 0.62, −58.8) yaw 180° pitch 0.03 | 1194 |

外景机位两轮试错：(−37.6,−46.2) yaw 40 太近（门被门廊压、匾不可见）；
(−34.5,−48.5) yaw 62 仍切顶；第三次才收到全楼（门 + 双柱门廊 + 雨篷 + 2F 窗带 + 女儿墙 + 匾 + 基座，
右侧教学楼、左侧红色跑道同框）。

## 七、门禁（本轮实测，worktree 含并行 WO 批改动）

| 门禁 | 结果 |
|---|---|
| `dotnet build DormitoryNotesGodot.csproj` | **0 error** / 36 警告 |
| `dotnet test tests\DormitoryNotesGodot.Tests.csproj` | **605 通过** |
| `--headless`（Spike + P1a） | `SPIKE_PASS built=1951 waypoints=5 walked=101.4m on_floor=True`、`P1A_PASS checks=1094` |
| `--headless -- --audit` | `SCENE_AUDIT_PASS checks=211 na=1 failures=0 groups=48/48` |

两条踩坑记录（写给后续批次）：

1. **`--audit` 必须用 `--` 分隔**：`SceneWiringAudit` 读的是 `OS.GetCmdlineUserArgs()`，
   `--path . --headless --audit` 会落进默认 Spike+P1a 分支，白跑一轮。
2. **P1a 会被脏档污染**：`src/P1aSelfTest.cs:6674` 的 `user://p2i-modal-save` 只建不清，
   上一轮被 kill 的进程留下的 `save_1.json` 会让 `P2i-2b「手动槽 1 为空」` 假红
   （本次 failures=1 即此因）。清掉该目录后复跑 1094 全绿。

`built=1951` 与本轮 worktree 一致；`reports/_m7cg_selftest*.log` 里的 `1979` 是并行 M7/Cg 批的**中间态**，
不构成 S12 基线（本批未回退、也未依赖那批）。

## 八、遗留（未改，等拍板）

1. **1F 无窗**：S12b 洞口表东/西只有 2F 开洞，1F 是大片实墙 —— 图书馆书库少窗说得通，但正立面显得闷。
2. **雨篷底板偏黑**：`lib_shell_canopy` 顶板用 `roofdark`，与外墙对比过强；改 `concrete` 需改
   `build_lib.py` 并重导该件。
3. **墙缘虚线斑点**：`reports/_crop_lib_facade.png` 可见沿墙缘/楼板边缘的虚线状阴影，
   疑共面 z-fighting，可按 S11b 的「外移 2.5 mm」口径再修一轮。
4. S10 遗留 punch list 仍在（走廊无教室门洞/门套、室内墙面用 `teach_trim` 雨痕、门厅斜梁正面空白）。

## 九、旧图对照

`reports/_before/s12-lib-front-0900.png`（机位在教室内部，拍到课桌与后脑勺）、
`reports/_before/s12-lib-interior-0900.png`（错落在教学楼/空地）——
两张均为机位/落位修正前的废图，保留作对照，不进验收。
