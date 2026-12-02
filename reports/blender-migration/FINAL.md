# FINAL · 视觉几何 Blender 化 · 总收口（S00–S18）

> 硬口径：**视觉几何一律 Blender 建 GLB 导回，代码只做碰撞 / 语义 / 合批 / 落位**。
> 本文件是 19 个会话（S00–S18）的总账：做了什么、量到了什么、还剩什么。
> 各批细节在 `S00-report.md` … `S17-report.md`；本文件不重复过程，只给结论、数字与风险。

## 一、结论

1. **19 批全部落地**：S00–S17 是资产与集成批次，S18 只做收口（性能复跑、审计总账、死代码、护栏、总图、文档），没接新范围。
2. **资产**：126 件 GLB / 190.4 MB / 11 个 `.blend` / 33 张图集。
3. **门禁**：build 0 error；`dotnet test` 605/605；`SPIKE_PASS built=1891`；`P1A_PASS checks=1094`；`SCENE_AUDIT_PASS checks=216 na=1 failures=0 groups=48/48`；护栏 `CHECK_NO_CODE_GEOM_PASS hits=238 baseline=238`。
4. **性能（本机同机位同口径）**：整帧 24.05 → **35.36 ms**（+47%），draw call 1840 → **1333**（−27.6%），三角面 1.553M → **1.879M**（+21%），显存 1479 → **5535 MB**（+274%）。
   合批是有效的（dc 掉 28%），但内容量与 PBR 三图贴图的成本把整帧推高了 11.3 ms，**显存是这一轮最该先处理的问题**（§九·1）。
5. **剩余代码几何 238 处**，已冻结成可执行的回归护栏：新增一处就 red。

## 二、做了什么（按范畴）

| 范畴 | 批次 | 结果 |
|---|---|---|
| 管线与样板 | S00–S04 | `export_kit/check_glb`、`PropColliders`、教室全部桌椅/讲台/黑板/柜/门窗灯 → GLB |
| 室内单体 | S05–S08 | 宿舍 203 家具、水房/门厅小件、学生校服三套（废运行期 ribbon） |
| 教学楼 | S09–S11 | 外壳、内隔墙/楼梯/门厅、立面窗阵 + 压梁腰线壁柱钟 |
| 公共建筑 | S12–S13 | 图书馆、食堂、门卫、校门剩余件 |
| 植被 | S14 | 3 种校园树 + 花/草卡片，替 FBX 与 `ArrayMesh` 卡片 |
| 场地 | S15–S17 | 地面/道路/广场、围墙/操场/停车场、湖/路灯/电杆/标线 |
| 收口 | S18 | 性能、总账、护栏、总图、文档 |

## 三、性能对比（方法先说清）

**口径**：同一机位（21:30 夜景，主楼前 `(-14, 1.65, -30)` yaw 0 pitch 0.09，灯全开）、预热 60 帧、采样 240 帧取整帧均值；
每侧跑 **3 次**取中位数；dc / 三角面 / 显存取最后一次 `Performance.get_monitor`（三次完全一致）。

| 指标 | 迁移前（git `33ea017`） | 迁移后（当前工作区） | Δ |
|---|---|---|---|
| 整帧 frame_ms（中位数） | 24.05（23.91 / 24.70 / 24.05） | 35.36（34.83 / 36.04 / 35.36） | **+11.31 ms（+47%）** |
| draw call | 1840 | 1333 | **−507（−27.6%）** |
| 三角面 prim | 1,553,365 | 1,879,136 | +325,771（+21%） |
| 显存 vram_mb | 1479 | 5535 | **+4056（+274%）** |

**怎么量出来的**（两个都不能凭记忆）：

- 「迁移前」= `git worktree add C:\Users\user\repo\_baseline_head 33ea017` 单独检出并 `dotnet build`，在同一台机器、同一 Vulkan 设备（Intel Arc）上跑同一个探针脚本 `tools/_s18_perf_probe.gd`（GDScript 版，逻辑与 `--p1perf` 逐行对应）。
- 「迁移后」= 当前工作区 `--p1perf`（`src/P1SiteShot.cs` 的 `PerfMode()`），同机位、同预热、同采样。
- 两侧都是 **3 次取中位数**，测完即删工作树（`git worktree remove`）。

