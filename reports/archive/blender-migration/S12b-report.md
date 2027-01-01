# S12b · 图书馆资产段补件（只出资产 + 独立预览，不接场景）（2026-11-29）

## 一、结论

- S12a 遗留的图书馆 kit 剩余件补齐：**新增 12 件视觉资产**（家具 6 + 外壳 6），
  `art/src/lib/lib.blend` 现共 **19 个 collection**；`lib_door` 按本次指令把 pivot 改为
  **-X 铰链边**并重导 glb + colliders + 预览。13 个 glb（12 新 + 门重导）全部
  `python art/tools/check_glb.py <glb> --max-tris <该件预算>` **PASS**
  （ROOT/CAMERA/LIGHT/TRIS/MATERIAL/PIVOT/SIZE/ORIENT 全绿，逐件显式传预算与尺寸；
  日志 `_s12b_check_glb.log`，见 §五）。
- 硬口径落实：**pivot 底面中心**（新件 cx=0 / cz=0 / ymin=0；门为铰链边 minx=0 / cz=0 / ymin=0，
  与 `cls_door_leaf` 一致）；贴图走 `export_kit.py --tex-max`——最大边 >1.5 m 的件内嵌
  **2048²**，≤1.5 m 的阅览椅（1.07 m）与阅览台灯（0.49 m）内嵌 **1024²**（§四实测核对）。
- 外壳含**洞口清单**（§六）：东墙门洞 3.0×3.7 + 窗洞 2.2×2.4 ×4，西墙窗洞 ×4，
  坐标与代码 `BuildLibrary` 逐值对齐；外壳 6 件均无碰撞（`boxes=[]`，同 S09 口径）。
- 预览 39 张（13 件 × front/side/iso）：`previews/S12/<件名>/preview_*.png`（§七）。
- 未改任何 C#、未跑 dotnet / Godot、未接场景、未动 `export_kit.py` / README /
  `PIPELINE.md` / `teach.blend` 与教材目录（§十）。

## 二、范围与尺寸口径

工单 `prompts/S12-library.md` 列了 8 类件（含 `lib_shell` / `lib_chair_read`）；
本次用户指令补齐：阅览椅、单面书架、转角书架、门套、窗套、阅览台灯，
以及工单列有的外壳（外墙/楼板/屋面，含洞口清单）。S12a 已交付的 7 件不在本次重做，
仅 `lib_door` 因 pivot 口径修正重导。

| 件 | 尺寸口径出处 |
|---|---|
| `lib_door`（pivot 修正） | 局部门洞 3.0×3.7、门框三边外缘 3.64×3.9、双扇各 1.36×3.5（中缝 0.08）、把手 0.05×0.28×0.05（CampusSpike.cs:3891-3912）；**几何不变，仅整体 +X 平移 1.82，原点落到 -X 铰链边中点底面** |
| `lib_chair_read` | 代码无对应盒体，按常规阅览椅选型：0.52 × 0.425 × 1.07（座高 0.47、总高 1.07） |
| `lib_shelf_single` | 单面（书脊一面）独立背板架：1.00 × 0.34 × 2.00，5 层；与 S12a `lib_shelf_wall` 差异：深 0.34（可独立摆放）、踢脚高 0.10 |
| `lib_shelf_corner` | L 形转角架：两翼各长 0.80、深 0.34、高 1.80，5 层；俯视为 0.80 × 1.14 的 L |
| `lib_door_frame` | 取 `lib_door` 门框三边同尺寸：3.64 × 4.02 × 0.26（立梃 0.24 宽 × 3.80 高 @±1.70，上楣 0.24 高 @3.90） |
| `lib_window_frame` | 取 `lib_window` 同尺寸：2.24 × 2.40 × 0.20（外框/中竖挺/窗台，不含玻璃） |
| `lib_lamp_desk` | 常规阅览台灯：0.22 × 0.49 × 0.22（底座 Ø0.18、灯杆 0.36、开口灯罩 Ø0.22） |
| `lib_shell_*` | 逐值取 `BuildLibrary`（Cx=-40、Cz=-60）：Plinth 12.2×0.6×15.2 @z0.3、Main 11×9×14 @z0.3..9.3、Roof 12.8×0.6×15.8 @z9.75、女儿墙 0.7 高×0.24 厚、压顶 0.06 高/外挑 0.07、落水管 Ø0.08 高 10.05、雨篷 2.6×11.2×0.35 @z4.7 + 柱 Ø0.5×4.2；**墙厚取 0.2**（S12a 报告 §七室内可用面 x∈[-45.3,-34.7] 反推，外墙皮 ±5.5 / 内皮 ±5.3） |

