# S03 · 教室·门/窗/吊灯资产报告（2026-11-29）

> 范围：只做 S03（4 个 collection + glb/colliders + 预览 + 本报告）。
> 在既有 `art/src/cls/cls.blend` 内追加 collection；未新建 blend、未新建第二张 atlas。
> 未改 Godot 场景、未改 C#、未跑 Godot、未做 S04。
> 仓库根：`C:\Users\<user>\repo\DormitoryNotes`。

## 一、结论

S03 四件资产完成，`check_glb.py` 全部 **RESULT PASS**：

| 资产 | tris | 上限 | 实测尺寸 X×Y×Z（m，glTF 口径） | 贴图 | 判定 |
|---|---:|---:|---|---|---|
| `cls_door_leaf` | 548 | 1.2k | `0.980 × 2.080 × 0.049` | 2048² | PASS |
| `cls_door_frame` | 368 | 0.6k | `1.120 × 2.160 × 0.200` | 2048² | PASS |
| `cls_window` | 1024 | 1.5k | `2.375 × 2.000 × 0.300` | 2048² | PASS |
| `cls_lamp_pendant` | 404 | 2.0k | `0.550 × 1.305 × 0.550` | 1024² | PASS |

补充断言：

- 门扇 pivot 在 **-X 铰链边中点底面**（`minx=0.0000`、`cz=0.0000`、`ymin=0.0000`，容差 5 mm）。
- 窗 glb 内存在独立 mesh **`glass`**；材质 **`cls_glass`** 为 `alphaMode=BLEND`、`baseColorFactor.a=0.12`、`doubleSided=true`（未做成不透）。
- 四件均单 root、无相机/灯；门扇/门套/窗正面朝 -Z；窗/灯为多 mesh 时根为空节点，子 mesh 名清晰（`cls_window_frame` + `glass`）。

## 二、交付物

```
art/src/cls/cls.blend                       # 同一文件，现 15 个 collection（S01 5 + S02 6 + S03 4）
art/tools/cls_atlas.py                      # atlas 由 2×3 扩为 2×4，新增 lamp / glow
art/tools/gen_cls_textures.py               # 新增 lamp / glow 两层，仍输出同一组 2K 三图
art/tools/build_cls.py                      # 追加 S03 四个构造器 + cls_glass/cls_lamp_shade/cls_lamp_glow
art/tools/export_kit.py                     # 未改（复用 --tex-max / 多 mesh 临时 root）
art/tools/check_glb.py                      # 新增 --require-mesh / --require-alpha-material / --require-double-sided
art/tools/render_preview.py                 # 新增 --yaw（门 0°/90°），修复 QUATERNION 旋转无效
assets/art/models/cls/cls_door_leaf.glb     + .colliders.json
assets/art/models/cls/cls_door_frame.glb    + .colliders.json
assets/art/models/cls/cls_window.glb        + .colliders.json
assets/art/models/cls/cls_lamp_pendant.glb  + .colliders.json
assets/art/textures/cls/cls_{trim,orm,normal}.png   # 仍是一张 2048²，重排为 2×4
reports/archive/blender-migration/previews/S03/     # 15 张（门 6 + 门套 3 + 窗 3 + 灯 3）
reports/archive/blender-migration/S03-report.md     # 本报告
```

glb 体积：门扇 1.10 MB、门套 1.12 MB、窗 1.18 MB（2K）；吊灯 0.82 MB（1K）。新 glb 尚未生成 `.import`（本轮按要求不跑 Godot）。

## 三、尺寸：代码值 vs 资产值

代码依据 `src/World/ClassroomPilot.cs`：门 `ClassroomDoorWidth=1.0`、`ClassroomDoorHeight=2.1`、`ClassroomWallThickness=0.2`；窗世界 `ClassroomWindowWidth=2.375`、`ClassroomWindowHeight=2.0`、`ClassroomWindowSillY=2.0`，局部 1.9×1.6 仅用于楼壳切洞。

