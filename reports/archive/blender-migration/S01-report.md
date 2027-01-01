# S01 · 教室桌椅资产报告（2026-11-28）

> 范围：只做 S01 收尾（碰撞命名归一、5 件全量校验、本报告）。
> 未改 Godot 场景、未改 `src/World/ClassroomPilot.cs`、未做 S02/S03、未跑 Godot（避免抢导入锁）。
> 仓库根：`C:\Users\<user>\repo\DormitoryNotes`。

## 一、结论

S01 五件资产收尾完成：

| 项 | 实测 | 判定 |
|---|---|---|
| `colliders.json` 命名 | 5 个文件仅含 `body` / `seat` / `back`，无 `COL_`、无件名前缀、无 `.001` 后缀 | PASS |
| `check_glb.py` × 5 | 全部 `RESULT PASS`（尺寸、面数、pivot、朝向、材质槽、无相机/灯） | PASS |
| `dotnet build DormitoryNotesGodot.csproj` | 0 error / 0 warning | PASS |
| 预览 | `reports/archive/blender-migration/previews/S01/` 下 5 件 × 3 视角 = 15 张 | 保留，未重渲（几何未变） |

## 二、本轮改动

1. `art/tools/export_kit.py`
   - 新增 `collider_name()`：导出时把 Blender 对象名归一为 PIPELINE §7 短名，去掉 `COL_` 前缀、件名前缀与 Blender 重名后缀（`.001`/`.002`）。
   - `write_colliders()` 的盒心改为按 **mesh 包围盒中心** 计算，不再直接读 `object.location`。原因：上一轮中断时对碰撞盒做过 Apply Transforms，`object.location` 已被清零；若继续用 location，会导出 `center=[0,0,0]`，与 §7 示例 `body center=[0,0.38,0]` 不符。改后盒心自动回到正确位置，且不依赖对象原点是否被 Apply。
2. `art/tools/build_cls.py`
   - 学生桌 A 的碰撞盒名 `COL_desk_a_body` 改为 `COL_body`，与 blend 内实际对象名及其余四件保持一致，避免下次重建时再带件名前缀。
3. 从现有 `art/src/cls/cls.blend` 重新导出全部 5 个 glb 与 5 个 colliders（未重建 blend、未改视觉几何）。

## 三、碰撞盒（`units="m"`，root 局部坐标）

| 资产 | boxes[].name | center (X,Y,Z) | size (X,Y,Z) | rotY |
|---|---|---|---|---|
| `cls_desk_student_a` | `body` | `[0, 0.38, 0]` | `[0.75, 0.76, 0.5]` | 0 |
| `cls_desk_student_b` | `body` | `[0, 0.38, 0]` | `[0.75, 0.76, 0.5]` | 0 |
| `cls_desk_teacher` | `body` | `[0, 0.38, 0]` | `[1.2, 0.76, 0.6]` | 0 |
| `cls_chair_student` | `seat` | `[0, 0.2375, 0]` | `[0.42, 0.475, 0.42]` | 0 |
| `cls_chair_student` | `back` | `[0, 0.68, 0.185]` | `[0.42, 0.42, 0.08]` | 0 |
| `cls_chair_teacher` | `seat` | `[0, 0.2375, 0]` | `[0.42, 0.475, 0.42]` | 0 |
| `cls_chair_teacher` | `back` | `[0, 0.696, 0.185]` | `[0.42, 0.448, 0.08]` | 0 |

说明：glTF/Godot 的 `+Z` 是资产背面；椅子靠背在 Blender `-Y`，换算后 `center.z=+0.185`，与“正面朝 -Z”一致。

## 四、代码值 vs 资产值尺寸

坐标口径：代码 `Vector3(X=宽, Y=高, Z=深)`；`check_glb.py` 的 glTF 顺序同为 `X=宽, Y=高, Z=深`。

| 件 | 代码依据 | 代码设计（宽×高×深，m） | 资产实测（m） | 偏差 | 判定 |
|---|---|---|---|---|---|
| 学生桌 A | `ClassroomPilot.cs:62-64` `ClassroomDeskWidth/Depth/Height = 0.75/0.5/0.76` | `0.75 × 0.76 × 0.50` | `0.7500 × 0.7600 × 0.5000` | 0 mm | PASS |
| 学生桌 B | 同上（同尺寸旧式全木） | `0.75 × 0.76 × 0.50` | `0.7500 × 0.7600 × 0.5000` | 0 mm | PASS |
| 教师桌 | 代码无教师桌常量；按 S01 提示词 `1.20×0.60×0.76` | `1.20 × 0.76 × 0.60` | `1.2000 × 0.7600 × 0.6000` | 0 mm | PASS |
| 学生椅 | `ClassroomPilot.cs:481-489` `AddChairParts`：座板 `0.42×0.05×0.42`、中心 y=0.45；靠背 `0.42×0.42×0.05`、中心 y=0.68 | 包络 `0.42 × 0.89 × 0.42` | `0.4212 × 0.8900 × 0.4200` | 宽 +1.2 mm（倒角） | PASS |
| 教师椅 | S01 提示词：同学生椅、靠背顶 0.92 | 包络 `0.42 × 0.92 × 0.42` | `0.4212 × 0.9200 × 0.4200` | 宽 +1.2 mm（倒角） | PASS |