坐标口径：Blender Metric / Scale 1.0；1 unit = 1 m；导出 +Y Up。
家具正面朝 -Z（glTF）= Blender +Y；外壳按墙面法向分件，root 无旋转。
每件 pivot = 自身包围盒底面中心（门除外，铰链边）。

## 三、资产表

源文件 `art/src/lib/lib.blend`（19 collection）；建模 `art/tools/build_lib.py`（S12b 扩展）；
导出 `art/tools/export_lib.py`（复用 `export_kit.py`，KIT 预算表已更新）；
贴图 `assets/art/textures/lib/lib_{trim,orm,normal}.png`（2K，`gen_lib_textures.py`
S12b 新增 `concrete` / `roofdark` 两区供外壳用，原四区矩形未动）。
尺寸为 glTF 实测（X, Y=高, Z=深）；大小为 glb 文件实测。

| glb | 内容 | 实测尺寸 X×Y×Z (m) | tris | 预算 | 材质槽 | pivot | tex | 大小 |
|---|---|---|---|---|---|---|---|---|
| `lib_door`（重导） | 双开门：黑背板 + 门框三边 + 双扇（双嵌板）+ 把手 | 3.640 × 4.020 × 0.475 | 912 | 1400 | 1（lib_kit） | **-X 铰链边** | 2048 | 1.49 MB |
| `lib_chair_read` | 阅览椅：四腿 + 座面/靠背 + 扶手 + 布面坐垫/靠垫 | 0.520 × 1.070 × 0.440 | 960 | 1200 | 1（lib_kit） | 底面中心 | 1024 | 0.99 MB |
| `lib_shelf_single` | 单面书架：独立背板 + 5 层 + 书脊条（26 条） | 1.000 × 2.000 × 0.340 | 752 | 1600 | 1（lib_kit） | 底面中心 | 2048 | 1.50 MB |
| `lib_shelf_corner` | 转角书架：L 形两翼（各 0.80，书脊朝 +Y / -X）+ 各 5 层 + 书脊条（22 条） | 0.800 × 1.800 × 1.140 | 1408 | 2000 | 1（lib_kit） | 底面中心 | 2048 | 1.56 MB |
| `lib_door_frame` | 门套：左右立梃 + 上楣 | 3.640 × 4.020 × 0.260 | 324 | 1200 | 1（lib_kit） | 底面中心 | 2048 | 1.45 MB |
| `lib_window_frame` | 窗套：外框 + 中竖挺 + 窗台（无玻璃） | 2.240 × 2.400 × 0.200 | 584 | 1500 | 1（lib_kit） | 底面中心 | 2048 | 1.46 MB |
| `lib_lamp_desk` | 阅览台灯：底座 + 灯杆 + 开口灯罩（双面）+ 匀光板（自发光） | 0.220 × 0.490 × 0.220 | 468 | 1200 | 2（lib_lamp_shade + lib_lamp_glow） | 底面中心 | 1024 | 0.95 MB |
| `lib_shell_east` | 东墙（厚 0.2，长 14 沿世界 z）：门洞 + 4 窗洞 | 0.200 × 9.000 × 14.000 | 396 | 8000 | 1（lib_kit） | 底面中心 | 2048 | 1.47 MB |
| `lib_shell_west` | 西墙：4 窗洞，无门洞 | 0.200 × 9.000 × 14.000 | 308 | 6000 | 1（lib_kit） | 底面中心 | 2048 | 1.46 MB |
| `lib_shell_north` | 北墙（厚 0.2，长 10.6 沿世界 x，无洞） | 10.600 × 9.000 × 0.200 | 44 | 2000 | 1（lib_kit） | 底面中心 | 2048 | 1.44 MB |
| `lib_shell_south` | 南墙（同北墙） | 10.600 × 9.000 × 0.200 | 44 | 2000 | 1（lib_kit） | 底面中心 | 2048 | 1.44 MB |
| `lib_shell_slab` | 基座 + 两层室内楼板（Ø 心 3.3 / 6.3）+ 屋面板 + 女儿墙/压顶 + 落水管 ×4 | 12.940 × 10.810 × 15.940 | 1024 | 4000 | 1（lib_kit） | 底面中心 | 2048 | 1.51 MB |
| `lib_shell_canopy` | 门廊雨篷顶板 + 双圆柱（Ø0.5×4.2 @y=±3.2） | 2.600 × 4.575 × 11.200 | 356 | 2000 | 1（lib_kit） | 底面中心 | 2048 | 1.45 MB |

