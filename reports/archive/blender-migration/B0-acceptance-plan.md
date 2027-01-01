# B0 · 后续批次（B1–B5）验收建议

> 生成日期：2026-12-22 · 配套：`B0-visual-geometry-baseline.md`、`B0-audit-locks.md`、`art/tools/audit_code_geometry.py`
>
> 原则：沿用 `PIPELINE.md §9` 五门禁 + 场景审计 + 新全量审计。**判据只增不减**；因资产化改判据时，
> 在批次报告写「旧判据 → 新判据 → 实测值 → 原因」，禁止 skip / 放宽 / 注释掉断言；不改碰撞/语义区/锚点/灯光/交互。
> 本文件所有命令都在仓库根目录运行，先设环境：

```powershell
$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"; $env:PATH="$env:DOTNET_ROOT;$env:PATH"
$godot=[Environment]::ExpandEnvironmentVariables("%USERPROFILE%\TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe")
$env:GODOT_BIN=$godot   # gdUnit4Net 用
```

## 1. 通用门禁（每批开工前 / 收口各跑一遍）

| # | 命令 | 通过判定（B0 实测基线） |
|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` | 0 error（30 warnings 基线全在 `addons/dialogue_manager`） |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo` | 通过 772 / 总计 772（失败 0） |
| 3 | `dotnet test tests/Integration/DormitoryNotesGodot.Integration.Tests.csproj --nologo` | 通过 4 / 总计 4（需 `GODOT_BIN`） |
| 4 | `python art\tools\check_no_code_geom.py` | `CHECK_NO_CODE_GEOM_PASS files=2 hits=44 baseline=44`（迁移后只许降；降了跑 `--update` 收口） |
| 5 | `python tools\check_local_paths.py` | `CHECK_LOCAL_PATHS_PASS files=2665` |
| 6 | `python art\tools\audit_code_geometry.py` | 报告模式 exit 0；应 0 stale / 0 unclassified；分类表需随本批改动更新 |
| 7 | `python art\tools\audit_code_geometry.py --check` | `CHECK_CODE_GEOM_V2_PASS content_sites=… baseline=…`；迁移后先 `--update-baseline` 下调 |
| 8 | `& $godot --headless --path . --quit-after 30000` | `SPIKE_PASS built=1818 waypoints=5 walked=101.4m … on_floor=True` + `DORM2F_WALK … waypoints=4/4 fell=False` + `P1A_PASS checks=1331` |
| 9 | `& $godot --headless --path . -- --audit` | `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0` |
| 10 | `powershell -File tools\verify.ps1`（可选一键链，约 3–4.5 分钟） | 末尾 `ALL PASS`；`-SkipHeadless` 跳过 import/自检/审计 |

> `--headless` 退出码 0 不等于通过：必须看到 `SPIKE_PASS`/`P1A_PASS`/`DORM2F_WALK 4/4` 行；
> `--audit` 必须 `failures=0`（`verify.ps1:128-147` 的判定口径）。
> 每批收口建议把 `--audit` / headless 输出存日志（`reports/_bN_*.log` 之类，按仓库现有习惯）。

## 2. 仓库已有的截图 / 取景 / 性能工具（准确命令）

> 截图工具全部是 **GUI 门控**（`& $godot --path . -- --<arg>`，不带 `--headless`；`DevToolsEntry.DispatchGui` 分发）。
> 出图前确保无其他 Godot 进程占窗口；出图后 `git status --short` 检查是否覆盖了用户/已入库图片。
> 输出目录统一走 `devtools/ReportPaths.cs`：一般落 `reports/`；`--p1final-shot` 落 `reports/archive/blender-migration/final/`。

