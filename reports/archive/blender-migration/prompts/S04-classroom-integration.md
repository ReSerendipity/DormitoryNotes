# S04 · 教室·集成与门禁（先读 `PIPELINE.md`）

## 目标

把 S01–S03 的 15 件资产接进教室，**替掉 `ClassroomPilot.cs` 里的盒体视觉**，碰撞/语义/锚点/灯光不动，四门禁全绿 + 五机位重渲 + 出对比图。

## 前置

S01/S02/S03 的 glb 已入库并在 Godot 里导入成功（`.import` 已提交）。开工 `git pull --rebase`，先跑基线门禁：`built=1979`、`P1A checks=1091`、`audit 210·48 na=1`、xUnit 596。

## 要做的事

1. `src/World/ClassroomPilot.cs`：
   - 删除课桌/椅/讲台/黑板/柜/门扇/门套/窗/吊灯的盒体构造（保留墙、吊顶、梁、墙裙、内衬、板书、幕、板报、挂钟、生活件——它们不在本批）。
   - 改为 `GD.Load<PackedScene>("res://assets/art/models/classroom/cls_xxx.glb")` 实例化；节点名沿用旧名（`ClassroomDesk_00`、`ClassroomChair_00`、`ClassroomPodium`、`ClassroomBoard`、`ClassroomCabinet_*`、`ClassroomDoorLeaf`…），**审计按名找，名字不许改**。
   - 桌椅仍挂 `ClassroomSeating` 下并走 `VisualMeshBatcher.Batch`：从 glb 实例里取 `MeshInstance3D` 的 mesh + 共享材质建 MultiMesh；**合批后桌 1 draw + 椅 1 draw 必须保持**，做不到就在报告里写原因。
   - 碰撞：24 桌 + 24 椅 + 讲台/柜/门 全部改由 `PropColliders.Attach` 读同目录 `.colliders.json` 生成，节点名 `ClassroomDeskCol_{i}` / `ClassroomChairCol_{i}` 保持不变。
   - 玻璃：用 `GeometryKit.Solid("ClassroomClearGlass", (0.86,0.93,0.95,0.12))` 共享实例替换导入材质，参数照 S03 报告。
   - `BuiltCount` 按实际实例数重算并在注释写新值。
2. `src/P1aSelfTest.cs` 的 `TestClassroomPilot()` 增 2 条：
   - 24 桌 + 24 椅的 `MeshInstance3D.Mesh.ResourcePath` 必须含 `res://assets/art/models/classroom/`（防回退成代码盒）；
   - 玻璃材质引用必须是 `GeometryKit` 缓存实例（`IsSharedMaterial`）。
3. `src/Audit/SceneWiringAudit.cs`：AUD-707（窗阵 109/666/111）本批不动（窗阵是 S11）；如新增按资产计数的判据，写实测值。
4. 重渲五机位：`& $godot --path . -- --p1g-shot`，输出到 `reports/`（G1–G5），**保留旧图**另存 `reports/_before/`。
5. 对比报告 `reports/archive/blender-migration/S04-report.md`：旧/新同机位并排描述、面数、draw call、门禁数字、遗留问题。
6. README 的 M7CG 条目补一行"教室家具已资产化（S04）"与新 `built` 值。

## 验收（全跑，贴原始输出）

```powershell
dotnet build DormitoryNotesGodot.csproj            # 0 error
dotnet test tests\DormitoryNotesGodot.Tests.csproj # 全绿
& $godot --headless --path . --quit-after 30000     # P1A_PASS checks=…（≥1091+2）
& $godot --headless --path . -- --audit            # failures=0 groups=48/48 na=1
& $godot --path . -- --p1g-shot                    # 五张图齐全
```

## 禁止

- 改桌椅数量、行列间距、门洞/窗洞尺寸、相机机位。
- 用 `GeometryKit.Box` 再造任何被替换件的视觉。
- 材料计数对不上时调低断言（按实测改口径并写说明）。
- 只改代码不出图就报完成。