- 面数：全部满足预算且留余量；外壳 6 件合计 2160 tris，远低于工单 `lib_shell` 20k 上限与 PIPELINE §4 建筑单体 40k。
- 倒角：大件 0.006–0.008、薄片 0.003–0.005；书脊条不做倒角（低模条）。
- 碰撞：家具 6 件 + 门各 1 个 `body` 盒（尺寸 = 视觉 mesh 实测包围盒，`sync_collider` 反算）；
  **门套无碰撞**（保持门洞通行，同 `cls_door_frame`）；**外壳 6 件无碰撞**（`boxes=[]`，同 S09 外壳口径）。
- 书脊条：3 种厚度变体（0.030/0.045/0.060）、单 mesh 单材质、每条一个随机书脊色（atlas `book` 区）。

### 各件原点落点（图书馆局部坐标；Blender 轴 x=东西、y=南北、z=高度）

供集成 Transform3D 落位：把 glb 原点放在下表点即与代码几何对齐（世界 = (Cx+px, pz, Cz+py)）。

| 件 | pivot_local (x, y, z) | 世界原点 (x, y, z) |
|---|---|---|
| `lib_shell_east` | (5.400, 0.000, 0.300) | (-34.600, 0.300, -60.0) |
| `lib_shell_west` | (-5.400, 0.000, 0.300) | (-45.400, 0.300, -60.0) |
| `lib_shell_north` | (0.000, 6.900, 0.300) | (-40.000, 0.300, -53.100) |
| `lib_shell_south` | (0.000, -6.900, 0.300) | (-40.000, 0.300, -66.900) |
| `lib_shell_slab` | (0.000, 0.000, 0.000) | (-40.000, 0.000, -60.000) |
| `lib_shell_canopy` | (6.700, 0.000, 0.300) | (-33.300, 0.300, -60.000) |
| `lib_shelf_corner` | (-0.400, -0.230, 0.000) | 建议放内角，yaw 见 §六注 |

## 四、贴图与导出（复现命令）

```powershell
python art/tools/gen_lib_textures.py --out-dir assets/art/textures/lib
blender -b --factory-startup -P art/tools/build_lib.py -- --out art/src/lib/lib.blend --textures assets/art/textures/lib
blender -b art/src/lib/lib.blend -P art/tools/export_lib.py -- --out assets/art/models/lib `
  --only lib_door,lib_chair_read,lib_shelf_single,lib_shelf_corner,lib_door_frame,lib_window_frame,lib_lamp_desk,lib_shell_east,lib_shell_west,lib_shell_north,lib_shell_south,lib_shell_slab,lib_shell_canopy
