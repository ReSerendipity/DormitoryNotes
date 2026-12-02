# S13 · 食堂 / 门卫室 / 校门 Blender 化 + 集成 报告

> 批次：S13（对应派工单 `prompts/S13-canteen-gatehouse-gate.md`）。
> 口径：**视觉几何一律 Blender 建 GLB，代码只做碰撞/语义/合批**。
> 结论：**S13 验收通过**。四门禁全绿，七件 GLB 已建已导已集成，六机位取证成立。
> 返工轮次：5 轮（外墙配色 / 售卖台超洞口 / atlas 分区重号 / 相机被第三人称臂带偏 / 两处树穿模）。

## 一、产出

| 类别 | 内容 | 数量/量级 |
|---|---|---|
| 模型 | `assets/art/models/cant/*.glb` | 4 件，合计 **5,364 三角面** |
| 模型 | `assets/art/models/gate/*.glb` | 3 件，合计 **5,024 三角面** |
| 贴图 | `assets/art/textures/{cant,gate}/{kit}_{trim,orm,normal}.png` | 两套 2K atlas，各 3×3 九区 |
| 源头 | `art/src/{cant/cant.blend,gate/gate.blend}`、`art/tools/{gen_site_textures,build_cant,build_gate,export_site}.py` | 全部可重跑 |
| 集成 | `src/CampusSpike.cs`：`CantAssetDir`/`GateAssetDir` + `InstantiateSiteAsset`/`ApplySharedKitMaterial`/`FindSiteMesh`/`MountCanteenShell`/`BuildCanteenDining`；`Building(...)` 增 `visualFromAsset` | 约 400 行新代码 |
| 取证 | `src/P1SiteShot.cs`（`--p1site-shot` 门控） | 6 机位 / 6 张 1920×1080 |

面数清单（`reports/_check_site_glb.py` 实测）：

```
cant_shell 2964（2 mesh：cant_shell_wall 走 shader + cant_shell_trim 走 atlas）
cant_counter 1104  cant_table 864  cant_bench 432
gate_house 2364  gate_apron 2292  gate_lamp 368
```

包围盒（pivot 底面中心，局部系）：

```
cant_shell   x -7.08…7.00  y 0…6.16   z -5.00…5.00   （C# 侧 14×4.2×10 @ (18,0,-45)，含檐口/女儿墙）
cant_counter x -0.68…0.02  y 0…1.84   z -0.79…0.79   （贴墙面在 x=0，朝 -x 外伸 0.68）
cant_table   x ±0.60       y 0…0.75   z ±0.30        （1.20×0.60×0.75）
cant_bench   x ±0.60       y 0…0.45   z ±0.17        （1.20×0.35×0.45）
gate_house   x ±2.36       y 0…2.90   z -2.40…1.86   （局部系同 C# GuardRoom，北墙门洞在 -z）
gate_apron   x ±14.00      y 0…0.14   z ±9.00        （28×0.14×18）
gate_lamp    x ±0.22       y 0…0.33   z ±0.22        （0.44×0.33×0.44）
```

## 二、食堂：只换皮不换锚（`visualFromAsset` 取舍）

食堂是**唯一**把「壳体视觉」整体交给 GLB 的建筑，原因与代价：

| 审计项 | 要求 | 本批处理 |
|---|---|---|
| AUD-706 | `Canteen` 必须是**带 ShaderMaterial 的 MeshInstance3D** | 壳体 mesh 在 C# 里改名 `Canteen`，盖 `GeometryKit.BuildingWall(...)`（世界空间采样，不吃 UV，见 `BuildingWall.gdshader` 头注） |
| AUD-421/422 | 女儿墙/压顶各 **8 段**（食堂 4 + 宿舍 4） | **代码段保留**：`Building(...)` 新增 `visualFromAsset` 只跳过墙体 Box，`RoofTrim` 与 `Collider` 照建；`BuildFacadeTrim` 仍走 `visualFromAsset:false` |
| AUD-430 | `Canteen_RoofTrim` 是 ≤0.7 薄板，`ParapetCap_Canteen_F` 顶面高于屋脊 | 同上，女儿墙/压顶未交给 GLB，天然满足 |
| AUD-433/434 | `GuardRoom_Shell` 带 ArrayMesh，门洞体素内无面 | 门卫室 GLB 主 mesh 改名 `GuardRoom_Shell`；`_check_site_glb.py` 实测 `aperture verts inside door volume: 0` |
| AUD-541 | 按 MeshInstance3D 收件，材质须共享 | 所有 GLB 的 surface 0 一律换共享 `GeometryKit` 材质；单面特例走 `SurfaceSetMaterial` |

一句话：**壳体视觉 GLB 化，女儿墙/压顶/碰撞留在代码**——这是「视觉全 Blender 化」与「AUD-421/422/430 代码段计数」两条硬约束唯一不打架的切法。

