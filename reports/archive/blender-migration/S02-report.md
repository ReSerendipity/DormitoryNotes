# S02 · 教室·讲台/黑板/柜资产报告（2026-11-28）

> 范围：只做 S02（6 个 collection + glb/colliders + 预览 + 本报告）。
> 未改 Godot 场景、未改 `src/World/ClassroomPilot.cs`、未跑 Godot、未做 S03/S04。
> 仓库根：`C:\Users\<user>\repo\DormitoryNotes`。

## 一、结论

S02 六件资产完成，全部 `check_glb.py` **RESULT PASS**：

| 资产 | tris | 上限 | 实测尺寸 X×Y×Z（m） | 判定 |
|---|---:|---:|---|---|
| `cls_podium` | 548 | 1.0k | `1.280 × 0.970 × 0.800` | PASS |
| `cls_podium_drawer` | 328 | 1.0k | `0.580 × 0.200 × 0.500` | PASS |
| `cls_blackboard` | 396 | 0.8k | `5.120 × 1.540 × 0.165` | PASS |
| `cls_cabinet_book` | 656 | 1.0k | `6.240 × 0.890 × 0.392` | PASS |
| `cls_cabinet_teacher` | 568 | 1.0k | `1.640 × 1.950 × 0.471` | PASS |
| `cls_cabinet_clean` | 812 | 1.0k | `0.660 × 1.550 × 0.422` | PASS |

六件均为：单 root、单 mesh、单材质槽（`slots=1`）、pivot 在底面中心（`cx=cz=ymin=0`）、根无旋转（正面朝 -Z）、无相机/灯。

## 二、交付物

```
art/src/cls/cls.blend                       # 同文件，S01 5 个 + S02 6 个 collection
art/tools/cls_atlas.py                      # 新增：共用 atlas 分区（2 行 × 3 列）
art/tools/gen_cls_textures.py               # 扩 atlas：新增 board / label 两区
art/tools/build_cls.py                      # 追加 S02 六个构造器并重建同一 blend
art/tools/render_preview.py                 # 修正 front/iso 相机到 +Y（见 §八-②）
assets/art/models/cls/cls_podium.glb        + .colliders.json
assets/art/models/cls/cls_podium_drawer.glb + .colliders.json
assets/art/models/cls/cls_blackboard.glb    + .colliders.json
assets/art/models/cls/cls_cabinet_book.glb  + .colliders.json
assets/art/models/cls/cls_cabinet_teacher.glb + .colliders.json
assets/art/models/cls/cls_cabinet_clean.glb + .colliders.json
assets/art/textures/cls/cls_{trim,orm,normal}.png   # 仍是一张 2048²，重排为六区
reports/archive/blender-migration/previews/S02/<资产>/preview_{front,side,iso}.png  # 18 张
reports/archive/blender-migration/S02-report.md     # 本报告
```

blend 内 collection（11 个）：`cls_desk_student_a`、`cls_desk_student_b`、`cls_chair_student`、`cls_desk_teacher`、`cls_chair_teacher`、`cls_podium`、`cls_podium_drawer`、`cls_blackboard`、`cls_cabinet_book`、`cls_cabinet_teacher`、`cls_cabinet_clean`。全 kit 仍只有一个材质 `cls_kit`、三张 2048² atlas（`cls_trim` / `cls_orm` / `cls_normal`）。

## 三、尺寸：代码值 vs 资产值

坐标口径：代码 `Vector3(X=宽, Y=高, Z=深)`；`check_glb.py` 的 glTF 顺序同为 `X=宽, Y=高, Z=深`。黑板高度按代码世界坐标换算到“粉笔槽底为 0”的资产局部坐标。

