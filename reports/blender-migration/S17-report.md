# S17 · 湖 / 路灯 / 电杆 / 路面标线 Blender 化 + 集成 报告

> 本批是 S00–S18 十九会话里的第 18 个（S17）。硬口径不变：**视觉几何一律 Blender 建 GLB 导回，代码只做碰撞 / 语义 / 合批 / 落位**。
> 本批把「湖 + 湖岸 + 路灯 + 电杆 + 电线 + 路面标线 / 修补块 / 井盖」从代码灰模换成 11 件 `site_*` 资产，并把沿用 P7 时代的 3 个真视觉缺陷一并处理掉。

## 一、产出

**资产（`assets/art/models/site/`，11 件，全部 `.glb` + `.import` + 空表 `.colliders.json`）**

| 资产 | 体积 | 贴图边长 | 用途 |
|---|---|---|---|
| `site_lake_bank_a/b/c` | 1.61 MB ×3 | 2048² | 22 件环湖岸线模块（3 个高度档 0.52 / 0.77 / 0.60） |
| `site_lake_bed` | 1.63 MB | 2048² | 湖底浅碗（±14.6，y −0.04..0.16） |
| `site_street_lamp` | 1.62 MB | 2048² | 路灯（拆 5 mesh：底座 / 灯杆 / 悬臂 / 灯头盖 / 灯罩） |
| `site_utility_pole` | 1.62 MB | 2048² | 电杆 + 横担 + 两种绝缘子 + 拉线 |
| `site_wire` | 257 KB | 512² | 单跨悬链线（一根 18m 跨） |
| `site_road_mark` | 244 KB | 512² | 单条斑马线（0.45×2.6×0.006） |
| `site_road_line` | 244 KB | 512² | 停止线基块（x×5.2 缩放用） |
| `site_road_patch` | 1.61 MB | 2048² | 沥青修补块 |
| `site_manhole` | 780 KB | 1024² | 井盖（座圈 + 盖板） |

**贴图（第三张 2K atlas）**

- `art/tools/gen_civic_textures.py`（新建）：9 区 atlas，种子 20261202，输出
  `assets/art/textures/site/site_civic_{trim,orm,normal}.png`（2048²）。
- 九区：`bankstone`（驳岸石）/ `mud`（淤泥）/ `grassedge`（草坡边）/ `polewood`（电杆木纹）/
  `steel`（锈钢横担）/ `glass`（灯罩暖白瓷）/ `wire`（线缆）/ `paint`（脏白漆）/ `asphalt`（冷黑沥青）。

**代码**

- `art/tools/build_site.py`：新增 `CIVIC_ZONE` / `czone_uv` / `cbox` / `quad_strip` / `arc_pt` /
  `local_z` / `bar` / `tapered_cyl` 与 11 个 builder；`tri_prism` 加 `uvfn` 形参。
- `art/tools/export_site.py`：KIT 表加 11 条，并扩成可选三元组（第三位＝贴图边长覆盖）。
- `art/src/site.blend`：重建，含 S15 地面 / S16 props / S17 civic 三套 collection（20 个）。
- `src/CampusSpike.cs`：五段改写 + 新增 `InstantiateSiteMesh()`（把 glb 的"壳 + 子 mesh"提到根，
  直接返回 `MeshInstance3D`，与 S16 的 `InstantiateSiteAsset()` 并存）。
- `src/Audit/SceneWiringAudit.cs`：改判 6 条（AUD-561/562/563/616/703/717）。
- `src/P1aSelfTest.cs`：新增 6 处断言（灯罩路径、亮灯计数、电杆 pivot、标线尺寸、湖岸外缘半径）。
- `src/World/DayNightLighting.cs`：`FindLampGlowRecursive` 的灯罩后缀 `_Head → _Glass`（只改这一行）。
- `src/P1SiteShot.cs`：新增 `--p1civic-shot`（五机位取证）与 `--p1diag-shot`（诊断用，**收尾时建议删**）。

## 二、atlas：第三张 2K 九区（不要和 S15 地面 / S16 props 混）

三张 atlas 各管一段语义，**同名区域内不许跨图取样**：

- S15 `site_ground_*`：广场石板 / 草地 / 土路 / 沥青主路 / 跑道胶面（大面铺装）。
- S16 `site_props_*`：围墙石 / 砖 / 混凝土 / 铁艺 / 篮球架漆 / 车位白线（构造件）。
- S17 `site_civic_*`：驳岸石 / 淤泥 / 草坡边 / 电杆木 / 锈钢 / 灯罩瓷 / 线缆 / 脏白漆 / 井盖沥青（市政件）。

