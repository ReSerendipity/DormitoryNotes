# S00 · 管线奠基（先读 `PIPELINE.md`）

## 目标

把 Blender→Godot 的资产管线搭起来并用一件样板件跑通。**本会话不出成品资产、不改场景**，只出工具、目录约定、碰撞加载器和一份操作说明。后面 17 个会话全部依赖这份产出。

## 范围

1. `art/` 目录骨架 + `.gitignore` 例外（只忽略 `*.blend1`、`*.blend2` 这类备份）。
2. `art/tools/export_kit.py`：无头导出脚本。
   - 参数：`--out <dir> --only a,b,c`（不传 `--only` 则整 kit）。
   - 每件单独 glb：只导该 collection、Apply Modifiers、`+Y Up`、Tangents 开、不含相机/灯、单 root。
   - 导出同时写 `<name>.colliders.json`（格式见 PIPELINE §7）：取该 collection 里以 `COL_` 开头的立方体，按其世界变换换算到局部坐标。
3. `art/tools/check_glb.py`：校验面数上限、材质槽数、包围盒对设计尺寸（±5 mm）、pivot 在底面中心、正面朝 -Z、是否含相机/灯。失败退出码非 0，逐条打印。
4. `src/World/PropColliders.cs`：
   - `public static IReadOnlyList<ColliderBox> Parse(string json)`（纯函数，可单测）。
   - `public static StaticBody3D Attach(Node3D parent, string visualName, IReadOnlyList<ColliderBox> boxes)`，节点名 `<visualName>Col_<NN>`，碰撞层沿用现有常量。
5. `tests/DormitoryNotesGodot.Tests` 增 4–6 条：正常解析、缺字段、单位为 cm 时报错、空 boxes。
6. `art/README.md`：一条完整命令示例 + 目录约定 + "只交 glb 不交 blend 视为未完成"。
7. 样板件：一个 0.75×0.5×0.76 的倒角桌体（`art/src/_sample/sample.blend`），跑通 export + check，**不进场景**。

## 规格要点

- 倒角 0.01 m / 2 段 / 40°；Smooth by Angle 35°。
- 样板件 ≤300 tris，1 个材质槽，2K atlas 占位。
- 预览渲染：3 视角（前/侧/斜 45°）800×800 PNG 到 `reports/archive/blender-migration/previews/S00/`。

## 验收

```powershell
$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"; $env:PATH="$env:DOTNET_ROOT;$env:PATH"
dotnet build DormitoryNotesGodot.csproj            # 0 error
dotnet test tests\DormitoryNotesGodot.Tests.csproj # 596 + 新增全绿
& $godot --headless --path . --quit-after 30000     # built=1979 / P1A 1091 不变
& $godot --headless --path . -- --audit            # 210·48 组 na=1 failures=0
python art\tools\check_glb.py assets\art\models\_sample\sample.glb   # PASS
```

## 交付

`art/` 骨架、两个脚本、`PropColliders.cs` + 测试、`art/README.md`、样板 glb 与预览图、一份 `reports/archive/blender-migration/S00-report.md`（含实际命令与输出摘要）。

## 禁止

- 改 `src/CampusSpike.cs`、`src/World/ClassroomPilot.cs` 或任何场景内容。
- 改 `docs/agent-contract.md`。
- 在 C# 里新增视觉 `GeometryKit.Box`（`PropColliders` 里造碰撞盒除外）。
- 门禁没跑完就报完成。