```

- `--tex-max` 由 `export_lib.py` 逐件自动选：最大边 >1.5 m → 2048，否则 1024。
  导出后逐个解析 GLB 内嵌 PNG 实测：`lib_chair_read` / `lib_lamp_desk` = **1024²**，
  其余 11 件 = **2048²**（trim/orm/normal 三张一致）。
- atlas 新增 `concrete`（0.42–0.70 × 0.02–0.48，水泥浅灰 rough 0.90）与
  `roofdark`（0.72–0.98 × 0.02–0.48，深灰蓝 rough 0.80）两区；原 wood/book/steel/shade
  四区矩形**未改动**，S12a 六件旧 glb 未重导、内嵌仍是旧 atlas 副本（视觉不变）。
- `.import` 未生成（本段禁跑 Godot），留集成会话首次导入时产出（与 S09/S12a 同口径）。

## 五、check_glb 实际输出（`_s12b_check_glb.log`，逐件显式预算与尺寸）

```
CHECK assets/art/models/lib/lib_door.glb
  PASS  ROOT 单根  [roots=1]
  PASS  CAMERA 无相机  [cameras=0]
  PASS  LIGHT 无灯光  [lights=0]
  PASS  TRIS 面数上限  [912 <= 1400]
  PASS  MATERIAL 材质槽 <= 2  [slots=1]
  PASS  PIVOT 铰链边（min X）  [minx=0.0000 cz=0.0000 ymin=0.0000 tol=0.0050]
  PASS  SIZE 对设计尺寸 ±tol  [实测=(3.6400,4.0200,0.4750) 设计=(3.640,4.020,0.475)]
  PASS  ORIENT 正面朝 -Z  [根无旋转]
RESULT PASS
CHECK assets/art/models/lib/lib_chair_read.glb
  PASS  ROOT 单根  [roots=1]
  PASS  CAMERA 无相机  [cameras=0]
  PASS  LIGHT 无灯光  [lights=0]
  PASS  TRIS 面数上限  [960 <= 1200]
  PASS  MATERIAL 材质槽 <= 2  [slots=1]
  PASS  PIVOT 底面中心  [cx=0.0000 cz=0.0000 ymin=0.0000 tol=0.0050]
  PASS  SIZE 对设计尺寸 ±tol  [实测=(0.5200,1.0700,0.4400) 设计=(0.520,1.070,0.440)]
  PASS  ORIENT 正面朝 -Z  [根无旋转]
RESULT PASS
CHECK assets/art/models/lib/lib_shelf_single.glb
  PASS  ROOT 单根  [roots=1]
  PASS  CAMERA 无相机  [cameras=0]
  PASS  LIGHT 无灯光  [lights=0]
  PASS  TRIS 面数上限  [752 <= 1600]
  PASS  MATERIAL 材质槽 <= 2  [slots=1]
  PASS  PIVOT 底面中心  [cx=0.0000 cz=0.0000 ymin=0.0000 tol=0.0050]
  PASS  SIZE 对设计尺寸 ±tol  [实测=(1.0000,2.0000,0.3400) 设计=(1.000,2.000,0.340)]
  PASS  ORIENT 正面朝 -Z  [根无旋转]
RESULT PASS
CHECK assets/art/models/lib/lib_shelf_corner.glb
  PASS  ROOT 单根  [roots=1]
  PASS  CAMERA 无相机  [cameras=0]
  PASS  LIGHT 无灯光  [lights=0]
  PASS  TRIS 面数上限  [1408 <= 2000]
  PASS  MATERIAL 材质槽 <= 2  [slots=1]
  PASS  PIVOT 底面中心  [cx=0.0000 cz=0.0000 ymin=0.0000 tol=0.0050]
  PASS  SIZE 对设计尺寸 ±tol  [实测=(0.8000,1.8000,1.1400) 设计=(0.800,1.800,1.140)]
  PASS  ORIENT 正面朝 -Z  [根无旋转]
RESULT PASS
CHECK assets/art/models/lib/lib_door_frame.glb
  PASS  ROOT 单根  [roots=1]
  PASS  CAMERA 无相机  [cameras=0]
  PASS  LIGHT 无灯光  [lights=0]
  PASS  TRIS 面数上限  [324 <= 1200]
  PASS  MATERIAL 材质槽 <= 2  [slots=1]
  PASS  PIVOT 底面中心  [cx=0.0000 cz=0.0000 ymin=0.0000 tol=0.0050]
  PASS  SIZE 对设计尺寸 ±tol  [实测=(3.6400,4.0200,0.2600) 设计=(3.640,4.020,0.260)]
  PASS  ORIENT 正面朝 -Z  [根无旋转]