| 资产 | 代码依据 | 代码包络（m） | 资产实测（m） | 偏差 |
|---|---|---|---|---|
| `cls_podium` | `ClassroomPilot.cs:271-274` 台体 `1.2×0.92×0.72` + 台面 `1.28×0.05×0.80` | `1.28 × 0.97 × 0.80` | `1.280 × 0.970 × 0.800` | 0 mm |
| `cls_blackboard` | `:237-245` 木框 `5.12×1.52×0.06`、板面 `5.0×1.4×0.04`、粉笔槽 `5.06×0.05×0.13` | `5.12 × 1.54 × 0.165` | `5.120 × 1.540 × 0.165` | 0 mm |
| `cls_cabinet_book` | `:308-321` 柜体 `6.2×0.85×0.35` + 顶板 `6.24×0.04×0.39` | `6.24 × 0.89 × 0.39` | `6.240 × 0.890 × 0.392` | 深 +2 mm（编号牌外凸） |
| `cls_cabinet_teacher` | `:323-328` 柜体 `1.6×1.9×0.45` + 顶板 `1.64×0.05×0.47` | `1.64 × 1.95 × 0.47` | `1.640 × 1.950 × 0.471` | 深 +1 mm（拉手外凸） |
| `cls_cabinet_clean` | `:330-331` 柜体 `0.66×1.55×0.42` | `0.66 × 1.55 × 0.42` | `0.660 × 1.550 × 0.422` | 深 +2 mm（百叶/拉手外凸） |
| `cls_podium_drawer` | 代码无独立抽屉；按讲台抽屉洞 `0.60×0.22` 内缩 | — | `0.580 × 0.200 × 0.500` | — |

补充：

- 黑板板面 `5.0 × 1.4`，中央 `4.2 × 1.25`（x ±2.10、z 0.155–1.405）为干净矩形：无文字、无贴纸、无几何遮挡，供 S04 继续用代码 `Label3D` 生成板书。木框内口与板面同大，板面比木框前脸凹进 50 mm（“板面凹槽”）。
- 讲台抽屉洞 `0.60 × 0.22`（x ±0.30、z 0.58–0.80），洞后为深木色背板，抽屉作为独立资产；`cls_podium_drawer` pivot 在底面中心，滑轨方向为资产 +Z（Godot），S04 沿 +Z 平移即可开合。
- 黑板资产 pivot 在**粉笔槽底**（代码世界 y=0.92 处），S04 落位需给 `y=0.92`；板面中心对应代码 `boardY=1.7`。

## 四、碰撞盒（`units="m"`，root 局部坐标）

| 资产 | `boxes[].name` | center (X,Y,Z) | size (X,Y,Z) | rotY |
|---|---|---|---|---|
| `cls_podium` | `body` | `[0, 0.485, 0]` | `[1.28, 0.97, 0.80]` | 0 |
| `cls_podium_drawer` | `drawer` | `[0, 0.10, 0]` | `[0.58, 0.20, 0.50]` | 0 |
| `cls_blackboard` | `body` | `[0, 0.77, 0]` | `[5.12, 1.54, 0.165]` | 0 |
| `cls_cabinet_book` | `body` | `[0, 0.445, -0.001]` | `[6.24, 0.89, 0.392]` | 0 |
| `cls_cabinet_teacher` | `body` | `[0, 0.975, -0.0005]` | `[1.64, 1.95, 0.471]` | 0 |
| `cls_cabinet_clean` | `body` | `[0, 0.775, 0]` | `[0.66, 1.55, 0.422]` | 0 |

柜体均按整体盒；抽屉单盒。碰撞盒名由 `export_kit.py` 归一为短名（`body` / `drawer`），无 `COL_` 前缀与 `.001` 后缀。

## 五、atlas 扩展（仍一张 2048²）

S01 的 2×2 四区扩成 **2 行 × 3 列** 六区；`wood/steel/paint/darkwood` 名称与语义不变，只重排 rect；新增 `board`（黑板深墨绿）与 `label`（编号牌冷白）。`cls_atlas.py` 为 `gen_cls_textures.py` 与 `build_cls.py` 的单一来源。

