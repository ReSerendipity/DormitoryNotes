# S07 · 水房 + 门厅走廊小件 + 集成（先读 `PIPELINE.md`）

## 目标

建水房套件与门厅走廊小件，替换 `BuildDormWaterRoom` / `BuildGroundFloorInterior` / `BuildDormInterior` 里的代码盒，门禁全绿。

## 前置

S00 完成。开工 `git pull --rebase`；先读上述三个函数，把每件的尺寸/位置抄表。

## 一、造型

新建 `art/src/hall/hall.blend` + `art/tools/export_hall.py`：

| 文件 | 说明 | 上限 |
|---|---|---|
| `hall_sink_trough.glb` | 水房长条水槽（含溢流口、下水口） | 1.6k |
| `hall_faucet.glb` | 水龙头（鹅颈，含阀柄），可重复实例 | 0.5k |
| `hall_pipe_set.glb` | 立管+横管+卡箍（一组，单 mesh 单材质） | 1.2k |
| `hall_notice_board.glb` | 门厅公告栏（木框+玻璃门+锁） | 0.8k |
| `hall_mailboxes.glb` | 信箱墙（3×4 格，含投信口） | 1.2k |
| `hall_fire_hydrant.glb` | 消防栓箱（红漆+玻璃门+标识位） | 0.8k |
| `hall_stair_rail.glb` | 楼梯扶手一段（立柱+扶手+横撑），可拼接 | 1.0k |

- kit 共用 `assets/art/textures/hall/hall_trim.png`（2K）+ ORM；红漆、镀铬、木纹三区。
- 镀铬件 metallic 0.9 / roughness 0.25；红漆 roughness 0.55。

## 二、集成

1. `BuildDormWaterRoom`：水槽/龙头/管路换 glb；水管走向与旧代码一致。
2. `BuildGroundFloorInterior` / `BuildDormInterior`：公告栏/信箱/消防栓/扶手换 glb，节点名不变。
3. 碰撞走 `PropColliders`；水槽与信箱必须可挡人（碰撞盒与旧代码同尺寸）。
4. `BuiltCount` 重算；`reports/archive/blender-migration/S07-report.md` 记面数、draw、门禁数字、旧/新图（走廊机位复用现有取证入口，没有就补一个 `--p1h-hall` 三机位）。

## 验收

```powershell
dotnet build DormitoryNotesGodot.csproj            # 0 error
dotnet test tests\DormitoryNotesGodot.Tests.csproj # 全绿
& $godot --headless --path . --quit-after 30000     # P1A_PASS / SPIKE_PASS
& $godot --headless --path . -- --audit            # failures=0 groups=48/48 na=1
```

## 禁止

- 改水房/门厅的墙体、门洞、走廊体积（`TB1Corridor_*`、`Guard_TB1_*`）。
- 改 `Area_Teach1F_Hall` 等语义区。
- 新增交互。