`site_wire`、`site_road_mark`、`site_road_line` 只用到单区，导出时压到 512²；`site_manhole` 压 1024²；
其余 2048²。这是 `export_site.py` 三元组第三位的用途，**不要再加第二套规则**。

## 三、模块口径与落位（pivot 是这一批最容易踩的地方）

1. **岸线模块**：pivot＝**湖心**，几何按半径 `14.05..15.90` 建在本地 `+x`，代码只给 yaw `i*360/22`。
   22 件首尾共点，接缝处 0.05m 重叠吃掉误差。`r_grass` 从 16.20 收到 **15.90**，给 AUD-703 留净空。
2. **湖底**：`site_lake_bed` 是一个 ±14.6 的浅碗，pivot 在湖心 y=0，直接落位；材质走
   `MaterialOverride` 挂 `ShoreWet`（否则 AUD-402/552 会报"材质建了不用"）。
3. **路灯**：pivot 在杆底，5 个 mesh 名固定为 `Lamp_XX_Base/_Pole/_Arm/_Cap/_Glass`。
   亮灯判定和点光都按 `Glass` 找（`glass.GetParent()` 挂点光），所以**灯罩节点名不能改**。
4. **电杆**：pivot 在首杆地面点，一根杆自带横担、两种绝缘子与**一根拉线**（单一 glb 无法区分首末杆，
   见 §十）。落位 x=−68、z=−45..+45，间距 18m，yaw −90。
5. **电线**：单跨 glb，5 跨复用；跨中下垂 0.54m，端点按相邻杆横担高度接。
6. **标线**：6mm 厚板抬离路面到 y=0.066（防 z-fighting），斑马线 6 道 x=−2.375..+2.375（步距 0.95、
   道宽 0.45、净距 0.50），停止线单独一件按 `Scale.X=5.2` 拉长。**共享 `Vis_RoadPaint` 材质**，
   所以 AUD-717 的"共享材质"判据不用放宽。

## 四、集成落位（`src/CampusSpike.cs`）

| 段 | 改动 |
|---|---|
| `Lamp()`（~6940） | glb 替换代码灯柱；拆壳取 5 件材质；点光从灯杆根改挂路灯根 |
| `BuildLake()`（~3010） | 保留 `WaterSurface` 圆柱与水位 0.3；加 `site_lake_bed` 贴 ShoreWet；22 件岸线；删 3 级入水台阶；散石挪到 r≥16.9；芦苇 r=17.4 |
| `BuildUtilityPoles()`（~2931） | 6 杆 + 5 跨悬链；yaw −90；18m 间距 / 下垂 0.54 |
| `BuildRoadMarkings()`（~5117） | 6 斑马线 + 1 停止线；6mm 板 y=0.066；停止线 `Scale.X=5.2`；共享 `Vis_RoadPaint` |
| `BuildRoadWeathering()`（~5152） | 3 修补块 + 2 井盖 |
| `BuildPopulationStroll()`（~1625） | **"环湖 3"路线的三个点原本全在湖里**（见 §七） |

新增 `InstantiateSiteMesh(kit, parent, name, pos)`：Godot 把单 mesh 的 glb 导成"`Node3D` 壳 + `MeshInstance3D` 子节点"，
`as MeshInstance3D` 全是 null；这个方法把子 mesh 提到根再返回，调用点就能直接设 `MaterialOverride` / `Scale`。

## 五、审计与 P1a 改写（判据跟着几何形态走，不降标准）

| 编号 | 新判据 |
|---|---|
| AUD-561 | 6 根按 `UtilityPole_` 前缀数（不再数代码杆件子节点） |
| AUD-562 | 首杆 pivot 落在 (−68, 0, −45) 地面 |
| AUD-563 | `UtilityArm_/UtilityIso_` 子节点数 = 0，`UtilityWire_` = 5（几何已进 glb） |
| AUD-616 | 数 `Lamp_*_Glass`；坏灯白名单 `Lamp_06_Glass, Lamp_17_Glass`；点光取 `glass.GetParent()` |
| AUD-703 | `ShoreBank_00` 的 `Mesh.GetAabb().End.X` 当外缘半径（不再写死 15.90） |
| AUD-717 | crossSize 从 mesh AABB 读 0.45 / 0.70；板厚 > 0.004；`stopLine.Scale.X ≈ 5.2`；位置读 `GlobalPosition` |

P1a 六处：灯罩/灯杆绝对路径（`../Campus/Lamp_00/Lamp_00_Glass`，子节点在路灯根下，**不是直挂 Campus**）、
亮灯计数遍历 `Lamp_*` 根查 `_Glass`、电杆 `post.GlobalPosition`、标线尺寸、井盖、湖岸外缘。

## 六、本批踩到并解决的真坑（后续改 .cs 会复现，记住）