**为什么整帧反而变慢（不许赖引擎）**：

1. **内容量真的变多了**：三角面 +21%（植被 10 件景树 + 围墙/湖岸 22+6+22 件模块），并且每个新件都是 albedo+normal+ORM 三图 PBR。
2. **合批确实生效**：dc 从 1840 掉到 1333，说明 S15/S16/S17 的 MultiMesh 化在起作用；若不做合批，按新增件数估 dc 会涨到 2100+。
3. **显存是硬伤**：32 件 `site_*` GLB **各自内嵌整张 2K 图集**（S15 18MB / S16 18.4MB / S17 8.4MB），同一张 atlas 在显存里存了十几份。5545MB 里有约 2 GB 是这种重复。
4. **尚未做的归因**：没做逐 pass 的 GPU 计时剖面（Radiance/NSight 不在本机），所以「fragment 成本 vs 顶点成本」只能按内容量和材质变化推断，**这一条是估算，不是测量**。

## 四、AUD 口径变更总账

迁移期间所有改过判据的条目（旧值 → 新值 → 原因）。判据改动都是「几何形态变了，判据跟着变」，没有为了过门禁而降标准。

| 编号 | 批次 | 旧判据 | 新判据 | 原因 |
|---|---|---|---|---|
| AUD-433/434 | S13 | `GuardRoom_Shell` 带 ArrayMesh，门洞体素内无面 | 门卫室 GLB 主 mesh 改名 `GuardRoom_Shell`，`_check_site_glb.py` 实测门洞体内顶点 0 | 几何换成 glb，判据改认资产 |
| AUD-706 | S13 | `Canteen` 必须是带 ShaderMaterial 的 MeshInstance3D | 壳体 mesh 在代码里改名 `Canteen` 并盖 `GeometryKit.BuildingWall` | 食堂壳换 glb，墙材仍走世界空间采样 |
| AUD-451/452 | S15 | 读 `BoxMesh.Size` 判路宽/步道 | 改读 `Multimesh.CustomAabb` + 实例数 | 路面变模块铺装，无 BoxMesh |
| AUD-704 | S15 | 主路北端 = `GlobalPosition.Z − BoxMesh.Size.Z/2` | 改读 `CustomAabb.Position.Z` | 模块自身无节点偏移 |
| AUD-618/618b | S16 | 数 `Slot_*/ParkStop_*` Box + 32×26 面 | `ParkingStall_Field == 12` + 足迹 31.4×22.2 | 车位改一张 glb 场 |
| AUD-620c | S16 | `Pillar_*` 逐根 Box | 四段 MultiMesh 实例数 16/16/17/17 | 围墙柱转 MultiMesh |
| AUD-723 | S16 | `Hoop_*` 三件在子树内 | `Hoop_Rack` 子树内有 `MeshInstance3D` | 三件并成一件 |
| AUD-526 | S16 | 旗杆在 (−24.5, 0, −30) | 改到 (−17.5, 0, −30) | 原位置落在球门里（实拍确认） |
| AUD-561 | S17 | 数代码杆件子节点 | 按 `UtilityPole_` 前缀数 6 根 | 电杆整体进 glb |
| AUD-562 | S17 | 首杆坐标 | 首杆 pivot 落 (−68, 0, −45) 地面 | pivot 改到杆底 |
| AUD-563 | S17 | 数 `UtilityArm_/UtilityIso_` | 子节点数 0，`UtilityWire_` = 5 | 横担绝缘子进 glb |
| AUD-616 | S17 | 数代码灯头 | 数 `Lamp_*_Glass`，坏灯白名单 `Lamp_06/17`，点光取 `glass.GetParent()` | 路灯 glb 拆 5 mesh |
| AUD-703 | S17 | 湖岸外缘写死 15.90 | 读 `ShoreBank_00.Mesh.GetAabb().End.X` | 22 件岸线模块化 |
| AUD-717 | S17 | 标线读代码盒尺寸 | 从 mesh AABB 读 0.45/0.70、板厚 >0.004、`stopLine.Scale.X≈5.2`、位置读 `GlobalPosition` | 标线变 glb 板 |

