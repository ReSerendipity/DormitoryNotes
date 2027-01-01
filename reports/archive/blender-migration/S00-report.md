# S00 · 管线奠基报告（2026-11-28）

> 范围：只做 S00（工具链 + `PropColliders.cs` + 单元测试 + 样板 glb + 预览 + 本报告）。
> 未改任何场景内容 / 未动 `docs/agent-contract.md` / 未提交 git。

## 一、结论

S00 管线搭建完成并跑通：Blender 源 → 无头导出（glb + colliders.json）→ 硬校验 → 三视角预览 → C# 碰撞加载器（解析 + 挂载）→ xUnit 契约测试。四门禁全绿且计数与基线一致：

| 门禁 | 实测 | 基线 | 判定 |
|---|---|---|---|
| `dotnet build DormitoryNotesGodot.csproj` | 0 error / 36 warning | 0 error / 36 warning | ✅ |
| `dotnet test tests/DormitoryNotesGodot.Tests.csproj` | 602 passed（596 + 新增 6） | 596 | ✅ |
| Godot 自检 `--quit-after 30000` | `SPIKE_BUILT nodes=1979`、`P1A_PASS checks=1091` | 同左 | ✅ |
| Godot 审计 `-- --audit` | `SCENE_AUDIT_PASS checks=210 na=1 failures=0 groups=48/48` | 同左 | ✅ |
| `check_glb.py sample.glb`（验收原命令） | RESULT PASS | — | ✅ |

样板件规格：108 tris（≤300）、1 个材质槽、包围盒实测 (0.7500, 0.7600, 0.5000) m 对设计值偏差 0 mm（±5 mm 内）、pivot 底面中心 cx/cz/ymin = 0.0000、根无旋转（正面朝 -Z）、无相机/灯、root mesh 名 = `sample`。

## 二、交付物清单

```
art/.gitignore                          # 只忽略 *.blend1/*.blend2/*.blend~（备份）
art/README.md                           # 目录约定 + 完整命令示例 + 提交红线（本次补）
art/src/.gdignore                       # 隔离 Blender 工作区（本次补，见 §五-③）
art/src/_sample/sample.blend            # 样板源文件（入库，1.77 MB；含 COL_body 碰撞盒）
art/tools/build_sample.py               # 建样板（本次补 COL_ 盒）
art/tools/export_kit.py                 # 通用无头导出（本次补 mesh 数据名 = 文件名）
art/tools/check_glb.py                  # 通用硬校验（上轮已有，复用了）
art/tools/render_preview.py             # 三视角 800×800（本次补绝对路径修复）
assets/art/models/_sample/sample.glb    # 1.81 MB，含 3 张 2K 占位贴图
assets/art/models/_sample/sample.colliders.json
assets/art/models/_sample/sample.glb.import + 3 张解包 png（Godot 导入产物，随库）
src/World/PropColliders.cs (+ .uid)     # Parse / Attach
tests/PropCollidersTests.cs (+ .uid)    # 6 条解析契约测试
reports/archive/blender-migration/previews/S00/preview_{front,side,iso}.png   # 800×800
reports/archive/blender-migration/S00-report.md # 本报告
```

`sample.colliders.json` 内容（实测）：`units="m"`、1 个 box、`name="COL_body"`、`center=[0,0,-0]`、`size=[0.75,0.76,0.5]`、`rotY=-0`。局部坐标以 root pivot（底面中心）为原点，因此 body 中心在 `[0,0,0]`；C# 侧把碰撞体挂在 visual 节点局部 `[0,0,0]` 即与视觉几何重合（StaticBody3D 盒心位于底面中心、尺寸 0.75×0.76×0.5）。

## 三、上轮半成品核对结果

| 件 | 状态 | 处理 |
|---|---|---|
| `.gitignore` | 满足 §2 | 保留 |
| `export_kit.py` | 基本满足 §6/§7（--out/--only、单 collection 单 glb、Apply Modifiers、+Y Up、Tangents、无相机/灯、COL_→colliders.json） | 补：单 mesh 件导出前把 **mesh 数据名**改为输出文件名（原实现只改节点名，mesh 数据名仍为 `Cube`，不合 §4「root mesh 名 = 文件名」） |
| `check_glb.py` | 满足 §4/§6 全部校验项，失败非 0 退出、逐条打印 | 保留 |
| `build_sample.py` | 缺碰撞盒 | 补 `COL_body`（否则 `colliders.json` 永远为空，§7 链路断裂） |
| `render_preview.py` | 相对路径缺陷 | 补 `abspath`（见 §五-①） |
| `art/README.md` | 缺失 | 新写 |
| `PropColliders.cs` / 测试 | 缺失 | 新写 |
| 样板 blend / glb / 预览 | 缺失 | 新建 |