1. 文件是 CRLF，多行锚点用 `\n` 匹配会 MISS → 读时归一再写回。
2. 临时 `_old_*.cs` 落进 `reports/` 会被 `.csproj` 通配编译，造成 `CS0102`。
3. `GeometryKit.MetalWear` 返回 `Material` 不是 `ShaderMaterial`（`CS0266`）。
4. 删变量后 `BuiltCount` 行仍引用。
5. Godot 把 glb 导成"壳 + 子 mesh"，`as MeshInstance3D` 全 null（→ `InstantiateSiteMesh`）。
6. 搬 mesh 出壳报 `owner inconsistent` 警告（无害）。
7. P1a 里灯罩路径少了 `Lamp_XX/` 中间层，崩在 3210 行。
8. `ShoreWet` 必须改挂湖底 bed 的 `MaterialOverride`，否则 AUD-402/552 报"材质建了不用"。
9. **`AdvanceTo` 只前进不回拨**：机位顺序必须按时间递增排（540 → 780 → 1260），
   否则先拍 21:00 会把后面几张一起拖进夜里——首轮 `wires`/`marks` 全黑就是这个原因。
10. **拍取景前必须设 `DOTNET_ROOT`**：漏了会报 `Could not load System.Runtime 9.0.0.0` +
    `Cannot instantiate C# script ... CampusSpike.cs`，进程挂在报错窗口不退出（看着像"卡住"）。

## 七、本批打回的三个真视觉缺陷

**1）"湖面上的黑方块"其实是既有的环境线索牌**
湖面正中/湖岸上一直有一块 0.5×0.9×0.06 的纯黑板子。排查用了 4 轮（AABB 探针、逐子树隐藏 + 像素统计、
俯视/侧视/近距三机位、关阴影关雾对照）全部无效，最后用**相机位姿 + 像素构造世界射线、对 mesh / multimesh
逐个 AABB 求交**（`tools/_dump_s17h.gd`）一次命中：
`/root/Main/Campus/EnvironmentClues/EnvClue_clue_fake_lake/EnvClueMark_clue_fake_lake`，
世界坐标 (−6, 1.38, −87.97)。它是既有玩法件（`BuildEnvironmentClues` 的 `BoxMesh 0.5×0.9×0.06` + 木纹材质，
位置 (−6,0.3,−88) 再抬 1.2），**不是 S17 资产缺陷**；只是背光下读成纯黑、悬在岸边很扎眼 → 记入 §十。
这套"射线求交定位法"已固化成 `tools/_dump_s17h.gd` / `_dump_s17l.gd`，比逐子树隐藏可靠得多。

**2）环湖 NPC 在水面上走路（真缺陷，已修）**
`BuildPopulationStroll` 的"环湖 3"路线三个点 (−6,−91) / (5,−102) / (−6,−113) 全在 r≤11 的湖里——
水面落地后就是"学生在湖面上走"。改成沿南岸草坡 r=18.5 折返：
(−20.17, 0.1, −90.11) / (−12.33, 0.1, −84.62) / (−2.79, 0.1, −83.78)，
在驳岸 15.9 外、散石 16.9 / 芦苇 17.4 外，且避开长椅 (−6,−86)。

**3）湖盆在 09:00 落在宿舍楼影子里（取证口径问题，已修）**
首轮湖面两张按 09:00 拍，整个湖盆（含驳岸石、散石）都在东侧宿舍楼投影里，读成一圈黑块。
本批把湖面两张改到 **13:00**（`s17-lakebank-1300.png` / `s17-lakewide-1300.png`），石面与水面才有直射光。
散石同时从 `SpherePart` 灰团换成 S14 已入库的 `veg_rock_a/b/c` 三块 Blender 景石（3 个 MultiMesh，4/3/3），
材质统一走湖岸共享石料。

## 八、取证（`--p1civic-shot`，五机位）

| 图 | 时刻 | 机位（player 位，相机再 +1.45m） | 看什么 |
|---|---|---|---|
| `s17-wires-0900.png` | 09:00 | (−64, 0.2, −58) yaw 172 / pitch 0.14 | 6 杆 + 5 跨悬链 + 横担绝缘子 + 拉线锚块 + 杆影 |
| `s17-marks-0900.png` | 09:00 | (3.0, 0.2, −18.0) yaw 160 / pitch 0.04 | 斑马线 6 道 + 停止线 + 井盖 + 路缘坡 |
| `s17-lakebank-1300.png` | 13:00 | (−18.7, 0.2, −89.3) yaw −50 / pitch −0.12 | 岸线石驳岸环 + 水位线 + 草坡过渡 |
| `s17-lakewide-1300.png` | 13:00 | (−14, 0.2, −84) yaw −24 / pitch 0.08 | 圆形水面 + 22 件岸线 + 散石 + 芦苇 + 长椅 |
| `s17-lampnight-2100.png` | 21:00 | (0, 0.2, −16) yaw 0 / pitch 0.06 | 灯罩自发光 + 点光 + 地面光斑 + 井盖 |

