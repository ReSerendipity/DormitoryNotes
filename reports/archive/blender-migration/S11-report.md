# S11 · 教学楼立面窗阵 + 装饰（2026-11-29）

工单：`prompts/S11-facade-windows-trim.md`。仓库根 `C:\Users\<user>\repo\DormitoryNotes`。
本报告只写实测；证据不足处标「未证」。单位 m，坐标为**真实坐标**（S10 已撤 1.25×，局部＝世界）。

---

## 0. 基线与开工门禁

| 门禁 | 开工前实测 | 结论 |
|---|---|---|
| `dotnet build` | 0 error | 一致 |
| `dotnet test` | 605 通过 / 0 失败 | 一致 |
| SPIKE | `built=1944 waypoints=5` | 一致 |
| P1A | `checks=1094` | 一致 |
| SCENE_AUDIT | `checks=211 na=1 failures=0 groups=48/48` | 一致 |
| `verify_teach.py` | 开窗 FAIL=0 / 包络 FAIL=0 | 一致 |

`git fetch origin` 后 `HEAD..origin/main` 为 0（本地领先 48），无需 rebase；工作区维持开工前的未提交状态（S09/S10/S10b 改动叠加），本工单未执行任何 git 写操作。

**用户确认的两处口径**（开工前 AskQuestion）：
1. 装饰资产范围取「提示词 5 件 + 屋顶设备」——额外把教学楼屋顶天线资产化为 `teach_roof_equip.glb`，AUD-426 同步改口径。
2. 玻璃材质名取 `teach_glass`（沿用 kit 前缀，与 `lib_glass`/`cls_glass` 同约定）。

---

## 1. 造型：teach.blend 新增 8 个 collection

源文件 `art/src/teach/teach.blend`（18 collection）；建模 `art/tools/build_teach.py`（追加 S11 构造器）；
导出 `art/tools/export_teach.py`（KIT 表已加 8 项，复用 `export_kit.py`）。

### 1.1 窗模块（单樘）

口径：洞口 **1.9×1.6**、墙厚 **0.30**（`BuildingWithDoor` `const float wall = 0.3f`）；
模块**深 0.10 嵌在墙厚正中**（南墙 mid z=-54.15、东 -2.15、西 -25.85）；
pivot ＝ 洞口下沿中心（= 模块局部原点），外框+中竖挺+中横挺+窗台板（带 2 cm 滴水槽）＋独立玻璃。
玻璃为**独立 mesh**（关闭档名 `glass`、内倒档名 `glass_open`——Blender 数据块名全局唯一，
若都叫 `glass` 后者会被自动改成 `glass.001`），材质 `teach_glass`：Alpha=0.12 / Roughness=0.03 / 双面。

| glb | 内容 | 实测 X×Y×Z | tris | 材质槽 | 局部原点(pivot) | 锚点 G0（glb 内） |
|---|---|---|---|---|---|---|
| `teach_window_module` | 外框+中竖挺+中横挺+窗台板+滴水槽（concrete）＋玻璃×2 瓣（teach_glass） | 2.040 × 1.650 × 0.200 | 1084 | 2 mesh / 各 1 材质 | (0,-0.05,0) | (0, 0.05, 0) |
| `teach_window_module_open` | 同上，玻璃绕**上沿内倒 15°** | 2.040 × 1.650 × 0.478 | 1084 | 2 mesh / 各 1 材质 | (0,-0.05,-0.139144) | (0, 0.05, 0.139144) |

> 内倒 15° 使玻璃下沿内摆 0.373（穿出内墙面 0.22 进入室内）——这是「内倒窗」的物理摆幅，
> 8 樘抽样可见从室外读到倾斜玻璃；无碰撞，不参与物理。

### 1.2 装饰件