| 工具 / 门控参数 | 准确命令 | 输出文件 / 机位说明 |
|---|---|---|
| 收口 11 图 | `& $godot --path . -- --p1final-shot` | `reports/archive/blender-migration/final/s18-*.png`（1920×1080）：见 §3 机位表 |
| 教室 5 机位 | `& $godot --path . -- --p1g-shot` | `reports/p1g-g1-door-0910.png` … `p1g-g5-night-2100.png`（见 §3） |
| 宿舍 203/室内 4 机位 | `& $godot --path . -- --p1d-dorm` | `reports/p1d-g1-door-0900.png`、`g2-bed-0902`、`g3-desk-0904`、`g4-night-2100` |
| 水房/走廊/楼梯 4 机位 | `& $godot --path . -- --p1h-hall` | `reports/p1h-h1-waterroom-0920.png`、`h2-corridor-board-0922`、`h3-stair-rails-1500`、`h4-hall-props-0928` |
| 教学楼外壳 3 机位 | `& $godot --path . -- --p1t-teach` | `reports/s10-south-facade-0900.png`、`s10-hall-interior-0900`、`s10-corridor-interior-0900` |
| 教学楼立面/窗阵 4 机位 | `& $godot --path . -- --p1t-teach-s11` | 见 `devtools/P1tTeachS11Shot.cs`（4 张，S11 窗阵/装饰） |
| 场地道具（S13 校门/门卫/食堂） | `& $godot --path . -- --p1site-shot` | `reports/s13-gate-front-0900.png`、`s13-gatehouse-out-0900`、`s13-gatehouse-in-0900`、`s13-canteen-window-0900`、`s13-canteen-front-0900`、`s13-canteen-dining-0900` |
| 围墙/操场/停车场（S16） | `& $godot --path . -- --p1props-shot` | `reports/s16-wall-0900.png`、`s16-breach-0900`、`s16-field-0900`、`s16-trackline-0900`、`s16-hoop-0900`、`s16-parking-0900` |
| 场地铺装（S15） | `& $godot --path . -- --p1ground-shot` | `reports/s15-forecourt-0900.png`、`s15-road-0900`、`s15-walk-0900`、`s15-corner-0900` |
| 植被（S14） | `& $godot --path . -- --p1veg-shot` | `reports/s14-avenue-north/south-0900.png`、`s14-tree-closeup-0900`、`s14-canteen-tree-0900` |
| 校门石作/门廊（S29） | `& $godot --path . -- --p1s29-shot` | `reports/s29-new-gate-0900.png` 等 4 张（`--s29-tag=old/new` 可控文件名） |
| S26 两翼 | `& $godot --path . -- --p1s26-shot` | `reports/s26-wings-front-0900.png`、`s26-wings-link-0900`、`s26-wings-night-2100` |
| S27 宿舍屋顶/雨棚 | `& $godot --path . -- --p1s27-shot` | `reports/s27-dorm-canopy-0900.png`、`s27-dorm-roof-0900`、`s27-dorm-canopy-night-2100` |
| 湖岸近景 4 张 | `& $godot --path . -- --p1civic-shot --lake-close` | `reports/_lake_close_stone0.png`（6,0.2,-101 yaw0 pitch0.30 13:00）、`stone1`（-17,0.2,-95）、`stone2`（-3,0.2,-87.5）、`bank`（-18.5,0.2,-90.9 pitch0.25） |
| 线索牌 2 张 | `& $godot --path . -- --p1civic-shot --clue-shot` | `reports/_clue_roster.png`、`_clue_shadow.png` |
| 教学楼大钟/校门立面 | `& $godot --path . -- --p1s25-shot` | `reports/s25-board-0900.png`、`s25-bars-0900.png` |
| S08 校服/NPC 九姿态 | `& $godot --path . -- --p1i-uniform` | `reports/S08-front.png`、`S08-side.png` 等 9 张 |
| P22 通用 10 张（HUD/越肩/黄昏/夜） | `& $godot --path . -- --p22-shot --p22-tag=<tag>` | `reports/p22-<tag>-<label>.png`：campus-approach(-2,1.65,12 yaw0 pitch0.05 12:00)、mainblock-view(-14,1.7,-30 0.09 12:00)、over-shoulder(-2,0.85,9 0.20)、teach-facade(-14,1.7,-26 0.06)、in-noon(0,0.85,42 yaw180 0.03)、in-dusk(0,0.85,40 17:50)、over-shoulder-dusk(-2,0.85,9)、dusk-campus(-2,1.70,9 0.05 17:50)、in-night(0,0.85,38 21:30)、night-mainblock(-14,1.7,-30 0.09 21:30) |
| P22 立面单张 | `& $godot --path . -- --p22-shot --p22-facade --p22-tag=<tag> [--p22-minute=720]` | `reports/p22-<tag>-facade.png`，机位 (-14,1.7,-26) yaw0 pitch0.06 |
| P22 连桥 | `& $godot --path . -- --p22-shot --p22-link --p22-tag=<tag>` | `reports/p22-<tag>-link.png`，机位 (-9,1.7,-44) yaw-22 pitch0.24，16:30 |
| P22 黄昏/亮窗换批 | `& $godot --path . -- --p22-shot --p22-duskpair --p22-tag=<tag>` | `reports/p22-<tag>-dusk-1759.png` / `-dusk-1800.png`，机位 (-2,1.70,9) yaw0 pitch0.05（时钟冻结） |
| P22 窗光渐亮 | `& $godot --path . -- --p22-shot --p22-windowramp --p22-tag=<tag>` | 同机位多时刻；另 `--p22-duskcurve` 色温曲线 |
| P22 逐类关件排查 | `& $godot --path . -- --p22-shot --p22-brow --p22-tag=<tag>` | `reports/p22-brow-<序号>-<项>.png`（单类关件对照，定位渲染问题用） |
| 性能探针（定向 A/B） | `& $godot --path . -- --p22-perf` | 输出 `P22_PERF ready/gpu_ms(8 段 off/on)/drift slope/resid_on/off/delta/lows/frame_ms=… dc=… prim=… vram_mb=…`；退出码 0 |
| 性能回归门禁（粗门禁） | `pwsh -NoProfile -File tools\perf_regression.ps1` | 跑 3 次 `--p1perf` 取 `frame_ms` 中位数，对比 `tools/perf_baseline.json`（frame_ms 30.96 / dc 1188 / prim 1789424 / vram_mb 1726，2026-12-04，容差 +8%）；`-UpdateBaseline` 仅在内容大改并报备后使用 |
| 性能归因（p1perf 开关） | `& $godot --path . -- --p1perf --perf-vsync-off [--perf-noshadow\|--perf-nofog\|--perf-noalbedo\|--perf-nopointlight\|--perf-nolamp\|--perf-nospill\|--perf-noglass\|--perf-dchist\|--perf-lighthist]` | 见 `FINAL.md §十`；用于把帧时增量归因到阴影/雾/贴图/灯/玻璃等 |
| 人群成本 A/B | `& $godot --path . -- --p22-crowdperf` | 输出 `P22_CROWDPERF v2=… capsule=…`（操场环内正对人群） |
| 场景审计 | `& $godot --headless --path . -- --audit` | `SCENE_AUDIT_PASS checks=221 na=1 failures=0 groups=48/48 unimplemented=0` |
| 自检/走点 | `& $godot --headless --path . --quit-after 30000` | `SPIKE_PASS built=1818 …`、`DORM2F_WALK 4/4`、`P1A_PASS checks=1331` |