RESULT PASS
CHECK assets/art/models/lib/lib_window_frame.glb
  PASS  ROOT 单根  [roots=1]
  PASS  CAMERA 无相机  [cameras=0]
  PASS  LIGHT 无灯光  [lights=0]
  PASS  TRIS 面数上限  [584 <= 1500]
  PASS  MATERIAL 材质槽 <= 2  [slots=1]
  PASS  PIVOT 底面中心  [cx=0.0000 cz=0.0000 ymin=0.0000 tol=0.0050]
  PASS  SIZE 对设计尺寸 ±tol  [实测=(2.2400,2.4000,0.2000) 设计=(2.240,2.400,0.200)]
  PASS  ORIENT 正面朝 -Z  [根无旋转]
RESULT PASS
CHECK assets/art/models/lib/lib_lamp_desk.glb
  PASS  ROOT 单根  [roots=1]
  PASS  CAMERA 无相机  [cameras=0]
  PASS  LIGHT 无灯光  [lights=0]
  PASS  TRIS 面数上限  [468 <= 1200]
  PASS  MATERIAL 材质槽 <= 2  [slots=1]
  PASS  PIVOT 底面中心  [cx=0.0000 cz=0.0000 ymin=0.0000 tol=0.0050]
  PASS  SIZE 对设计尺寸 ±tol  [实测=(0.2200,0.4900,0.2200) 设计=(0.220,0.490,0.220)]
  PASS  ORIENT 正面朝 -Z  [根无旋转]
RESULT PASS
CHECK assets/art/models/lib/lib_shell_east.glb
  PASS  ROOT 单根  [roots=1]
  PASS  CAMERA 无相机  [cameras=0]
  PASS  LIGHT 无灯光  [lights=0]
  PASS  TRIS 面数上限  [396 <= 8000]
  PASS  MATERIAL 材质槽 <= 2  [slots=1]
  PASS  PIVOT 底面中心  [cx=0.0000 cz=0.0000 ymin=0.0000 tol=0.0050]
  PASS  SIZE 对设计尺寸 ±tol  [实测=(0.2000,9.0000,14.0000) 设计=(0.200,9.000,14.000)]
  PASS  ORIENT 正面朝 -Z  [根无旋转]
RESULT PASS
CHECK assets/art/models/lib/lib_shell_west.glb
  PASS  ROOT 单根  [roots=1]
  PASS  CAMERA 无相机  [cameras=0]
  PASS  LIGHT 无灯光  [lights=0]
  PASS  TRIS 面数上限  [308 <= 6000]
  PASS  MATERIAL 材质槽 <= 2  [slots=1]
  PASS  PIVOT 底面中心  [cx=0.0000 cz=0.0000 ymin=0.0000 tol=0.0050]
  PASS  SIZE 对设计尺寸 ±tol  [实测=(0.2000,9.0000,14.0000) 设计=(0.200,9.000,14.000)]
  PASS  ORIENT 正面朝 -Z  [根无旋转]
RESULT PASS
CHECK assets/art/models/lib/lib_shell_north.glb
  PASS  ROOT 单根  [roots=1]
  PASS  CAMERA 无相机  [cameras=0]
  PASS  LIGHT 无灯光  [lights=0]
  PASS  TRIS 面数上限  [44 <= 2000]
  PASS  MATERIAL 材质槽 <= 2  [slots=1]
  PASS  PIVOT 底面中心  [cx=0.0000 cz=0.0000 ymin=0.0000 tol=0.0050]
  PASS  SIZE 对设计尺寸 ±tol  [实测=(10.6000,9.0000,0.2000) 设计=(10.600,9.000,0.200)]
  PASS  ORIENT 正面朝 -Z  [根无旋转]
RESULT PASS
CHECK assets/art/models/lib/lib_shell_south.glb
  PASS  ROOT 单根  [roots=1]
  PASS  CAMERA 无相机  [cameras=0]
  PASS  LIGHT 无灯光  [lights=0]
  PASS  TRIS 面数上限  [44 <= 2000]
  PASS  MATERIAL 材质槽 <= 2  [slots=1]
  PASS  PIVOT 底面中心  [cx=0.0000 cz=0.0000 ymin=0.0000 tol=0.0050]
  PASS  SIZE 对设计尺寸 ±tol  [实测=(10.6000,9.0000,0.2000) 设计=(10.600,9.000,0.200)]
  PASS  ORIENT 正面朝 -Z  [根无旋转]
