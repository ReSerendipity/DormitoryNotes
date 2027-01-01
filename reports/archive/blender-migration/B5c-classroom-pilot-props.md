# B5c · 教室小件（讲台水杯 / 雨伞杆）→ Blender 真模 GLB

> 日期：2026-12-24 ｜ 阶段：B5c（B5 第 3 批）
> 范围：`ClassroomPilot` 的 `ClassroomTeacherCup`、`ClassroomUmbrellaShaft`；
> 换单套件 `classroom_pilot_props_s70.glb`（2 mesh / 152 tris / 2 材质名 /
> images=0 / 附加碰撞 0）。不碰 `ClassroomBoardArt`（intentional_effect）、座椅/黑板/
> 讲台资产与任何碰撞；未 commit / 未 push。

## 0. 摘要

- 水杯（旧 `Cylinder h0.12 d0.08`）换为微锥形杯身（AABB 精确保持 0.08×0.12×0.08）。
- 雨伞杆（旧 `Cylinder h0.92 d0.035`，带倾斜 Rotation）换为微锥杆（AABB 精确保持
  0.035×0.92×0.035），运行期倾斜 `Rotation=(0.12,0,0.10)` 保留。
- 两件均为讲台/清扫角的小件，无 AUD/P1a 断言；共享材质运行期覆盖
  `ClassroomPaper` / `ClassroomUmbrella`，身份不变。

## 1. 门禁实测

与 B5a-c 合并收口态一致，见 `B5a-outside-ring.md` §1 与 `b5abc/final-*`：
Rebuild 0 错/30 警；xUnit 772/772；gdUnit4 4/4；`check_no_code_geom` hits=8 baseline=8；
`audit_code_geometry --check` content_sites=28 baseline=28（扫描 99）；
`check_local_paths` 2665；headless `built=1818 / P1A 1332 / DORM2F 4/4`；
`--audit` 221/0/48；`--p22-perf` 28.65/29.47/28.88 ms。

## 2. 资产

| 项 | 路径 / 值 |
|---|---|
| Blender 脚本 | `art/tools/build_classroom_pilot_props_s70.py` |
| `.blend` | `art/src/teach/classroom_pilot_props_s70.blend`（92,898 B） |
| GLB | `assets/art/models/teach/classroom_pilot_props_s70.glb`（11,612 B） |
| 碰撞表 | `classroom_pilot_props_s70.colliders.json`（空盒） |

- 顶层 2 mesh：`ClassroomTeacherCup`（92 tris）、`ClassroomUmbrellaShaft`（60 tris）；
  材质 `ClassroomPaper` / `ClassroomUmbrella`；images=0 / cameras=0 / lights=0 / colliders=0。
- `check_glb.py`：ROOT/CAMERA/LIGHT/MESH/TRIS/MATERIAL/ORIENT PASS；**PIVOT FAIL 预期**。

### 2.1 几何清单

| Mesh | tris | 局部 AABB | 旧等价 |
|---|---:|---|---|
| `ClassroomTeacherCup` | 92 | 0.08×0.12×0.08 | Cylinder h0.12 d0.08 |
| `ClassroomUmbrellaShaft` | 60 | 0.035×0.92×0.035 | Cylinder h0.92 d0.035 |
| **合计** | **152** | — | 2 mesh |

## 3. C# 接入

- `BuildClassroomPilot`：在 §8（水杯）与 §12（雨伞）各实例化一次
  `classroom_pilot_props_s70`（kit 根 `ClassroomPropsKit`），`AdoptKitMesh` 取件并显式
  重钉旧位置；伞杆取出后设置旧 `Rotation`；随后 `ReleaseKitRoot`。
- 缺失 GLB 时 `AdoptKitMesh` 返回 null 并 `GD.PushError`，不回退代码圆柱。

## 4. 审计同步与探针

- 删除 2 条锚点（`ClassroomTeacherCup`/`ClassroomUmbrellaShaft`）；`ClassroomBoardArt`
  锚点随插入块 +4（290→294）。content_sites 33→28（B5c 段再 -2，B5b/B5c 合计 -5）。
- 运行期探针：水杯 ArrayMesh + AABB 0.08×0.12；伞杆 ArrayMesh + 高 0.92 + 倾斜保留；
  套件根释放；PASS。

## 5. 截图

`reports/archive/blender-migration/b5abc/{before,after}/classroom-cup.png`：机位
`(-20.5,1.35,-63.2) / yaw 45° / pitch -0.12rad`，讲台水杯与伞杆同框；
before 为旧圆柱，after 为真模。

## 6. 遗留风险

1. 水杯/伞杆为微锥面而非纯圆柱，轮廓与旧件略有差异（包络精确一致）。
2. 工作区未 commit / 未 push。