| glb | 内容 | 实测 X×Y×Z | tris | 预算 | pivot（落位 Position） |
|---|---|---|---|---|---|
| `teach_trim_lintel` | 门头压梁，**按窗洞分段**（`ClassroomLintelSkipLocalX()` 断点）；当前数据切出 **1 段** x[-18.45,-6.56] | 11.890 × 0.280 × 0.450 | 108 | 2k | (-12.505, 2.40, -53.96) |
| `teach_trim_belt` | 四道腰线（y=3.72/6.82/9.92/13.02，通长 23.6），断面 45° 切角 + 2 cm 滴水槽 | 23.600 × 9.460 × 0.140 | 992 | 3k | (-14, 3.64, -53.92) |
| `teach_pilaster` | 壁柱三段式（柱础 0.5/柱身 14.5/柱头 0.7，宽 0.42 深 0.22，基座/柱头加宽到 0.54/0.30） | 0.540 × 15.700 × 0.300 | 324 | 1.2k | (0,0,0)，实例摆 (x,0.15,-53.88) |
| `teach_clock` | 背坂 3.90×3.70 + 底板 3.10×2.95 + 边框 r1.075 + **钟面 r0.95 独立 mesh** + 时针/分针（10:10，指针单独 collection `teach_clock_hands`） | 3.900 × 3.700 × 0.375 | 1000 | 1.8k | (-14, 11.80, -53.8525) |
| `teach_ac_unit` | 空调外机 0.85×0.60×0.22 + 两根支架 + 0.36 m 冷凝水嘴（单 mesh 便于合批） | 0.850 × 0.960 × 0.300 | 440 | 1.0k | (0,-0.66,0)，实例摆 (x, y-0.66, -53.74) |
| `teach_roof_equip` | 屋顶天线：立杆 r0.03×2.2 + 三横杆（0.8/0.6/0.4） | 0.800 × 2.200 × 0.060 | 464 | 1.0k | (-8.72, 16.8, -60) |

- 材质：`teach_concrete`（框/腰线/壁柱/钟壳/空调）、`teach_metal`（指针）、`teach_plinth`（天线）、`teach_glass`。
  钟面在 Godot 侧另换共享浅色 Unshaded 材质（见 §3.4）。
- 碰撞：8 件 `.colliders.json` 均为 `{"units":"m","boxes":[]}`（纯视觉件）。
- 面数预算全部满足且留余量（最大利用率 66%）。

### 1.3 校验（`_s11_check_glb.log` 口径，逐条显式预算）

```
python art/tools/check_glb.py assets/art/models/teach/teach_window_module.glb \
  --size 2.040,1.650,0.200 --max-tris 1500 --pivot center \
  --require-mesh glass --require-alpha-material teach_glass --require-double-sided teach_glass   # RESULT PASS
python art/tools/check_glb.py .../teach_window_module_open.glb --size 2.040,1.650,0.478 --max-tris 1600 --tol-mm 8 \
  --require-mesh glass_open --require-alpha-material teach_glass --require-double-sided teach_glass  # RESULT PASS
python art/tools/check_glb.py .../teach_trim_lintel.glb --size 11.890,0.280,0.450 --max-tris 2000   # RESULT PASS
python art/tools/check_glb.py .../teach_trim_belt.glb   --size 23.600,9.460,0.140 --max-tris 3000   # RESULT PASS
python art/tools/check_glb.py .../teach_pilaster.glb    --size 0.540,15.700,0.300 --max-tris 1200   # RESULT PASS
python art/tools/check_glb.py .../teach_clock.glb       --size 3.900,3.700,0.375 --max-tris 1800   # RESULT PASS
python art/tools/check_glb.py .../teach_ac_unit.glb     --size 0.850,0.960,0.300 --max-tris 1000   # RESULT PASS
python art/tools/check_glb.py .../teach_roof_equip.glb  --size 0.800,2.200,0.060 --max-tris 1000   # RESULT PASS
```

`verify_teach.py` 重跑：**开窗 FAIL=0 / 包络 FAIL=0 / VERIFY_RESULT PASS**（85 洞不变）。

---

## 2. 集成：CampusSpike.cs

### 2.1 立面窗：三批 MultiMesh → 窗模块 MultiMesh（84 樘）