> 未改判但被本批「顺带救活」的：AUD-402/552（材质建了必须用）——S17 把 `ShoreWet` 挂到湖底 `MaterialOverride` 才不报红。

## 五、死代码清理（先 grep，再动手）

工单点名的四处，实际结论与工单假设不同：

| 目标 | 结论 | 证据 |
|---|---|---|
| `BuildFlowerCardMesh` | **已不存在**，S14 换 veg kit 时已删 | 全仓 grep 0 命中 |
| `BuildGrassTuftMesh` | **已不存在**，同上 | 全仓 grep 0 命中 |
| `BuildTree` | **仍在用，保留** | `CampusSpike.cs:3185` 落 `Tree_Legacy_Bark004`；`:3218` 落主路/湖岸 10 棵 `Vis_Tree_*`。删了会掉 11 棵树 |
| `UniformVariants` ribbon 路径 | **无 ribbon 路径可删** | `UniformVariants.cs` 只有 `Apply/ApplyLook/RetintColor/DarkTintOf`，S08 已把 ribbon 换成贴壳蒙皮；P22 仍在用它做换装校验 |

按「删前 grep 调用点、删了要写进报告」的规矩，本批**没有删除任何仍在用的代码**；真正的清理在 S14/S08 已经发生。

## 六、防回归护栏

`art/tools/check_no_code_geom.py`：

- 扫 `src/**/*.cs`，数 `GeometryKit.Box(` 命中，**按文件计数对比基线**（`art/tools/code_geom_baseline.json`）。
- 基线外新文件、或任一文件超过基线条数 → **非 0 退出**。
- 白名单（不产出可见几何 / 只在测试树里产出）：`P1aSelfTest.cs`、`P22GateShot.cs`、`World/PropColliders.cs`。
- `--list` 打印存量聚簇（便于排期），`--update` 重写基线（涨了必须在 PR 里写理由）。
- **提交前跑**：`python art\tools\check_no_code_geom.py`。当前输出：`CHECK_NO_CODE_GEOM_PASS files=3 hits=238 baseline=238`。

存量聚簇（`--list`）：`CampusSpike.cs` 205 处（`Vis*` 39、`Dorm2F*` 21、`PlinthBand*` 9、`SouthGate*` 6、`Parapet*` 8、`Tread*` 4…），`ClassroomPilot.cs` 32 处（墙裙/吊顶/梁/黑板槽/投影盒/窗台…），`PlayerAvatar.cs` 1 处。

## 七、收口图（`reports/blender-migration/final/`，1920×1080）

| 文件 | 机位（player 位，相机再 +1.45m） | 时刻 | dc |
|---|---|---|---|
| `s18-gate-0900.png` | (0, 0.2, 41) yaw 180 pitch 0.07 | 09:00 | 85 |
| `s18-teach-0900.png` | (−14, 0.85, −34) yaw 0 pitch 0.12 | 09:00 | 1493 |
| `s18-dorm-0900.png` | (22, 0.2, −70) yaw 0 pitch 0.10 | 09:00 | 1043 |
| `s18-library-0900.png` | (−30, 0.2, −44) yaw 56 pitch 0.12 | 09:00 | 416 |
| `s18-canteen-0900.png` | (3.0, 0.2, −33) yaw −50 pitch 0.07 | 09:00 | 1450 |
| `s18-class-1-west.png` | (−19.2, 0.85, −57.20) yaw 90 pitch −0.02 | 09:10 | 594 |
| `s18-class-2-back.png` | (−22.4, 0.85, −64.30) yaw 180 pitch −0.04 | 09:12 | 1286 |
| `s18-class-3-front.png` | (−22.4, 0.85, −55.10) yaw 0 pitch 0.02 | 09:14 | 1244 |
| `s18-class-4-window.png` | (−19.3, 3.45, −49.1) yaw 20 pitch 0.17（外看窗） | 12:00 | 975 |
| `s18-aerial-1500.png` | (42, 36, 8) yaw 47 pitch −0.60（鸟瞰 45°） | 15:00 | 1206 |
| `s18-class-5-night.png` | (−22.4, 0.85, −57.05) yaw 0 pitch 0.03 | 21:00 | 1140 |