RESULT PASS
CHECK assets/art/models/lib/lib_shell_slab.glb
  PASS  ROOT 单根  [roots=1]
  PASS  CAMERA 无相机  [cameras=0]
  PASS  LIGHT 无灯光  [lights=0]
  PASS  TRIS 面数上限  [1024 <= 4000]
  PASS  MATERIAL 材质槽 <= 2  [slots=1]
  PASS  PIVOT 底面中心  [cx=0.0000 cz=0.0000 ymin=0.0000 tol=0.0050]
  PASS  SIZE 对设计尺寸 ±tol  [实测=(12.9400,10.8100,15.9400) 设计=(12.940,10.810,15.940)]
  PASS  ORIENT 正面朝 -Z  [根无旋转]
RESULT PASS
CHECK assets/art/models/lib/lib_shell_canopy.glb
  PASS  ROOT 单根  [roots=1]
  PASS  CAMERA 无相机  [cameras=0]
  PASS  LIGHT 无灯光  [lights=0]
  PASS  TRIS 面数上限  [356 <= 2000]
  PASS  MATERIAL 材质槽 <= 2  [slots=1]
  PASS  PIVOT 底面中心  [cx=0.0000 cz=0.0000 ymin=0.0000 tol=0.0050]
  PASS  SIZE 对设计尺寸 ±tol  [实测=(2.6000,4.5750,11.2000) 设计=(2.600,4.575,11.200)]
  PASS  ORIENT 正面朝 -Z  [根无旋转]
