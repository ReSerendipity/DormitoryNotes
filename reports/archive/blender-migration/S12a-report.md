# S12a · 图书馆资产段（只出资产 + 独立预览，不接场景）（2026-11-29）

## 一、结论

- 图书馆 kit 7 件视觉资产完成：`art/src/lib/lib.blend`（7 个 collection）→ **7 个 glb + 7 个 `.colliders.json`**，
  全部 `python art/tools/check_glb.py <glb> --max-tris <该件预算>` **PASS**（ROOT/CAMERA/LIGHT/TRIS/MATERIAL/PIVOT/SIZE/ORIENT 全绿，
  逐件显式传预算，未用默认 1500；日志 `_s12_check_glb.log`）。
- 硬口径落实：**pivot 底面中心**（7 件 cx=0 / cz=0 / ymin=0）；贴图按 PIPELINE §5 走 `export_kit.py --tex-max`——
  最大边 >1.5 m 的 5 件内嵌 **2048²**，≤1.5 m 的阅览桌（1.40 m）与吊灯（1.305 m）内嵌 **1024²**；
  碰撞盒短名统一 `body`（PIPELINE §7）。
- 范围按本次指令：书架（双面 + 靠墙）、阅览桌、服务台、窗、门、灯；**不含**外壳与阅览椅（见 §二、§八.1）。
- 预览 21 张（每件 front/side/iso）：`previews/S12/<件名>/preview_*.png`。
- 未改任何 C#、未跑 dotnet / Godot、未接场景、未动 `export_kit.py` / 两份 README / `PIPELINE.md` / `teach.blend` 与教材目录（见 §九）。

## 二、范围与尺寸口径

工单 `prompts/S12-library.md` 列了 8 件（含 `lib_shell` / `lib_chair_read`）；本次用户指令为
「书架、阅览桌、服务台、窗、门、灯」，故本段交付 7 件，外壳与阅览椅**不在本段**（留后续段，见 §八.1）。

| 件 | 尺寸口径出处 |
|---|---|
| `lib_door` | `BuildLibrary`（CampusSpike.cs:3853-3984）：门洞 3.0×3.7、门框三边外缘 3.64×3.9、双扇各 1.36×3.5（中缝 0.08）、把手 0.05×0.28×0.05；代码门框底 y=0.2 埋入基座（楼内地面 0.3），资产从地面起建 |
| `lib_window` | 同函数 `LibWin_*`：玻璃片 0.15×2.4×2.2 @ y=5.4、z=-64.9/-61.64/-58.38/-55.12（正/背各 4） |
| `lib_shelf_double` / `lib_shelf_wall` / `lib_counter` / `lib_table_read` / `lib_lamp_pendant` | 代码**无对应盒体**（源仓盒拼未在 spike 实现）；按工单尺寸/常规图书馆家具定：双面架 1.20×0.62×2.20（6 层两面）、靠墙架 1.00×0.30×2.00（5 层）、借阅台 1.84×0.64×1.10、阅览桌 1.40×0.80×0.75（工单 1.4×0.8）、吊灯与教室同形制 0.55×1.305×0.55 |

坐标口径：Blender Metric / Scale 1.0；1 unit = 1 m；导出 +Y Up；资产正面朝 -Z（glTF）= Blender +Y；pivot 底面中心。

## 三、资产表

源文件 `art/src/lib/lib.blend`（7 collection）；建模 `art/tools/build_lib.py`；导出 `art/tools/export_lib.py`（复用 `export_kit.py`）；
贴图 `assets/art/textures/lib/lib_{trim,orm,normal}.png`（2K，`art/tools/gen_lib_textures.py` 生成，4 区：wood / book 彩条 / steel / shade）。
尺寸为 glTF 实测（X, Y=高, Z=深）；包围盒 min 为 Blender 局部（x, y, z）。