`BuildFacadeWindows` 的教学楼分支重写：

- 落位 84 樘 = **南 44 + 东 20 + 西 20**；南门洞格 (x=-14, y=2.4) **不装窗**。
- 南：`teachSouthX × teachFloors`，靶心 = 洞口下沿中心（x, y-0.8, -54.15），yaw 0；
  东：墙厚中面 x=-2.15，yaw +90；西：x=-25.85，yaw -90。
- 落位公式 `instance = Translation(target - R·G0) · R`，G0 由建模端打印的 `S11_ANCHOR` 给出。
- **抽样 8 樘内倒**：按 84 樘的有序序号 `seq % 11 == 0`（seq = 0/11/22/33/44/55/66/77，
  分布在南/东/西三面）。
- 合批：框 **84 樘一档**（内倒档只动玻璃、框几何与关闭档完全相同，故共用一档）；
  玻璃分**关闭 76 / 内倒 8**两档（半透材质单独覆盖，关掉投影）。共 **3 个 draw**
  （旧教学楼部分为 glass/frame/sill 3 批）。
- 新增 `LoadTeachSubMesh()`（从 glb 取子 mesh 并 Duplicate）与 `BuildTeachWindowBatch()`。
- 玻璃材质 Godot 侧 `GeometryKit.Solid("TeachWindowGlass", (0.86,0.93,0.95,0.12))`，
  Transparency=Alpha / Roughness=0.03 / CullMode=Disabled（共享，AUD-541 不破）。
- 夜景亮片 `WGlowT_*` 与 `DuskPane_*` 深度从 -53.990 移到 **-54.20**（新玻璃面 -54.144 之后 5 cm，
  读作「屋里开灯」），仍挂 `_teachingScaleRoot`（P1f 路径断言不变）。

### 2.2 立面装饰：代码件 → 资产

`BuildFacadeTrim` 增加 `visualFromAsset` 开关（仅教学楼传 true，食堂/宿舍路径逐字节不变）：

| 原代码件 | 处理 | 替代 |
|---|---|---|
| `TeachingBuilding_RoofTrim`（BuildingWithDoor） | 停用（屋面交资产） | `teach_slab_edges`（S09） |
| `Parapet_Teach_*` ×4 / `ParapetCap_Teach_*` ×4 | 停用 | `teach_slab_edges` |
| `PlinthBand_Teach_*` ×5 | 停用 | `teach_canopy`（S09） |
| `RoofAntenna_Teach_*` ×4 | 停用 | `teach_roof_equip` |
| `PorchLintel_Teach`（分段逻辑保留） | 改资产实例 | `teach_trim_lintel` |
| `Vis_TeachCanopy/_Soffit/_PorticoColumn×2/_PorticoBase×2/_EntranceStep×3` | 停用 | `teach_canopy` |
| `Vis_TeachBand` ×4 | 停用 | `teach_trim_belt` |
| `Vis_TeachPilaster` ×6 + `Vis_TeachTowerPilaster` ×6 | 停用 | `teach_pilaster` ×6 |
| `Vis_TeachAC/_Arm×2/_Drain` ×16（64 节点） | 停用 | `teach_ac_unit`（1 个 MultiMesh，16 实例） |
| `Vis_TeachClockPanel/_Plate/_Back/_Face` + `Vis_ClockHour/_Minute` | 停用 | `teach_clock`（指针节点名保持） |

- 新增 `MountTeachFacadeTrimAssets(campus)`：腰线 1 + 壁柱 6 + 钟 1 + 空调 1 批 + 屋顶天线 1 = **BuiltCount +10**。
- 壁柱外侧 2 道用 `Vis_TeachPilaster`（0.395 深灰褐）、中央 4 道用 `Vis_TeachTowerStone`（0.885 浅石）
  共享材质覆盖，沿用旧观感。
- 保留（非重复件，不在资产清单）：`Vis_TeachBrickPlinth`、`Vis_TeachCanopyEdge`、
  `Vis_TeachTowerSpandrel`（窗间墙）、`Vis_TeachTowerParapet`、细天线 `Vis_TeachAntenna*`。
