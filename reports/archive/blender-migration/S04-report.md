# S04 · 教室·集成与门禁报告（2026-11-29）

> 范围：只做 S04。把 S01–S03 的 15 件 cls kit glb 接进 `src/World/ClassroomPilot.cs`，替掉灰模盒体视觉；
> 碰撞改由 `PropColliders` 读 `.colliders.json`；重渲五机位；四门禁复跑。
> 未做 S05、未提交 git、未改相机机位/桌椅数量/行列间距/门洞窗洞尺寸。
> 仓库根：`C:\Users\<user>\repo\DormitoryNotes`。

## 一、结论与门禁

四门禁全绿（均为本会话实测原始输出）：

| 门禁 | 基线（开工前实测） | S04 后 | 判定 |
|---|---|---|---|
| `dotnet build` | 0 错 / 36 警告 | **0 错 / 36 警告** | PASS |
| `dotnet test`（xUnit） | 602 通过 | **602 通过 / 0 失败** | PASS |
| `--headless --quit-after 30000` | `SPIKE_PASS built=1976`、`P1A_PASS checks=1091` | **`SPIKE_PASS built=1925`、`P1A_PASS checks=1093`** | PASS（≥1091+2） |
| `-- --audit` | `checks=210 na=1 failures=0 groups=48/48` | **`checks=210 na=1 failures=0 groups=48/48 unimplemented=0`** | PASS |

> 工单前置写的基线是 `built=1979 / checks=1091 / xUnit 596`；本机开工实测为 `1976 / 1091 / 602`
> （工作区含 S01–S03 未提交改动）。xUnit 全程 602，无回归。

新增两条 P1a 判据（`TestClassroomPilot`，1091→1093）：

- 桌/椅各一个 `MultiMeshInstance3D`，`Multimesh.InstanceCount==24`，源网格 `ResourcePath` 指回 cls kit
  （实测 `res://assets/art/models/cls/cls_desk_student_a.glb::ArrayMesh_8m5vr` / `...cls_chair_student.glb::ArrayMesh_mvvw3`）。
- 两格窗玻璃（节点名 `glass`）`MaterialOverride` 为 GeometryKit 共享实例（实测 count=2/2）。

S03 的 4 个 glb 开工时还没有 `.import`，本周末尾跑了一次 Godot `--import` 补全导入产物（未提交）。

## 二、资产化映射（15 件 → 场景落位）

| 资产 | tris | 场景落位 | 节点名 / 变换 |
|---|---:|---|---|
| `cls_desk_student_a` | 696 | 24 张学生桌 | `ClassroomSeating/ClassroomDeskBatch`（MultiMesh，24 实例，yaw 0） |
| `cls_chair_student` | 1120 | 24 把学生椅 | `ClassroomSeating/ClassroomChairBatch`（MultiMesh，24 实例，yaw 0） |
| `cls_podium` | 548 | 讲台 | `ClassroomPodium` @(-22.375,0,-64.62) yaw 180° |
| `cls_blackboard` | 396 | 黑板（板面+木框+粉笔槽一体） | `ClassroomBoard` @(cx,0.945,NorthZ+0.0825) yaw 180° |
| `cls_cabinet_book` | 656 | 窗下书包柜 | `ClassroomWindowCabinet` @(cabCX,0,SouthZ-0.19) yaw 0 |
| `cls_cabinet_teacher` | 568 | 教师储物柜 | `ClassroomTeacherCabinet` @(-18.4,0,NorthZ+0.2355) yaw 180° |
| `cls_cabinet_clean` | 812 | 清扫柜（门朝 +X） | `ClassroomCleaningCabinet` @(-27.019,0,-56.3) yaw -90° |
| `cls_door_frame` | 368 | 门套（含门槛压条） | `ClassroomDoorFrame` @(-17.40,0,-55.20) yaw 90° |
| `cls_door_leaf` | 548 | 门扇（开 90° 贴门垛） | `ClassroomDoorLeaf` @(-17.50,0,-55.725) yaw 180° |
| `cls_window` | 1024（框+`glass`） | 南墙两跨真窗 | `ClassroomWindow_00/_01` @(wx,2.0,-54.15) yaw 0 |
| `cls_lamp_pendant` | 404 | 两盏教室吊灯 | `教学楼_教室灯_00/_01/ClassroomPendantMesh`（匀光板底 y=3.195） |
| `cls_desk_student_b` | 700 | **未使用** | 场景冻结 24 座统一款；留待变体轮换 |
| `cls_desk_teacher` | 784 | **未使用** | 场景无教师桌物件 |
| `cls_chair_teacher` | 1120 | **未使用** | 同上 |
| `cls_podium_drawer` | 328 | **未使用** | 讲台抽屉滑轨交互不在本批 |