> 说明：**没有**「任意坐标/任意节点单独出图」的命令行工具；要新增机位只能改 `devtools/*Shot.cs`
> 或使用现有固定机位。B1–B5 尽量复用上表固定机位；需要近景特写且现有工具覆盖不到时，在批次里
> 说明「无现成机位」并优先用 P22 通用 10 张/`--p22-tag` 序列或现有近景机位替代，不要伪造截图。

## 3. 关键机位（固定坐标，可直接抄进批次报告）

| 机位（输出文件） | player 位 `(x,y,z)`（相机再 +1.45m） | yaw° / pitch | 时刻 | 适用批次 |
|---|---|---|---|---|
| `s18-gate-0900.png` | (0, 0.2, 41) | 180 / 0.07 | 09:00 | B1（校门/门前地坪）|
| `s18-teach-0900.png` | (−14, 0.85, −34) | 0 / 0.12 | 09:00 | B2（教学楼立面/两翼）|
| `s18-dorm-0900.png` | (22, 0.2, −70) | 0 / 0.10 | 09:00 | B2/B3（宿舍立面/入口）|
| `s18-library-0900.png` | (−30, 0.2, −44) | 56 / 0.12 | 09:00 | B1（湖/图书馆周边）|
| `s18-canteen-0900.png` | (3.0, 0.2, −33) | −50 / 0.07 | 09:00 | B2/B4（食堂立面/窗）|
| `s18-class-1-west.png` | (−19.2, 0.85, −57.20) | 90 / −0.02 | 09:10 | B3/B4（教室）|
| `s18-class-2-back.png` | (−22.4, 0.85, −64.30) | 180 / −0.04 | 09:12 | B3/B4 |
| `s18-class-3-front.png` | (−22.4, 0.85, −55.10) | 0 / 0.02 | 09:14 | B3/B4（讲台水杯/雨伞）|
| `s18-class-4-window.png` | (−19.3, 3.45, −49.1)（外看窗） | 20 / 0.17 | 12:00 | B2（窗）|
| `s18-aerial-1500.png` | (42, 36, 8) | 47 / −0.60 | 15:00 | 全部（鸟瞰体块）|
| `s18-class-5-night.png` | (−22.4, 0.85, −57.05) | 0 / 0.03 | 21:00 | B2（夜景窗光）|
| `p1d-g1-door-0900.png` | (23.20, 3.85, −85.10) | 0 / 0.02 | 09:00 | B3（203 门/墙/海报）|
| `p1d-g2-bed-0902.png` | (22.70, 3.85, −86.30) | 90 / −0.05 | 09:02 | B3 |
| `p1d-g3-desk-0904.png` | (23.10, 3.85, −86.60) | −90 / −0.02 | 09:04 | B3/B4（桌面件）|
| `p1d-g4-night-2100.png` | (24.60, 3.85, −85.30) | 35 / 0.01 | 21:00 | B3 |
| `p1h-h3-stair-rails-1500.png` | (14.80, 3.95, −83.30) | 90 / −0.12 | 15:00 | B3（楼梯/栏板）|
| `p1h-h4-hall-props-0928.png` | (14.20, 2.00, −79.50) | 0 / −0.18 | 09:28 | B4（门厅小件）|
| `s16-field-0900.png` | (−18.0, 0.2, −31.5) | 122 / 0.02 | 09:00 | B1（操场/跑道/球门）|
| `s16-parking-0900.png` | (36.0, 0.2, −8.0) | 0 / 0.16 | 09:00 | B1（停车场）|
| `s16-wall-0900.png` | (9.0, 0.2, 45.2) | 216 / 0.02 | 09:00 | B1（围墙/校门南界）|
| `s16-breach-0900.png` | (−28.0, 0.2, 45.5) | 180 / 0.14 | 09:00 | B1（翻墙缺口）|
| `s13-gate-front-0900.png` | (0, 0.2, 41.0) | 180 / 0.07 | 09:00 | B1（校门石作）|
| `s13-canteen-window-0900.png` | (8.6, 0.2, −49.0) | −90 / 0.02 | 09:00 | B4（早餐窗口）|
| `s15-road-0900.png` | (0.4, 0.2, −30.0) | 1 / 0.03 | 09:00 | B1（主路）|
| `_lake_close_stone0/1/2/bank` | 见 §2 湖岸近景 | 0 / 0.25–0.30 | 13:00 | B1（湖石/岸线）|
| `p22-<tag>-dusk-1759/1800.png` | (−2, 1.70, 9) | 0 / 0.05 | 17:59 / 18:00 | B2（WGlow/DuskPane）|
| `p22-<tag>-facade.png` | (−14, 1.7, −26) | 0 / 0.06 | 12:00（可 `--p22-minute=`） | B2 |
| `p22-<tag>-link.png` | (−9, 1.7, −44) | −22 / 0.24 | 16:30 | B2（两翼连桥）|
| `p22-<tag>-night-mainblock.png` | (−14, 1.7, −30) | 0 / 0.09 | 21:30 | B2（夜景亮窗）|