| 资产 | 代码依据 | 设计/推导（m） | 资产实测（m） | 偏差/说明 |
|---|---|---|---|---|
| `cls_door_leaf` | 提示词 `0.98×2.08×0.045` | `0.98 × 2.08 × 0.045` | `0.980 × 2.080 × 0.049` | 深 +4 mm：双嵌板/执手**两面各**向 ±Y 凸 2 mm，仍在 ±5 mm 内 |
| `cls_door_frame` | 门洞 `1.0×2.1` + 墙厚 `0.2` | 立梃/上楣宽 0.06 → `1.12 × 2.16 × 0.20` | `1.120 × 2.160 × 0.200` | 0 mm；门槛压条 `1.0×0.02×0.2` |
| `cls_window` | 世界窗洞 `2.375×2.0`，窗台 y=2.0 | 外框深 0.10 + 内窗台深 0.20 → `2.375 × 2.0 × 0.30` | `2.375 × 2.000 × 0.300` | 0 mm；局部 1.9×1.6 不在资产里缩放 |
| `cls_lamp_pendant` | `AddClassroomPendant`：吊杆 1.2×Ø0.02、灯罩 Ø0.55×0.16、匀光板 Ø0.46×0.03 | 包络 `0.55 × 1.305 × 0.55` | `0.550 × 1.305 × 0.550` | 0 mm；pivot 从灯原点下移 0.105 到匀光板下沿 |

说明：

- 门扇本体从 `x=0` 长到 `x=0.98`，pivot 在铰链边 `-X`，可直接绕 Y 轴做 0–90° 开合；门扇正面为 Godot `-Z`。
- 门套按“门洞净宽 1.0 全通”建：立梃在门洞两侧，门槛压条只高 20 mm；`colliders.json` 为空，不挡门洞。
- 窗为“外框 + 中竖挺 + 双内扇 + 内窗台”；外框深 0.10 居中，窗台向室内（Blender +Y / Godot -Z）出挑 0.20，整体深 0.30。
- 吊灯按代码尺寸建：吊杆从灯罩顶向上 1.2 m，灯罩为开口截锥壳（Ø0.55→Ø0.44、高 0.16），匀光板 Ø0.46×0.03 在灯罩下沿。

## 四、碰撞盒（`units="m"`，root 局部坐标）

| 资产 | `boxes[].name` | center (X,Y,Z) | size (X,Y,Z) | rotY |
|---|---|---|---|---|
| `cls_door_leaf` | `body` | `[0.49, 1.04, -0.0]` | `[0.98, 2.08, 0.047]` | -0 |
| `cls_door_frame` | — | — | `boxes=[]`（门洞保持通行） | — |
| `cls_window` | `body` | `[0.0, 1.0, -0.0]` | `[2.375, 2.0, 0.30]` | -0 |
| `cls_lamp_pendant` | `body` | `[0.0, 0.6525, -0.0]` | `[0.55, 1.305, 0.55]` | -0 |

- 门扇单盒随铰链 pivot 局部坐标；窗按“框整体”一盒（含内窗台深度）；灯单盒覆盖整件（吊杆 + 灯罩 + 匀光板），挂在 3.2 m 以上，不影响行走。
- JSON 中的 `-0.0` 等价 0，C# 解析无影响。

## 五、atlas 扩展（仍一张 2048²）

`cls_atlas.py` 由 S02 的 2 行×3 列扩为 **2 行×4 列**，仍是同一组 `cls_trim/orm/normal` 文件，没有第二张 atlas。原六区名称与语义不变，仅重排 rect；新增 `lamp`、`glow`：

| 分区 | UV 范围 (u0,v0,u1,v1) | 用途 |
|---|---|---|
| `wood` | `0.02, 0.52, 0.26, 0.98` | 门扇/窗框/窗台浅木 |
| `steel` | `0.26, 0.52, 0.50, 0.98` | 门执手/合页、门槛 |
| `darkwood` | `0.50, 0.52, 0.74, 0.98` | 门套、门扇双嵌板 |
| `lamp` | `0.74, 0.52, 0.98, 0.98` | 吊杆/灯罩漆面（S03 新增） |
| `paint` | `0.02, 0.02, 0.26, 0.48` | 原有柜体/桌斗灰绿漆 |
| `board` | `0.26, 0.02, 0.50, 0.48` | 原有黑板墨绿 |
| `label` | `0.50, 0.02, 0.74, 0.48` | 原有编号牌冷白 |
| `glow` | `0.74, 0.02, 0.98, 0.48` | 吊灯匀光板暖白（S03 新增） |

注意：blend 已统一到新 2×4 atlas；S01/S02 的 11 个 glb **本轮未重导**，其内嵌仍是旧 2×3 atlas 副本（视觉不变）。S04 重导 cls kit 时会自动一致。

## 六、玻璃参数与 Godot 侧替换方案

### 6.1 资产侧

