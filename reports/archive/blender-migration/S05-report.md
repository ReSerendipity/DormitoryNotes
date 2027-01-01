# S05 · 宿舍 203 家具 A 收尾报告（2026-11-28）

> 范围：只做 S05 收尾（尺寸复核、碰撞命名归一、逐件 `check_glb.py`、本报告）。
> 未改场景、未改 `src/CampusSpike.cs`、未跑 Godot、未做 S06。
> 仓库根：`C:\Users\<user>\repo\DormitoryNotes`。

## 一、结论

S05 六件资产收尾完成，尺寸与 `BuildDormRoom203` 逐项对齐，全部 `check_glb.py` 通过：

| 项 | 实测 | 判定 |
|---|---|---|
| 尺寸复核 | 6 件、19 个可见子件，代码值 vs 资产值偏差均为 **0 mm**（≤5 mm） | PASS |
| `colliders.json` 命名 | 仅 `body` / `seat`，无 `COL_` 前缀、无 `.001`/`.002` 后缀 | PASS |
| `check_glb.py` × 6 | 全部 `RESULT PASS`（尺寸、面数、pivot、朝向、材质槽、无相机/灯） | PASS |
| 203 房净空 | 床/桌/柜包围盒均能塞进 5.30×3.40×3.00 m 内空，最小净距 70 mm | PASS |
| 预览 | `reports/archive/blender-migration/previews/S05/` 下 6 件 × 3 视角 = 18 张 | 保留，未重渲 |

## 二、本轮改动

1. `assets/art/models/dorm/*.colliders.json`
   - 盒名归一：`COL_body` → `body`、`COL_seat` → `seat`、`COL_body.001` → `body`、`COL_body.002` → `body`。
   - 同时修正盒心：旧导出器直接读 `object.location`，而碰撞盒做过 Apply Transforms，导致 `center=[0,0,0]`（盒底在地面、碰撞盒整体下沉半个高度）。现按 blend 内 `bound_box` 实测中心写入：
     - 床 `[0, 0.475, 0]`、椅 `[0, 0.225, 0]`、桌 `[0, 0.375, 0]`、床头柜 `[0, 0.225, -0.01]`。
   - 未改 `size` / `rotY`；未重导 glb（尺寸 0 偏差，且避免打断已有 `.import` 状态）。
2. `art/tools/export_kit.py`（与 S01 收尾共用）
   - `collider_name()` 已把 Blender 对象名归一为 PIPELINE §7 短名；`write_colliders()` 已改为按 mesh 包围盒中心计算 `center`。后续重建/重导会自动产出与本次 JSON 一致的结果。

## 三、代码值 vs 资产值尺寸

坐标口径：代码 `Vector3(X=宽, Y=高, Z=深)`；`check_glb.py` 的 glTF 顺序同为 `X=宽, Y=高, Z=深`。
资产值由 GLB 顶点按焊接连通块实测（倒角在包络内，不改变外廓）。

### 3.1 整体包围盒

| 资产 | 代码设计（宽×高×深，m） | 资产实测（m） | 偏差 | 判定 |
|---|---|---|---|---|
| `dorm_bed_single` | `0.95 × 0.95 × 1.95` | `0.9500 × 0.9500 × 1.9500` | 0 mm | PASS |
| `dorm_bed_mattress` | 床垫+枕包络 `0.85 × 0.23 × 1.85` | `0.8500 × 0.2300 × 1.8500` | 0 mm | PASS |
| `dorm_bed_quilt` | 被褥+垂边+折边包络 `0.94 × 0.33 × 1.17` | `0.9400 × 0.3300 × 1.1700` | 0 mm | PASS |
| `dorm_desk_student` | 代码 `0.70 × 0.75 × 1.20`；按 -Z 前脸建模后轴序为 `1.20 × 0.75 × 0.70` | `1.2000 × 0.7500 × 0.7000` | 0 mm | PASS |
| `dorm_chair` | `0.40 × 0.45 × 0.40` | `0.4000 × 0.4500 × 0.4000` | 0 mm | PASS |
| `dorm_nightstand` | 柜体+抽屉包络 `0.45 × 0.45 × 0.40` | `0.4500 × 0.4500 × 0.4000` | 0 mm | PASS |