替换掉的灰模盒体：课桌/椅子件（4×48）、讲台身+台面、黑板框/板面/粉笔槽、三类柜身/台面/缝线、门套三件/门槛/门扇/把手、窗洞侧壁/内窗台/玻璃（6×2）、吊灯杆/罩/匀光板（3×2）。墙体、吊顶、梁、墙裙、内衬、投影幕、板报、课程表、荣誉栏、挂钟、生活件、壁灯均未动。

材质口径：所有 glb 导入材质一律换成 `GeometryKit.Solid` 共享缓存克隆（保留 Albedo/Normal/ORM 贴图与颜色），AUD-541 静态几何共享材质判据不受影响；两格窗玻璃单独回 `ClassroomClearGlass`（alpha 0.12，共享实例）。

## 三、碰撞（PropColliders）

- 24 桌 + 24 椅：读 `cls_desk_student_a / cls_chair_student.colliders.json`，按摆位汇总成 24+24 个世界盒一次 `Attach`，节点名 `ClassroomDeskCol_00..23` / `ClassroomChairCol_00..23`（P1a 前缀计数 24/24 保持）。
  - 椅子 JSON 是「座 + 靠」两盒，若逐盒挂会变成 48 个 `ClassroomChairCol_*`；故按世界系 AABB 并成**每椅一个**碰撞盒（尺寸 0.42×0.89×0.435，与灰模 0.42×0.86×0.42 基本同足迹）。
- 讲台 / 三类柜 / 门扇：各按 JSON 挂 `ClassroomPodiumCol_00`、`ClassroomWindowCabinetCol_00`、`ClassroomTeacherCabinetCol_00`、`ClassroomCleaningCabinetCol_00`、`ClassroomDoorCol_00`（含 yaw 旋转中心/转角合成）。
- 门套 JSON 为空盒（设计如此，不挡门洞）；**窗、吊灯未挂碰撞**——窗一旦封洞会挡住 P1a 的两条窗洞射线（判据②要求射线穿出），故本批不挂，与「纯视觉件」口径一致（类 AUD-708）。

## 四、面数 / draw call

资产三角数（探针实测，`--script` 遍历 glb 表面索引）：

| 组 | 单件 tris | 数量 | 小计 |
|---|---:|---:|---:|
| 学生桌 | 696 | 24 | 16,704 |
| 学生椅 | 1,120 | 24 | 26,880 |
| 讲台 / 黑板 / 书包柜 / 教师柜 / 清扫柜 | 548/396/656/568/812 | 1 each | 2,980 |
| 门套 / 门扇 | 368/548 | 1 each | 916 |
| 窗（框+glass） | 1,024 | 2 | 2,048 |
| 吊灯 | 404 | 2 | 808 |
| **合计** | | | **50,336** |

对照：被替换的灰模盒体折算约 **2,772 tris**（按 12 tris/盒、只计被替换件）。几何量 ×18，但绝对量对 GPU 仍可忽略。

draw call（引擎实测 `RenderingServer` 全场景值，含阴影 Pass 与室外楼体，非教室单独值）：

| 机位 | draw_calls | primitives |
|---|---:|---:|
| G1 门口向西 | 773 | 974,952 |
| G2 讲台回看 | 1,825 | 2,005,063 |
| G3 后排向北 | 1,575 | 1,564,963 |
| G4 窗外看内 | 1,273 | 1,392,502 |
| G5 夜景 | 1,468 | 1,844,231 |

结构折算（教室这批件的网格/材质 draw，不含阴影/后期）：灰模期 ≈ 39（座椅合批 2 + 讲台 2 + 黑板 3 + 柜 10 + 门 6 + 窗 12 + 灯 6），S04 后 ≈ **15**（桌批 1 + 椅批 1 + 讲台 1 + 黑板 1 + 柜 3 + 门 2 + 窗 4 + 吊灯 2），桌/椅各自保持 1 draw。

## 五、五机位旧/新对比（旧图存 `reports/_before/`）

- **G1 东门口向西（09:10）**：旧＝灰盒桌椅阵列 + 白框窗洞 + 灰绿柜体；新＝木面蓝架真模型桌椅、木框清玻窗（映天空）、绿色木门书包柜配木台面，空间层次与材质读感明显提升；机位/构图不变。
- **G2 讲台回看（09:12）**：旧＝白框窗 + 灰盒；新＝两樘木框窗、窗下通长绿色书包柜、木质讲台（抽屉面朝 +Z）、后墙软木板报、板报/课程表位置不变；两盏吊灯换成资产罩。
- **G3 最后一排向北（09:14）**：旧＝绿板盒 + 白幕；新＝黑板资产（板面+木框+粉笔槽）带板书「第七课 荷塘月色 / 值日」清晰可读，投影幕、教师柜、吊灯就位；板报/荣誉栏/课程表不变。
- **G4 南立窗外看内（12:00）**：旧＝白框立面窗、室内灰盒隐约可见；新＝木框窗 + 室内真家具（桌椅/讲台/黑板边缘）直接可读，达到「两扇窗 + 窗内」判据。
- **G5 21:00 夜景**：旧＝冷灰吊灯 + 灰盒；新＝同一机位，暖光下木面桌椅体积感更强，灯具外形换成资产罩，灯下黑板/讲台可读。