| 分区 | UV 范围 (u0,v0,u1,v1) | 用途 |
|---|---|---|
| `wood` | `0.02, 0.52, 0.34, 0.98` | 讲台台体/踏脚以上、书包柜顶板、抽屉盒 |
| `steel` | `0.34, 0.52, 0.66, 0.98` | 抽屉拉手、柜门拉手、黑板挂图钩 |
| `darkwood` | `0.66, 0.52, 0.98, 0.98` | 讲台台面/踏脚/抽屉前脸/内衬、黑板木框/粉笔槽 |
| `paint` | `0.02, 0.02, 0.34, 0.48` | 三类柜体柜身与柜门、百叶 |
| `board` | `0.34, 0.02, 0.66, 0.48` | 黑板板面（新增） |
| `label` | `0.66, 0.02, 0.98, 0.48` | 书包柜 5 个编号牌（新增） |

贴图尺寸（按 PIPELINE §5：最大边 ≤1.5 m → 1024²，>1.5 m → 2048²，导出走 `export_cls.py --tex-max`）：

| 资产 | 最大边 | 内嵌 trim/orm/normal | glb |
|---|---:|---|---:|
| `cls_podium` | 1.28 m | 1024² ×3 | 0.81 MB |
| `cls_podium_drawer` | 0.58 m | 1024² ×3 | 0.79 MB |
| `cls_cabinet_clean` | 1.55 m | 1024² ×3 | 0.83 MB |
| `cls_blackboard` | 5.12 m | 2048² ×3 | 1.07 MB |
| `cls_cabinet_book` | 6.24 m | 2048² ×3 | 1.08 MB |
| `cls_cabinet_teacher` | 1.95 m | 2048² ×3 | 1.07 MB |

## 六、几何细节

- 讲台：台体（背板+侧板+顶底板+带洞前框）、踏脚内凹 50 mm、独立台面；抽屉洞真实镂空，洞后深木色背板形成凹腔；抽屉独立资产（前脸+盒体+钢拉手）。
- 黑板：木框（左右立梃+上下横档，前脸比板面凸 50 mm）、凹进板面、粉笔槽、2 个挂图钩；无文字/板书。
- 书包柜：5 格柜门，门间 2 mm 真实缝（缝后柜体面缩进 20 mm）、5 个编号牌位、顶板。
- 教师柜：下双门 + 上顶柜双门（横缝 20 mm、中缝 2 mm），4 个独立倒角拉手。
- 清扫柜：双门（中缝 2 mm）+ 每门 6 条真实凸起百叶（12 mm 凸、35 mm 高）+ 2 个拉手。
- 倒角：主盒体 0.008–0.010 m、2 段；薄件按 `min(size)*0.3` 收窄；平滑 35°。

## 七、实际命令与输出摘要

```powershell
# 1) 重生成 atlas（2×3 六区）
python art\tools\gen_cls_textures.py --out-dir assets\art\textures\cls
# → TEX ×3 / DONE textures=assets\art\textures\cls

# 2) 重建同一 blend（S01 5 件 + S02 6 件，共 11 collection）
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup `
  -P art\tools\build_cls.py -- --out art\src\cls\cls.blend --textures assets\art\textures\cls
# → BUILD ×11（S02：podium 548 / drawer 328 / blackboard 396 / book 656 / teacher 568 / clean 812）
# → CLS saved art\src\cls\cls.blend

# 3) 分两批导出（小件 1024²，大件 2048²）
& "...blender.exe" -b art\src\cls\cls.blend -P art\tools\export_cls.py -- `
  --only cls_podium,cls_podium_drawer,cls_cabinet_clean --tex-max 1024
& "...blender.exe" -b art\src\cls\cls.blend -P art\tools\export_cls.py -- `
  --only cls_blackboard,cls_cabinet_book,cls_cabinet_teacher --tex-max 2048