- **碰撞一律未动**：外壳碰撞三角面、教室 `_Body`、语义区/锚点/灯光全部逐值不动；新资产零碰撞。

### 2.3 教室两跨真窗洞

`ClassroomPilot` 不再单独摆 `cls_window`（它比洞口大、会与新窗模块重影）；两格由立面窗模块的
`teach_glass`（α=0.12 双面半透）承担，**洞口尺寸与玻璃透明度口径未改**（G4「窗外看内」仍成立，
近景图可见室内白板/吊灯）。`OverrideGlass`/`ClassroomClearGlass` 一并移除。

### 2.4 钟面材质

资产把钟面拆成独立 mesh `clock_dial`；Godot 侧在 `MountTeachFacadeTrimAssets` 里给它换
`GeometryKit.Solid("Vis_ClockDial", (0.90,0.89,0.84))` + `ShadingMode=Unshaded`（恢复旧「白表盘」读感），
边框/背板保持混凝土色；整个钟 subtree `Layers=32`（与旧一致）。

---

## 3. 审计 / P1a 口径变更

| 判据 | 前 | 后（实测） | 说明 |
|---|---|---|---|
| AUD-707 | 玻璃109/框666/台111（111 樘） | 教学楼框84/玻璃76+内倒8；食堂+宿舍 玻璃27/框162/台27 | 几何来源变更，非放宽 |
| AUD-421 | 女儿墙 12 | 8（食堂4+宿舍4；教学在 `teach_slab_edges`） | 资产化 |
| AUD-422 | 压顶 12 | 8（同上） | 资产化 |
| AUD-423 | 勒脚 14 | 9（宿舍5+食堂4；教学五段在 `teach_canopy`） | 资产化 |
| AUD-426 | `RoofAntenna_`==4 | 资产 `Teach1F_RoofEquip` 在位且代码件计数 0 | 资产化 |
| AUD-430 | 读 `TeachingBuilding_RoofTrim`+`ParapetCap_Teach_F` | 教学楼改判 `Teach1F_ShellSlabEdges` 在位；食堂/宿舍口径不变 | 资产化 |
| AUD-708 | `Vis_Win` 零碰撞 | 扩到 `Vis_Win` + `Vis_TeachWin` | 加严 |
| P1a ⑦（教室玻璃） | 教室两格 `glass` 节点为共享实例 ×2 | 窗模块玻璃批 76 + 共享 + Alpha=0.12 | 资产化 |

审计判据只增不减（AUD-708 加严），其余为「换了几何来源」的口径重写，文案内写实测值。

---

## 4. 出图（4 张，09:00）与旧图备份

新增 dev-only 机位 `--p1t-teach-s11`（`src/P1tTeachS11Shot.cs`，同款最小运行栈，默认路径零变化）。
每次出图前把同名旧图**只增不改**地备份到 `reports/_before/`。

| 图 | 机位（真实坐标） | draw calls（整帧） |
|---|---|---|
| [s11-south-facade-0900.png](C:/Users/<user>/repo/DormitoryNotes/reports/s11-south-facade-0900.png) | 楼前 20m 正中略仰 (-14,0.85,-34) yaw 0 pitch 0.12 | **1877**（S10 同机位 1958，Δ-81） |
| [s11-south-east-45-0900.png](C:/Users/<user>/repo/DormitoryNotes/reports/s11-south-east-45-0900.png) | 东南 45° (3,2,-43) yaw 45 pitch 0.06 | 1592 |
| [s11-low-angle-0900.png](C:/Users/<user>/repo/DormitoryNotes/reports/s11-low-angle-0900.png) | 地面仰视 (-14,0.5,-42) yaw 0 pitch 0.30 | 1769 |
| [s11-window-closeup-0900.png](C:/Users/<user>/repo/DormitoryNotes/reports/s11-window-closeup-0900.png) | 一层西南角窗近景 (-24.6,0.85,-50.2) yaw 0 pitch 0.38 | 1343 |