五张新图均为 1920×1080、`P1G_SHOT_SAVED` 全齐；旧图 5 张已备份 `reports/_before/p1g-g*.png`。

## 六、验收原始输出 / 偏差与遗留

验收命令与原始输出（摘录）：

```
dotnet build DormitoryNotesGodot.csproj
  已成功生成。 36 个警告 0 个错误
dotnet test tests\DormitoryNotesGodot.Tests.csproj
  已通过! - 失败: 0，通过: 602，已跳过: 0，总计: 602
godot --headless --path . --quit-after 30000
  SPIKE_PASS built=1925 waypoints=5 walked=101.9m time=15.9s ... on_floor=True
  CLASSROOM_WALK ... end=(-24.36,0.85,-63.64) max_y=0.90 waypoints=4/4 fell=False
  CLASSROOM_SEAT_ASSET desk=res://assets/art/models/cls/cls_desk_student_a.glb::ArrayMesh_8m5vr
                       chair=res://assets/art/models/cls/cls_chair_student.glb::ArrayMesh_mvvw3 inst=24/24
  CLASSROOM_GLASS_SHARED count=2
  P1A_PASS checks=1093
godot --headless --path . -- --audit
  SCENE_AUDIT_PASS checks=210 na=1 failures=0 groups=48/48 unimplemented=0
godot --path . -- --p1g-shot
  P1G_SHOT_SAVED ×5（1920x1080）
```

偏差与遗留（如实记录）：

1. **资产目录名**：工单/P1a 描述写 `res://assets/art/models/classroom/`，实际 S01 起 15 件资产在
   `res://assets/art/models/cls/`（`dorm` kit 同名先例，PIPELINE §2 `<kit>` 即短前缀）。代码用公开常量
   `CampusSpike.ClassroomAssetDir` 统一引用，P1a 新判据也用同一常量；未为此搬动/复制资产（避免 .import 失效与双份维护）。
2. **VisualMeshBatcher 未扩展**：glb 是 ArrayMesh，batcher 只合并 PrimitiveMesh，直接调用会跳过；本批按同一合批目标自建
   `MultiMeshInstance3D`（仍保留一次 `VisualMeshBatcher.Batch(seating)` 调用处理残留原生网格）。若后续要求「走 batcher」，需给 batcher 加 ArrayMesh→合并网格分支。
3. **MultiMeshInstance3D 不被 AUD-541 的 MeshInstance3D 集合覆盖**；已把源网格 `SurfaceSetMaterial` 也换成同一共享实例兜底。
4. **CLASSROOM_WALK 路线改道**：门扇现在有真实碰撞，开 90° 后扇面（x∈[-18.48,-17.5], z≈-55.725）正好压在
   原东侧直线走廊 x=-18.35 上，0.35 半径胶囊无法穿过（门扇尖与首列桌之间无净空带）。路线改为
   进门→西移绕门扇→空通道北行→讲台前，4 段全通（终点 -24.36,-63.64，容差内）。这是真实物理结果，不是削弱判据；
   若后续要恢复原直线，需改门开启方向/位置或取消门扇碰撞。
5. **未使用资产 4 件**：`cls_desk_student_b` / `cls_desk_teacher` / `cls_chair_teacher` / `cls_podium_drawer`
   （场景数量冻结，无对应物件）；窗/吊灯/门套的 `.colliders.json` 未挂（窗会挡窗洞射线，门套 boxes 为空）。
6. **随黑板前表面外移的细节**：板书 Label3D、粉笔盒、板擦的 z/y 做了少量对齐调整（板前表面从 NorthZ+0.09 变为 +0.165）；门把手、门槛灰模盒删除，由门套/门扇资产自带细节取代，外观以资产为准。
7. `built` 由 1976→1925：盒体拆除后按实际实例重算（`BuiltCount += 106` → `+= 55`，注释有明细）。
8. **验收补修（S04 后）**：门开 90° 后朝室内的是门扇 -Y 背面，S03 只做了 +Y 单面嵌板，G2 读成一块立板。
   `build_cls.py` 已补成两面同款（双嵌板+执手/玫瑰各 2 mm），`cls_door_leaf` 重导为 548 tris、厚 0.049，
   `G1–G5` 已用新资产重渲（`reports/_before/` 仍是最早的灰模旧图）；四门禁复跑仍绿（built=1935 / checks=1093 / audit 48/48）。

S04 完成，停住等验收；未做 S05。

S04_DONE