## 4. 性能观察项（每批收口必看）

- **TRI/PRIM（三角面）**：`--p22-perf` 输出 `P22_PERF frame_ms=… dc=… prim=… vram_mb=…`（`devtools/P22GateShot.cs:1582-1605`）。
  - 当前参照：`tools/perf_baseline.json`（2026-12-04 `--p1perf` 口径）`frame_ms 30.96 / dc 1188 / prim 1,789,424 / vram_mb 1726`；
    `README.md:19` 记录 ART-01 后热跑 `--p22-perf --quality=Medium` 17.96/18.26 ms（55.7/54.8 fps、dc 557、prim 1,134,034、VRAM 1797MB）。
  - 资产化后 `prim` 预期变化（高模件比代码盒三角多，重复件务必走 MultiMesh 以免 `dc` 爆）；`dc` 不升是硬观察项
    （尤其 B2 两翼玻璃原靠 `VisualMeshBatcher` 合批为每材质 1 个 MeshInstance，换 GLB 后不再被 `PrimitiveMesh` 合批路径接收）。
- **draw call（dc）**：`--p22-perf` 的 `dc=` 与 `--p1perf`/`--perf-dchist`；`AUD-541` 保证共享材质，但**节点数**多了 dc 仍会涨。
- **帧时间**：`--p22-perf` 的 `frame_ms=…` + `lows avg=… p1=… worst=…`（1% low / 0.1% low）。注意 `--p22-perf` 内部先
  **预热 60 帧**（`:1553-1555`），再 **8 段交替（关→开…）×20 帧**并做**段序最小二乘去漂移**（`:1557-1580`），
  最后 90 帧稳态测 `frame_ms/dc/prim/vram`（`:1582-1605`）；不要用单段前后对比下结论。
