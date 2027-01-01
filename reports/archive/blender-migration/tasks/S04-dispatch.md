# S04 派工单 · 教室·集成与门禁

一个会话只做这一件事。全部完成后打印 `S04_DONE` 并停住等验收，不要接着做 S05。

## 0. 进场

- 仓库根：`C:\Users\<user>\repo\DormitoryNotes`（当前目录不是它就 `cd` 过去）。
- 先读：`reports/archive/blender-migration/PIPELINE.md`、`S01-report.md`、`S02-report.md`、`S03-report.md`、`prompts/S04-classroom-integration.md`。
- 动手前跑一次基线门禁，记下数字：`dotnet build`、`dotnet test`、`--headless --quit-after 30000`（P1A）、`-- --audit`。
- 工具链每个新 PowerShell 进程都要重设：

```powershell
$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"; $env:PATH="$env:DOTNET_ROOT;$env:PATH"
$godot = "$env:USERPROFILE\TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"
```

不设 `DOTNET_ROOT` 起 Godot 会报 `System.Runtime, Version=9.0.0.0` 缺失导致 C# 脚本实例化失败。

## 1. 改 `src/World/ClassroomPilot.cs`

- 删除课桌/椅/讲台/黑板/三类柜/门扇/门套/窗/吊灯的**盒体视觉**构造（共 15 件）。
- 保留：墙、吊顶、梁、墙裙、内衬、板书、投影幕、板报、挂钟、生活件。它们不在本批。
- 改为 `GD.Load<PackedScene>("res://assets/art/models/classroom/cls_xxx.glb")` 实例化；节点名沿用旧名（`ClassroomDesk_00`、`ClassroomChair_00`、`ClassroomPodium`、`ClassroomBoard`、`ClassroomCabinet_*`、`ClassroomDoorLeaf`…），**审计按名找，名字不许改**。
- 桌椅仍挂 `ClassroomSeating` 下并走 `VisualMeshBatcher.Batch`：从 glb 实例里取 `MeshInstance3D` 的 mesh + 共享材质建 MultiMesh；**合批后桌 1 draw + 椅 1 draw 必须保持**，做不到就在报告里写清原因。
- 碰撞：24 桌 + 24 椅 + 讲台/柜/门全部改由 `PropColliders.Attach` 读同目录 `.colliders.json` 生成，节点名 `ClassroomDeskCol_{i}` / `ClassroomChairCol_{i}` 不变。
- 玻璃：用 `GeometryKit.Solid("ClassroomClearGlass", (0.86,0.93,0.95,0.12))` 共享实例替换导入材质，参数照 S03 报告。
- `BuiltCount` 按实际实例数重算，并在注释里写新值。

## 2. 改 `src/P1aSelfTest.cs`

`TestClassroomPilot()` 增 2 条：

1. 24 桌 + 24 椅的 `MeshInstance3D.Mesh.ResourcePath` 必须含 `res://assets/art/models/classroom/`（防回退成代码盒）。
2. 玻璃材质引用必须是 `GeometryKit` 缓存实例（`IsSharedMaterial`）。

## 3. 审计

`src/Audit/SceneWiringAudit.cs`：AUD-707（窗阵 109/666/111）本批不动（窗阵是 S11）；如新增按资产计数的判据，写实测值。

## 4. 出图

- 先把现有 `reports/p1g-g*.png` 备份到 `reports/_before/`。
- `& $godot --path . -- --p1g-shot` 重渲五机位 G1–G5，输出在 `reports/`。

## 5. 写报告

`reports/archive/blender-migration/S04-report.md`：新旧同机位并排描述、面数、draw call、门禁数字、遗留问题。
README 的 M7CG 条目补一行「教室家具已资产化（S04）」与新 `built` 值。

## 验收（全跑，贴原始输出）

```powershell
dotnet build DormitoryNotesGodot.csproj               # 0 error
dotnet test tests\DormitoryNotesGodot.Tests.csproj    # 全绿（当前基线 602）
& $godot --headless --path . --quit-after 30000       # P1A_PASS checks=…（≥1093）
& $godot --headless --path . -- --audit               # failures=0 groups=48/48 na=1
& $godot --path . -- --p1g-shot                       # 五张图齐全
```

## 禁止

- 改桌椅数量、行列间距、门洞/窗洞尺寸、相机机位。
- 用 `GeometryKit.Box` 再造任何被替换件的视觉。
- 材料计数对不上时调低断言（按实测改口径并写说明）。
- 只改代码不出图就报完成。
