# V2a 立面空墙治理第一弹：09 机位左侧空山墙

> 日期：2026-12-25 ｜ 仓库：C:/Users/<user>/repo/DormitoryNotes ｜ 分支 `main` ｜ HEAD `634a3d8`
> 状态：**DONE（门禁全绿；工作区未 commit / 未 push）**
> 口径提醒：**门禁通过 ≠ 画面完成**。本批只处理 09 机位左侧那面空山墙（教学楼右翼东端山墙），不做其它立面 / 地面 / 光照，也不越界做 V3–V5。
> 本批改动仅限：`teach_wing_facade.glb`（升级重导出）+ `art/src/teach/teach_wings.blend` + `art/tools/build_teach_wings.py` + `devtools/Audit/SceneWiringAudit.cs`（仅新增 AUD-806）+ 本报告与 `reports/archive/blender-migration/v2a/` 证据。

---

## 1. 空墙定位结论（§1）

**结论：这面墙不是 1 号楼东山墙，而是「教学楼右翼（Vis_TeachWingFacade 右翼）的东端山墙」。**

定位方法（临时只读探针 `devtools/V2aProbe.cs`，已删）：以 09 固定相机 `(28,2,-63.5)`、`(pitch 0.014rad / yaw 57.99°)`、Fov=70、1564×1021 画幅建相机，对画面左侧条带做**软射线（Möller–Trumbore）逐三角形求交**，并对全部 MeshInstance3D 做 8 角点屏幕投影枚举。射线在左半幅（sx −0.95…−0.33）命中的都是同一平面 **x≈15.8**：

```
V2A_RAY sx=-0.95 sy=0.00 hit=Vis_WingWall/teach_wing_facade_Vis_WingWall_mesh t=12.55 at=(15.80,2.12,-60.56)
V2A_RAY sx=-0.45 sy=0.00 hit=Vis_WingWall/... t=12.27 at=(15.80,2.15,-64.83)
V2A_RAY sx=-0.33 sy=0.00 hit=Vis_WingWall/... t=12.50 at=(15.80,2.16,-66.21)
```

| 项 | 值 |
|---|---|
| 节点路径 | `/root/Main/Campus/TeachingScaleRoot/Vis_TeachFacade/Vis_TeachWingFacade/Vis_WingWall` |
| GLB | `assets/art/models/teach/teach_wing_facade.glb`（S26 两翼静态立面套件） |
| mesh 名 | `teach_wing_facade_Vis_WingWall_mesh`（8 个按材质合并 mesh 之一） |
| 材质（运行期） | `BuildingWing`（GeometryKit.BuildingWall 共享 ShaderMaterial，由 `ApplyTeachWingMaterials` 按 mesh 名覆盖）；GLB 内材质槽名 `TeachAsset_teach_wing_facade_0` |
| 尺度 | 墙盒 x[−0.2,15.8]、y[0,13]、z[−66.4,−54.4]（右翼）；**东端山墙平面 x=15.8，面宽 12m（z 向）、高 13m** |
| 朝向 | 山墙面法线 +X（朝东，正对宿舍前广场 / 09 机位） |
| 09 画面区域 | 画面左侧约 1/3（sx −1.0…−0.31）；因透视，可见的是山墙靠北一段（z≈−66.4…−60.2），其余被画框左缘裁掉 |
| 所属建筑 | 教学楼右翼（纯视觉侧翼，S26 资产化；不挂碰撞、不进 BuiltCount） |

补充：左翼（x[−42,−26]）的东山墙（x=−26）在 S26 已做「3 道线脚 + 3 列×4 层侧窗」，而**右翼东山墙（x=15.8）什么都没有**——这正是 09 那面空墙。

---

## 2. 改动与哈希（§2）

做法（对应工单 A 方案）：**升级并重导出既有 GLB**，在既有 mesh 上加细节，不新增独立可见批次。

### 2.1 文件清单

| 文件 | 改法 | SHA256 前 → 后 |
|---|---|---|
| `art/tools/build_teach_wings.py` | 在 `specs()` 末尾追加「右翼东山墙细节」97 个盒体（仅用既有 8 种材质） | （脚本，见 git diff；未单独计哈希） |
| `art/src/teach/teach_wings.blend` | 由脚本重生成 | `70db81a0…93bb1be` → `ef5743d5…b717107` |
| `assets/art/models/teach/teach_wing_facade.glb` | `export_teach.py --only teach_wing_facade --no-tex` 重导出 | `592920e7…0f0ff3a9` → `c6cb512b…74165874` |
| `assets/art/models/teach/teach_wing_facade.colliders.json` | **未改**（重新导出仍为空盒） | `34f70fbf…485281be`（前后同值） |
| `devtools/Audit/SceneWiringAudit.cs` | 仅新增 `AuditV2aWingGable()`（AUD-806）与 1 处调用 | — |