### 3.2 子件级（代码依据 `src/CampusSpike.cs` `BuildDormRoom203`）

| 资产 / 子件 | 代码值（m） | 资产实测（m） | 偏差 |
|---|---|---|---|
| 床 · `BedFrame` | `0.95 × 0.08 × 1.95` | `0.95 × 0.08 × 1.95` | 0 mm |
| 床 · `BedLeg` ×4 | `0.06 × 0.37 × 0.06` | `0.06 × 0.37 × 0.06` | 0 mm |
| 床 · `BedRail` ×2 | `0.05 × 0.12 × 1.75` | `0.05 × 0.12 × 1.75` | 0 mm |
| 床 · `BedHeadBoard` | `0.95 × 0.35 × 0.06` | `0.95 × 0.35 × 0.06` | 0 mm |
| 床 · `BedFootBoard` | `0.95 × 0.30 × 0.06` | `0.95 × 0.30 × 0.06` | 0 mm |
| 床 · `UnderBedCase` | `0.55 × 0.26 × 0.80` | `0.55 × 0.26 × 0.80` | 0 mm |
| 床垫 · `mattress` | `0.85 × 0.15 × 1.85` | `0.85 × 0.15 × 1.85` | 0 mm |
| 床垫 · `pillow` | `0.55 × 0.08 × 0.35` | `0.55 × 0.08 × 0.35` | 0 mm |
| 被褥 · `quilt` | `0.91 × 0.12 × 1.17` | `0.91 × 0.12 × 1.17` | 0 mm |
| 被褥 · `QuiltFold_Side` | `0.03 × 0.26 × 1.10` | `0.03 × 0.26 × 1.10` | 0 mm |
| 被褥 · `QuiltFold_Top` | `0.87 × 0.03 × 0.14` | `0.87 × 0.03 × 0.14` | 0 mm |
| 书桌 · `Desk` 桌面 | `0.70 × 0.05 × 1.20` | `1.20 × 0.05 × 0.70`（绕 Y 90°） | 0 mm |
| 书桌 · `DeskLeg` ×4 | `0.05 × 0.70 × 0.05` | `0.05 × 0.70 × 0.05` | 0 mm |
| 书桌 · `DeskApron` | `0.60 × 0.12 × 0.04` | `0.04 × 0.12 × 0.60`（绕 Y 90°） | 0 mm |
| 书桌 · `DeskDrawer` | `0.45 × 0.40 × 0.50` | `0.50 × 0.40 × 0.45`（绕 Y 90°） | 0 mm |
| 书桌 · `DeskDrawerFace` | `0.03 × 0.34 × 0.44` | `0.44 × 0.34 × 0.03`（绕 Y 90°） | 0 mm |
| 书桌 · `DeskDrawerKnob` | `0.04 × 0.05 × 0.06` | `0.06 × 0.05 × 0.04`（绕 Y 90°） | 0 mm |
| 椅 · `Stool` 座面 | `0.40 × 0.05 × 0.40` | `0.40 × 0.05 × 0.40` | 0 mm |
| 椅 · `StoolLeg` ×4 | `0.045 × 0.40 × 0.045` | `0.045 × 0.40 × 0.045` | 0 mm |
| 床头柜 · `NightstandBody` | `0.45 × 0.45 × 0.38` | `0.45 × 0.45 × 0.38` | 0 mm |
| 床头柜 · `NightstandDrawer` | `0.36 × 0.16 × 0.02` | `0.36 × 0.16 × 0.02` | 0 mm |

说明：

