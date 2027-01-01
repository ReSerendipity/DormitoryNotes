# S10 教学楼外壳 B + 集成报告

工单：`prompts/S10-teach-shell-b.md`（教学楼外壳 B + 集成，高风险，按顺序做）。
仓库根：`C:\Users\<user>\repo\DormitoryNotes`。本报告只写实测；证据不足处标「未证」。

---

## 0. 基线与口径

工单给出的当前真实基线（开工前实测复核，全部一致）：

| 门禁 | 基线实测 |
| --- | --- |
| `dotnet build` | 0 error |
| `dotnet test` | 605 通过 / 0 失败 |
| SPIKE | `built=1935 waypoints=5` |
| P1A | `checks=1094` |
| SCENE_AUDIT | `checks=211 na=1 failures=0 groups=48/48` |

变换口径：S09 已把外壳建成**真实尺寸**（不带 1.25×），本工单按其报告口径把
`_teachingScaleRoot` 的 `1.25×` 撤销，资产按局部坐标＝世界坐标直接落位。
红线遵守情况：**碰撞三角面逐面未改**（外壳 `BuildingWithDoor` 的碰撞仍由原代码三角面生成；
教室三面墙 `_Body` 静态盒尺寸/位置逐值未改）；**未保留任何 1.25×**；语义区/锚点/灯光的
**相对设计关系未改**（仅随楼体做等比坐标换算，见 §3）。

---

## 1. 第一步：teach.blend 补 3 件资产

在 `art/tools/build_teach.py` 新增三个 collection（连同 S09 的 6 件一起重导出、重校验）。
几何全部取 `src/World/ClassroomPilot.cs` 与 `BuildingWithDoor` 的碰撞常量，真实尺寸。

| 资产 | 内容 | 面数 | 预算 | check_glb |
| --- | --- | --- | --- | --- |
| `teach_partition` | 门厅隔墙 x[-16.8,-2]（厚 0.3、**全高 16.2**，贴 `hallPartitionFromX=-16.8` 碰撞）+ 教室西/北/东三面墙（厚 0.2、到吊顶 3.6，东墙开 1.0×2.1 教室门，门垛/门楣分段），洞口边缘 8–10mm 倒角 | 648 | ≤6000 | PASS |
| `teach_stairs` | 主楼梯（门厅北墙边、沿 x 向直跑 1F→2F）：18 级踏步（rise 0.18 / going 0.26，总高 3.24）+ 1.5m 休息平台 + 两侧栏板基座；**踏步前缘 3mm 倒角 + 2cm 防滑槽**（写进侧剖面） | 1052 | ≤10000 | PASS |
| `teach_hall_ceiling` | 门厅吊顶 y[3.16,3.24]，封门厅 x[-16.8,-2]/z[-57.2,-54]，开梯井洞 + 2 个 φ0.6 灯孔 + 南侧一条管道包覆风管 | 328 | ≤4000 | PASS |

S09 六件外壳（同步重导出，尺寸/开窗未变）：

| 资产 | 面数 |
| --- | --- |
| `teach_shell_south` | 11880 |
| `teach_shell_east` | 5600 |
| `teach_shell_west` | 5596 |
| `teach_shell_north` | 1098 |
| `teach_slab_edges` | 3132 |
| `teach_canopy` | 1728 |

新三件合计 **2028** 面；九件合计 **28460** 面。
校验命令与结论：

```
python art/tools/check_glb.py assets/art/models/teach/teach_partition.glb --size 22.8,16.2,11.4 --max-tris 6000   # RESULT PASS
python art/tools/check_glb.py assets/art/models/teach/teach_stairs.glb    --size 6.18,3.59,1.5  --max-tris 10000  # RESULT PASS
python art/tools/check_glb.py assets/art/models/teach/teach_hall_ceiling.glb --size 14.8,0.24,3.2 --max-tris 4000 # RESULT PASS
python art/tools/verify_teach.py --models assets/art/models/teach --openings art/src/teach/teach_openings.json
# VERIFY_RESULT PASS（开窗 FAIL=0 包络 FAIL=0，开口数 n=85 不变）
```

