# S35：教室样板间吊顶/横梁/墙裙资产化

日期：2026-12-04
基线：`dec2e77`（S34 后，`codegeom 89`）
提交：`12f51fb`（资产/代码/报告同批）

## 1. 目标与边界

把 `src/World/ClassroomPilot.cs` 的 5 处源码盒体调用（运行时 **6 个盒**）收成
`classroom_shell_trim.glb` 的 **2 个 mesh**：

| 原代码盒 | 运行时数量 | 新 mesh | 材质 |
|---|---:|---|---|
| `ClassroomCeiling` | 1 | `ClassroomCeiling`（与两道梁合并） | `ClassroomCeiling` |
| `ClassroomBeam_0/1` | 2 | 同上 | `ClassroomCeiling` |
| `ClassroomWainscot_S/W/E` | 3 | `ClassroomWainscot`（三段合并） | `ClassroomGreenPaint` |

边界：

- 只动视觉盒；教室墙体碰撞 `ClassroomWall_*_Body`、门洞、窗洞、课桌/椅子碰撞全部不动。
- 吊顶/横梁原本无碰撞（玩家跳不到 4.5 m）；墙裙是 2 cm 贴墙薄片，原本也无碰撞。
- 节点名不参与 `SceneWiringAudit` / `P1aSelfTest` 的直接路径与 `BoxMesh` 尺寸判据；
  合并后 `ClassroomBeam_*`、`ClassroomWainscot_*` 这些细分名不再存在，若后续系统要按名取件，
  需要拆回多 mesh（见 §6 风险）。
- 不碰宿舍 2F 的 AUD-282/283/521 与 P1a 钉死件。

## 2. 资产

- 源文件：`art/src/site/classroom_s35_shell.blend`（90,014 B）
- 构建脚本：`art/tools/build_classroom_shell_s35.py`（Godot→Blender 映射 `(x,-z,y)`）
- 导出：`export_kit.py --out assets/art/models/site --only classroom_shell_trim --no-tex`
- 成品：`assets/art/models/site/classroom_shell_trim.glb`（9,528 B，2 mesh，**images=0**）
- 碰撞：`classroom_shell_trim.colliders.json`（0 盒）
- 位置：按教室世界坐标烘焙（`Teach1F_ClassroomPilot` 根在原点，局部=世界）

GLB 节点：根 `classroom_shell_trim` → `ClassroomCeiling`、`ClassroomWainscot`。
两份材质的占位色只用于导出，运行期覆盖回共享材质，不引新贴图。

## 3. 接线

`ClassroomPilot.BuildClassroomPilot`：

```csharp
var classroomShell = InstantiateSiteAsset(SiteAssetDir, "classroom_shell_trim", room,
    "Vis_ClassroomShellTrim", Vector3.Zero);
if (classroomShell != null)
{
    OverrideSiteAssetMaterial(classroomShell, "ClassroomCeiling", ceilingMat);
    OverrideSiteAssetMaterial(classroomShell, "ClassroomWainscot", greenPaint);
}
```

原 6 个 `GeometryKit.Box` 调用删除；`room` 仍是 `Teach1F_ClassroomPilot`，语义区/行走不变。

## 4. 等价证据（节点 AABB 逐值）

GLB 顶点包围盒：

- `ClassroomCeiling`：min `(-24.7000008, 3.3199999, -65.5999985)`，
  max `(-16.7000008, 3.75, -54.2000008)`；
- `ClassroomWainscot`：min `(-24.6000004, 0, -65.5)`，
  max `(-16.8000011, 1.6000000, -54.3000031)`。

与代码原值逐项一致：

- 吊顶：中心 `(-20.7, 3.675, -59.9)`，尺寸 `(8.0, 0.15, 11.4)`；
- 梁 0/1：中心 `(-20.7, 3.46, -61.0/-57.0)`，尺寸 `(7.8, 0.28, 0.24)`；
- 南墙裙：中心 `(-20.7, 1.225, -54.312)`，尺寸 `(7.8, 0.75, 0.02)`；
- 西/东墙裙：中心 `(∓, 0.55, -59.9)`，尺寸 `(0.02, 1.1, 11.2)`，x=`-24.588` / `-16.812`。

**无像素 A/B**：临时 `--p1s35-shot` 在室内试了三个机位，均被课桌/讲台/黑板遮挡，
按 skill 约定没有反复盲调，探针与废截图已删除；等价性以 AABB 逐值和材质覆盖为准。

## 5. 门禁

| 门禁 | 结果 |
|---|---|
| `dotnet build` | **0 error / 38 warning** |
| xUnit | **605/605** |
| `SPIKE_PASS` | `built=1713 waypoints=5 walked=101.3m on_floor=True` |
| `DORM2F_WALK` | **4/4** |
| `P1A_PASS` | **checks=1098**（新增 2 条：S35 资产在位、两份材质覆盖） |
| `SCENE_AUDIT_PASS` | **checks=219 na=1 failures=0 groups=48/48** |
| `CHECK_NO_CODE_GEOM` | **hits=84 baseline=84**（`ClassroomPilot.cs` 11 → 6） |

## 6. 计数与风险

- 源码调用：**5 处 → 0**（吊顶 1、梁循环 1、墙裙 3）；运行时盒：**6 → 2 mesh**。
- 全局 hits：**89 → 84**；分文件 `CampusSpike.cs` 77、`ClassroomPilot.cs` 6、`PlayerAvatar.cs` 1。
- 室内 MeshInstance 6 → 2；主性能机位看不到教室，未用 `--p1perf` 计 dc，不声称 dc 变化。
- 风险：合并后丢失 `ClassroomBeam_0/1`、`ClassroomWainscot_S/W/E` 细分节点名；当前审计/P1a
  不依赖，未来若需按名取件要拆 mesh。资产缺失时教室会少吊顶/墙裙，不保留代码 fallback
  （与既有 P1-2 批次一致）。
