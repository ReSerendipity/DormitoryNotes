# P9-C3 首收口：立面设备 + 长椅材质（2026-11-18）

> 性质：P9-C 第三批（M7 切片）落地记录。零新增外部资产；设备件纯视觉零碰撞；
> 判据只增不减（AUD-711/712）。
> 上游：[P9 提案](p9-visual-upgrade-proposal-2026-11-18.md) §0.0；
> 上一批 [P9-C2 校园树](p9-c2-campus-trees-closeout-2026-11-18.md)。

## 1. 落地范围

| 项 | 内容 | 文件 |
|---|---|---|
| 空调外机 ×6 | 三栋楼东西山墙各 1 台：0.85×0.62×0.34 机身 + 深色风扇 + 支架 | `src/CampusSpike.cs` |
| 消防栓 ×2 | 南门内东侧、宿舍前路西侧；红筒 + 浅色帽 | 同上 |
| 长椅金属件 | `BenchMetal` 0.92/0.93/0.95 白漆 → 0.23/0.24/0.25 深铁灰；腿/扶手减薄 | 同上 |
| 命名 | `Vis_AC_00`–`05`、`Vis_Hydrant_00/01`；不进入既有立面前缀 | 同上 |
| 判据 | AUD-711：空调 6 台零碰撞；AUD-712：消防栓 2 个零碰撞 | `src/Audit/SceneWiringAudit.cs` |

## 2. 基线读数（2026-11-18 本机）

```text
dotnet build DormitoryNotesGodot.csproj -t:Rebuild     0 警告 / 0 错误
dotnet test tests/DormitoryNotesGodot.Tests.csproj     538/538 通过
godot --headless --path . --quit-after 30000
  SPIKE_PASS built=1864 waypoints=5 walked=101.3m on_floor=True
  DORM2F_WALK 4/4 fell=False
  P1A_PASS checks=1065
godot --headless --path . -- --audit
  SCENE_AUDIT_PASS checks=198 na=1 failures=0 groups=48/48
```

## 3. 实拍对照

- `p9-v2-main-road-0710.png`：教学楼东山墙近景可见窗下空调外机（灰机身 + 深色风扇），
  与窗台/雨痕同一面墙的层次不再只有窗洞。
- `p9-v3-teaching-1200.png`：长椅金属件由白漆改深铁灰后，腿/扶手不再像白色塑料板；
  草地上的长椅读作"木面铁架"，而不是一堆白块。
- `p9-v5-dorm-2300.png`：宿舍楼左右山墙各一台外机，夜间为暗色小块，不抢灯窗。

## 4. 设计口径

1. **设备贴墙、不落地**：空调全部挂在 y=3.9–4.6，避开窗洞；无碰撞，玩家不会撞到。
2. **消防栓缩尺**：0.62m 高、0.24m 径，低于人物视点，不遮挡交互提示。
3. **长椅只改材质与尺寸，不改落位/朝向**：AUD-522/523 与 P1a 的 6 张位置断言不受影响。
4. **共享材质**：AcBody/AcGrille/AcBracket、HydrantBody/HydrantCap 全部走 GeometryKit
   缓存，AUD-541 合批口径不变。
5. **计数隔离**：`Vis_AC_*` / `Vis_Hydrant_*` 独立前缀；`built` 仍 1864。

## 5. 已知项

1. 空调外机没有冷凝水管/防盗网，近看仍是三个盒子；P9-C4 可加细管与格栅。
2. 消防栓没有碰撞，贴脸走过会穿模；若用户觉得出戏，可加 0.2m 胶囊碰撞（改判据）。
3. 长椅扶手仍是一根方管，未做弯曲；低模风格下可接受。
4. 立面设备只挂在东西山墙，南面正立面尚未加；下一批可按开间补。