旧图备份（`reports/_before/`）：`s11-south-facade-0900.png`、`s11-south-east-45-0900.png`、
`s11-low-angle-0900.png`、`s11-window-closeup-0900.png`（首轮版本，便于对照；此后备份不再覆盖）。
S10 三张历史件（s10-*）仍在 `_before/`，本工单未重跑 `--p1t-teach`。

---

## 5. 门禁终检（全绿）

| 门禁 | 结果 |
|---|---|
| `dotnet build DormitoryNotesGodot.csproj` | **0 error / 36 警告**（与基线同） |
| `dotnet test tests/DormitoryNotesGodot.Tests.csproj` | **605 通过 / 0 失败** |
| `--headless --quit-after 30000` | **SPIKE_PASS built=1935**（基线 1944，**Δ-9**）/ **P1A_PASS checks=1094** |
| `--headless -- --audit` | **SCENE_AUDIT_PASS checks=211 na=1 failures=0 groups=48/48 unimplemented=0** |
| `verify_teach.py` | **PASS**（开窗 FAIL=0、包络 FAIL=0、85 洞不变） |
| `check_glb.py` ×8 | **全 PASS** |

**SPIKE built 1944 → 1935（Δ-9）拆解**（实测，非调低）：
屋面薄板 +3→+2（-1）、BuildFacadeTrim 跳过女儿墙/压顶 -8、勒脚 -5、天线 -4、压梁分段 -1，
新增资产实例 +10（腰线 1 + 壁柱 6 + 钟 1 + 空调批 1 + 屋顶天线 1）= **-9**。

**draw call 变化**：南立面同机位 1958 → 1877（-81）。旧「玻璃109/框666/台111」三批中，
教学楼 84 樘不再走 code 盒；新窗模块 3 批 + 食堂/宿舍旧 3 批，另装饰合并（16 台空调 64 节点 → 1 批）。

---

## 6. 偏差与遗留

1. **窗模块「内扇」以中竖挺+中横挺表达**，未做独立扇框（工单列了「内扇」，但用户消息只要求
   「框/中挺/玻璃」；为控面数 <1.5k 未建独立扇料）。如需独立扇框可后续补。
2. **壁柱宽度统一 0.42**：原中央四道塔柱为 0.60 宽（浅石），现统一成 0.42 三段式 + 浅石材质覆盖，
   宽度差未保留（观感差异：中央壁柱比 S10 略细）。窗间墙（spandrel）保留，中央浅石带的读感仍在。
3. **屋顶水箱未资产化**：教学楼代码本来就没有水箱（`roofTank:false`），`teach_roof_equip` 只含天线；
   宿舍水箱 9 件仍是代码件（S11 是教学楼立面批，未越界）。AUD-425 口径未变。
4. **内倒窗抽样**：`seq % 11 == 0` 得 8 樘（南 4 / 东 2 / 西 2），内倒后玻璃下沿进入室内 0.22，
   从室内看会看到玻璃面斜出；从室外读作「开启的窗」。未证室内观感是否接受。
5. **宿舍 / 食堂立面窗未资产化**：仍为旧三批 MultiMesh（27/162/27），工单只要求教学楼 84 樘；
   后续若要做全校窗阵需另开工单。
6. **`--p1g-shot` 教室机位未重跑**（超出本工单范围）；其相机坐标仍是缩放世界值的历史问题见 S10 §6.4。
7. **PIPELINE.md §9 的基线数字已过期**（写的是 built=1979 / checks=1091 / audit 210），本工单未改
   （非工单范围）；当前真值见 §5。
8. 命令踩坑（供 S12+ 复用）：
   - Blender 无头下 `bound_box`/`matrix_world` 取包围盒时，圆柱/圆盘助手必须与 `box_obj` 一样
     按当前 `PIVOT` 换算，否则 `set_pivot` 非零的件会整体偏移（本批 roof_equip/ac_unit 都踩过）；
   - Blender 数据块名**全局唯一**，两个 collection 里的 `glass` 会被自动改名 `glass.001`，
     多档变体要显式命名（`glass` / `glass_open`）；
   - 旋转要在**局部空间**做（`_b` 已把 local 映到 baked），直接对 baked 网格转会错轴。

