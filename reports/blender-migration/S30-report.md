# S30 — 宿舍门厅墙 / 走廊踢脚 / 203 床覆层资产化

> 批次：P1-2「代码几何 → Blender GLB」第 30 批（S29 后续）
> 日期：2026-12-04
> 基线：`f601a5a`（S29 + P3-2 文档回填）

## 一、目标与边界

S29 后 `CampusSpike.cs` 剩 110 处 `GeometryKit.Box(`。本批收掉三组
**固定尺寸、零交互、无审计按名计数**的视觉盒体：

- **1F 楼梯前室两片墙** `Dorm1F_Vestibule_N/E`：只保留视觉盒；
  `*_Body` 碰撞盒仍由代码生成（P1a 行走依赖）。
- **2F 走廊两条踢脚** `CorridorSkirt_N/S`：无碰撞、无按名审计。
- **203 室外床覆层三件** `KenneyBase/Mattress/Pillow`：挂在
  `ExtBed_Kenney` 下；`AUD-521` 只要求该根存在且可视件 ≥2，
  P1a 只校验其零碰撞，不按子节点名取值。

明确不动：

- 203 七面墙、水房墙裙/门套、`Dorm2F_RoomL0_SkirtA` 三段：
  `AUD-521` 按名数 3 段、4 门套、5 条瓷砖带，留代码。
- 楼梯 11 级 `Step_*`、斜坡道：`AUD-283`/P1a 按尺寸与行走路径依赖。
- 其余楼板/门板/地面薄板与 `BuildSchoolGate` fallback。

## 二、资产

| 资产 | mesh | tris | GLB 字节 | 碰撞盒 |
|---|---:|---:|---:|---:|
| `dorm_hall_trim.glb` | 4 | 24 | 8,556 | 0 |
| `dorm_ext_bed_kenney.glb` | 3 | 18 | 6,916 | 0 |

- 源文件：`art/src/dorm/dorm_s30_trim.blend`；构建脚本
  `art/tools/build_dorm_trim_s30.py`；`export_dorm.py` 导出，
  GLB `images=0`（沿用 dorm kit 的共享材质范式）。
- `dorm_hall_trim` 以 `Dorm2F_Interior` 原点为 pivot（与世界坐标一致），
  运行时挂到 `interior`；`dorm_ext_bed_kenney` 以 `ExtBed_Kenney`
  局部原点为 pivot，保留原节点的 position=(21.23,3.00,-87.02)、
  yaw180、scale=(0.95,1,1.95)。
- 材质在运行期按 mesh 名换回：门厅墙 `floorMat`、踢脚 `skirtMat`、
  床架 `woodMat`、床垫 `linenMat`、枕头 `ExtBedPillow`，不新增贴图。

## 三、代码接线

`src/CampusSpike.cs`：

- `BuildDormInterior`：删除 2 条走廊踢脚 + 2 片门厅视觉墙共 4 处 Box，
  改为一次 `InstantiateDormAsset("dorm_hall_trim", interior,
  "DormHallTrim", Vector3.Zero)`；两段 `*_Body` 碰撞与 `BuiltCount`
  口径不变；公告板仍挂在 `corridorTrim` 下。
- `BuildRoom203`：删除床架/床垫/枕头 3 处 Box，改为
  `InstantiateDormAsset("dorm_ext_bed_kenney", ext, "KenneyBedTrim", Zero)`，
  再按名覆盖材质；`room.AddChild(ext)` 与根节点变换不变。

数字：

- `src/CampusSpike.cs`：110 → **103**。
- 全局 codegeom：122 → **115**（`CampusSpike 103 / ClassroomPilot 11 /
  PlayerAvatar 1`）。
- 运行时 mesh 数不变（4 + 3 与原盒体一一对应），
  `SPIKE_PASS built=1713` 不变。

## 四、视觉等价核验

本批**没有入库机位图**：宿舍 1F 前室与 2F 走廊被墙/门洞遮挡，
临时探针多次取景只能得到墙面或门缝；203 床位也只能从门边斜看。
因此改用比像素差更直接的**节点世界坐标 + AABB 尺寸**逐项核验
（临时 GDScript 探针打印后已删除）：

| 节点 | 世界中心（新） | AABB 尺寸（新） | 旧代码值 |
|---|---|---|---|
| `Dorm1F_Vestibule_N` | (9.75, 1.40, −84.10) | 6.90×2.80×0.20 | 同 |
| `Dorm1F_Vestibule_E` | (13.30, 1.40, −83.25) | 0.20×2.80×1.50 | 同 |
| `CorridorSkirt_N` | (13.45, 3.06, −83.985) | 13.70×0.12×0.03 | 同 |
| `CorridorSkirt_S` | (13.45, 3.06, −82.015) | 13.70×0.12×0.03 | 同 |
| `KenneyBase` | (21.23, 3.05, −87.02) | 0.88×0.10×0.94 | 同 |
| `KenneyMattress` | (21.23, 3.18, −87.02) | 0.84×0.16×0.90 | 同 |
| `KenneyPillow` | (21.23, 3.30, −86.396) | 0.50×0.08×0.22 | 局部 z=−0.32，经 yaw180 得 −86.396 |

7 个节点均 `visible=True`。同时：

- `DORM2F_WALK 4/4 fell=False`（楼梯 → 走廊）；
- `DORM2F_ROOM_WALK waypoints=2/2 fell=False`（穿 203 门洞到床边）；
- `SCENE_AUDIT_PASS failures=0`（含 AUD-521 与 ExtBed 可视件计数）。

## 五、门禁

| 门禁 | 结果 |
|---|---|
| `dotnet build` | 0 error / 38 warning |
| `dotnet test` | 605 / 605 |
| `--headless` | `SPIKE_PASS built=1713 … on_floor=True` |
| 同上 | `DORM2F_WALK 4/4`、`DORM2F_ROOM_WALK 2/2` |
| 同上 | `P1A_PASS checks=1096` |
| `--audit` | `SCENE_AUDIT_PASS checks=219 na=1 failures=0 groups=48/48` |
| `check_no_code_geom.py` | `PASS files=3 hits=115 baseline=115` |
| `--p1perf` | `frame_ms=39.42 dc=1227 prim=1791926 vram=1726` |

`dc/prim/vram` 与 S29 同量级（dc +1、prim −4.2k 属 NPC/可见性抖动）；
本批不是性能批次，收益是删除 7 处代码盒、几何来源统一到 GLB。

## 六、风险 / 未做

1. **无像素 A/B**：原因见 §四；坐标/尺寸逐值一致 + 行走/审计全绿。
2. **无 fallback**：GLB 缺失时 7 件视觉件不生成，碰撞盒仍在；与 S25–S29 同口径。
3. **剩余 103 处 CampusSpike**：主要是 203/水房墙与门套、楼梯踏步、
   1F 门厅其他件、操场/外环地面薄板、路灯发光片、校门 fallback；
   多数被 AUD/P1a 钉死或属于地面薄片，下一批需先挑无按名依赖的组。
