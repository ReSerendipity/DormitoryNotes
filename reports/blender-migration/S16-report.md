# S16 · 围墙 / 操场 / 停车场 Blender 化 + 集成 报告

> 批次：S16（`prompts/S16-walls-playground-parking.md`）
> 口径：视觉几何一律 Blender 建 GLB；代码只做碰撞 / 语义 / 合批。
> 结果：**四门禁全绿**（build 0 error / 0 警告、test 605、`SPIKE_PASS built=1945`、`P1A_PASS checks=1094`、
> `SCENE_AUDIT_PASS checks=216 na=1 failures=0 groups=48/48`），`--p1props-shot` 六张取证图定版。

## 一、产出

`art/tools/gen_props_textures.py`（新建）+ `art/tools/build_site.py`（扩 7 个 builder）
+ `art/tools/export_site.py --kit ground`，导出 7 件到 `assets/art/models/site/`：

| 资产 | 尺寸 (m) | tri | UV 区 | 说明 |
|---|---|---|---|---|
| `site_wall_seg` | 3.0×2.6×0.4 | 48 | wall + granite + cap | 墙身 + 花岗岩勒脚 + 压顶出檐 + 12mm 通缝里补填充板（不靠贴图画缝） |
| `site_wall_pillar` | 0.45×2.72×0.45 | 48 | wall + cap | 10m 一道的墙柱，柱帽出檐 6cm |
| `site_wall_breach` | 1.6×1.9 | 132 | wall + brick + stone | 阶梯断口 + 露砖断面 + 三块碎石，"真破" |
| `site_hoop` | 3.6 高 | 336 | steel + board + paint | 立柱 + 斜撑 + 白篮板 + torus 筐圈（筐圈自带第二 UV 层） |
| `site_goal` | 门 7.44×2.44 | 324 | paint + steel | 门柱 / 横梁 / 后撑 + 球网（13 竖 × 5 横，2cm 线） |
| `site_track_line` | 3.0×0.12 | 24 | paint | 白线模块，末端非等比缩放贴合 18m 直线段 |
| `site_parking_stall` | 5.2×5.0 | 60 | paint + rubber | 一个车位＝分隔线 + 端缘线 + 挡车器一件成型 |

每件 glb 内嵌 2048² atlas（PIPELINE §5：最大边 >1.5m 用 2048²），单件 2.61–2.64MB，七件合计 18.4MB。

## 二、atlas：第二张 2K 九区（不要和 S15 的地面 atlas 混）

`assets/art/textures/site/site_props_{trim,orm,normal}.png`（2048²，`gen_props_textures.py`，种子 20261201）：

```
wall(抹灰墙)     cap(压顶/勒脚石)  brick(露砖)
granite(花岗岩)  steel(钢构件)     board(篮板/标牌)
paint(白漆)      rubber(胶面)      stone(碎石)
```

- 3×3 等分、UV 2% 内缩防 mip 出血；`build_site.py` 的 `PROP_ZONE` 与生成器逐值一致，`pzone_uv()` 负责把
  模块局部 uv 映射进窗口，`pbox()` 负责"按 zone 出盒子"（同类 `grid_slab` 但走 zone 材质）。
- 与地面 atlas 分开的理由：props 需要**金属/漆面/胶面**三档不同 roughness 与 metallic，混进地面九区会把
  1/9 区域的使用率压得过低，且 `site_props_*` 只被这七件采样，脏不了 S15 的观感。
- 反面教材（本批踩过的）：`site_goal` 的网线如果用 paint 区（纯白 0.92）会亮成"发光铁丝"，实际网线走
  steel 区压到 0.45 明度才读成网。

## 三、模块口径与落位（**pivot 是这一批最容易踩的地方**）

导出器**不居中 pivot**：Blender 世界原点就是 glb pivot。所以：

- `wall_seg / wall_pillar / track_line / wall_breach / hoop` 一律**按中心 0 建**，落位参数直接是中心坐标。
- `parking_stall` 是 `x 0..5.2` 的**偏 pivot**（pivot 在西端），摆放时 pivot x 要比车位中心偏半个模块：
  南排 `yaw 0, pivot x = -15.6 + 5.2k`，北排 `yaw 180, pivot x = -10.4 + 5.2k`（k=0..5）。