- **显存 / VRAM**：`vram_mb=`；新 GLB 走 `export_kit.py --no-tex` + 运行期共享图集材质（`PIPELINE.md §5/§8`），
  避免每件内嵌 2K 图集（S20 反例 +289 MB 见 `FINAL.md §九·1`）。
- **真机**（若本批涉及移动端验收）：`--p22-perf` 同类探针需报帧率时带 Thermal Status（`local/` 既有口径），
  不在本批范围。

## 5. 分批次验收建议

### B1 · 室外场地 / 校门 / 围墙外环 / 操场 / 停车场 / 广场 / 湖

- **迁移目标（`visible_model`，B1）**：`SouthGate_PostL_Lamp`、`Pillar/Slab`（SouthGate_PostL、NamePylon、ParkingPad）、
  `Path_TB2/TB3`、`Vis_GateApronRoad/Vis_GateOuterGround`、`Tread_*`、`Apron_*`、`Weed_*/Blade_*`（360 个 UnitSphere）、
  `Pebble_0..59`、`SouthEdgeShelf/Berm`、`Outside_*_Mesh`、`Track_*`（4）、`Field`、`TrackArc_*`（12）、
  `ParkingLot/Surface`、`Reed_*`（18）、`Rock_0..2`（SpherePart）。
- **先改的锁**：`B0-audit-locks.md` §1 #6（AUD-611/612/613 圆柱类型）、#8（AUD-730 水面 CylinderMesh）；
  §2 AUD-601~607、AUD-617/617c/617d、AUD-618 系列、AUD-431/424/453/729/731；`SouthGate_BeamMesh` 隐形贴图载体不要删。
- **最小 grep / 静态断言**：
  ```powershell
  git grep -nE "Tread_|Apron_|Pebble_|Reed_|Track_|TrackArc_|Field|SouthEdge|Vis_GateApron|Vis_GateOuterGround|PlazaApron|PlazaRing|WaterSurface|UnitSphere" -- src/CampusSpike.cs
  python art\tools\check_no_code_geom.py            # hits 应下降；收口后 --update 重冻
  python art\tools\audit_code_geometry.py --check   # 更新分类表/基线后应 PASS
  ```
- **运行时断言**：`--audit` 关注 `AUD-601/602/603/604/605/606/607`、`AUD-611/612/613/614`、`AUD-617/617c/617d`、
  `AUD-618/618c`、`AUD-729/730/731/732`、`AUD-431/424/453`；`--headless` 保持 `SPIKE_PASS`/`P1A_PASS`/`DORM2F_WALK` 全绿。
  迁移 `Track_/Field/TrackArc_` 后 `BuiltCount` 若有变化（现 `+= 4+1+12+1`）按实测更新文档不改语义。
- **截图机位**：`--p1final-shot`（`s18-gate-0900`、`s18-library-0900`、`s18-canteen-0900`、`s18-aerial-1500`）、
  `--p1props-shot`（`s16-field-0900`、`s16-parking-0900`、`s16-wall-0900`、`s16-breach-0900`、`s16-trackline-0900`）、
  `--p1site-shot`（`s13-gate-front-0900` 等）、`--p1ground-shot`（`s15-road-0900` 等）、
  `--p1civic-shot --lake-close`（`_lake_close_stone0..2/bank`）。