补充：

- 学生椅座面顶 = 0.45 + 0.05/2 = **0.475 m**；靠背顶 = 0.68 + 0.42/2 = **0.89 m**（与代码视觉件一致）。
- 代码学生椅碰撞盒是单个 `StaticBox(0.42, 0.86, 0.42)`（`ClassroomPilot.cs:294-296`，顶 0.86）；资产按 PIPELINE §7 拆成 `seat` + `back`，反映视觉件实际体量（座顶 0.475、靠背顶 0.89）。
- 教师椅无代码常量，靠背顶 0.92 取 S01 提示词。

## 五、面数

| 资产 | tris | 上限（PIPELINE §4 / S01） | 判定 |
|---|---:|---:|---|
| `cls_desk_student_a` | 696 | 1500 | PASS |
| `cls_desk_student_b` | 700 | 1500 | PASS |
| `cls_desk_teacher` | 784 | 1500 | PASS |
| `cls_chair_student` | 1120 | 1200 | PASS |
| `cls_chair_teacher` | 1120 | 1200 | PASS |

全部单 mesh、单材质槽（`slots=1`），root mesh 名 = 文件名，pivot 在底面中心（`cx=cz=ymin=0`），根节点无旋转。

## 六、贴图分区

- 三张 **2048×2048** 图集：`cls_trim.png`（sRGB albedo）、`cls_orm.png`（Non-Color，R=AO / G=roughness / B=metallic）、`cls_normal.png`（Non-Color 法线）。
- 全 kit 一个材质 `cls_kit`，UV 按 2% margin 映射到 4 个分区：

| 分区 | UV 范围 (u0,v0,u1,v1) | 用途 | ORM 参数 |
|---|---|---|---|
| `wood` | `0.02, 0.52, 0.48, 0.98` | 学生桌/教师桌桌面、学生椅座面与靠背 | rough≈0.55, metal=0 |
| `steel` | `0.52, 0.52, 0.98, 0.98` | 钢侧板、桌撑、椅腿/侧撑、靠背立柱、抽屉拉手 | rough≈0.38, metal≈0.45 |
| `paint` | `0.02, 0.02, 0.48, 0.48` | 学生桌桌斗、教师桌侧板/裙板/抽屉柜 | rough≈0.55, metal=0 |
| `darkwood` | `0.52, 0.02, 0.98, 0.48` | 旧式全木学生桌桌腿/裙板/侧轨、教师桌抽屉面板 | rough≈0.50, metal=0 |

件级分区：

- 学生桌 A：桌面 `wood`；两侧钢侧板/下横撑 `steel`；桌斗底/前挡板/两侧/挡边 `paint`。
- 学生桌 B：桌面 `wood`；四腿/前后裙板/侧轨 `darkwood`；桌斗 `wood`。
- 教师桌：桌面 `wood`；侧板/前裙板/后横撑/抽屉柜 `paint`；三块抽屉面板 `darkwood`；拉手 `steel`。
- 学生椅/教师椅：座板/靠背 `wood`；座框/四腿/侧撑/前撑/靠背立柱 `steel`。

## 七、与 PIPELINE 的偏差

1. **AO 未烘焙**：§5 要求 AO 进 albedo（Multiply）或经 `glTF Settings` 写入 ORM 的 R 通道。当前 `gen_cls_textures.py` 把 ORM `R` 恒设为 `1.0`，着色器再与 albedo 相乘等于无操作，实际没有 AO。本轮未改（不在三项收尾范围）。
2. **倒角宽度**：§4 要求 `0.008–0.015 m`。主要盒体用 `0.010`，符合；小件受尺寸限制用了 `0.0015–0.006`（椅腿 `0.002`、靠背 `0.005`、桌斗薄板 `0.004`），低于规范下限，属有意取舍。
3. **椅子尺寸与 S01 提示词不一致**：提示词写“座宽 0.40、座深 0.38、座高 0.44、靠背顶 0.86”；资产按用户指定的 `ClassroomPilot.cs` 视觉件做：`0.42×0.42`、座顶 `0.475`、靠背顶 `0.89`。教师椅靠背顶按提示词 `0.92`。
4. **学生椅碰撞体量**：代码是单盒 `0.42×0.86×0.42`；资产按 §7 拆 `seat`（顶 0.475）+ `back`（顶 0.89）。集成时若沿用代码单盒口径，需在 S04 决定以哪边为准。
5. **教师桌无代码常量**：`ClassroomPilot.cs` 只有学生桌常量与讲台 `1.2×0.92×0.72`；教师桌 `1.2×0.6×0.76` 取 S01 提示词，不是代码实测值。
6. **glb 内嵌贴图**：每个 glb 各自内嵌同一套 2K trim/ORM/normal（单件约 1.30–1.32 MB）。Blender 源文件共用材质；Godot 侧是否共享材质实例需在 S04 按 §5/§8 验证（AUD-541 会判逐实例克隆）。
7. **JSON `-0.0`**：`center.z`/`rotY` 仍可能输出负零，JSON 合法，C# 解析等价 0，无影响。
8. **预览未重渲**：本轮只改碰撞导出与碰撞 JSON，视觉几何未变，`previews/S01` 的 15 张继续有效。