- Blender `+y` → Godot `−z`；`Strip()` 里的 yaw 用 `atan2(-dir.Y, dir.X)`（S15 的 90° 教训同源）。

`src/World/SiteTiles.cs` 本批新增两个入口：

- `Props()`：材质固定 `site_props_{trim,orm,normal}`、`ResourceName="SitePropsTrim"`、
  `VertexColorUseAsAlbedo=true`、`TextureFilter=LinearWithMipmapsAnisotropic`（`Trim()` 也一并改成各向异性）。
- `Strip(parent, name, module, from, to, topY, moduleLen, halfWidth, material, height, castShadow)`：
  按走向定 yaw，`count=round(len/moduleLen)`、`realStep=len/count`，逐件 `Scaled(realStep/moduleLen, 1, 1)`
  非等比缩放 → 覆盖与旧整段 Box **严格等长**；`CustomAabb` 显式给出（`MultiMeshInstance3D.GetAabb()` 返回 0）。

## 四、集成落位（`src/CampusSpike.cs`）

| 位置 | 旧 | 新 | 对账 |
|---|---|---|---|
| `AddWallSegment` | 每段 1 Box + 1 Collider + 压顶条 + 每 4m 一道贯穿分缝板 | `WallCollider_`（同名同尺寸）+ `SiteTiles.Strip(... "site_wall_seg", 3m)` | 四侧 from..to **逐值未动**：南 -76..76（门 0±4、缺口 -28）、北 -76..76（缺口 30）、西 -135..51（缺口 -38）、东 -135..51（缺口 -20）；模块数 48/50/61/61 = **220** |
| `BuildWallPillars` | 每 4m 一根 Box（按 x/z 命名） | 4 段 MultiMesh：`Pillar_S/N/W/E_Field` **16/16/17/17 = 66** | 间距口径改为 10m 一道（与旧压顶"20m 公倍数相遇"注释一致），数量与旧 Box 逐侧核对 |
| `BuildBreachPair` | LowWall + 3 Sphere 碎石 + 内外 Landing/Trigger | `site_wall_breach` 单实例（horizontal ? 0° : 90°）+ 保留 `LowWallCollider_` / 内外 Landing / Trigger / BreachPoint | 四处缺口位置/宽度（2.6m）**未动**，E2 翻墙路径不依赖视觉件 |
| `BuildPlayground` 球门 | 2 门 × 3 Box（柱/柱/梁） | `site_goal` ×2（局部 x=±12.7） | 门宽 7.44、横梁 2.44 逐值一致，足迹 X≈26.4 |
| `BuildPlayground` 跑线 | `TrackLine_N/S 1..3` 共 6 条 18m Box | `site_track_line` 3m 模块 ×36（一条 MultiMesh） | 18m÷3m×6 条 = 36；z 位置由 `13-i` 修正为 `13-0.8(i-2)`（见 §七·3） |
| `BuildParkingLot` 车位 | `Slot_N/S` 12 + `SlotEdge_N/S` 2 + `ParkStop_N/S` 12 = **26 件** | `site_parking_stall` 12 件（两排各 6） | 车位宽 5.2、排距 z=±8.5、挡车器 z=±10.9 与旧值同；旧 26 件整组删除 |
| 停车场道闸 | `ParkGate_Base/Post/Arm/Strip` 4 件 | **原样保留**（不在本批七件清单内） | 仍是代码件，见 §十·3 |
| `BuildSportsEquipment` | `Hoop_Post/Board/Rim` 3 件 | `Hoop_Rack` 单 glb 实例（(23.5, 0, -36)，yaw 0）+ `ApplySharedKitMaterial(hoop, "hoop")` | 3→1，AUD-541 合批口径沿用 |

`BuiltCount` 重算后 `SPIKE_PASS built=1945`（S15 为 1967）。

## 五、审计改写（判据跟着几何形态走，不降标准）