资产 pivot（= 落位 Position，见 §2）：`partition(-13.4,0,-60)`、`stairs(-5.29,0,-56.35)`、
`hall_ceiling(-9.4,3.0,-55.6)`。

---

## 2. 第二步：集成

### 2.1 BuildingWithDoor 增加 visualFromAsset 开关

`src/CampusSpike.cs`：

- `BuildingWithDoor(...)` 末尾新增 `bool visualFromAsset = false`。
- `true` 时**不再提交外壳视觉三角面**，改为建一个**零三角面**的 `MeshInstance3D`
  （节点名仍为 `TeachingBuilding`、仍挂同一 `shellMat` ShaderMaterial），
  供既有按名查询（P22 追校目标、AUD-706 材质判据）继续命中；**碰撞 ConcavePolygonShape3D 逐面不动**。
- 屋面薄板 `TeachingBuilding_RoomTrim` 仍由代码建（保持 AUD-430 判据成立）。
- 宿舍/食堂调用未传该参数，行为逐字节不变。

### 2.2 资产落位（MountTeachShellKit / MountTeachInteriorAssets）

新增两个方法 + `InstantiateTeachAsset` / `ApplySharedTeachMaterial`：
`GD.Load<PackedScene>` → 剥导入壳 → 命名 → 写 Position（即 pivot）→ 逐面把导入材质换成
`GeometryKit.SharedClone`（贴图/ORM/Normal 随 clone 保留，满足 AUD-541 共享材质判据）。

| 节点名 | glb | Position（原位置） |
| --- | --- | --- |
| `Teach1F_ShellSouth` | teach_shell_south | (-14, 0, -54.146) |
| `Teach1F_ShellEast` | teach_shell_east | (-2.146, 0, -60) |
| `Teach1F_ShellWest` | teach_shell_west | (-25.854, 0, -60) |
| `Teach1F_ShellNorth` | teach_shell_north | (-14, 0, -65.85) |
| `Teach1F_ShellSlabEdges` | teach_slab_edges | (-14, 2.99, -60) |
| `Teach1F_ShellCanopy` | teach_canopy | (-14, 0, -58.62) |
| `Teach1F_Partition` | teach_partition | (-13.4, 0, -60) |
| `Teach1F_Stairs` | teach_stairs | (-5.29, 0, -56.35) |
| `Teach1F_HallCeiling` | teach_hall_ceiling | (-9.4, 3.0, -55.6) |

节点名保持 `Teach1F_*` 系列（审计/P1a 按名找）。资产**零碰撞**（不加 colliders）。

### 2.3 撤 1.25×

- `TeachingScale = 1f`、`TeachingScaleOffsetX = 0f`；`TeachWorldX/Y`、`TeachP` 退化为恒等，
  所有既有调用点自动输出真实坐标。`TeachingScaleRoot` 节点保留但变换为单位阵，
  仅为兼容既有子级路径（P1f 走廊灯 / WGlowT / Teach1F_Floor）。
- 教室（`src/World/ClassroomPilot.cs`）：边界常量改真实值；家具/灯具/生活件的世界坐标按
  `(x-3.5)/1.25`、`y/1.25` 换算；**三面隔墙的代码视觉盒撤掉**（`AddRoomWall(..., visual:false)`），
  `_Body` 碰撞盒尺寸/位置逐值不动。`BuiltCount` 55 → 50（−5 视觉墙）。
- 一号楼 1F/2F 走廊语义体积与门卫点同步换算（§3）。
- P1a `CLASSROOM_WALK` 行走点/终点、门洞断言口径同步更新（§3、§4）。

### 2.4 用户授权的两处判断

1. 教室三面墙视觉改由 `teach_partition.glb` 承担（授权项 replace_classroom_walls），
   P1a 门洞断言从「读代码盒」改为「资产在位 + 设计常量 + 门洞实测射线」（详见 §4）。
2. 主楼梯落位（授权项 hall_north）：门厅北墙边、沿 x 向、1F→2F；为此给门厅吊顶开了梯井洞，
   否则楼梯顶部会穿吊顶。

