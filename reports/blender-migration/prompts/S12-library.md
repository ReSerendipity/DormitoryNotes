# S12 · 图书馆 + 集成（先读 `PIPELINE.md`）

## 目标

图书馆资产化：外壳、门窗、书架、借阅台、阅览桌椅，替换 `BuildLibrary`（约 3792 行，23 处盒体）并跑通门禁。

## 前置

S00 完成（S09–S11 的建筑经验可直接复用）。开工 `git pull --rebase` + 基线门禁。

## 一、造型

新建 `art/src/lib/lib.blend` + `art/tools/export_lib.py`：

| 文件 | 说明 | 上限 |
|---|---|---|
| `lib_shell.glb` | 外壳：墙/楼板/屋面/门窗洞/雨篷（按代码尺寸，含窗洞） | 20k |
| `lib_window.glb` / `lib_door.glb` | 窗模块 / 双开门（pivot 铰链边） | 1.5k / 1.4k |
| `lib_shelf_double.glb` | 双面书架（6 层，含立板/层板/顶板/踢脚） | 2.2k |
| `lib_shelf_wall.glb` | 靠墙书架（5 层） | 1.6k |
| `lib_counter.glb` | 借阅台（台面/前板/抽屉/踏脚） | 1.4k |
| `lib_table_read.glb` / `lib_chair_read.glb` | 阅览桌 1.4×0.8 / 阅览椅 | 1.2k / 1.2k |

- 书籍用**低模书脊条**（3 种厚度变体，单 mesh 单材质）并入书架 collection，不做逐本。
- 共用 `assets/art/textures/lib/lib_trim.png` 2K + ORM；木纹/漆面/布面三区。
- 倒角 0.008–0.012；书架层板前缘 3 mm 倒角（近景能看出来）。

## 二、集成

1. `BuildLibrary`：外壳/窗/门/书架/台/桌椅换 glb 实例，节点名不变（审计按名找）。
2. 碰撞走 `PropColliders`；书架/台/桌必须挡人，尺寸与旧代码一致（±2 cm）。
3. 重复件（书架 6–10 组、桌椅 8–12 套）走 MultiMesh；玻璃单独一批。
4. `BuiltCount` 重算；`S12-report.md`：面数、draw、门禁数字、旧/新图（图书馆正面+室内两机位）。

## 验收

```powershell
dotnet build DormitoryNotesGodot.csproj            # 0 error
dotnet test tests\DormitoryNotesGodot.Tests.csproj # 全绿
& $godot --headless --path . --quit-after 30000     # P1A_PASS / SPIKE_PASS
& $godot --headless --path . -- --audit            # failures=0 groups=48/48 na=1
```

## 禁止

- 改图书馆的语义区（`Area_*`）、门锚点、碰撞外形。
- 把书做成贴图（要几何书脊，近景可见）。
- 门禁没过就报完成。