| 条目 | 旧判据 | 新判据 |
|---|---|---|
| AUD-617b | 读 `TrackLine_N/S` 节点数 | 读 `TrackLine_Field` 实例数 == 36 |
| AUD-617f | 读 `Goal_*_Post/Cross` Box | 读 `Goal_Field` 实例数 == 2 + 足迹 X≈26.4 |
| AUD-618 / 618b | 读 `Slot_*/ParkStop_*` Box 与 32×26 面 | 合并改读 `ParkingStall_Field` == 12 + 足迹 31.4×22.2 |
| AUD-620c | 读 `Pillar_*` 逐根 Box | 改读四段 MultiMesh 实例数 16/16/17/17（局部函数 `Pil(name)`） |
| AUD-723 | 要求 `Hoop_*` 三件在子树内 | 改判 `Hoop_Rack` 子树内有 `MeshInstance3D` |
| AUD-526 | 旗杆在 (-24.5, 0, -30) | 改到 (-17.5, 0, -30)（见 §七·2） |
| **AUD-727**（新） | — | `PerimeterWalls` 子节点里 `Wall_` 全为 MultiMesh、run ≥ 9、实例 ≥ 60、Box 残留 == 0 |
| **AUD-728**（新） | — | `BreachShell_*` 恰好 4 个且每个子树内有网格 |

`SCENE_AUDIT_PASS checks=214 → 216 na=1 failures=0 groups=48/48 unimplemented=0`。

**别只改 SceneWiringAudit**：`src/P1aSelfTest.cs:5149/5160` 还有两条旗杆判据（落位 + 射线命中），
旗杆一挪就 `P1A_FAIL checks=1094 failures=2`。本批一并改到 (-17.5, 0, -30)，射线起点 (‑17.5, 12.5, ‑30)。

## 六、围墙质感：两轮返工才定版

1. **第一版是"垂帘"**：wall zone 用了 16% 竖向雨痕扰动，3m 模块一平铺，逐模块重复的竖纹像剧场幕布。
2. **第二版**：改 mottle（18 格低频斑）+ 3 道横向抹灰分格线（打断纵向重复）+ 雨痕降到 2%（72 格细纹），
   高度场 `0.04*grain - 0.01*streaks - 0.30*forms`（分格线是凹槽，不是画上去的线）。
3. **12mm 通缝**：原来墙身短 12mm、缝里是空的，掠光下能看穿墙（一片亮线）。改成"墙身短 12mm + 缝里补
   两侧各内缩 6mm 的填充板（cap 灰）"，缝还在、但不再漏光。

## 七、本批打回的三个真视觉缺陷

1. **球门是一副空框**：`build_goal` 只有柱/梁/后撑，近景读成"晾衣架"。补 13 竖 + 5 横 2cm 网线；
   顶部横线放 2.25（**避开 2.44 的横梁**，否则镜头里是"双梁"）。tri 324。
2. **旗杆插在东球门里**：旗杆原在 (-24.5, -30)，东球门在 x=±12.7 → 门柱在 -24.7，两者相距 1.2m，
   W3 机位里就是"旗杆从球门里长出来"。挪到跑道东侧草地 (-17.5, -30)，与门柱脱开 5.8m；AUD-526 与
   P1a 两条判据同步改。
3. **两条跑线甩在跑道外**：旧式 `13-i` 给 z=12/11/10，而 3.6m 宽的红色胶面带在局部 z=11.2..14.8，
   i=1/2 两条落在草地上（W6 里"白线浮在草上"）。改 `13 - 0.8*(i-2)` → 12.2/13.0/13.8，三条全在带内。

## 八、取证（`--p1props-shot`，09:00，cam = player 上方 1.45m）

yaw 口径：0 = 北、90 = 西、180 = 南、270 = 东。

| 图 | 机位 | yaw / pitch | dc | 要证的东西 |
|---|---|---|---|---|
| `s16-wall-0900.png` | (9.0, 0.2, 45.2) | 216° / 0.02 | 67 | 花岗岩勒脚 + 压顶出檐 + 墙柱 + 3m 分缝 |
| `s16-breach-0900.png` | (-28, 0.2, 45.5) | 180° / 0.14 | 37 | 阶梯断口 + 露砖红顶 + 碎石，两侧墙段断开 |
| `s16-field-0900.png` | (-18, 0.2, -31.5) | 122° / 0.02 | 437 | 球门柱/梁/后撑/网线，旗杆已不在门里 |
| `s16-trackline-0900.png` | (-45, 0.2, -40.2) | 270° / 0.04 | 1832 | 南直段三道白线全在胶面带内 |
| `s16-hoop-0900.png` | (23.5, 0.2, -30) | 0° / 0.10 | 1545 | 篮球架立柱/斜撑/篮板/torus 筐 + 车位线 |
| `s16-parking-0900.png` | (36, 0.2, -8) | 0° / 0.16 | 1679 | 两排 6 位、分隔线/缘线/挡车器、道闸、场内车辆 |