- **性能观察**：360 草叶/60 碎石/18 芦苇/3 湖石转 MultiMesh 后 `dc` 应≤原值、`prim` 随资产面数变化；
  `--p22-perf` 记录 `frame_ms/dc/prim/vram` 对比；`pwsh tools\perf_regression.ps1` 不过红线。

### B2 · 建筑外立面 / 楼壳（含 WGlow/DuskPane 先改锁）

- **迁移目标**：`DrainPipe_*`（6）、`TeachingBuilding2/3` 门廊柱 `Pillar_*`（6）、`Vis_WingGlassPane`（左 28/右 28）、
  `Vis_WingSideGlass`（12）、`Vis_TeachLinkGlass`（1）、`WGlowT_W*`（9）、食堂 7 樘旧窗 `AddWindowBatch`
  （BoxMesh 模板，56 实例）、`DormitoryBuilding` 外壳（SurfaceTool ArrayMesh）、`Canteen_RoofTrim`、
  `DormitoryBuilding_RoofTrim`；`WGlowD_0/1`、`WGlowT_0..13`、`DuskPane_*`（5）先改 AUD-411/412 锁再议。
- **先改的锁**：§1 #1 AUD-412（BoxMesh）、#2 AUD-430（RoofTrim BoxMesh）；§2 AUD-411/424/707/708；§3
  `DayNightLighting` 按名收 `WGlowD/T`、`DuskLitWindows` 组名、`VisualMeshBatcher` 跳过 `WGlow*`、AUD-541/706/402/552；
  `DormitoryBuilding` 外壳保节点名/共享 `BuildingWall` 材质/AABB（AUD-731）。
- **最小 grep / 静态断言**：
  ```powershell
  git grep -nE "DrainPipe_|Pillar_\" \+ index|Vis_WingGlass|Vis_WingSideGlass|Vis_TeachLinkGlass|WingLitPane|AddWindowBatch|new SurfaceTool|_RoofTrim|WGlow|DuskPane" -- src/CampusSpike.cs
  python art\tools\check_no_code_geom.py
  python art\tools\audit_code_geometry.py --check
  ```
- **运行时断言**：`--audit` 关注 `AUD-411/412`、`AUD-424`、`AUD-707/708`、`AUD-430`、`AUD-541`、`AUD-706`、`AUD-731`；
  P1a `P1f` 窗光断言（`P1aSelfTest.cs:4140-4142/4232/4262`）、`WGlowT_0` 直接路径；`--headless` 全绿。
  改判据后 `--audit` 的 `checks=` 总数会变（记录实测量）。
- **截图机位**：`--p1final-shot`（`s18-teach-0900`、`s18-canteen-0900`、`s18-dorm-0900`、`s18-class-4-window`、`s18-class-5-night`）、
  `--p1t-teach`（3 张）、`--p1t-teach-s11`（4 张）、`--p22-shot --p22-tag=b2 --p22-facade`（12:00 立面）、
  `--p22-shot --p22-tag=b2 --p22-link`（16:30 连桥）、`--p22-shot --p22-tag=b2 --p22-duskpair`（17:59/18:00 换批重合）、
  `--p22-shot --p22-tag=b2`（含 `night-mainblock`、`in-night`）。
- **性能观察**：两翼玻璃原由 `VisualMeshBatcher` 合批（1 材质 1 draw）；换 GLB 后不进 `PrimitiveMesh` 合批路径，
  需检查 `dc` 是否上升（必要时资产按材质合批/ MultiMesh）；`PrimitiveMesh`→ArrayMesh 需共享材质保持 AUD-541；
  观察 `prim`、`vram_mb`（新图集共享）；`--p22-perf` 对比 `dc/prim/frame_ms`。

### B3 · 宿舍室内（楼板 / 楼梯 / 1F 地板 / 楼壳 / 被褥摊）

- **迁移目标**：`Dorm2F_Slab_N/S/W/E`、`Step_1..11`、`StairRampVis`（隐藏占位）、`Dorm1F_Floor`、`Teach1F_Floor`、
  `DormitoryBuilding` 外壳（与 B2 协同）、`DormSupplies_Bundle_*`/`_Rope_*`。