出图命令：`godot --path . -- --p1final-shot`（GUI，headless 不触发取景）。
鸟瞰那张临时暂停了 `EnvironmentManager` 与 `DayNightLighting`、关掉距离雾再拍，拍完还原——只动 `Environment`，没动灯和材质。
`_sheet_final.jpg` 是八张缩略拼图，看完可删。

## 八、没做什么

- **没接新范围**：没加新资产、没改玩法/数值/剧情。
- **没压贴图**：32 件 `site_*` GLB 仍各自内嵌 2K 图集（§九·1 的根因）。压到共享材质是独立一批工作量。
- **没做 LOD / 遮挡剔除 / 合批二次优化**：`VisualMeshBatcher` 只在原范围生效。
- **没在真机上复测**：本轮性能只在本机 Windows + Intel Arc + Vulkan 上量；安卓侧只有 S13 之前的历史数据。
- **没提交**：工作区 156 项改动（28 改 + 129 未跟踪，含全部新资产）仍在本地，`git pull --rebase` 未做（未提交的工作树不适合 rebase）。提交时机与分支策略待你拍板。

## 九、剩余风险（按优先级）

1. **显存 5.5 GB（P0）**：32 件 site glb 各内嵌整张 2048²×3 图集，同一 atlas 在显存里重复十几份；移动端必炸。
   建议：改 `export_site.py` 出「无贴图 glb + 代码挂共享材质」，或导出时统一压到 512² 占位。
2. **整帧 +11.3 ms（P1）**：材料从纯色变三图 PBR，fragment 成本上升；未做逐 pass 剖面。
   建议：先用 `--p1perf` 做「关 normal/关 ORM」A/B，再决定是减贴图还是减件数。
3. **238 处代码几何（P1）**：教学楼内部、看台/跑道弧段、停车道闸、宿舍 2F 仍是代码盒；护栏只能防新增，不能减存量。
4. **性能回归没有自动化（P2）**：旧 `--p22-perf` / `--p22-crowdperf` 在本机当前场景里**卡在场景构建之后不再前进**（跑了 8 分钟无输出、进程空转），本轮因此改用 `--p1perf`。要么修 P22 探针的前置等待，要么把 `--p1perf` 接进 CI 阈值。
5. **视觉遗留（P2）**：`EnvClueMark` 黑牌悬空、岸线模块背光外侧土面读成黑竖块、汀步石像半沉混凝土管、散石低模、09:00 教学楼立面点状光斑、夜间主干道上方细斜线未定位。
6. **审计放宽项需要人肉复核（P3)**：§四 的 14 条改判都是形态驱动，但其中 AUD-616 的「坏灯白名单 `Lamp_06/17`」是硬编码，后续换灯要同步。

## 十、复跑命令

```powershell
# 环境（每个 PowerShell 进程重设一次）
$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"; $env:PATH="$env:DOTNET_ROOT;$env:PATH"; $env:DOTNET_ROLL_FORWARD="LatestMajor"
$godot=[Environment]::ExpandEnvironmentVariables("%USERPROFILE%\TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe")

# 五门禁
Get-Process *Godot* | Stop-Process -Force
dotnet build DormitoryNotesGodot.csproj -v q --nologo          # 0 error
dotnet test tests\DormitoryNotesGodot.Tests.csproj -v q --nologo # 605 / 605
& $godot --path . --headless                                    # SPIKE_PASS / P1A_PASS
& $godot --path . --headless -- --audit                         # failures=0 groups=48/48 na=1
python art\tools\check_no_code_geom.py                          # PASS

# 性能（GUI，3 次取中位数）
& $godot --path . -- --p1perf

# 收口图（GUI，11 张）
& $godot --path . -- --p1final-shot

# 迁移前基线（另开工作树，测完删）
git worktree add C:\Users\user\repo\_baseline_head 33ea017
#   把 tools/_s18_perf_probe.gd 拷进去 → dotnet build → godot -s res://tools/_s18_perf_probe.gd
git worktree remove --force C:\Users\user\repo\_baseline_head
```

> 跑门禁前清 `%APPDATA%\Godot\app_userdata\DormitoryNotes\p2i-modal-save\*`；
> 跑取景/性能前必须设 `DOTNET_ROOT`，否则 .NET9 程序集加载失败、进程挂在报错窗口。