## 7. S11b · 立面近景复看三处修正（2026-11-30）

工单：用户消息「S11b2：只修 S11 立面近景三处，不扩范围」。基线（用户给定）：
`build 0 / test 605 / SPIKE built=1935 / P1A 1094 / audit 211 na=1 failures=0`。
诊断裁图沿用上一轮留在 `reports/_s11b_tmp/` 的 `J_center_zoom / K_center_col_full / G_central_band`，未重复裁。

### 7.1 三处根因（实测）

**① 近景通高深色大柱 = 外侧两道壁柱（不是落水管）。**
`--s11b-hide=Pilaster`（临时诊断钩子，用后已删）重渲染：暗柱消失，确认来自 `teach_pilaster` 实例。
- 落位 `pilasterX = {-23.6,-18.2,-15.4,-12.7,-9.8,-4.4}`（S10 旧值直译），其中 **-23.6 / -9.8 / -4.4 不在窗间缝正中**；
  窗模块框外缘宽 2.04、窗洞 1.9，窗间缝仅 0.56，0.42 宽的柱身（含 0.54 柱础/柱头）在 -23.6 处压进
  x=-24.6 窗框 0.23、在 -4.4 处压进 x=-3.4 窗框 0.23 → 近景读作「把窗框切两半」。
- 材质：外侧两道 `Vis_TeachPilaster` 0.395 深灰褐（S10 旧观感），在 SW 角近景（相机 x=-24.6）贴脸且厚重。
- 雨水管（`DrainPipe_Teach_L/R`，d0.16）在**北面** z=-66.06，南立面近景不可见，排除。

**② 窗台白挑檐边缘锯齿 = 两类共面 z-fighting（Blender 逐面扫描实测）。**
把 `teach_window_module` 按 Godot 同口径摆进某窗洞后做共面重叠面对扫描，命中两类：
- `teach_shell_*` 泛水（窗台白挑檐）背面 z=-54.30 与**墙内面**共面（每个窗洞 1 处）；
- 窗模块框料外缘（x=±0.95 / y=0 / y=1.6）与**洞口披露面**逐面共面（四面全周）——这是近景外缘锯齿的主因。

**③ 中央白色竖带：查证为「非漏做」，按依据保留。**
- S09 洞口表：中心列 x=-14 有 5.5/8.6/11.7/14.8 四个窗洞 + 2.4 门洞（全楼 85 洞，`verify_teach.py` 复核 FAIL=0）。
- `BuildFacadeWindows` 实落 84 樘**含中心列四樘**（仅门洞格跳过）；渲染实测中心列可见窗：11.7 下半 / 8.6 / 5.5。
- 顶部 14.8 窗洞被 S11 钟龛面板（`clock_panel` y 11.80–15.50、x -15.95..-12.05）整洞遮挡，11.7 上半被遮 0.7；
  参考图 `reports/ref-c2-building.png` 的钟塔同样是「钟上方实心、钟下为窗」→ 属既有钟龛叠加口径（S10 同款），
  非本批漏做，**不改几何**；「实心钟塔墙」的表述亦不准确（墙体开洞与窗模块均在位）。

### 7.2 处置（只改这三处）

建模端 `art/tools/build_teach.py`：

| 处 | 改动 |
|---|---|
| 壁柱 | 总宽收到 0.30 内（柱身 0.24 / 柱础·柱头 0.30，进深不变）；`PILASTER_X` 与 Godot 侧同步改为**窗间缝居中** `-23.3/-18.1/-15.4/-12.7/-10.0/-4.7` |
| 泛水（南/东/西） | 整体外移 **2.5 mm**（内端 `ZF-WALL+0.0025`，**外挑量仍 8 mm**），外口上下棱各加 **0.8 mm** 倒角；`finish` bevel 由 4 mm 收到 0.8 mm |
| 窗模块框 | 四条框料外缘各**外移 2.5 mm**（外缘 1.905×1.605，嵌入洞口边，消除与披露面的共面），倒角 0.8 mm |

