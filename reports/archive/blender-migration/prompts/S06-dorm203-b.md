# S06 · 宿舍 203·家具 B + 集成（先读 `PIPELINE.md`）

## 目标

补完宿舍 203 剩余件（衣柜、书架、杂物、房门），并把 S05+S06 的资产接进 `BuildDormRoom203`，门禁全绿 + 203 房取证图。

## 前置

S05 已入库且导入成功。开工 `git pull --rebase`，跑基线门禁确认 `built=1979 / P1A 1091 / audit 210·48 na=1`。

## 一、造型（先做，后集成）

在 `art/src/dorm/dorm.blend` 继续加：

| 文件 | 说明 | 上限 |
|---|---|---|
| `dorm_wardrobe.glb` | 双门衣柜，含挂衣杆、门缝、拉手 | 1.6k |
| `dorm_shelf.glb` | 三层书架/置物架 | 1.0k |
| `dorm_props_set.glb` | 脸盆、暖瓶、饭盒、书堆、衣架（一组小件，单 mesh 单材质） | 2.0k |
| `dorm_door_leaf.glb` + `dorm_door_frame.glb` | 房门 0.9×2.0，pivot 在铰链边 | 1.2k / 0.6k |

## 二、集成

1. `src/CampusSpike.cs` 的 `BuildDormRoom203`：删除床/桌/椅/床头柜/衣柜/书架/杂物/门扇的盒体视觉，换 glb 实例，**节点名保持**（审计按名找）。
2. 碰撞：改 `PropColliders.Attach`（S00）读 `.colliders.json`，碰撞节点名不变；床/桌/柜的碰撞盒尺寸与旧代码一致（误差 ≤2 cm，写进报告）。
3. 门扇 pivot 在铰链边，开合角度由现有交互逻辑驱动（若 203 门暂无交互，只做静态 90° 贴墙，不新增交互）。
4. `BuiltCount` 重算并写注释。
5. 203 取证图：先 `grep -rn "\-\-p1.*shot\|DormRoom203.*Shot" src` 找现有入口；有就复用，没有就按 `src/P1gClassroomShot.cs` 的模式加一个 `--p1d-dorm` 四机位（门内/床侧/桌侧/窗侧，1920×1080），**只做取证，不加交互**。
6. `reports/archive/blender-migration/S06-report.md`：旧/新图、面数、draw、门禁数字。

## 验收

```powershell
dotnet build DormitoryNotesGodot.csproj            # 0 error
dotnet test tests\DormitoryNotesGodot.Tests.csproj # 全绿
& $godot --headless --path . --quit-after 30000     # P1A_PASS / SPIKE_PASS（built 新值）
& $godot --headless --path . -- --audit            # failures=0 groups=48/48 na=1
```

+ 203 房四张取证图齐全。

## 禁止

- 改房间尺寸、家具数量、床位朝向。
- 新增交互（交互属于后续阶段）。
- 用代码盒补任何一件被替换的视觉。
- 门禁未全绿报完成。