| glb | 内容 | 实测尺寸 X×Y×Z (m) | tris | 材质槽 | pivot | 包围盒 min (x,y,z) | tex-max | 大小 |
|---|---|---|---|---|---|---|---|---|
| `lib_shelf_double` | 双面书架：中板贯通 + 端板/顶板/踢脚 + 6 层×两面低模书脊条（81 条） | 1.200 × 2.200 × 0.620 | 1720 | 1（lib_kit） | 底面中心 | (-0.600,-0.310,0) | 2048 | 1.20 MB |
| `lib_shelf_wall` | 靠墙书架：背板 + 5 层 + 书脊条（26 条） | 1.000 × 2.000 × 0.300 | 752 | 1（lib_kit） | 底面中心 | (-0.500,-0.150,0) | 2048 | 1.11 MB |
| `lib_counter` | 借阅台：台面/前板/侧板/背抽三层 + 钢拉手/踏脚 | 1.840 × 1.100 × 0.6405 | 912 | 1（lib_kit） | 底面中心 | (-0.920,-0.320,0) | 2048 | 1.10 MB |
| `lib_table_read` | 阅览桌：台面 + 四腿 + 围裙 + 裙板 | 1.400 × 0.750 × 0.800 | 824 | 1（lib_kit） | 底面中心 | (-0.700,-0.400,0) | 1024 | 0.71 MB |
| `lib_window` | 高窗模块：外框/中竖挺/窗台 + 独立玻璃 mesh `glass` | 2.240 × 2.400 × 0.200 | 608 | 2（lib_kit + lib_glass） | 底面中心 | (-1.120,-0.100,0) | 2048 | 1.08 MB |
| `lib_door` | 双开门：黑背板 + 门框三边 + 双扇（双嵌板）+ 把手 | 3.640 × 4.020 × 0.475 | 912 | 1（lib_kit） | 底面中心 | (-1.820,-0.238,0) | 2048 | 1.10 MB |
| `lib_lamp_pendant` | 吊灯：吊杆 + 开口灯罩（双面）+ 匀光板（自发光） | 0.550 × 1.305 × 0.550 | 404 | 2（lib_lamp_shade + lib_lamp_glow） | 底面中心 | (-0.275,-0.275,0) | 1024 | 0.69 MB |

- 面数上限（工单）：2.2k / 1.6k / 1.4k / 1.2k / 1.5k / 1.4k / 2.0k → 全部满足且留余量。
- 倒角：大件 0.008–0.010、薄片 0.003–0.005（书架层板前缘 3 mm）；书脊条不做倒角（低模条）。
- 碰撞：7 件均 1 个 `body` 盒，尺寸 = 视觉 mesh 实测包围盒（`sync_collider` 从 mesh 反算，避免手工尺寸漂移）；
  书架/台/桌可挡人；窗/门模块给整件盒供集成取舍；灯盒覆盖整灯（挂 3 m 以上，不影响行走）。

## 四、贴图与导出（复现命令）

```powershell
python art/tools/gen_lib_textures.py --out-dir assets/art/textures/lib
blender -b --factory-startup -P art/tools/build_lib.py -- --out art/src/lib/lib.blend --textures assets/art/textures/lib
blender -b art/src/lib/lib.blend -P art/tools/export_lib.py -- --out assets/art/models/lib
```

- `--tex-max` 由 `export_lib.py` 逐件自动选：最大边 >1.5 m → 2048，否则 1024；导出后内嵌贴图已核对：
  `lib_table_read` / `lib_lamp_pendant` = 1024²，其余 5 件 = 2048²。
- 每 glb 内嵌 trim/orm/normal 三张（共用同一 2K atlas，UV 分区采样）；单件 ≤2 材质槽。
- `.import` 未生成（本段禁跑 Godot），留集成会话首次导入时产出（与 S09 同口径）。

## 五、check_glb 实际输出（`_s12_check_glb.log`，逐件显式预算）

