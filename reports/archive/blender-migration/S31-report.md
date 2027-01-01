# S31 — 203 踢脚 + 水房瓷砖墙裙/门套资产化

> 批次：P1-2「代码几何 → Blender GLB」第 31 批（S30 后续）
> 日期：2026-12-04
> 基线：`0e92677`（S30）

## 一、目标与边界

S30 后 `CampusSpike.cs` 剩 103 处 Box。本批收掉两组**审计按名计数、
但不要求 BoxMesh 尺寸**的室内饰面：

- **203 踢脚线 3 段** `SkirtN/SkirtW/SkirtE`：`AUD-521` 只数
  `Dorm2F_RoomL0_SkirtA` 下 `MeshInstance3D == 3`，可整体换 GLB。
- **水房瓷砖墙裙 5 段** `Dorm2F_Water_TileBand_*` +
  **门套/把手 4 件** `Dorm2F_Water_DoorTrim_0..3`：
  `AUD-301` 数前缀 4、检查 0/1/2 的 `GlobalPosition` 反算
  净宽 1.8 / 净高 2.4；`P1a` 还按 `<roomPath>/<节点名>` **直接路径**
  取门套与 `Front_L/R` 墙裙。

明确不动：水房/203 的墙、门洞、过梁与其碰撞体；203 门套 4 件
（S06 已资产化）；其余楼板/楼梯。

## 二、资产

| 资产 | mesh | tris | GLB 字节 | 碰撞盒 |
|---|---:|---:|---:|---:|
| `dorm_room203_skirt.glb` | 3 | 18 | 约 7 KB | 0 |
| `dorm_water_finish.glb` | 9 | 54 | 约 13 KB | 0 |

- 源文件：`art/src/dorm/dorm_s31_finish.blend`；构建脚本
  `art/tools/build_dorm_finish_s31.py`；`export_dorm.py` 导出，`images=0`。
- **节点 translation 必须保留**：与 S29/S30「把位置烘焙进顶点」不同，
  本批在 Blender 里只应用 scale，`location` 留给 glTF 节点。
  否则 `GlobalPosition` 全为 0，AUD-301/P1a 反算净宽会变 0。
- 运行期按 mesh 名换回 `tileMat`（WashTile）、`trimMat`（DormDoorTrim）
  与 `DoorHandle`，不新增贴图。

## 三、代码接线与 P1a 路径坑

- 203：保留 `Dorm2F_RoomL0_SkirtA` 根，GLB 挂成它的子级；
  AUD-521 的递归 `CountByType<MeshInstance3D>` 数到 3。
- 水房：`InstantiateDormAsset` 先得到 `WaterFinish` 根。首版把 9 个 mesh
  留在该根下，结果 `P1A failures=4`：
  - 门套净宽/净高实=0.000；
  - 门套子树碰撞体检查失败；
  - `TileBand_Front_L/R` 直接路径找不到。
  修法：把 9 个 `Node3D` 从 `WaterFinish` 移到 `room` **直接子级**，
  移动前后读/写 `GlobalTransform` 保持世界变换不变，再 `QueueFree` 空根。
  修复后 `P1A_PASS checks=1096`、`AUD-301` 净宽/净高全过。

数字：

- `src/CampusSpike.cs`：103 → **91**。
- 全局 codegeom：115 → **103**（`CampusSpike 91 / ClassroomPilot 11 /
  PlayerAvatar 1`）。
- 运行时 mesh 数不变（3 + 9），`SPIKE_PASS built=1713` 不变。

## 四、视觉/几何等价核验

本批同样没有入库机位图（室内机位限制见 S30 §四），采用：

- **AUD-301**：门套 1/2 的 x 反算净宽 1.8、门套 0 的 y 反算净高 2.4，
  门套子树零碰撞；`AUD-521`：203 踢脚 3 件、水房墙裙 5 段。
- **P1a**：直接路径取到全部门套与 `Front_L/R`，墙裙包围盒仍满足
  「跳过 1.8 m 开口、高 1.5 m」。
- **行走**：`DORM2F_WALK 4/4`、`DORM2F_ROOM_WALK 2/2`、
  `CLASSROOM_WALK 4/4`。

## 五、门禁

| 门禁 | 结果 |
|---|---|
| `dotnet build` | 0 error / 38 warning |
| `dotnet test` | 605 / 605 |
| `--headless` | `SPIKE_PASS built=1713`、`P1A_PASS checks=1096`、exit 0 |
| `--audit` | `SCENE_AUDIT_PASS checks=219 na=1 failures=0 groups=48/48` |
| `check_no_code_geom.py` | `PASS files=3 hits=103 baseline=103` |
| `--p1perf` | `dc=1224 prim=1,781,942 vram=1726`；`frame_ms=46.63`（后台负载偏高，不作回归结论） |

dc 1227 → 1224，未上升；本批不是性能批次。

## 六、风险 / 未做

1. **直接路径是硬约束**：以后再把水房件 GLB 化，必须保持
   `<waterRoom>/<节点名>` 为直接子级，或同步修改 P1a；本批选择前者，
   未放宽任何测试。
2. **无 fallback**：GLB 缺失时 12 件饰面不生成，墙体与碰撞仍在。
3. **剩余 91 处 CampusSpike**：203/水房墙体与门洞过梁（带碰撞）、
   楼梯踏步、校门 fallback、操场/外环地面薄板、路灯发光片等；
   下一批优先挑无直接路径依赖的固定件。