机位坑（比几何更容易翻车）：

- **yaw 和坐标混用**：前两版把 -28 当成"南"，结果"球门/篮球架/车位"三张全是空镜。yaw 是朝向、坐标是
  位置，两者不能互相推。
- **`--p1props-shot` 在 headless 下不生效**：headless 走的是 Spike+P1a 流程，取景必须 GUI 跑。
- **后台 import 卡住会连累 build**：一次 `Start-Job --headless --import` 没退出，`dotnet build` 没跑，
  Godot 加载旧 DLL，表现为"日志坐标和源码不一致"。用 `Start-Job` + `Wait-Job -Timeout 150` 包裹即可。

## 九、门禁

```
dotnet build DormitoryNotesGodot.csproj          0 error / 0 警告
dotnet test  tests\DormitoryNotesGodot.Tests     Passed 605 / Failed 0
godot --path . --headless                        SPIKE_PASS built=1945 waypoints=5 walked=101.4m on_floor=True
                                                 P1A_PASS checks=1094
godot --path . --headless -- --audit             SCENE_AUDIT_PASS checks=216 na=1 failures=0 groups=48/48 unimplemented=0
```

警告从 36 条降到 0：删掉 26 件车位/12 件墙段/球门/篮球架代码件后，`GeometryKit` 里那些"建了不用的
Solid 材质"警告自然消失（不是压警告，是少建了件）。跑门禁前照例：杀残留 Godot、清
`%APPDATA%\Godot\app_userdata\DormitoryNotes\p2i-modal-save\*`、设 `DOTNET_ROOT`。

## 十、遗留（交 S17/S18，本批不动）

1. **墙身竖向极细条纹**（约 1.5–2cm 世界尺度、贯穿墙高，09:00 掠光下最明显）。已做三组对照：关法线
   （`NormalEnabled=false`）同纹、换贴图（雨痕 16%→7%→2%）同纹、各向异性过滤同纹 → 判定为平行光
   shadow 的偏置条纹（自阴影表面在掠射角的经典 acne），属**灯光设置**，不是本批几何/贴图问题。
   `DayNightLighting.cs` 属并行 WO 批未提交改动（不得回退），留 S18 与阴影 bias 一起收口。
2. **道牙未建**：派工单提到"跑道环道牙"，本批七件清单未含，按偏差处理（胶面带边缘仍是 8cm 高差直落）。
   若要补，加一件 `site_track_curb`（0.25×0.12 断面）沿环道 4 段摆即可。
3. **挡车器朝向**：`site_parking_stall` 把挡车器做在模块本地 +y（车头/车道侧，沿用旧 `z=±10.9`），
   视觉上"挡车器在车道那头"。几何与旧值一致，但物理直觉该在车尾；改不改需拍板（改 = 模块镜像 + 两排
   pivot 重算）。
4. 跑道四角弧段仍是 12 个 Box 拼的圆角（有三角缺口）、沥青面 / 道闸 / 看台仍是代码灰模 —— 属 S18 收口
   候选，本批七件清单不含。
5. 七件 glb 各内嵌 2048 atlas → 18.4MB（与 S15 的 18MB 合计 36MB）。可选：glb 内压 512 占位 + C# 侧共享 2K
   atlas（材质已 `MaterialOverride`，视觉不依赖内嵌贴图）。

## 十一、可重跑命令

```powershell
# atlas（系统 python，PIL+numpy）
python art\tools\gen_props_textures.py

# 建模（绝对路径！site.blend 同时含 S15 地面件与 S16 props 件，14 个 collection）
& $blender -b --factory-startup -P art\tools\build_site.py -- `
    --out "$PWD\art\src\site\site.blend" --textures "$PWD\assets\art\textures\site"

# 导出（--only 逗号分隔，不是重复传参）
& $blender -b art\src\site\site.blend -P art\tools\export_site.py -- `
    --kit ground --out "$PWD\assets\art\models\site" --only `
    site_wall_seg,site_wall_pillar,site_wall_breach,site_hoop,site_goal,site_track_line,site_parking_stall

godot --path . --headless --import      # 新 glb / 新贴图必须先导入（否则读到旧 .ctex）
godot --path . -- --p1props-shot        # 六张取证图（需 GUI）
```