- 独立 mesh：`glass`（两扇玻璃合并，`2.235 × 1.8 × 0.006`，位于 `cls_window` 根下，与 `cls_window_frame` 平级）。
- 独立材质：`cls_glass`。
  - Base Color `(0.86, 0.93, 0.95, 1.0)`，Alpha `0.12`；
  - Roughness `0.03`、Metallic `0`、IOR `1.45`；
  - `alphaMode=BLEND`、`doubleSided=true`（对应 CullMode=Disabled）；
  - 不透明度实测：glb `baseColorFactor.a=0.12`，checker 的 `ALPHA 半透材质` 与 `DOUBLE 双面材质` 均 PASS。

### 6.2 Godot 侧（S04 照做）

`ClassroomPilot.cs` 已有共享材质实例：

```csharp
StandardMaterial3D clearGlass = GeometryKit.Solid("ClassroomClearGlass",
    new Color(0.86f, 0.93f, 0.95f, 0.12f));
clearGlass.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
clearGlass.Metallic = 0f;
clearGlass.Roughness = 0.03f;
clearGlass.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
```

替换方案：

1. 实例化 `cls_window.glb` 后，找到子节点 **`glass`**（`MeshInstance3D`）；
2. 把它的 `MaterialOverride` 设为上面这个**共享实例**（`GeometryKit.Solid` 缓存返回同一 `StandardMaterial3D`），**不要**逐实例 `new`/`Duplicate`，否则 AUD-541 判红；
3. `CastShadow = Off`（与现代码清玻一致）；
4. 窗框 `cls_window_frame` 保留 glb 内嵌的 `cls_kit` 材质，不改；
5. 不要使用 glb 内嵌的 `cls_glass` 直接渲染（虽然它已是 BLEND/双面，但共享实例口径要求走 `ClassroomClearGlass`）。

## 七、吊灯材质

- `cls_lamp_shade`：`cls_kit` 的副本，`use_backface_culling=False`（glb `doubleSided=true`），UV 走 atlas `lamp` 分区；吊杆、灯罩、顶圈共用此材质，灯罩为开口壳，内壁可见。
- `cls_lamp_glow`：匀光板单材质，Base Color 取 atlas `glow` 分区，`Emission Color=(1.0,0.86,0.72)`、`Emission Strength=1.0`；glb `emissiveFactor=[1,0.86,0.72]`。
- 资产内**没有 Light 节点**；点光仍由 `AddClassroomPendant` 的 `OmniLight3D` 建，S04 不动灯光。
- 吊灯 mesh 为单 root、2 个材质槽（灯罩/吊杆 + 匀光板），符合“单件最多 2 材质”。

## 八、预览

`reports/archive/blender-migration/previews/S03/` 共 15 张 800×800：

- `cls_door_leaf/`：`preview_{front,side,iso}_yaw000.png` 与 `_yaw090.png`（门 0°/90° 两姿态，绕铰链竖轴）；
- `cls_door_frame/`：`preview_{front,side,iso}.png`；
- `cls_window/`：`preview_{front,side,iso}.png`（玻璃半透，可见框内）；
- `cls_lamp_pendant/`：`preview_{front,side,iso}.png`（灯罩内壁 + 匀光板）。

`render_preview.py` 新增 `--yaw 0,90`；并修复 glTF 导入对象默认 `QUATERNION` 导致直接写 `rotation_euler` 无效的问题（先切 `XYZ`）。

## 九、实际命令与输出摘要

```powershell
# 1) 重生成 2×4 atlas（仍是同一组 2K 三图）
python art\tools\gen_cls_textures.py --out-dir assets\art\textures\cls
# → TEX ×3 / DONE textures=assets\art\textures\cls

# 2) 重建同一 blend（15 collection：S01 5 + S02 6 + S03 4）
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup `
  -P art\tools\build_cls.py -- --out art\src\cls\cls.blend --textures assets\art\textures\cls
# → BUILD ×15（S03：door_leaf 372 / door_frame 368 / window 1024 / lamp 404）
# → CLS saved art\src\cls\cls.blend

# 3) 导出（>1.5 m 走 2048²；吊灯 1.305 m 走 1024²）
& "...blender.exe" -b art\src\cls\cls.blend -P art\tools\export_cls.py -- `
  --only cls_door_leaf,cls_door_frame,cls_window --tex-max 2048
& "...blender.exe" -b art\src\cls\cls.blend -P art\tools\export_cls.py -- `
  --only cls_lamp_pendant --tex-max 1024
# → DONE exported=3 + 1

# 4) 硬校验（全部 RESULT PASS）
python art\tools\check_glb.py assets\art\models\cls\cls_door_leaf.glb `
  --size 0.98,2.08,0.047 --max-tris 1200 --pivot hinge-left
python art\tools\check_glb.py assets\art\models\cls\cls_door_frame.glb `
  --size 1.12,2.16,0.20 --max-tris 600