- 书桌按 PIPELINE「资产正面朝 -Z」建模，抽屉面在 Blender `+Y`（glTF `-Z`），因此相对代码的 X/Z 轴旋转 90°；尺寸集合 `1.20 / 0.75 / 0.70` 与代码 `0.70 / 0.75 / 1.20` 完全一致，偏差 0 mm。S06 落位时 `yaw +90°` 即与代码 `DeskDrawerFace` 朝 `-X` 一致。
- 床/床垫/被褥的资产正面为 glTF `-Z`（床尾方向；枕头/折边在 `+Z` 背面），代码床尾在 `+Z`；S06 落位时 `yaw 180°`。床头柜资产抽屉面在 `-Z`，代码床头柜（`yaw90` 后）抽屉面在 `+X`；S06 落位时 `yaw -90°`。椅（凳）四向对称，无需旋转。以上仅为 S06 提示，本轮未改场景。

## 四、面数与材质

| 资产 | tris | 上限 | 材质槽 | 判定 |
|---|---:|---:|---:|---|
| `dorm_bed_single` | 1080 | 1800（S05 提示词） | 1 | PASS |
| `dorm_bed_mattress` | 216 | 1500（PIPELINE 桌/通用件上限） | 1 | PASS |
| `dorm_bed_quilt` | 324 | 1500 | 1 | PASS |
| `dorm_desk_student` | 972 | 1500 | 1 | PASS |
| `dorm_chair` | 540 | 1200 | 1 | PASS |
| `dorm_nightstand` | 216 | 800（S05 提示词） | 1 | PASS |

六件均为单 mesh、单 primitive、单材质 `dorm_kit`；root mesh 名 = 文件名；pivot 在底面中心（`cx=cz=ymin=0`）；根节点无旋转（正面朝 -Z）；无相机/灯。

## 五、贴图分区

- 三张 **2048×2048** 图集：`assets/art/textures/dorm/dorm_trim.png`（sRGB albedo）、`dorm_orm.png`（Non-Color，R=AO / G=roughness / B=metallic）、`dorm_normal.png`（Non-Color 法线）。
- 全 kit 一个材质 `dorm_kit`；UV 按 2% margin 映射到 5 个分区（UV 不旋转，木纹沿面长边）。

| 分区 | UV 范围 (u0,v0,u1,v1) | 用途 |
|---|---|---|
| `wood` | `0.02, 0.52, 0.48, 0.98` | 书桌桌面/腿/裙板、凳座/腿、床头柜柜体 |
| `iron` | `0.52, 0.52, 0.98, 0.98` | 床架/腿/护栏/床头尾板、桌抽屉拉手 |
| `linen` | `0.02, 0.02, 0.34, 0.48` | 床垫、枕头 |
| `quilt` | `0.35, 0.02, 0.66, 0.48` | 被褥、垂边、折边 |
| `darkwood` | `0.67, 0.02, 0.98, 0.48` | 桌斗/抽屉面、床下储物箱、床头柜抽屉 |

件级分区（GLB UV 已按 glTF `v` 翻转回 Blender `v=1-v` 核对）：

| 资产 | 分区使用（UV loop 数） |
|---|---|
| `dorm_bed_single` | `iron` 927、`darkwood` 96 |
| `dorm_bed_mattress` | `linen` 192 |
| `dorm_bed_quilt` | `quilt` 307 |
| `dorm_desk_student` | `wood` 643、`darkwood` 195、`iron` 96 |
| `dorm_chair` | `wood` 524 |
| `dorm_nightstand` | `wood` 96、`darkwood` 96 |

## 六、碰撞盒（`units="m"`，root 局部坐标）

| 资产 | `boxes[].name` | center (X,Y,Z) | size (X,Y,Z) | rotY |
|---|---|---|---|---|
| `dorm_bed_single` | `body` | `[0, 0.475, 0]` | `[0.95, 0.95, 1.95]` | 0 |
| `dorm_bed_mattress` | —（软装，无碰撞） | — | — | — |
| `dorm_bed_quilt` | —（软装，无碰撞） | — | — | — |
| `dorm_desk_student` | `body` | `[0, 0.375, 0]` | `[1.2, 0.75, 0.7]` | 0 |
| `dorm_chair` | `seat` | `[0, 0.225, 0]` | `[0.4, 0.45, 0.4]` | 0 |
| `dorm_nightstand` | `body` | `[0, 0.225, -0.01]` | `[0.45, 0.45, 0.4]` | 0 |