Godot 端 `src/CampusSpike.cs`：壁柱六道改居中落位；**外侧两道改墙面同色** `(0.56,0.59,0.60)`（原深灰褐），
中央四道保持浅石 `(0.885,0.868,0.822)`；节点名/数量/BuiltCount 口径不变（仍 +10）。

重导 GLB：`teach_pilaster` / `teach_shell_south` / `teach_shell_east` / `teach_shell_west` /
`teach_window_module` / `teach_window_module_open`（`--only` 定向导出，其余件未动）。

### 7.3 校验与门禁（全绿）

`check_glb.py` 显式预算逐件：

```
teach_shell_south        --size 23.400,16.200,0.308  --max-tris 18000   PASS（13676 tris）
teach_shell_east/west   --size 0.308,16.200,12.000  --max-tris  8000   PASS（6400 / 6396 tris）
teach_window_module     --size 2.040,1.6525,0.200   --max-tris  1500   PASS（1084）
teach_window_module_open--size 2.040,1.6525,0.4783 --max-tris  1600   PASS（1084）
teach_pilaster          --size 0.300,15.700,0.300   --max-tris  1200   PASS（324）
```

- `verify_teach.py`：**开窗 FAIL=0 / 包络 FAIL=0 / VERIFY_RESULT PASS**；85 洞不变，包围盒最大偏差 **8.0 → 6.8 mm**。
- `dotnet build` **0 error / 36 警告**；`dotnet test` **605 通过 / 0 失败**；
- `--headless --quit-after 30000`：**SPIKE_PASS built=1936**（= 基线 1935 + 另一在制批 DuskPlazaFill 的一盏灯，
  见 `reports/archive/legacy/wo00-03-visual-firstpass-2026-11-30.md`，非本批）/ **P1A_PASS checks=1094**；
- `--headless -- --audit`：**SCENE_AUDIT_PASS checks=211 na=1 failures=0 groups=48/48 unimplemented=0**。

### 7.4 出图与目检

复跑 `--p1t-teach-s11`（旧图仍在 `reports/_before/`，只增不改）：

| 图 | draw calls（S11 原） | 目检 |
|---|---|---|
| [s11-south-facade-0900.png](C:/Users/<user>/repo/DormitoryNotes/reports/s11-south-facade-0900.png) | **1884**（1877） | 左右各一道深色大柱消失，窗框不再被切 |
| [s11-south-east-45-0900.png](C:/Users/<user>/repo/DormitoryNotes/reports/s11-south-east-45-0900.png) | 1599（1592） | 东南 45° 同 |
| [s11-low-angle-0900.png](C:/Users/<user>/repo/DormitoryNotes/reports/s11-low-angle-0900.png) | 1776（1769） | 仰视无黑柱 |
| [s11-window-closeup-0900.png](C:/Users/<user>/repo/DormitoryNotes/reports/s11-window-closeup-0900.png) | 1350（1343） | 同坐标 6× 放大：框缘「拉链状」锯齿消失，仅余贴图颗粒 |

### 7.5 环境偏差（非本批引入，如实记录）

1. **WO-01（PC 默认越肩第三人称）与 WO-08（Tripo 角色 / 人群牌）在工作区在制**：固定机位一度被
   相机臂带偏、且角色/路人牌入镜。`src/P1tTeachS11Shot.cs` 内加了 dev-only 处理：落位后压回第一人称、
   隐藏玩家可视子树与相机附近 `Crowd_Queue_*`，并**等两帧再存图**（SaveShot 取当前帧，隐藏需先过一帧）。
   仅影响该 dev-only 机位，玩法默认与默认路径零变化。
2. 广场地材/植被/新灯杆等为 WO-03/WO-05 等并行批的未提交改动，重出图里会一并出现，与本批三处无关。

S11_DONE

---

S11B_DONE