未动：其它既有 GLB/.blend/CC0 文件、`src/CampusSpike.cs`（行数保持 **8762**）、`src/World/V1Environment.cs`、8 个冻结 content_sites、B5d、雾/天空/光照/DayNight、`final-tour/` 原图。

### 2.2 表面数 / 三角面（前 → 后）

8 个 mesh 均**保持 1 surface**（材质槽数与顺序不变），`images=0`、`colliders=0`、节点名/层级不变。总三角面 **4728 → 5892（+1164）**：

| mesh | tris 前 → 后 | Δ | 新增盒数 |
|---|---|---:|---:|
| Vis_WingWall | 24 → 24 | 0 | 0（墙盒本身不动） |
| Vis_WingBand | 132 → 204 | +72 | 6 |
| Vis_WingFrame | 2892 → 3408 | +516 | 43 |
| Vis_WingAc | 96 → 276 | +180 | 15 |
| Vis_WingSeam | 696 → 936 | +240 | 20 |
| Vis_WingSill | 672 → 768 | +96 | 8 |
| Vis_WingPier | 168 → 228 | +60 | 5 |
| Vis_TeachLinkDeck | 48 → 48 | 0 | 0 |
| **合计** | **4728 → 5892** | **+1164** | **97** |

运行期复核（Godot 内实际 mesh）：`V2A_WING_TOTAL tris=5892`，8 节点 surf=1，材质引用与阴影口径不变。

### 2.3 落地细节（三层，全部贴 x=15.8 面、嵌入 0.05、向外凸出，无共面/无缝隙）

- **建筑层**：勒脚（0.24 厚凸 0.14，通长）、三道腰线（y=3.40/6.60/9.80）、女儿墙压顶（凸 0.20、两端各挑 0.18）、两端角壁柱（x=15.8 处凸 0.16）、两条竖向分格缝（z=−63.5 / −60.0）。
- **功能层**：**2 列 × 4 层真窗**（z=−64.9 / −62.1，层高与南立面 `WING_Y=[2.35,5.55,8.75,11.70]` 对齐；每樘含左右窗套、上下框、窗楣、窗台、深色扇面、窗下暗缝）、雨水管（近北角，含雨水斗/出水口/3 道卡箍）、通风百叶（ground 层 z=−60.7）、空调外机位（z=−62.1 窗下，含支架）、配电箱 + 电缆槽（z=−58.0）。
- **生活层**：贴墙宣传板（面 + 边框 + 标题条 + 两条支腿，z=−63.5）、壁挂标识牌（z=−60.7，y=2.2）。

约束核对：不改既有门/入口/台阶/牌匾/既有窗阵（均在南立面 z=−54.4，本批未触碰）；不遮 09 已验收元素（宿舍立面/广场盘/宿舍入口/中景）；细节与墙无可见缝隙、无悬空/穿模/漏光；零碰撞、零交互、零灯光、零 Label3D。

---

## 3. C# 接入与节点清单

**无新增节点、无摆放账、无需改 `CampusSpike.cs` / `V1Environment.cs`。** 细节全部作为既有 GLB 内既有 mesh 的新增三角面，运行期沿用 `InstantiateTeachAsset("teach_wing_facade")` + `ApplyTeachWingMaterials`（按 mesh 名换共享材质），因此：

- `SPIKE_BUILT nodes=1818` 不变；
- 材质仍走共享缓存（`IsSharedMaterial` true）；
- 阴影沿用 S26 原口径 **On**（本批未改，见 §9 偏离说明）。

---

## 4. AUD-806 内容（审计 226 → 227）

新增唯一断言 `AUD-806`（挂在既有组内，`_groups` 固定 48，不改任何旧断言）：

- `Vis_TeachWingFacade` 组在树；
- 8 个约定 mesh（Vis_WingWall/Band/Frame/Ac/Seam/Sill/Pier/TeachLinkDeck）齐备；
- 每个 mesh 恰 **1 surface**，mesh 资源名 = `teach_wing_facade_<名>_mesh`；
- 每个 mesh `MaterialOverride` 为共享材质（`IsSharedMaterial`）；
- `CastShadow == On`（锁定 S26 原口径未被本批改动）；
- 组内零碰撞；
- **8 mesh 总三角面 == 5892** 且 `Vis_WingWall == 24`（证明新细节存在且总量受控、墙盒未变）。

读数：`SCENE_AUDIT_PASS checks=227 na=1 failures=0 groups=48/48 unimplemented=0`（清理后复跑同值）。

---