python art\tools\check_glb.py assets\art\models\cls\cls_window.glb `
  --size 2.375,2.0,0.30 --max-tris 1500 `
  --require-mesh glass --require-alpha-material cls_glass --require-double-sided cls_glass
python art\tools\check_glb.py assets\art\models\cls\cls_lamp_pendant.glb `
  --size 0.55,1.305,0.55 --max-tris 2000

# 5) 预览
& "...blender.exe" -b --factory-startup -P art\tools\render_preview.py -- `
  assets\art\models\cls\cls_door_leaf.glb reports\blender-migration\previews\S03\cls_door_leaf --yaw 0,90
& "...blender.exe" -b --factory-startup -P art\tools\render_preview.py -- `
  assets\art\models\cls\cls_door_frame.glb reports\blender-migration\previews\S03\cls_door_frame
# 窗/灯同理
```

内嵌贴图实测：门扇/门套/窗均为 2048×2048；吊灯为 1024×1024（trim/orm/normal 三张一致）。

## 十、偏差、坑与遗留

1. **门扇深度 0.049 vs 0.045**：双嵌板/执手两面各向 ±Y 凸 2 mm 才可见（不做布尔挖槽）；仍在 `--tol-mm 5` 内，checker 以 0.049 断言。S04 首轮只做了 +Y 单面，门开 90° 后朝室内的是 -Y 光板（G2 像一块立板），S04 验收时补成双面，面数 372→548。
2. **门套尺寸为推导值**：代码只给门洞 1.0×2.1 与墙厚 0.2，资产取立梃/上楣 0.06、外框 1.12×2.16×0.20；门槛压条 1.0×0.02×0.20。
3. **窗深度 0.30 含内窗台**：世界窗洞只有 2.375×2.0；0.30 是“外框 0.10 + 窗台向室内 0.20”。S04 落位时窗中心 z 取墙厚中点。
4. **灯碰撞为整件单盒**：尺寸 0.55×1.305×0.55，包含细吊杆；灯在 3.2 m 以上，不参与玩家行走。若 S04 认为过重，可只保留灯罩/匀光板段（0.55×0.185×0.55），需同步改 JSON。
5. **atlas 重排**：S01/S02 的 11 个 glb 未重导，仍内嵌旧 2×3 atlas；blend 已是新 2×4。S04 重导 cls kit 后统一，不影响本轮 4 件。
6. **未跑 Godot**：4 个新 glb 没有 `.import` 与解包 png；S04 首次导入时生成并随库提交。
7. **AO 未烘焙**：与 S01/S02 同口径，ORM 的 R 通道仍为 1.0。
8. **玻璃未做不透**：`alphaMode=BLEND`、alpha 0.12、doubleSided；Godot 侧按 §6.2 换共享 `ClassroomClearGlass`。
9. **未改场景/C#**：`ClassroomPilot.cs`、场景、碰撞加载器均未动；本轮只新增资产。

## 十一、S04 落位/朝向建议（未集成）

- **门套**：`yaw +90°`，位置 `(eWallX, 0, ClassroomDoorCenterZ)` = `(-17.40, 0, -55.20)`；外框宽沿 Z、深沿 X，正好填 0.2 m 墙厚。门套无碰撞，门洞保持 1.0 净宽。
- **门扇**：铰链在资产 `-X` 边。关闭态 `yaw -90°`、铰链 `(eWallX, 0, d0=-55.70)`（扇宽沿 +Z 盖住门洞）；向室内开 90° 后 `yaw -180°`（等同 180°），铰链移到 `(wx1, 0, d0-0.025)` 即与现代码“贴北侧门垛”的静态门扇重合。S04 若做开合动画，只绕铰链 Y 轴插值即可。
- **窗**：`yaw 0°`，位置 `(ClassroomWindowCenterX[w], 2.0, -54.15)`；资产正面 -Z 朝室内，窗台向室内出挑；外框占墙外半、窗台到内墙面 `-54.30`。玻璃节点名 `glass`，按 §6.2 覆盖材质。
- **吊灯**：`yaw 0°`，位置 `(x, 3.195, z)`（代码灯位 y=3.30 减去 pivot 下移 0.105）；两盏分别对应 `(-24.4, -61.2)`、`(-20.3, -57.4)`，吊杆顶到 4.50 m 吊顶。

## 十二、验收

四件 `check_glb.py` 全 PASS（门扇铰链 pivot、窗 `glass` mesh、`cls_glass` 半透/双面均单独断言）。本轮未跑 Godot 门禁（按要求只做资产）。

S03_DONE