```
CHECK assets\art\models\lib\lib_shelf_double.glb
  PASS  ROOT 单根  [roots=1]
  PASS  CAMERA 无相机  [cameras=0]
  PASS  LIGHT 无灯光  [lights=0]
  PASS  TRIS 面数上限  [1720 <= 2200]
  PASS  MATERIAL 材质槽 <= 2  [slots=1]
  PASS  PIVOT 底面中心  [cx=0.0000 cz=0.0000 ymin=0.0000 tol=0.0050]
  PASS  SIZE 对设计尺寸 ±tol  [实测=(1.2000,2.2000,0.6200) 设计=(1.200,2.200,0.620)]
  PASS  ORIENT 正面朝 -Z  [根无旋转]
RESULT PASS
EXIT=0
CHECK assets\art\models\lib\lib_shelf_wall.glb
  PASS  ROOT 单根  [roots=1]
  PASS  CAMERA 无相机  [cameras=0]
  PASS  LIGHT 无灯光  [lights=0]
  PASS  TRIS 面数上限  [752 <= 1600]
  PASS  MATERIAL 材质槽 <= 2  [slots=1]
  PASS  PIVOT 底面中心  [cx=0.0000 cz=0.0000 ymin=0.0000 tol=0.0050]
  PASS  SIZE 对设计尺寸 ±tol  [实测=(1.0000,2.0000,0.3000) 设计=(1.000,2.000,0.300)]
  PASS  ORIENT 正面朝 -Z  [根无旋转]
RESULT PASS
EXIT=0
CHECK assets\art\models\lib\lib_counter.glb
  PASS  ROOT 单根  [roots=1]
  PASS  CAMERA 无相机  [cameras=0]
  PASS  LIGHT 无灯光  [lights=0]
  PASS  TRIS 面数上限  [912 <= 1400]
  PASS  MATERIAL 材质槽 <= 2  [slots=1]
  PASS  PIVOT 底面中心  [cx=0.0000 cz=0.0000 ymin=0.0000 tol=0.0050]
  PASS  SIZE 对设计尺寸 ±tol  [实测=(1.8400,1.1000,0.6405) 设计=(1.840,1.100,0.640)]
  PASS  ORIENT 正面朝 -Z  [根无旋转]
RESULT PASS
EXIT=0
CHECK assets\art\models\lib\lib_table_read.glb
  PASS  ROOT 单根  [roots=1]
  PASS  CAMERA 无相机  [cameras=0]
  PASS  LIGHT 无灯光  [lights=0]
  PASS  TRIS 面数上限  [824 <= 1200]
  PASS  MATERIAL 材质槽 <= 2  [slots=1]
  PASS  PIVOT 底面中心  [cx=0.0000 cz=0.0000 ymin=0.0000 tol=0.0050]
  PASS  SIZE 对设计尺寸 ±tol  [实测=(1.4000,0.7500,0.8000) 设计=(1.400,0.750,0.800)]
  PASS  ORIENT 正面朝 -Z  [根无旋转]
RESULT PASS
EXIT=0
CHECK assets\art\models\lib\lib_window.glb
  PASS  ROOT 单根  [roots=1]
  PASS  CAMERA 无相机  [cameras=0]
  PASS  LIGHT 无灯光  [lights=0]
  PASS  TRIS 面数上限  [608 <= 1500]
  PASS  MATERIAL 材质槽 <= 2  [slots=1]
  PASS  PIVOT 底面中心  [cx=0.0000 cz=0.0000 ymin=0.0000 tol=0.0050]
  PASS  SIZE 对设计尺寸 ±tol  [实测=(2.2400,2.4000,0.2000) 设计=(2.240,2.400,0.200)]
  PASS  ORIENT 正面朝 -Z  [根无旋转]
RESULT PASS
EXIT=0
CHECK assets\art\models\lib\lib_door.glb
  PASS  ROOT 单根  [roots=1]
  PASS  CAMERA 无相机  [cameras=0]
  PASS  LIGHT 无灯光  [lights=0]
  PASS  TRIS 面数上限  [912 <= 1400]
  PASS  MATERIAL 材质槽 <= 2  [slots=1]
  PASS  PIVOT 底面中心  [cx=0.0000 cz=0.0000 ymin=0.0000 tol=0.0050]
  PASS  SIZE 对设计尺寸 ±tol  [实测=(3.6400,4.0200,0.4750) 设计=(3.640,4.020,0.475)]
  PASS  ORIENT 正面朝 -Z  [根无旋转]
RESULT PASS
EXIT=0
CHECK assets\art\models\lib\lib_lamp_pendant.glb
  PASS  ROOT 单根  [roots=1]
  PASS  CAMERA 无相机  [cameras=0]
  PASS  LIGHT 无灯光  [lights=0]
  PASS  TRIS 面数上限  [404 <= 2000]
  PASS  MATERIAL 材质槽 <= 2  [slots=1]
  PASS  PIVOT 底面中心  [cx=0.0000 cz=0.0000 ymin=0.0000 tol=0.0050]
  PASS  SIZE 对设计尺寸 ±tol  [实测=(0.5500,1.3050,0.5500) 设计=(0.550,1.305,0.550)]
  PASS  ORIENT 正面朝 -Z  [根无旋转]
RESULT PASS
EXIT=0
```