五张均 1920×1080，各带 `-view.jpg`（1280×720，供快速阅览）。诊断产物 `s17_diag_*.png` /
`_diag_sheet*.jpg` / `_crop_*.jpg` 已在收尾时删除，定位脚本保留在 `tools/`。

## 九、门禁

```
dotnet build DormitoryNotesGodot.csproj     0 error
dotnet test tests\DormitoryNotesGodot.Tests.csproj    605 / 605 通过
godot --path . --headless                    SPIKE_PASS built=1891 waypoints=5 walked=101.4m on_floor=True
godot --path . --headless                    P1A_PASS checks=1094
godot --path . --headless -- --audit         SCENE_AUDIT_PASS checks=216 na=1 failures=0 groups=48/48 unimplemented=0
```

> 记录一条偶发：P1a 的 "P1b 掉出世界保底回出生点（_voidYThreshold=-25）" 在 12-01 一轮复跑里红过一次，
> 同代码紧接重跑即 1094 全过（该断言只等 0.06s≈4 帧，属时序抖动）。后续若再红，先复跑两次再当回归查。

## 十、遗留（交 S18，本批不动）

1. **`EnvClueMark_clue_fake_lake` 仍是代码 `BoxMesh` 0.5×0.9×0.06**，背光读成纯黑板、离地 1.2m 悬空。
   S18 建议：换成 Blender 小立牌（带腿），或改成不可见触发 + HUD 提示。
2. **岸线模块外侧土面读成黑竖块**：`lakewide` 右侧那排竖块是模块的 `mud/grassedge` 背光面，
   建议下一版把外侧面 UV 收到 `grassedge` 且提亮 albedo。
3. **汀步石 `Rock_0..2` 仍是代码 `SpherePart`**：宽顶平盖 + 斑点贴图，实拍读成"半沉混凝土管"，
   S18 换 Blender 汀步石。
4. **散石用 `veg_rock_a/b/c` 低模**：近距两块仍读成方盒，S18 若要近景特写需换一档更细的景石。
5. **09:00 教学楼立面一片点状白光斑**（疑似窗玻璃高光 / 窗辉小亮块日光下常亮），来源未查。
6. **夜间主干道上方一条细斜线**未定位（可能是拉线或远处电线）。
7. **电杆每根都自带拉线**（单一 glb 无法区分首末杆），是否做首末杆变体未拍板。
8. **删掉的 3 级入水台阶**是否以别的形式补回未拍板（现由岸线模块自带 0.52–0.60m 石驳岸 + 水位线代替）。
9. **32 件 site glb 各内嵌整张 atlas**（S15 18MB / S16 18.4MB / S17 8.4MB），是否压到 512² 占位未定。
10. 墙身竖向细纹（S16 判平行光 shadow bias，1.5–2cm 世界尺度）、停车场挡车器位置、跑道四角弧段拼缝，
    仍在 S16 遗留清单里等 S18 一并处理。

## 十一、可重跑命令

```powershell
# 环境（每个 PowerShell 进程都要重设）
$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"; $env:PATH="$env:DOTNET_ROOT;$env:PATH"; $env:DOTNET_ROLL_FORWARD="LatestMajor"

# atlas：生成第三张 2K 九区
python art\tools\gen_civic_textures.py

# 建模（重建 site.blend，含 S15/S16/S17 三套 collection）
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b -P art\tools\build_site.py

# 导出（--only 逗号分隔，不是重复传参；第三位是贴图边长覆盖）
python art\tools\export_site.py --only site_lake_bank_a,site_lake_bank_b,site_lake_bank_c,site_lake_bed,site_street_lamp,site_utility_pole,site_wire,site_road_mark,site_road_line,site_road_patch,site_manhole

# 导入（新 glb / 贴图必须先做一次）
& $godot --path . --headless --import

# 四门禁
dotnet build DormitoryNotesGodot.csproj -v q --nologo
dotnet test tests\DormitoryNotesGodot.Tests.csproj -v q --nologo
& $godot --path . --headless
& $godot --path . --headless -- --audit

# 取证（必须 GUI，headless 不触发取景）
Get-Process *Godot* | Stop-Process -Force
& $godot --path . -- --p1civic-shot
```

> 跑门禁前：`Get-Process *Godot* | Stop-Process -Force`，并清
> `%APPDATA%\Godot\app_userdata\DormitoryNotes\p2i-modal-save\*`。