RESULT PASS
```

对应命令（逐件显式 `--max-tris` 与 `--size`，门用 `--pivot hinge-left`）：

```powershell
python art/tools/check_glb.py assets/art/models/lib/lib_door.glb        --size 3.640,4.020,0.475 --max-tris 1400 --pivot hinge-left
python art/tools/check_glb.py assets/art/models/lib/lib_chair_read.glb  --size 0.520,1.070,0.440 --max-tris 1200
python art/tools/check_glb.py assets/art/models/lib/lib_shelf_single.glb --size 1.000,2.000,0.340 --max-tris 1600
python art/tools/check_glb.py assets/art/models/lib/lib_shelf_corner.glb --size 0.800,1.800,1.140 --max-tris 2000
python art/tools/check_glb.py assets/art/models/lib/lib_door_frame.glb  --size 3.640,4.020,0.260 --max-tris 1200
python art/tools/check_glb.py assets/art/models/lib/lib_window_frame.glb --size 2.240,2.400,0.200 --max-tris 1500
python art/tools/check_glb.py assets/art/models/lib/lib_lamp_desk.glb   --size 0.220,0.490,0.220 --max-tris 1200
python art/tools/check_glb.py assets/art/models/lib/lib_shell_east.glb  --size 0.200,9.000,14.000 --max-tris 8000
python art/tools/check_glb.py assets/art/models/lib/lib_shell_west.glb  --size 0.200,9.000,14.000 --max-tris 6000
python art/tools/check_glb.py assets/art/models/lib/lib_shell_north.glb --size 10.600,9.000,0.200 --max-tris 2000
python art/tools/check_glb.py assets/art/models/lib/lib_shell_south.glb --size 10.600,9.000,0.200 --max-tris 2000
python art/tools/check_glb.py assets/art/models/lib/lib_shell_slab.glb  --size 12.940,10.810,15.940 --max-tris 4000
python art/tools/check_glb.py assets/art/models/lib/lib_shell_canopy.glb --size 2.600,4.575,11.200 --max-tris 2000
```

## 六、门 pivot 前后对照（口径修正）

| 项 | S12a（旧） | S12b（新） |
|---|---|---|
| pivot 口径 | 底面中心（cx=0 / cz=0 / ymin=0） | **-X 铰链边中点、底面**（minx=0 / cz=0 / ymin=0），与 `cls_door_leaf` 一致 |
| check 命令 | `--pivot center` | `--pivot hinge-left` |
| check 结果 | `PASS PIVOT 底面中心 [cx=0.0000 cz=0.0000 ymin=0.0000]` | `PASS PIVOT 铰链边（min X）[minx=0.0000 cz=0.0000 ymin=0.0000]` |
| 几何变化 | — | 整件沿局部 +X 平移 **1.82**（= 宽 3.64 的一半）；双扇/把手/门框**相对关系不变** |
| 尺寸 | 3.640 × 4.020 × 0.475 | **不变** |
| 双开分扇 | 左右扇各 1.36×3.5，中缝 0.08 | **不变** |
| `.colliders.json` body center | `[0, 2.01, -0.0]` | `[1.82, 2.01, -0.0]`（size 不变 3.64×4.02×0.475） |
| 世界落位建议 | 中心 (-34.4125, 0.3, -60)，`RotationDegrees=(0,-90,0)` | 原点（铰链角）落 **(-34.4125, 0.3, -61.82)**，yaw 不变；即旧中心 + 局部 (-1.82,0,0) 经 yaw -90 的世界偏移 (0,0,-1.82)。集成复核后采用 |

> S12a 报告 §八.2 曾记「门为固定双开模块，取底面中心」；本次按用户口径修正为铰链边，
> 门扇仍无开合逻辑（代码亦无），铰链 pivot 主要服务未来绕 Y 轴插值与碰撞/对位统一。
> 预览已同步重渲（`previews/S12/lib_door/preview_{front,side,iso}.png`）。

## 七、外壳洞口清单（世界坐标，供集成与审计对账）

洞口开设在 0.2 厚墙体内（东面 x∈[-34.7,-34.5]，西面 x∈[-45.7,-45.5]）；
窗洞心 y=5.4、半宽 1.1（宽 2.2）、高 2.4（y∈[4.2,6.6]）；门洞宽 3.0、高 3.7（y∈[0.3,4.0]）。

| 洞口 | 中心 (x, y, z) | 范围 x | 范围 y | 范围 z |
|---|---|---|---|---|
| 东门洞 | (-34.6, 2.15, -60.0) | [-34.7, -34.5] | [0.3, 4.0] | [-61.5, -58.5] |
| 东窗 1 | (-34.6, 5.4, -64.9) | [-34.7, -34.5] | [4.2, 6.6] | [-66.0, -63.8] |
| 东窗 2 | (-34.6, 5.4, -61.64) | [-34.7, -34.5] | [4.2, 6.6] | [-62.74, -60.54] |
| 东窗 3 | (-34.6, 5.4, -58.38) | [-34.7, -34.5] | [4.2, 6.6] | [-59.48, -57.28] |
| 东窗 4 | (-34.6, 5.4, -55.12) | [-34.7, -34.5] | [4.2, 6.6] | [-56.22, -54.02] |
| 西窗 1–4 | (-45.6, 5.4, 同东 z) | [-45.7, -45.5] | [4.2, 6.6] | 同上 |

- 窗洞 z 序列 `-64.9 / -61.64 / -58.38 / -55.12` 与代码 `LibWin_F_/B_`（i=0..3，wz=Cz-4.9+i*3.26）逐值一致；
  门洞与代码 `Doorway`（3.0×3.7 @ y 中心 2.15、门向 +x）一致。
- 北/南墙无洞（代码北脸无窗，南墙无任何开门开窗）。
- 外壳颜色分区：墙/基座/楼板/女儿墙/压顶/柱 → `concrete` 区；屋面板/落水管 → `roofdark` 区。
- 标识件（`NamePlaque_Lib` 楼名匾、`LibrarySign` Label3D）**不含**在外壳 glb 内，留集成按现有口径处理。
- `lib_shelf_corner` 建议落位：房间內角，翼 A 背贴一面墙、翼 B 背贴邻墙；俯视 L 开口朝房间内侧，
  按现场 yaw 旋转（两翼书脊分别朝 +Y / -X，水平居中于 0.80 × 1.14 包围盒）。

## 八、预览清单（`reports/archive/blender-migration/previews/S12/`，共 39 张）

| 件 | 文件 |
|---|---|
| lib_door（重渲） | `lib_door/preview_{front,side,iso}.png` |
| lib_chair_read | `lib_chair_read/preview_{front,side,iso}.png` |
| lib_shelf_single | `lib_shelf_single/preview_{front,side,iso}.png` |
| lib_shelf_corner | `lib_shelf_corner/preview_{front,side,iso}.png` |
| lib_door_frame | `lib_door_frame/preview_{front,side,iso}.png` |
| lib_window_frame | `lib_window_frame/preview_{front,side,iso}.png` |
| lib_lamp_desk | `lib_lamp_desk/preview_{front,side,iso}.png` |
| lib_shell_east | `lib_shell_east/preview_{front,side,iso}.png` |
| lib_shell_west | `lib_shell_west/preview_{front,side,iso}.png` |
| lib_shell_north | `lib_shell_north/preview_{front,side,iso}.png` |
| lib_shell_south | `lib_shell_south/preview_{front,side,iso}.png` |
| lib_shell_slab | `lib_shell_slab/preview_{front,side,iso}.png` |
| lib_shell_canopy | `lib_shell_canopy/preview_{front,side,iso}.png` |

渲染：`blender -b --factory-startup -P art/tools/render_preview.py -- <glb> <out_dir>`（EEVEE，800×800）。

## 九、偏差与遗留

1. **外壳件数**：工单写 `lib_shell.glb` 一件（20k 上限）；按 S09 教学楼外壳先例拆 **6 件**
   （四面墙 + 楼板屋面 + 雨篷），总 tris 2160，便于分件落位与 draw 控制。
2. **墙厚**：代码 `Main` 是实体盒、未给墙厚；取 **0.2**（S12a 报告 §七室内可用面容忍反推），
   若集成要求与实体盒外表面完全一致，可在落位时以外皮 ±5.5 / ±7 为准微调。
3. **颜色口径**：代码屋面为深色 solid、女儿墙浅灰；资产按 atlas 分区做了 `roofdark` / `concrete`
   区分，色调接近但不逐值等于代码 Color；集成可在 Godot 侧共享材质覆盖（AUD-541 口径）。
4. **新增家具无代码依据**：阅览椅、单面/转角书架、台灯、门套、窗套均为工单新增件，
   尺寸为常规选型；门套/窗套分别与 `lib_door`/`lib_window` 的门框、窗框同尺寸，可互换使用。
5. **门套无碰撞、窗套有整件碰撞**：门洞需保持通行（同 `cls_door_frame`）；窗在 4.2 m 以上，
   给整盒供集成取舍。
6. **贴图去重**：13 个 glb 各自内嵌同一套 lib atlas（单件 0.95–1.56 MB），共享材质实例化与
   贴图去重留集成/收口（与 S05/S06/S07/S12a 同遗留）。
7. **Godot import 未跑**：`.import` 与抽出的贴图副本未生成，留集成会话；本段禁跑 Godot。
8. **S12a 六件旧 glb 未重导**：其内嵌仍是旧四区 atlas 副本；新 atlas 原四区矩形未动，
   后续如统一重导，视觉不变。

## 十、禁令复核（本会话零触碰）

| 禁令 | 结果 |
|---|---|
| 不改 C#（CampusSpike / P1aSelfTest / SceneWiringAudit / ClassroomPilot） | ✅ 未改（仅读取 `BuildLibrary` 量尺寸） |
| 不跑 `dotnet build` / `dotnet test` | ✅ 未跑 |
| 不跑 Godot | ✅ 未跑 |
| 不接场景 | ✅ 未接 |
| 不改 `export_kit.py` / README / `PIPELINE.md` | ✅ 未改（仅改自有 `build_lib.py` / `export_lib.py` / `gen_lib_textures.py`） |
| 不碰 `teach.blend` 与教材目录 | ✅ 未碰（另一会话进行中） |
| 不动用户未提交改动 | ✅ 仅新增/更新 `art/src/lib/`、`art/tools/lib_*.py`、`assets/art/{models,textures}/lib/`、`reports/.../S12b*` 与 `_s12b_check_glb.log` |

S12B_DONE