对应命令（逐件显式 `--max-tris` 与 `--size`）：

```powershell
python art/tools/check_glb.py assets/art/models/lib/lib_shelf_double.glb --size 1.200,2.200,0.620 --max-tris 2200 --pivot center
python art/tools/check_glb.py assets/art/models/lib/lib_shelf_wall.glb   --size 1.000,2.000,0.300 --max-tris 1600 --pivot center
python art/tools/check_glb.py assets/art/models/lib/lib_counter.glb      --size 1.840,1.100,0.640 --max-tris 1400 --pivot center
python art/tools/check_glb.py assets/art/models/lib/lib_table_read.glb   --size 1.400,0.750,0.800 --max-tris 1200 --pivot center
python art/tools/check_glb.py assets/art/models/lib/lib_window.glb       --size 2.240,2.400,0.200 --max-tris 1500 --pivot center
python art/tools/check_glb.py assets/art/models/lib/lib_door.glb        --size 3.640,4.020,0.475 --max-tris 1400 --pivot center
python art/tools/check_glb.py assets/art/models/lib/lib_lamp_pendant.glb --size 0.550,1.305,0.550 --max-tris 2000 --pivot center
```

## 六、预览清单（`reports/archive/blender-migration/previews/S12/`，共 21 张）

| 件 | 文件 |
|---|---|
| lib_shelf_double | `lib_shelf_double/preview_{front,side,iso}.png` |
| lib_shelf_wall | `lib_shelf_wall/preview_{front,side,iso}.png` |
| lib_counter | `lib_counter/preview_{front,side,iso}.png` |
| lib_table_read | `lib_table_read/preview_{front,side,iso}.png` |
| lib_window | `lib_window/preview_{front,side,iso}.png` |
| lib_door | `lib_door/preview_{front,side,iso}.png` |
| lib_lamp_pendant | `lib_lamp_pendant/preview_{front,side,iso}.png` |

渲染：`blender -b --factory-startup -P art/tools/render_preview.py -- <glb> <out_dir>`（EEVEE，800×800；glTF 正面 -Z 导入后置于 +Y 机位）。

## 七、与世界坐标对位说明

图书馆世界落位（`BuildLibrary`，Cx=-40、Cz=-60、宽 14 沿世界 z、深 11 沿世界 x）：
主体 `Main` = (11, 9, 14) @ y∈[0.3, 9.3] → **室内地面 y=0.3**，室内可用 x∈[-45.3,-34.7]、z∈[-66.8,-53.2]；
门向 +x（东脸 x=-34.5），门廊/门模块在东侧。

**通用公式**：资产原点在底面中心、正面 glTF -Z；集成用 Transform3D 给位置与 yaw。
「高差」= 落位 y − 0.3（家具落地）；「朝 +x」= Godot `RotationDegrees=(0,-90,0)`，「朝 -x」= `(0,90,0)`，
「朝 +z」= `(0,180,0)`，「朝 -z」= `(0,0,0)`。

| 件 | 世界对位（积分会话执行） |
|---|---|
| `lib_door` | 中心 **(-34.4125, 0.3, -60)**，`RotationDegrees=(0,-90,0)`。模块背缘落 -34.65（=代码 Doorway 背面 doorX-0.15）、把手前缘落 -34.175（=doorX+0.325），与代码逐值对齐；模块高 4.02 = 代码可见段 0.3..4.32 |
| `lib_window` | 中心 **(Cx±5.56, 5.4, z_i)**，z_i = -64.9 / -61.64 / -58.38 / -55.12；东面 yaw -90、西面 yaw +90。模块厚 0.20（含窗台板）比代码玻璃片 0.15 厚 5 cm，玻璃净面积 2.06×2.26 略小于代码洞 2.2×2.4（见 §八.4） |
| `lib_shelf_double` ×6（建议） | (-44.2, 0.3, -64.5/-61.5/-58.5) 与 (-36.8, 0.3, -64.5/-61.5/-58.5)，yaw 0（双面，两面都可浏览） |
| `lib_shelf_wall` ×4（建议） | 北墙 (-44.0, 0.3, -66.8)、(-41.5, 0.3, -66.8) yaw 180；南墙 (-44.0, 0.3, -53.2)、(-41.5, 0.3, -53.2) yaw 0（背面贴墙） |
| `lib_counter` ×1（建议） | (-36.0, 0.3, -64.0)，yaw -90（正面朝 +x，迎门） |
| `lib_table_read` ×4（建议） | (-42.5, 0.3, -64.5)、(-40.0, 0.3, -64.5)、(-42.5, 0.3, -60.0)、(-40.0, 0.3, -60.0)，yaw 0 |
| `lib_lamp_pendant` ×6（建议） | 吊杆顶贴屋面 y=9.3 → 根 y=9.3−1.305=**7.995**；(-42.5, 7.995, -64.5/-60.0/-56.0) 与 (-40.0, 7.995, …) |

