# S14 · 植被（先读 `PIPELINE.md`）

## 目标

把校园植被从"CC0 FBX + 运行期卡片"改成 Blender 资产：3 种校园树 + 花/草卡片替身。保留现有风摆与合批口径。

## 前置

S00 完成。先读：
- `BuildCampusTrees` / `BuildTree`（2909 / 3427）、`BuildCc0Nature`（2943）、`BuildCc0Pines/Rocks/Flowers/Grass`；
- `BuildFlowerCardMesh`（3341）、`BuildGrassTuftMesh`（3377）与 `AddFoliageBatch`（3308）：确认现在的 MultiMesh 组织与材质（是否带风摆 shader）。

## 一、造型

新建 `art/src/veg/veg.blend` + `art/tools/export_veg.py`：

| 文件 | 说明 | 上限 |
|---|---|---|
| `veg_tree_campus_a.glb` | 香樟型：主干+3 级分枝+树冠团块（叶片用 alpha 卡片并入） | 6k |
| `veg_tree_campus_b.glb` | 梧桐型：直立主干+横向枝 | 6k |
| `veg_tree_pine.glb` | 松：锥形层片 | 4k |
| `veg_flower_card.glb` | 花丛卡片（双面，alpha 剪影） | 0.3k |
| `veg_grass_tuft.glb` | 草丛（5 片交叉，alpha） | 0.3k |
| `veg_rock.glb` | 景石（3 变体合一个 glb，单 mesh 单材质） | 1.5k |

- 树冠**不要**用纯球：至少 3 层团块 + 内部暗部体积，叶卡密度 0.6/m³。
- 风摆：若现有材质是 `ShaderMaterial`，资产导出时保留同名材质槽，Godot 侧沿用原 shader；不要换成 StandardMaterial3D。
- 贴图：`veg_atlas.png` 2K（树皮/叶/花瓣三区）+ alpha。

## 二、集成

1. `BuildCc0Nature` 的 5 种 FBX 换成 3 种 Blender 树；`BuildCampusTrees`/`BuildTree` 的代码树路径删除。
2. 花/草卡片：`BuildFlowerCardMesh`/`BuildGrassTuftMesh` 删除，改读 `veg_flower_card.glb` / `veg_grass_tuft.glb`，仍走 `AddFoliageBatch` 的 MultiMesh。
3. 数量与落位**不变**（落位表在 `BuildCampusTrees` 里，逐棵对账，写进报告）。
4. `BuiltCount` 重算；`S14-report.md`：棵数对账表、面数、draw、门禁、旧/新对比图（林荫道/教学楼前）。

## 验收

```powershell
dotnet build DormitoryNotesGodot.csproj            # 0 error
dotnet test tests\DormitoryNotesGodot.Tests.csproj # 全绿
& $godot --headless --path . --quit-after 30000     # P1A_PASS / SPIKE_PASS
& $godot --headless --path . -- --audit            # failures=0 groups=48/48 na=1
```

## 禁止

- 删树/加树（数量与落位必须与代码表一致）。
- 换掉风摆 shader 或让卡片失去 alpha 裁剪。
- 保留旧 FBX 引用（换成资产后旧文件可留在仓库，但代码不得再加载）。