## 5. 门禁逐项实际读数

环境：PowerShell 7 / bash 等价；`DOTNET_ROOT` 与 `PATH` 前置；Godot `~/.todo/tools/godot-4.7.2-mono/...console.exe`。日志全部在 `reports/archive/blender-migration/v2a/`。

| # | 命令 | 实际读数 | 日志 |
|---|---|---|---|
| 1 | `dotnet build DormitoryNotesGodot.csproj -t:Rebuild` | **0 错 / 30 警** | `rebuild.log` |
| 2 | `dotnet test tests/DormitoryNotesGodot.Tests.csproj` | **772 / 772，失败 0** | `xunit.log` |
| 3 | gdUnit4Net **冷缓存首跑**（移走 zip/lock 到 `%TEMP%\v2a_gdunit4_cache_20261225_100435`） | **4 / 4，失败 0** | `gdunit4-cold.log` |
| 4 | gdUnit4Net **热缓存重跑** | **4 / 4，失败 0** | `gdunit4.log` |
| 5 | `check_no_code_geom.py` | **PASS files=1 hits=1 baseline=1** | `check_no_code_geom.log` |
| 6 | `audit_code_geometry.py --check` | **PASS content_sites=8 baseline=8**（0 stale / 0 unclassified） | `audit_code_geometry.log` |
| 7 | `check_local_paths.py` | **PASS files=2665** | `check_local_paths.log` |
| 8 | `godot --headless --path . --quit-after 30000` | `SPIKE_BUILT nodes=1818`；`SPIKE_PASS built=1818 walked=101.4m on_floor=True`；`DORM2F_WALK 4/4 fell=False`；`P1A_PASS checks=1332` | `spike.log` |
| 9 | `godot --headless --path . -- --audit` | **SCENE_AUDIT_PASS checks=227 na=1 failures=0 groups=48/48** | `audit.log` / `audit-after-cleanup.log` |
| 10 | `--p22-perf --resolution 1564x1021 --quality=Medium` ×3 | 见 §6 | `p22-perf-1..3.log` |
| 11 | 临时探针 `--v2a-probe` | **V2A_PROBE_RESULT PASS tris=5892 nodes=8** | `probe-headless.log` |
| 12 | `check_glb.py` 被改 GLB | mesh 名 8/8 PASS；材质槽 `slots=1` PASS；`images=0`；TRIS/PIVOT FAIL（**kit 设计预期**，见 §9） | `check_glb.log` |

冷缓存口径：只移走 gdUnit4 归档 zip/lock，未清 imported/mono 全量缓存，**不写「全冷」**；两份日志都归档。

---

## 6. 性能 3 次读数与预算对照

固定口径：1564×1021、Medium、GUI 前台空闲；每格 3 次。

| 指标 | 本批预算 | 实测 1 / 2 / 3 | 取最大 | 结论 |
|---|---|---|---|---|
| dc | 三次全 ≤698（不得高于 V1 终态最大值 698） | **697 / 697 / 697** | 697 | **通过**：比 V1 终态 698/697/697 还低 1，净增 0，未新增可见批次 |
| prim | ≤ +25k | 884,734 / 884,734 / 884,734 | 884,734 | **通过**：相对 V1 终态最大 884,973 为 −239（视锥波动），远低于 +25k |
| vram | ≤1800 | 1757 / 1757 / 1757 | 1757 | **通过**：与 V1 终态持平 |
| frame_ms 中位 | ≤27.5 | 26.26 / 26.09 / 26.42 | 中位 **26.26** | **通过**：低于 V1 终态中位 26.41 |

> dc 结构说明：新增几何全部并入既有 8 个 mesh，未新增任何 MeshInstance / MultiMesh / surface，故 dc 不增；`--p22-perf` 相机视锥未见东山墙时新三角面被正常裁剪，prim 亦不增。

---

## 7. 截图证据与视觉核对

before（V1 终态对照，未改动）：`reports/archive/blender-migration/v1e/after/09-plaza-terrazzo-1300.png`
after：`reports/archive/blender-migration/v2a/after/`

| 文件 | 机位 | 时刻 | 作用 |
|---|---|---|---|
| `09-plaza-terrazzo-1300.png` | `(28,2.0,-63.5)` → `(16,2.2,-71)`，yaw 57.99° pitch 0.014 | 13:00 | 09 定点复拍（与 before 同口径，独立自由相机 Fov=70，隐藏玩家/UI） |
| `20-v2a-wall-close-0900.png` | `(24,3.0,-60.5)` → `(15.85,3.2,-63.2)` | 09:00 | 东山墙近景（偏正面）：2 列×4 层窗、腰线、勒脚、分格缝、宣传板、标识牌、空调位读得清 |
| `21-v2a-wall-close2-0900.png` | `(22,1.7,-61.0)` → `(15.85,2.6,-64.8)` | 09:00 | 低角度近景：窗台/窗楣/雨水管/百叶/宣传板支腿/勒脚 2m 内信息 |

