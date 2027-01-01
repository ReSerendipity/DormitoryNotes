# art/ · Blender 资产管线（PIPELINE v1）

> 规范全文见 [reports/archive/blender-migration/PIPELINE.md](../reports/archive/blender-migration/PIPELINE.md)。
> C# 从此只负责碰撞、语义区、锚点、合批、灯光与交互；视觉几何一律走本目录建 → `assets/art/` 导。

## 1. 目录约定

```
art/src/<kit>/<kit>.blend                  # 源文件，必须入库（备份 *.blend1/*.blend2 除外）
art/tools/export_<kit>.py                  # 该 kit 的导出脚本（S00 通用件 export_kit.py 可复用）
art/tools/check_glb.py                     # 通用验收校验（面数/材质/尺寸/pivot/朝向）
art/tools/render_preview.py                # 三视角 800x800 预览渲染
assets/art/models/<kit>/<prefix>_<item>_<variant>.glb
assets/art/models/<kit>/<prefix>_<item>_<variant>.colliders.json
assets/art/textures/<kit>/<prefix>_<kit>_trim.png   # 2K atlas
assets/art/textures/<kit>/<prefix>_<kit>_orm.png
```

前缀：`cls_` 教室 / `dorm_` 宿舍 / `hall_` 门厅走廊 / `lib_` 图书馆 / `cant_` 食堂 /
`gate_` 门卫校门 / `teach_` 教学楼 / `veg_` 植被 / `site_` 场地市政 / `prop_` 通用小件。

- 1 Blender unit = 1 m（Metric / Scale 1.0）；导出 **+Y Up**，资产正面朝 **-Z**，pivot 在**底面中心**。
- 建模前 `Ctrl+A → All Transforms`，禁止非均匀缩放。
- 倒角 0.008–0.015 m / 2 段 / 40°，勾 Harden Normals；平滑 Smooth by Angle 30–40°；禁 subdivision。
- 单件独立 collection，命名 `<prefix>_<item>_<variant>`，导出后 root mesh 名 = 文件名。
- 碰撞**不在 Blender 建网格**：在同 collection 里放 `COL_` 开头的立方体作碰撞盒，
  由 `export_kit.py` 换算成同名 `.colliders.json`（单位 m、相对 root 局部坐标）。

## 2. 一条完整命令示例（以 S00 样板件为例）

```powershell
# ① 建源文件（无头）
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup `
  -P art\tools\build_sample.py -- --out art\src\_sample\sample.blend
# ② 导出 glb + colliders.json
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b art\src\_sample\sample.blend `
  -P art\tools\export_kit.py -- --out assets\art\models\_sample
# ③ 验收校验（任一失败退出码非 0）
python art\tools\check_glb.py assets\art\models\_sample\sample.glb `
  --size 0.75,0.76,0.5 --max-tris 300
# ④ 三视角预览（前 / 侧 / 斜 45°，800x800 PNG）
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup `
  -P art\tools\render_preview.py -- assets\art\models\_sample\sample.glb reports\blender-migration\previews\S00
```

批量导整 kit 时把 `--out` 指向 `assets/art/models/<kit>`，`--only` 逗号分隔 collection 名
（不传则整文件全部 collection）。**导出后立即跑 `check_glb.py`**；`.import` 文件随 glb 一起提交。

## 3. 提交红线

- **只交 glb 不交 blend 视为未完成**：`art/src/**.blend` 必须入库，缺源文件的资产不予验收。
- 备份文件（`*.blend1` / `*.blend2` / `*.blend~`）不入库（见 `art/.gitignore`）。
- 面数超上限（椅 1.2k / 桌 1.5k / 柜 1.0k / 门 1.2k / 窗 1.5k / 建筑 40k …）先砍再报，不许放宽校验。
- 单件 1–2 个材质槽；一个 kit 共用 1 张 2K trim atlas + 1 张 ORM。