- **先改的锁**：§1 #3 AUD-282（BoxMesh.Size）、#4 AUD-283（Step_ BoxMesh.Size）、#5 AUD-284（楼板反算开口）、
  #9 P1a 复验#6（BoxMesh）；§2 P1a 复验#6/#7、DORM2F_WALK 4/4；碰撞 `_Body`/`Dorm2F_StairRamp` 不动。
- **最小 grep / 静态断言**：
  ```powershell
  git grep -nE "Dorm2F_Slab_|Step_|StairRampVis|Dorm1F_Floor|Teach1F_Floor|DormSupplies_Bundle|new SurfaceTool" -- src/CampusSpike.cs
  python art\tools\check_no_code_geom.py
  python art\tools\audit_code_geometry.py --check
  ```
- **运行时断言**：`--audit` 关注 `AUD-282/283/284/285/286`、`AUD-541`、`AUD-731`；`--headless` 必须出现
  `DORM2F_WALK ... waypoints=4/4 fell=False` 与 `P1A_PASS`；P1a 复验#6/#7 材质共享（`Dorm1FFloor` / `Dorm2F_Slab_*_Mat`
  为 `GeometryKit.Textured` Terrazzo）保持。
- **截图机位**：`--p1d-dorm`（`p1d-g1..g4`）、`--p1h-hall`（`p1h-h1..h4`，含 `h3-stair-rails-1500`）、
  `--p1g-shot`（5 张）、`--p1final-shot`（`s18-dorm-0900`、`s18-class-1..5`）、`--p1t-teach`（门厅/走廊 2 张）。
- **性能观察**：楼板/踏步低模资产化后 `prim` 可能上升（倒角/厚度），`dc` 不应上升（4 块板+11 级踏步可合批/单 mesh 多件）；
  `--p22-perf` 记录 `prim/dc/vram/frame_ms`；DORM2F 走点碰撞不变（`_Body`/斜面碰撞红线）。

### B4 · 场景道具 / 交互点 / 室内小件

- **迁移目标**：早餐窗口 `FrameMesh`、`SvcWin_Open_A`、`SvcWin_Jamb_A_L/R`、`SvcWin_Menu_Board`、`SvcWin_Menu_Paper1/2`、
  `counter`；`HelpSource` ×5 的 `PostMesh/Cab_Skirt/Cab_Cap`；`Rec_*` 活动点 `SpotPost/PostMesh`；`Flagpole` 的
  `FlagBall/FlagRope`（`Pole` 先改 AUD-526/P1a 锁）；`Battery_*_Body_Mesh` ×4；`Vis_Hydrant_*`（Body/Cap ×2）；
  `BuildIndoorGuard` 门卫四件套（6 名：Body/Head/Cap/Nightstick）；`ClassroomTeacherCup`、`ClassroomUmbrellaShaft`。
- **先改的锁**：§1 #7 AUD-526 + P1a 6192（旗杆 CylinderMesh）；§2 AUD-431（校门灯/柱名）、AUD-712、AUD-216；
  P1a 5903-5946 活动点（`SpotPost` 碰撞射线）、P1a 4227 门柱灯材质、P1a 2042 `DormSupplies_Desk_0_Top`、`FlagPoleBody` 碰撞。
- **最小 grep / 静态断言**：
  ```powershell
  git grep -nE "ClassroomTeacherCup|ClassroomUmbrellaShaft|FrameMesh|SvcWin_|PostMesh|Cab_Skirt|Cab_Cap|SpotPost|FlagBall|FlagRope|DormSupplies_Bundle|Battery|FireHydrant|Vis_Hydrant_|BuildIndoorGuard" -- src/CampusSpike.cs src/World/ClassroomPilot.cs
  python art\tools\check_no_code_geom.py
  python art\tools\audit_code_geometry.py --check
  ```
- **运行时断言**：`--audit` 关注 `AUD-526/527`、`AUD-712`、`AUD-216`、`AUD-431`；P1a `TestScenePropsRecreationSpots`
  （4 处位置/kind/id/文案 + `HitsBody(..., "SpotPost")`）、旗杆 `Pole` 断言（改后重钉）、`--headless` 全绿。