### 2.1 室内衬面（第一轮返工）
第一版壳体是「一层皮」，`backface_culling` 关掉后从室内看是土黄木色（外墙材质反光）。改为：

- `cant_shell_wall`：外墙皮，走 `BuildingWall` shader；
- `cant_shell_trim`：**墙内侧 1cm 衬面 + 洞口内壁**，走 atlas 的 plaster 区；洞口比外墙每边放大 1.5cm，避免两层皮在洞口边缘 z-fighting。

### 2.2 洞口表（与 C# 窗组逐值对齐）

- 西墙（x=10.99 面）：打饭窗口 1.6×1.8 @ z=-49（洞底 y0.9）、早餐窗口 2.4×1.8 @ z=-41（洞底 y0.0）；
- 南墙（z=-40 面）：x 13 / 18 / 23 三樘 1.8×1.3 @ y2.7；
- 东墙（x=25 面）：1 樘 1.8×1.3 @ y2.7。

`cant_shell` **只允许用 `normalize_bottom`**（只归零底面）——按 bbox 居中会把整面墙移 4cm，窗口洞与 C# 窗组错位（踩过）。

### 2.3 售卖台（第二轮返工）
`cant_counter` 初版 2.3m 宽 → 超出 1.6m 洞口的洞口两侧各 0.35m，玻璃挡板 2.0m 高压住洞口上半。现缩到 **1.58m 宽、玻璃顶 1.84m**，落位 local `(-0.2,0,0)`（世界 x=11.0，贴西墙内表面）。`BuildCanteenWindow` 只留 `WindowBody + 招牌 + SvcWin_Counter`。

### 2.4 就餐区（新几何，全部 GLB）
- 4 桌 @ (14.2/21.6, 0.12, -47.4/-42.6)，每桌 2 凳（z±0.62）；
- 3 盏 `CanteenFill_{14,18,22}` OmniLight3D @ y3.15 / energy2.6 / range9；
- 地砖 `grid_slab` 2m 分格（atlas tile 区）。

## 三、atlas 分区重号（第三轮返工，最隐蔽）

`gen_site_textures.py` 的 `ZONES` 首版里 **wood 与 roofdark 是同一矩形**，后画的 roofdark 把 wood 整块覆盖 → 餐桌顶渲成深蓝灰。改为 3×3 九区：

```
plaster   tile    steel
wood      paint   stone
asphalt   tactile roofdark
```

采样验证（`reports/_tex_check.py`）：`cant wood=(136,99,68)` 棕 ✓、`gate stone=(111,109,104)` 灰 ✓。

## 四、门卫室 / 校门

### 4.1 门卫室
- 视觉整件换 `gate_house.glb`：石色墙体 + 深色挑檐 + 屋面 + 真门洞（0.9×2.0）+ 真窗洞（1.4×0.9）+ 门扇 + 台阶；
- 碰撞**仍用原 `AddBoxTris` 三角面 + ConcavePolygon**（不换）；
- `GuardRoom_Interior` 节点保留（语义/锚点引用未断）；
- 主 mesh 改名 `GuardRoom_Shell`（AUD-433），surface 1 换共享 `GeometryKit.WindowGlass()`；
- BuiltCount 沿用 **+12**。

### 4.2 校门
- `gate_apron.glb` 换掉 `Vis_GateApron` 盒（地坪 + 2 条盲道 + 3 道排水沟盖 + 四周缘石）。glb 板体 0.14 厚，落位 **y=-0.14** 让板顶与校内地面 0 齐平；与既有 `Vis_GateApronRoad`（顶面 0.04）拉开 4cm，**消掉原先同面 z-fighting**（第六轮修）。
- `gate_lamp.glb` 换掉 Glow/Cap 两盒（灯座 + 发光面 + 灯帽 + 顶珠），surface 1 换共享 `GeometryKit.Glow("LampGlow", ffedbf, 2.2)`；OmniLight3D 保留（夜间只亮 2 盏）。
- **`gate_pillar.glb` 未建**：`gate_campus.glb` 的 `GateStone` 已含柱身/柱帽/柱础（AABB 10.12×4.57×1.32），再挂一套会叠模。差异记在此，不补。

## 五、相机口径（第四轮返工）

`ProbeTeleport` 后相机会被第三人称臂带偏（实测 cam 与 player 不同点），室内地面标高还把胶囊压到膝高。`P1SiteShot.Shoot()` 改为：

1. settle 若干帧；
2. `FreezeSubtree(player)`；
3. `camera.TopLevel = true`；
4. 直接 `GlobalPosition = position + (0,1.45,0)`、`RotationDegrees = (pitch, yaw, 0)`；
5. 打印 `P1SITE_CAM` 供核对（第六轮六张全部 `cam = player 上方 1.45`）。

## 六、穿模树（第五/六轮）

两处树与建筑互相穿模，都是历史迁移遗留：