> 家具 5 件代码无对应盒体，以上坐标为**建议布局**（避开入口门洞 z∈[-61.82,-58.18] 与书架列），集成可按现场调整；
> 但 **门/窗必须按上表世界值落位**（与代码门洞/窗片逐值对齐）。审计按名找节点（AUD-619b/c：`DoorLeaf_`/`DoorFrame_`/`DoorHandle_`/`Pillar_`/`LibWin_` 计数），
> 集成时节点名需沿用现有命名口径。

## 八、偏差与遗留

1. **范围口径**：工单列 8 件（含 `lib_shell`/`lib_chair_read`），本段按用户指令只做「书架、阅览桌、服务台、窗、门、灯」7 件；
   **外壳与阅览椅未做**，留后续段（若验收要求本段补齐，可在此 kit 内追加 collection）。
2. **门 pivot**：工单写「pivot 铰链边」，用户硬口径「pivot 底面中心」→ 取**底面中心**；
   本门为固定双开模块（代码门扇亦无开合逻辑），不需要铰链 pivot。
3. **门框底部**：代码门框底 y=0.2（埋进基座 0.1），资产从室内地面 0.3 起建（module 底 0），可见段一致。
4. **窗模块厚度**：代码 `LibWin_*` 是 0.15 厚玻璃片（无框）；资产做成含框+窗台的 0.20 厚模块，
   玻璃净面积 2.06×2.26（代码洞 2.2×2.4，四周搭接 7 cm）。集成若要求玻璃满洞，可把框截面收窄或把模块缩到 1.94×2.14。
5. **家具为新增**：spike 代码无书架/台/桌/灯盒体（源仓盒拼未直译），尺寸按工单与常规选定；布局坐标为建议值。
6. **书脊条**：按工单「低模书脊条、3 种厚度变体、单 mesh 单材质、不做逐本」，每条一个随机书脊色（atlas `book` 区），
   单件仍 1 个材质槽（UV 分区采样）→ 可 MultiMesh 合批。
7. **玻璃 alpha**：`lib_glass` Alpha=0.18（教室 `cls_glass` 为 0.12）；图书馆高窗代码用深色 `WindowGlass` 贴图，
   集成可在 Godot 侧改共享材质参数（AUD-541 要求共享实例）。
8. **Godot import 未跑**：`.import` 与抽出的贴图副本未生成，留集成会话；本段禁跑 Godot。
9. **贴图去重**：7 个 glb 各自内嵌同一套 lib atlas（单件 0.7–1.2 MB，合计约 7.0 MB），共享材质实例化与贴图去重留集成/收口（与 S05/S06/S07 同遗留）。

## 九、禁令复核（本会话零触碰）

| 禁令 | 结果 |
|---|---|
| 不改 C#（CampusSpike / P1aSelfTest / SceneWiringAudit / ClassroomPilot） | ✅ 未改（仅读取 `BuildLibrary` 量尺寸） |
| 不跑 `dotnet build` / `dotnet test` | ✅ 未跑 |
| 不跑 Godot | ✅ 未跑 |
| 不接场景 | ✅ 未接 |
| 不改 `export_kit.py` / README / `PIPELINE.md` | ✅ 未改（新增 `build_lib.py` / `export_lib.py` / `gen_lib_textures.py`） |
| 不碰 `teach.blend` 与教材目录 | ✅ 未碰（另一会话进行中） |
| 不动用户未提交改动 | ✅ 仅新增 `art/src/lib/`、`art/tools/lib_*.py`、`assets/art/{models,textures}/lib/`、`reports/.../S12*` 与本报告 |

S12A_DONE