- **截图机位**：`--p1site-shot`（`s13-canteen-window-0900` 早餐窗口）、`--p1final-shot`（`s18-canteen-0900`、
  `s18-class-3-front` 讲台/水杯）、`--p1g-shot`（G2/G3 讲台/后排）、`--p1h-hall`（`p1h-h4-hall-props-0928` 门厅小件）、
  `--p1props-shot`（`s16-field-0900` 旗杆/操场）、`--p22-shot --p22-tag=b4`（`campus-approach`/`over-shoulder` 校门灯/门卫）、
  `--p1i-uniform`（校服/人群对照，非门卫）；门卫室内无专属近景机位（如实记录，用 P1a clearance + `--audit` 替代）。
- **性能观察**：小件多而碎，资产化务必共享图集（`PIPELINE.md §5`）避免 `dc`/`vram` 双涨；`--p22-perf` 对比
  `dc/prim/vram_mb/frame_ms`；`--perf-dchist` 可查 draw call 来源分布。

### B5 · 角色 / 兜底 / 遗留清理（可选资产化：Delusion 特效）

- **迁移/清理目标**：`PlayerAvatar` 程序化替身（`CuffL/R`、`Limb`、`Box`、`Sphere`，主路径不可达）、`AddPantsStripe` 运行期
  ArrayMesh（仅 `tripo_tex_material` 命中）、人群远档兜底 3 处、命名 NPC 缺盘兜底 3 处、`UniformVariants.Rebuild`、
  `Building()` 死分支、`SouthGate_BeamMesh` 隐形贴图载体（先核 AUD-402/552 使用账）、`StairRampVis` 隐藏占位；
  `DelusionSystem` 黑影/假门（B0 归 `intentional_effect`，若资产化需保临时节点名/Area3D 凝视/淡出）。
- **先改的锁**：§4 `check_no_code_geom`（清理 `PlayerAvatar.cs` 1 处后 `--update` 基线 0）、`BuiltCount`（如有计件变化）；
  `UniformVariantsTests` 逻辑单测保持；P22 取证探针仍调用 `UniformVariants.Apply`，不要破坏其方法签名。
- **最小 grep / 静态断言**：
  ```powershell
  git grep -nE "_procedural|GeometryKit\.(Box|Cylinder|Sphere)\(|AddPantsStripe|new ArrayMesh|new PlaneMesh|UniformVariants\.Rebuild|visualFromAsset" -- src/PlayerAvatar.cs src/NPC/UniformVariants.cs src/Pressure/DelusionSystem.cs src/CampusSpike.cs
  python art\tools\check_no_code_geom.py       # 清理后应 hits 下降，跑 --update
  python art\tools\audit_code_geometry.py --check
  ```
- **运行时断言**：`dotnet test tests\DormitoryNotesGodot.Tests.csproj`（含 `UniformVariantsTests` 5 变体逻辑）、
  `--headless` 全绿（`SPIKE_PASS/P1A_PASS/DORM2F_WALK`）、`--audit`（`AUD-402/552` 贴图账不变、`AUD-411/412` 不变）；
  `--p22-shot --p22-tag=b5`（`over-shoulder`/`over-shoulder-dusk` 看主角，`--p22-crowdperf` 看人群）、`--p1i-uniform`（校服/姿态）、
  `--p22-shot --p22-tag=b5 --p22-duskpair`（若动 WGlow/Dusk 相关）。
- **性能观察**：清理类只应降 `prim`/`dc`/`vram` 或持平；`--p22-perf` 记录 `frame_ms/dc/prim/vram_mb`；
  若动 `VisualMeshBatcher`/`UniformVariants` 需复测 `--p22-crowdperf` 与 `--p22-perf`。

## 6. 截图 / 性能记录模板（写进批次报告）

```text
门禁：Rebuild 0 错/30 警；xUnit __/772；gdUnit4 __/4；check_no_code_geom PASS hits=__ baseline=__；
      headless SPIKE_PASS built=__ P1A_PASS checks=__ DORM2F_WALK 4/4；--audit SCENE_AUDIT_PASS checks=__ na=1 failures=0 groups=48/48；
      audit_code_geometry --check content_sites=__ baseline=__。
截图：<文件> 机位/时刻/用途（前后对照时列 old/new）。
性能：--p22-perf frame_ms=__ dc=__ prim=__ vram_mb=__（lows p1=__ worst=__）；
      perf_regression.ps1 结果（3 次中位数 vs baseline +8%）。
判据变更：旧 → 新 → 实测值 → 原因（无则不写）。
遗留：…
```