# → EXPORT ×6（mesh=1，colliders=1）DONE exported=3 + 3

# 4) 逐件硬校验（glTF 顺序 X=宽,Y=高,Z=深）
python art\tools\check_glb.py assets\art\models\cls\cls_podium.glb          --size 1.28,0.97,0.80   --max-tris 1000
python art\tools\check_glb.py assets\art\models\cls\cls_podium_drawer.glb   --size 0.58,0.20,0.50   --max-tris 1000
python art\tools\check_glb.py assets\art\models\cls\cls_blackboard.glb      --size 5.12,1.54,0.165  --max-tris 800
python art\tools\check_glb.py assets\art\models\cls\cls_cabinet_book.glb    --size 6.24,0.89,0.39   --max-tris 1000
python art\tools\check_glb.py assets\art\models\cls\cls_cabinet_teacher.glb --size 1.64,1.95,0.47   --max-tris 1000
python art\tools\check_glb.py assets\art\models\cls\cls_cabinet_clean.glb   --size 0.66,1.55,0.42   --max-tris 1000
# → 6 × RESULT PASS

# 5) 预览（front/side/iso 800×800）
& "...blender.exe" -b --factory-startup -P art\tools\render_preview.py -- `
  assets\art\models\cls\<资产>.glb reports\blender-migration\previews\S02\<资产>
# → PREVIEW ×18
```

## 八、偏差、坑与遗留

1. **atlas 重排而非新建第二张**：S01 的四个分区 rect 从 2×2 改为 2×3 中的对应格，名称/材质语义不变；`cls_trim/orm/normal` 仍是同一组 2048² 文件。S01 的 5 个 glb **本轮未重导**（范围只做 S02），其内嵌的仍是旧 2×2 atlas 副本，视觉不变；blend 已统一到新六区，后续若重导 S01 会自动一致。
2. **`render_preview.py` 朝向修正**：旧脚本 front/iso 相机放在 Blender `-Y`，而 glTF `-Z` 正面导入 Blender 后映射为 `+Y`，旧预览实际拍的是背面。本轮把 front/iso 移到 `+Y`，S02 预览已重渲为正面；`previews/S00`、`previews/S01` 未重渲（几何未变，保留原图）。
3. **柜体包络深度**：门板/百叶/拉手为真实几何，允许比代码盒体外凸 1–2 mm（均 ≤5 mm 校验容差）。为保持包络，教师柜/清扫柜的内部柜身深度比代码盒体浅 20 mm（教师 0.43 vs 0.45；清扫 0.40 vs 0.42），外轮廓仍与代码一致（+1/+2 mm）。
4. **AO 未烘焙**：与 S01 同口径，ORM 的 R 通道仍为 1.0，AO 烘焙留后续统一处理。
5. **未生成 `.import`**：按要求未跑 Godot，6 个新 glb 尚无 `.import` 与解包贴图；S04 首次导入时生成并随库提交。
6. **S04 落位朝向提示**（本轮未集成）：资产正面 = Godot `-Z`。黑板书面向房间 `+Z` → `yaw 180°`；教师柜门朝 `+Z` → `yaw 180°`；讲台抽屉面朝 `+Z` → `yaw 180°`；书包柜门朝房间 `-Z` → 不转；清扫柜门朝 `+X` → `yaw -90°`。黑板 pivot 在粉笔槽底，需 `y=0.92` 落位。
7. **JSON `-0.0`**：`center.z` / `rotY` 可能输出负零，JSON 合法，C# 解析等价 0。

## 九、遗留（交 S04）

- 6 个 glb 的 Godot 导入、`.import` 生成与共享材质实例验证。
- 讲台抽屉的滑轨交互与关闭位置对齐（抽屉洞 `0.60×0.22`，抽屉 `0.58×0.20×0.50`）。
- 黑板板书仍由代码 `Label3D` 生成，资产只提供 `4.2×1.25` 干净矩形。

S02_DONE
