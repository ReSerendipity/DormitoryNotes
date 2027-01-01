# S06 · 宿舍 203 家具 B 与集成报告（2026-11-28）

> 范围：补完宿舍 203 剩余件（衣柜、书架、杂物组、房门），把 S05+S06 资产接进 `BuildDormRoom203`，四门禁全绿 + 203 房四机位取证。
> 未改房间尺寸/家具数量/床位朝向，未新增交互，未动 cls 资产与教室代码。

## 一、结论

| 项 | 结果 | 判定 |
|---|---|---|
| 新资产 5 件 | wardrobe / shelf / props_set / door_leaf / door_frame，`check_glb` 全 PASS | PASS |
| 集成 | 床/床垫/被褥/床头柜/书桌/凳/门套/门扇 + 衣柜/书架/杂物组全部 glb 实例化 | PASS |
| `dotnet build` | 0 error / 36 警告（基线 36） | PASS |
| `dotnet test` | 602 通过 / 0 失败 | PASS |
| `--headless --quit-after 30000` | `SPIKE_PASS built=1976`、`P1A_PASS checks=1091` | PASS |
| `--audit` | `SCENE_AUDIT_PASS checks=210 na=1 failures=0 groups=48/48` | PASS |
| 取证图 | `reports/p1d-g1..g4` 4 张 1920×1080 | PASS |

## 二、新资产

| 文件 | 尺寸（宽×高×深） | tris | 贴图 | 大小 |
|---|---|---|---:|---|---:|
| `dorm_wardrobe.glb` | 0.90 × 2.00 × 0.55 | 1268 | 2048²（>1.5 m） | 3.62 MB |
| `dorm_shelf.glb` | 0.80 × 1.20 × 0.30 | 756 | 1024² | 1.52 MB |
| `dorm_props_set.glb` | 0.80 × 0.37 × 0.54（脸盆/暖瓶/饭盒/书堆/衣架一组） | 1428 | 1024² | 1.52 MB |
| `dorm_door_leaf.glb` | 0.90 × 2.00 × 0.045，pivot 在铰链边 | 648 | 2048² | 3.61 MB |
| `dorm_door_frame.glb` | 1.16 × 2.18 × 0.12（楣/柱×2/把手） | 432 | 2048² | 3.62 MB |

宿舍 kit 现共 11 个 glb，合计 25.0 MB（床架/衣柜/门扇/门套四件走 2K，其余 1K）。

## 三、集成改动（`src/CampusSpike.cs` · `BuildDormRoom203`）

1. **替换**：床→`dorm_bed_single`、床垫→`dorm_bed_mattress`、被褥→`dorm_bed_quilt`、床头柜→`dorm_nightstand`、书桌→`dorm_desk_student`、凳→`dorm_chair`、门套→`dorm_door_frame`、门扇→`dorm_door_leaf`；节点名全部保持（`DormBed`/`BedWakeSpot`/`ExtFurniture_Nightstand_1`/`Desk`/`Stool`/`Dorm2F_RoomL0_DoorFrame`/`Dorm2F_RoomL0_DoorLeaf`）。
2. **新增**（原 S06 只建了 glb 没落位，本次补上）：
   - 衣柜 `Wardrobe`：中心 (24.55, 3.00, -87.78)，yaw 180°，柜门朝南；北墙净距 45 mm、书桌净距 50 mm。
   - 书架 `Shelf`：中心 (25.66, 3.00, -85.15)，yaw 90°，格子朝西；东墙净距 40 mm、南墙净距 50 mm。
   - 杂物组 `PropsSet`：书桌面 (25.40, 3.75, -86.45)，替换原暖瓶/木塞/搪瓷缸三件代码圆柱（已删）。
3. **碰撞**：走 `PropColliders.Attach` 读 `.colliders.json`；床/桌/凳/衣柜/书架用 `useBoxNames:true`（`body`/`seat`），床头柜沿用视觉名派生名。床盒 0.95×0.95×1.95、桌盒 1.2×0.75×0.7，与旧代码盒一致（误差 0）。
4. **门扇**：静态 90° 贴墙，无碰撞、不缩 1.0×2.1 门洞净宽（203 无门交互，按要求不新增）。
5. **BuiltCount**：1979 → **1976**（−3 暖瓶圆柱，+5 衣柜 2/书架 2/杂物组 1）。

## 四、取证机位（`--p1d-dorm`，新增 `src/P1dDormShot.cs`）

| 图 | 时间 | 位置 / 朝向 | 内容 |
|---|---|---|---|
| `p1d-g1-door-0900.png` | 09:00 | (23.20, 3.85, -85.10) yaw 0 | 门内向北：床、衣柜、书桌、北墙 |
| `p1d-g2-bed-0902.png` | 09:02 | (22.70, 3.85, -86.30) yaw 90 | 床侧向西：床/床头柜/西北角 |
| `p1d-g3-desk-0904.png` | 09:04 | (23.10, 3.85, -86.60) yaw -90 | 桌侧向东：书桌/抽屉/书架/杂物组 |
| `p1d-g4-night-2100.png` | 21:00 | (24.60, 3.85, -85.30) yaw 35 | 东南角夜景总览 |

## 五、偏差与遗留

1. **原 S06 冒烟偏差**：衣柜/书架/杂物组三个 glb 建好但从未实例化（`src` 里 0 引用），本次补齐；暖瓶三圆柱与 props_set 重复，已删。
2. **门套/门扇/衣柜仍是 2K**：按“最大边 >1.5 m 用 2048²”口径执行，门套 2.18 m 属边界情况，单件 3.6 MB 偏重，后续可单独降到 1K。
3. **AO 未烘焙**：全 kit ORM 的 R 通道仍为 1.0，与 S01/S05 同口径。
4. **剩余代码几何**：扫帚/簸箕（值日角交互件）、墙裙/踢脚线/房壳仍由 `GeometryKit` 生成，不在 S06 替换清单内，留 S09+ 壳体迁移。
5. **材质共享**：11 个 glb 各自内嵌同一套 dorm 图集（25 MB 里约 19 MB 是重复贴图），共享材质实例留后续统一处理。

S06_DONE