## 八、实际命令与输出摘要

```powershell
# 1) 重新导出 5 个 glb + colliders（Blender 5.3 无头）
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b art\src\cls\cls.blend `
  -P art\tools\export_cls.py -- --out assets\art\models\cls
# → EXPORT ×5（mesh=1；colliders=1/2）DONE exported=5

# 2) 逐件硬校验（glTF 顺序 X=宽,Y=高,Z=深）
python art\tools\check_glb.py assets\art\models\cls\cls_desk_student_a.glb --size 0.75,0.76,0.5 --max-tris 1500
python art\tools\check_glb.py assets\art\models\cls\cls_desk_student_b.glb --size 0.75,0.76,0.5 --max-tris 1500
python art\tools\check_glb.py assets\art\models\cls\cls_desk_teacher.glb  --size 1.2,0.76,0.6  --max-tris 1500
python art\tools\check_glb.py assets\art\models\cls\cls_chair_student.glb --size 0.42,0.89,0.42 --max-tris 1200
python art\tools\check_glb.py assets\art\models\cls\cls_chair_teacher.glb --size 0.42,0.92,0.42 --max-tris 1200
# → 5 × RESULT PASS

# 3) 编译门禁
$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"; $env:PATH="$env:DOTNET_ROOT;$env:PATH"
dotnet build DormitoryNotesGodot.csproj
# → 0 error / 0 warning
```

命名复核（脚本枚举）：`body`、`body`、`body`、`seat`+`back`、`seat`+`back`，无越界短名。

## 九、交付物

```
art/src/cls/cls.blend                                  # 源文件（未重建）
art/tools/build_cls.py                                 # 碰撞盒名与 blend 对齐
art/tools/export_kit.py                                # 短名归一 + 盒心按 bbox 计算
art/tools/export_cls.py                                # 入口（未改）
art/tools/check_glb.py                                 # 校验器（未改）
assets/art/models/cls/cls_desk_student_a.glb + .colliders.json
assets/art/models/cls/cls_desk_student_b.glb + .colliders.json
assets/art/models/cls/cls_desk_teacher.glb  + .colliders.json
assets/art/models/cls/cls_chair_student.glb + .colliders.json
assets/art/models/cls/cls_chair_teacher.glb + .colliders.json
assets/art/textures/cls/cls_{trim,orm,normal}.png       # 2K ×3（未改）
reports/archive/blender-migration/previews/S01/                 # 15 张（未改）
reports/archive/blender-migration/S01-report.md                 # 本报告
```

## 十、遗留（交 S04 / 后续会话）

- AO 烘焙（ORM R 或 albedo）尚未做。
- Godot 侧共享材质实例与 5 件 glb 的导入验证留到 S04（本轮按要求不跑 Godot）。
- 学生椅碰撞“单盒 0.86”与资产“seat+back”口径需在 S04 集成时定稿。
- 教师桌尺寸来源是 S01 提示词，不是 `ClassroomPilot.cs` 常量。

## 十一、贴图瘦身（19:13 追加）

按 PIPELINE §5 新口径「最大边 ≤1.5 m 的件用 1024²」重导 5 件（视觉几何未动，仅内嵌贴图降采样）：

| 项 | 改前 | 改后 |
|---|---:|---:|
| 单件 glb | 1.24–1.26 MB | 0.91–0.93 MB |
| 内嵌三图（1024²） | trim 469 + normal 519 + orm 264 KB | trim 344 + normal 319 + orm 219 KB |
| 5 件合计 | ≈6.3 MB | ≈4.6 MB（−27%） |

- 工具：`export_kit.py` 新增 `--tex-max`，导出前在内存等比缩小贴图、导出后 `reload()` 还原源图，blend 与 2K 源图不动。
- 复核：`check_glb.py` 5/5 `RESULT PASS`，面数不变（696/700/784/1120/1120），pivot/朝向/单材质槽均未变。
- 遗留：5 个 glb 仍各自内嵌同一套图集（4.6 MB 里约 4.4 MB 是重复贴图），共享材质实例留 S04 按 §8 验证。

S01_DONE