| 物 | 原落位 | 新落位 | 原因 |
|---|---|---|---|
| `TreeV2_Plane_01` | (11,0,-2) | **(17,0,2)** | 站在门卫室墙体里 |
| `Vis_Tree_03` | (16,0,-46) | **(29.5,0,-46)** | M6Y 为躲教学楼右半挪进来，正好落在食堂壳体内；S13 食堂开真窗后从室内一眼看见树干 |

`Vis_Tree_03` 移走后，`_probe_canteen2.gd` 的 AABB 相交表里已无 `Vis_Trees`（仅剩壳体/餐桌/地坪/环境线索板）。

## 七、取证（`--p1site-shot`，六机位，09:00）

| 图 | 机位 | dc |
|---|---|---|
| `reports/s13-gate-front-0900.png` | (0,0.2,41) yaw180 pitch0.07 | 102 |
| `reports/s13-gatehouse-out-0900.png` | (7.2,0.2,1.2) yaw-45 | 1953 |
| `reports/s13-gatehouse-in-0900.png` | (12,0.2,-2.1) yaw0 | 2363 |
| `reports/s13-canteen-window-0900.png` | (8.6,0.2,-49) yaw-90 | 949 |
| `reports/s13-canteen-front-0900.png` | (3.0,0.2,-33) yaw-50 | 1876 |
| `reports/s13-canteen-dining-0900.png` | (18,0.2,-49.2) yaw180 | 1611 |

成立项：打饭窗口台面/双饭盆/汤桶/玻璃挡板/洞内见棕色餐桌连凳；就餐区抹灰墙 + 2m 分格地砖 + 顶部补光；门卫室真门洞真窗洞 + 蓝玻璃 + 室内墙纹理；校门外景石色柱身 + 敞开铁扇 + 齐平地坪（无 z-fighting 条纹）。

## 八、门禁（第六轮，最终值）

```
dotnet build   0 error / 36 warning
dotnet test    605 passed / 0 failed
SPIKE_PASS     built=1967 waypoints=5 walked=101.4m time=15.7s on_floor=True
P1A_PASS       checks=1094
SCENE_AUDIT    checks=211 na=1 failures=0 groups=48/48 unimplemented=0
```

- `built` 由 S12 的 1951 → **1967**（食堂就餐区 4 桌 8 凳 + 门卫/校门新增件计入），Spike 的 `on_floor` 仍为 True。
- `--audit` 必须写 `--path . --headless -- --audit`（`SceneWiringAudit` 读 `OS.GetCmdlineUserArgs()`）。
- 跑 P1a 前清 `%APPDATA%\Godot\app_userdata\DormitoryNotes\p2i-modal-save\`，否则 `P2i-2b「手动槽 1 为空」` 假红（`src/P1aSelfTest.cs:6674` 只建不清）。

## 九、遗留 / 差异（不做，留给 S14–S18）

1. **旧新对照图缺失**：首轮「改前图」被同名覆盖，且旧程序化食堂/门卫/校门的视觉代码已在同一工作区就地替换，无法再出真「改前」帧。本报告以「逐值读源 + 包围盒 + 门禁数字」替代对照。
2. **校门两侧偏空**（dc=102）：门外只有地坪与远处地形，缺围墙外延/行道树/路灯，属 S16（围墙）/S14（植被）范围。
3. **匾额竖排「全校手记」**：`gate_campus.glb` 的 `GateGlyphs` 既有内容（非本批产物，且属并行 WO 变更），不改。
4. **食堂无室内门洞**：`CanteenDoor` 锚点 (10.5,0,-45) 仍是空锚，门套/门扇未做，S15/S18 再定。
5. **食堂西墙 09:00 背光偏暗**：`BuildingWall` shader 的污渍高度 + 背光叠加，游戏内可接受；若 S18 统一调色再一并处理。
6. **门卫室顶灯读作「柱顶石灯」**：`gate_lamp` 落在石梁顶面（y4.62），日间更像压顶石饰；夜间靠 OmniLight 起作用。加挂臂/吊杆需再建模，暂记。
7. **`gate_house` 局部 z 范围 -2.40…1.86** 略不对称（门扇外摆 + 台阶延伸），集成落位按墙体对齐，未按 bbox 居中。
8. S10 遗留 punch list（走廊无教室门洞/门套、室内墙面雨痕、门厅斜梁正面空白）仍在，不在本批范围。

## 十、可重跑命令

```powershell
# 贴图 → 建模 → 导出
python art/tools/gen_site_textures.py --kit cant
python art/tools/gen_site_textures.py --kit gate
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b -P art/tools/build_cant.py
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b -P art/tools/build_gate.py
python art/tools/export_site.py --kit cant --out assets/art/models/cant
python art/tools/export_site.py --kit gate --out assets/art/models/gate

# 导入 + 门禁 + 取证
& $godot --path . --headless --import
& $godot --path . --headless                       # Spike + P1a
& $godot --path . --headless -- --audit            # 场景审计
& $godot --path . -- --p1site-shot                 # 六机位（需 GUI）
```