---

## 3. 撤缩放前后坐标对照

楼体包络（真实坐标）：`x[-26,-2] y[0,16.2] z[-66,-54]`（原缩放世界为 `x[-29,1] y[0,20.25]`）。

| 项 | 前（缩放世界） | 后（真实坐标） | 换算 |
| --- | --- | --- | --- |
| `TeachingScale` / `OffsetX` | 1.25 / 3.5 | 1 / 0 | — |
| `ClassroomWestX` | −27.25 | −24.6 | 设计局部值 |
| `ClassroomEastX` | −17.50 | −16.8 | 设计局部值 |
| `ClassroomCeilingY` | 4.50 | 3.6 | ÷1.25 |
| 窗洞宽 / 窗台高 / 洞高 | 2.375 / 2.0 / 2.0 | 1.9 / 1.6 / 1.6 | 去 `*1.25` |
| 窗中心 x | −24.0 / −20.75 | −22 / −19.4 | 设计局部值 |
| 课桌列 x（4 列） | −25.225/−23.325/−21.425/−19.525 | −22.98/−21.46/−19.94/−18.42 | `(x−3.5)/1.25` |
| 讲台 x | −18.4 | −17.52 | `(x−3.5)/1.25` |
| 柜列 x | −25.55 … −19.35 | −23.24 … −18.28 | `(x−3.5)/1.25` |
| 吊灯 x | −24.4 / −20.3 | −22.32 / −19.04 | `(x−3.5)/1.25` |
| 补光 x, y | −24.4/−20.6, 4.0 | −22.32/−19.28, 3.2 | x `(x−3.5)/1.25`、y ÷1.25 |
| 门厅壁灯 y | 2.95 | 2.36 | ÷1.25 |
| 门牌/板报/荣誉栏/课程表 高度 | 1.6–2.12 | 1.28–1.696 | ÷1.25 |
| 生活件（笔记本/书包/伞/扫帚） | 各值 | 各值 | x `(x−3.5)/1.25`、y ÷1.25 |
| 走廊语义体积 F1 中心/尺寸 | (−10.1,1.5,−58.8) / 14.2×3×2.4 | (−10.88,1.2,−58.8) / 11.36×2.4×2.4 | x `(x−3.5)/1.25`、y ÷1.25 |
| 走廊门卫点 F1/F2 | x −16/−8, y 0.1/3.1 | x −15.6/−9.2, y 0.08/2.48 | 同上（z 不变） |
| `CLASSROOM_WALK` 起点 | (−16.9,0.9,−55.2) | (−16.32,0.9,−55.2) | 同上 |
| `CLASSROOM_WALK` 航点 | −18.35 / −20.60 / −20.60 / −24.60 | −17.48 / −19.28 / −19.28 / −22.48 | 同上 |
| 行走终点断言 | (−24.60,−63.60) | (−22.48,−63.60) | 同上 |
| 走廊灯 / WGlow 光片 / 1F 地板 | 局部坐标（挂缩放根下） | 同值（单位阵后即世界） | 不变 |

注：`z` 全程不缩放，所有 z 值原样保留。

---

## 4. P1a 断言与实测数字

- `P1A_PASS checks=1094`（与基线同数：门洞一条 Check 被替换为另一条，未增删）。
- `CLASSROOM_WALK start=(-16.32,0.90,-55.20) end=(-22.23,0.85,-63.64) max_y=0.90 waypoints=4/4 fell=False`。
- 窗洞射线（两跨，y=3.0，z −57.5→−52.5）通过，**断言未改**。
- 门洞断言口径变更（授权）：原读 `ClassroomWall_E_N/_E_S/_Lintel` 代码盒尺寸，
  现改为「`Teach1F_Partition` 资产在位 + `ClassroomDoorWidth/Height==1.0/2.1` +
  门洞中心射线空 / 两垛内侧射线挡 / 门楣高度射线挡」。实测
  `中心射线空=True、两垛挡=True、门楣挡=True`（探针往碰撞盒内侧各让 2cm；
  注：资产无碰撞，物理射线命中的是保留的 `_Body` 盒）。**未放宽任何几何阈值。**