说明：

- 床/桌/柜为整体盒；椅按代码 `Stool`（无靠背）只给 `seat` 一盒。S05 提示词写「椅座+背两盒」，但代码里是凳、没有靠背，按「代码优先、不加戏」处理。
- 床垫在代码里有 `BedMattress_Body` 静态盒，但床资产的整体 `body` 盒已覆盖其体积；床垫/被褥作为可替换软装不重复给碰撞，保持 `boxes=[]`（S05 提示词也只要求床/桌/柜整体盒 + 椅座/背）。被褥在代码里无独立碰撞。

## 七、203 房净空核对

房间口径（`BuildDormRoom203`）：内空 `X∈[20.55, 25.85]`（5.30 m）、`Z∈[-88.10, -84.70]`（3.40 m）、`floorY=3.00`、`roomH=3.00`（顶 6.00 m）；门洞 `1.00 × 2.10`，中心 `x=23.20`，位于南墙 `z=-84.70`。

| 件 | 代码落位 (x,z) | 朝向 | 占地 X×Z (m) | 与墙/邻件净距 | 高度 |
|---|---|---|---|---:|---:|
| 床 | `(21.30, -87.02)` | 床尾 +Z | `0.95 × 1.95` | 西墙 0.275、北墙 0.105、南 1.345 | 0.95 |
| 床头柜 | `(21.30, -85.75)` | `yaw90` | `0.40 × 0.45` | 西墙 0.55、南 0.825、距床 0.070 | 0.45 |
| 书桌 | `(25.40, -86.40)` | 抽屉面 -X | `0.70 × 1.20` | 东墙 0.10、北/南 1.10 | 0.75 |
| 凳 | `(24.50, -86.40)` | 对称 | `0.40 × 0.40` | 距桌 0.35、距床 2.525 | 0.45 |
| 门洞通道 | `x=23.20` | — | `1.00 × 0.825`（净深到床头柜） | 通道内无家具 | 门高 2.10 |

判定：

- 床/桌/柜包围盒均完全落在房间内空内，所有净距为正，无重叠；最小净距为床尾-床头柜 **70 mm**，其次书桌-东墙 **100 mm**、床头-北墙 **105 mm**。
- 门洞 1.00 m 宽、2.10 m 高；门前 `1.00 × 0.825 m` 区域无家具，可正常进出。
- 竖向：最高家具为床 0.95 m，床面叠加床垫/被褥后仍 < 1.0 m；房间净高 3.00 m，门高 2.10 m，均满足。
- 结论：**床/桌/柜包围盒能塞进 203 房现有净空**。

## 八、与 S05 提示词的冲突（代码优先）

| 项 | S05 提示词 | 代码 `BuildDormRoom203` / 实际 | 处理 |
|---|---|---|---|
| 床 | 1.9×0.9；若代码是上下铺则只建上下铺 | 单人床，占地 `0.95×1.95`，高 `0.95` | 建单人床，不建上下铺 |
| 书桌 | `0.9×0.55×0.74`，带二层书架 | `0.70×1.20`，桌面高 0.75，无书架 | 按代码，不加书架 |
| 椅 | 木椅，椅座+背两盒 | 代码只有 `Stool`（无靠背） | 按代码建凳，只给 `seat` 碰撞 |
| 床头柜 | `0.45×0.40×0.55`，单抽+柜门 | 柜体 `0.45×0.45×0.38` + 抽屉，整体高 0.45 | 按代码，不加柜门 |
| 床垫/被褥 | 单独 collection | 代码有独立 `BedMattress` / `BedQuilt` | 已拆成独立 glb |

## 九、实际命令与输出摘要