## 四、实际命令与输出摘要

```powershell
$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"; $env:PATH="$env:DOTNET_ROOT;$env:PATH"
# 样板链
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup `
  -P art\tools\build_sample.py -- --out art\src\_sample\sample.blend
#   → SAMPLE saved ... dims=(0.75,0.5,0.76)
& "...blender.exe" -b art\src\_sample\sample.blend -P art\tools\export_kit.py `
  -- --out assets\art\models\_sample
#   → EXPORT assets\art\models\_sample\sample.glb mesh=1 colliders=1 / DONE exported=1
python art\tools\check_glb.py assets\art\models\_sample\sample.glb --size 0.75,0.76,0.5 --max-tris 300
#   → PASS×8（ROOT/CAMERA/LIGHT/TRIS 108<=300/MATERIAL slots=1/PIVOT/SIZE/ORIENT）RESULT PASS
& "...blender.exe" -b --factory-startup -P art\tools\render_preview.py `
  -- assets\art\models\_sample\sample.glb reports\blender-migration\previews\S00
#   → PREVIEW ×3（800×800 PNG）
# 资源导入（生成 .import 与解包贴图）
& $godot --headless --path . --import      # sample.glb.import + sample_sample_*.png
# 门禁（输出见 §一表格）；自检与审计均在最终磁盘状态复跑一次。
```

xUnit 新增 6 条（`tests/PropCollidersTests.cs`）：正常解析、rotY/多盒顺序、缺 center、缺 units、units=cm 报错、空 boxes 返回空表。

## 五、偏差、坑与遗留

1. **`render_preview.py` 相对路径落仓库外**：`--factory-startup`（无打开的 blend）时 Blender 按 `C:\` 解析相对渲染路径，3 张图曾写到 `C:\reports\...`。已改为 `abspath`，图已移回 `previews/S00/`；`C:\reports\blender-migration\previews\S00\` 残留空目录链（工作区外，未删，留待用户确认）。
2. **`export_kit.py` mesh 数据名**：见 §三；已修复并复导，roots/meshes 均为 `sample`。
3. **`art/src/.gdignore`**：Godot 扫描 `res://` 时会把 `art/src/**/*.blend` 当资源交给外部 Blender 转换，headless 下报 `Blender path is invalid` 并**中断同批导入队列**，导致 `sample.glb` 拿不到 `.import`（实验：移走 blend 后立即导入成功）。故加此文件隔离工作区；后续 kit 照此，不影响 Python 脚本读写。
4. **JSON `-0.0`**：`center`/`rotY` 出现负零（等价 0，JSON 合法，C# 解析与断言无碍）；`name` 保留 `COL_` 前缀（PIPELINE §7 示例为 `"body"`，规范未强制，保留对象原名便于追溯）。
5. **`PropColliders.Attach` 对空 boxes 抛 `ArgumentException`**：空碰撞件属调用错误，显式失败；集成时无碰撞件请跳过调用。碰撞层/掩码取默认第 1 层（与 `GeometryKit.StaticBox` / 玩家 `CharacterBody3D` 同口径），以常量 `DefaultCollisionLayer/Mask` 暴露。
6. **场景集成从 S04 开始**：`PropColliders` 当前未接入场景，自检/审计计数与基线一致；命名 `<visualName>Col_<NN>`（NN 两位零填充）已按 S00 规格实现，集成时如需 `ClassroomDeskCol_{i}` 形式请在 S04 侧对齐。

## 六、给后续会话的注意事项

- 新开会话先 `git pull --rebase` 并复跑四门禁确认基线（当前基线：built=1979 / P1A 1091 / audit 210·na=1·48 组 / xUnit 602）。
- 导入新 glb 后记得跑 `& $godot --headless --path . --import` 生成 `.import` 与解包贴图，随库提交。
- 导出前先确认 collection 命名 = 目标文件名（`<prefix>_<item>_<variant>`）；`--only` 逗号分隔。
- 每件导出后立刻 `check_glb.py --size W,H,D --max-tris <上限>`（注意 glTF 坐标顺序：X=宽、Y=高、Z=深）。
- 预览渲染统一用 `render_preview.py`，输出放 `reports/archive/blender-migration/previews/S<会话号>/`。

S00_DONE