其余计数变化（实测，非调低）：

| 指标 | 前 | 后 | 原因 |
| --- | --- | --- | --- |
| SPIKE `built` | 1935 | **1939** | −5 教室视觉墙 +6 外壳实例 +3 室内实例 |
| ClassroomPilot `BuiltCount` | 55 | 50 | 隔墙视觉盒撤销，碰撞仍在 |
| audit `checks/na/failures/groups` | 211/1/0/48 | 211/1/0/48 | 未改判据即通过 |
| xUnit | 605 | 605 | — |

---

## 5. 出图（三张，09:00）与旧图备份

新增 dev-only 取证机位 `--p1t-teach`（`src/P1tTeachShot.cs`，同款最小运行栈，默认路径零变化）。
每次出图前把同名旧图**只增不改**地备份到 `reports/_before/`。

| 图 | 机位（真实坐标） | draw calls（整帧） |
| --- | --- | --- |
| [s10-south-facade-0900.png](C:/Users/<user>/repo/DormitoryNotes/reports/s10-south-facade-0900.png) | 楼前 20m 正中略仰 (-14,0.85,-34) yaw 0 | 1958 |
| [s10-hall-interior-0900.png](C:/Users/<user>/repo/DormitoryNotes/reports/s10-hall-interior-0900.png) | 门厅东南角地面看西 (-3.5,0.95,-54.9) yaw 90 pitch 0.10 | 1372 |
| [s10-corridor-interior-0900.png](C:/Users/<user>/repo/DormitoryNotes/reports/s10-corridor-interior-0900.png) | 隔墙后走廊中段看西 (-6,0.85,-58.8) yaw 90 | 1244 |

旧图备份（`reports/_before/`）：`s10-south-facade-0900.png`、`s10-hall-interior-0900.png`、
`s10-corridor-interior-0900.png`（均为首轮机位版，便于对照；此后备份不再覆盖）。
另注：`reports/_before/p1g-g1..g5` 为既有教室五机位的历史件，本工单未重跑 `--p1g-shot`（见 §6）。

---

## 6. 遗留与偏差（未证/待后续）

1. **重复几何（已知、留待 S11 立面批去重）**：`Teach1F_ShellSlabEdges` 的屋面/女儿墙/挑檐
   与代码 `TeachingBuilding_RoofTrim`、`BuildFacadeTrim` 的 parapet/cap/plinth、
   `BuildTeachingFacadeProps` 的雨棚/台阶/门廊在同一位置重叠（屋面完全重合，有 z-fighting 风险）。
   本轮按「只换外壳视觉三角面、其余一律不动」执行，未删这些程序件。
2. **隔墙全高口径**：提示词写「1F 门厅/教室隔墙」，但 `BuildingWithDoor` 的门厅隔墙碰撞是
   **全高 16.2**，按红线「视觉与碰撞不齐时改资产不改碰撞」，资产做成全高；1F 之上外观未证。
3. **楼梯/吊顶为新增视觉**：代码无锚点，落位按用户授权（门厅北墙边、沿 x 向）；
   吊顶因此开梯井洞。楼梯无碰撞（视觉件），人可穿模——未证是否接受。
4. **`--p1g-shot` 机位已过期**：其相机坐标仍是缩放世界值，本工单未改（超出工单范围）；
   下次跑 `--p1g-shot` 前需按 §3 换算。
5. **draw calls** 为整帧实测值（`Performance.RenderTotalDrawCallsInFrame`），非教学楼盘件贡献；
   未做分项归因。
6. 工作区为开工前的未提交状态（S09 及其前序改动均未提交），本工单改动叠加其上，
   未执行任何 git 写操作。

---

门禁终检：`build 0 error` / `test 605` / `SPIKE_PASS built=1939` / `P1A_PASS checks=1094` /
`SCENE_AUDIT_PASS checks=211 na=1 failures=0 groups=48/48 unimplemented=0`。

S10_DONE