```powershell
# 1) 逐件硬校验（glTF 顺序 X=宽,Y=高,Z=深）
python art\tools\check_glb.py assets\art\models\dorm\dorm_bed_single.glb    --size 0.95,0.95,1.95 --max-tris 1500
python art\tools\check_glb.py assets\art\models\dorm\dorm_bed_mattress.glb  --size 0.85,0.23,1.85 --max-tris 1500
python art\tools\check_glb.py assets\art\models\dorm\dorm_bed_quilt.glb     --size 0.94,0.33,1.17 --max-tris 1500
python art\tools\check_glb.py assets\art\models\dorm\dorm_desk_student.glb  --size 1.2,0.75,0.7   --max-tris 1500
python art\tools\check_glb.py assets\art\models\dorm\dorm_chair.glb         --size 0.4,0.45,0.4   --max-tris 1200
python art\tools\check_glb.py assets\art\models\dorm\dorm_nightstand.glb    --size 0.45,0.45,0.4  --max-tris 1000
# → 6 × RESULT PASS

# 2) blend 源文件尺寸复核（Blender 5.3 无头，只读）
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b art\src\dorm\dorm.blend -P <临时脚本>
# → 六件 collection 的 object.dimensions 与 GLB 实测一致

# 3) colliders.json 命名/盒心复核（Python）
# → body / seat / body / body；center=[0,0.475,0]、[0,0.225,0]、[0,0.375,0]、[0,0.225,-0.01]
```

## 十、偏差、坑与遗留

1. **AO 未烘焙**：`gen_dorm_textures.py` 的 ORM `R` 恒为 `1.0`，与 S01 同口径；不在本轮三项收尾范围。
2. **倒角宽度**：主盒体 `BEVEL=0.010`，符合 S05 提示词 `0.008–0.012`；小件按 `min(size)*0.3` 自动收窄，部分低于 0.008，属有意取舍。
3. **glb 内嵌 2K 贴图**：每件约 3.7 MB；Godot 侧共享材质实例需 S06 按 PIPELINE §5/§8 验证。
4. **未重导 glb**：尺寸 0 偏差，且上一轮已生成 `.import`；按要求不跑 Godot，保留现有导入状态。导出器已修正，后续重建会自动得到相同的短名与盒心。
5. **JSON `-0.0`**：`center.z` / `rotY` 可能输出负零，JSON 合法，C# 解析等价 0，无影响。
6. **预览未重渲**：本轮只改碰撞 JSON，视觉几何未变，`previews/S05/` 的 18 张继续有效。
7. **S06 落位朝向**：见 §3.2 说明（床/床垫/被褥 `yaw180`、书桌 `yaw+90`、床头柜 `yaw-90`）；本轮未改场景、未做 S06。

## 十一、贴图瘦身（19:13 追加）

按 PIPELINE §5 新口径重导：床架（1.95 m）保留 2048²，其余 5 件用 1024²（床垫 1.85 m 属软装纯布面，按判例一并降 1K）。

| 资产 | 贴图 | 改前 | 改后 |
|---|---|---:|---:|
| `dorm_bed_single` | 2K | 3.64 MB | 3.64 MB（未动） |
| `dorm_bed_mattress` | 1K | 3.59 MB | 1.49 MB |
| `dorm_bed_quilt` | 1K | 3.60 MB | 1.50 MB |
| `dorm_desk_student` | 1K | 3.63 MB | 1.53 MB |
| `dorm_chair` | 1K | 3.61 MB | 1.51 MB |
| `dorm_nightstand` | 1K | 3.59 MB | 1.49 MB |
| 六件合计 | — | ≈21.7 MB | ≈11.2 MB（−48%） |

- 工具同 S01：`export_dorm.py --tex-max`。
- 复核：`check_glb.py` 6/6 `RESULT PASS`，面数不变（1080/216/324/972/540/216）。
- 注意：Godot 导入时会把内嵌图抽成同名 png（`assets/art/models/*/` 下），当前那批仍是旧的 2K 抽取物，S06 首次导入时会按新 glb 自动重生成，不要手改。

S05_DONE