**视觉核对结论**：09 after 中该墙由「纯平灰板」变为有层次（水平线脚 + 2×4 窗阵 + 雨水管 + 百叶 + 配电箱/空调 + 宣传板/标识），**不再违反「无空墙（2m 内有信息）」**；建筑层/功能层/生活层三层均可读。画面右侧宿舍立面与广场盘、宿舍入口、09 中景均未被遮挡；未见悬空、穿模、漏光、缝隙或 z-fighting。性能达标。

---

## 8. 临时工具清理确认

- 已删除：`devtools/V2aProbe.cs` + `.uid`、`devtools/V2aShot.cs` + `.uid`（`ls devtools/V2a*` 无残留）。
- `devtools/DevToolsEntry.cs` 已还原：移除本批新增的 `--v2a-probe` / `--v2a-shot` 两个分支，无 `V2a` 字样残留；devtools 重编译 **0 警告 0 错误**，清理后 `--audit` 复跑仍 `checks=227 ... failures=0`。
- 中间图片 `reports/archive/blender-migration/_v2a_left_crop.png`、`_v2a_full_small.png` 已删。
- 原始件备份留在 `%TEMP%\v2a_backup\`（原 GLB/blend/colliders），冷缓存备份留 `%TEMP%\v2a_gdunit4_cache_20261225_100435\`。
- `src/CampusSpike.cs` `wc -l` = **8762**（保持）；无残留 Godot 进程。

---

## 9. 偏离与降级说明（如实）

1. **AUD-806 断言的是 `CastShadow == On`，不是工单示例里的 Off**：S26 翼楼 kit 原本就是 On，本批只重导出几何；把阴影改成 Off 必须动 `CampusSpike.cs`（工单禁止，且会改 8762 行），故按「实际设计」锁定 On。V1 各批的「全 Off」是 V1 预算措施，与本既有 B2 资产无关。
2. **`check_glb.py` 结果为 FAIL（TRIS 5892 > 1500、PIVOT 非底面中心）**：与本批前的同件读数同类（原 GLB 也是 TRIS 4728 FAIL、PIVOT FAIL）——该套件是「多 mesh + pivot=世界原点」设计（PIPELINE §4 允许，运行期挂 `_teachingScaleRoot`），FAIL 属口径预期，不是回归。mesh 名/材质槽/images=0 均 PASS。
3. **12/13 等既有鸟瞰机位**不涉及本墙；本批只在 09 及两张自制近景核验。
4. **git 计数**：开工 192 行 porcelain → 交付 196 行（报告写完后）。构成：本批把 3 个**原本干净**的 tracked 文件改为已修改——`art/tools/build_teach_wings.py`、`art/src/teach/teach_wings.blend`、`assets/art/models/teach/teach_wing_facade.glb`（+3），另加新报告 `V2a-facade-blankwall.md`（+1）；`devtools/Audit/SceneWiringAudit.cs` 与 `src/CampusSpike.cs` 开工时已是「M」（B0–B6/V1 遗留），非本批新增计数。`reports/archive/blender-migration/v2a/**` 的 `.png/.log` 被 `.gitignore`（`reports/**/*.png`、`reports/**/*.log`）覆盖，不计数。`devtools/DevToolsEntry.cs` 已还原为干净（不在改动列表）。
5. **工作区未提交**：B0–B6 + V1a–V1e + 本批改动全部保持本地未提交；未 commit / 未 push。

---

## 10. 未解决风险

1. **dc 余量仍未回复**：本批 dc 697（比 V1 终态低 1），但红线 699 的结构性余量问题没变；后续批次仍需合批/复用。
2. **北翼北立面 / 右翼北立面仍空**：本批只治 09 视野内的右翼东山墙；右翼北立面（z=−66.4）在部分近景里仍是大空面（见 `20-...` 右半），不在本批范围。
3. **窗扇为深色实板**：受「玻璃留代码（WindowGlass shader 依赖 BoxMesh UV、S26 已论证）」约束，东山墙新窗用 `Vis_WingSeam` 深色实板代替玻璃，无天光渐变；如需与其它立面玻璃一致，需另立「山墙窗玻璃合批」小批。
4. **全部 CastShadow 仍为 On**（既有口径）；未做 V1 那种投影开关实验。
5. **测量口径敏感**：perf 必须固定 1564×1021 + Medium + GUI 前台；跨批对比前先统一分辨率。
