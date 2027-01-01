# S37 — 教室教案本 + 粉笔灰带资产化

> 批次：P1-2 第 37 批（S36 后续）
> 日期：2026-12-04
> 基线：`d938ce8`（S36 后，codegeom 78）
> 提交：`cd127cf`

## 一、目标与边界

把 `src/World/ClassroomPilot.cs` 里 2 处 `GeometryKit.Box` 收进
`classroom_props.glb`（2 mesh / 0 collider）：

| 原代码盒 | 尺寸 | 中心（世界=局部，room 根在原点） | 材质 |
|---|---|---|---|
| `ClassroomLessonPlan` | 0.30×0.03×0.22 | (−23.05, 0.985, −64.58) | `ClassroomPaper` |
| `ClassroomChalkDust` | 1.5×0.004×0.22 | (−20.9, 0.012, −65.22) | `ClassroomDust` |

选件依据（全仓 grep 已确认）：

- `SceneWiringAudit.cs`、`P1aSelfTest*.cs`、`tests/**` 都没有按
  `ClassroomLessonPlan` / `ClassroomChalkDust` 取名、取路径或读 `BoxMesh.Size`；
- 两件无碰撞、不在 `CountByPrefix` 名单里；
- `ClassroomTeacherCup`（Cylinder）不在护栏口径内，本批不动；
- 壁灯 `Body`/`Glow` 留到下一批单独评估（灯根节点进 `DayNightLighting`
  收集，需先确认运行期是否遍历子级改发光）。

## 二、资产

| 项 | 值 |
|---|---|
| 源文件 | `art/src/site/classroom_s37_props.blend` |
| 构建脚本 | `art/tools/build_classroom_props_s37.py` |
| 成品 | `assets/art/models/site/classroom_props.glb`（2 mesh / images=0） |
| 碰撞 | `classroom_props.colliders.json`（0 盒） |
| 导出 | `export_kit.py --only classroom_props --no-tex` |

位置**烘焙进顶点**（与 S35 同口径，无人读这两件的节点位移），根留在原点。
GLB 实测包围盒与旧代码逐值一致：

- `ClassroomLessonPlan`：min (−23.200, 0.970, −64.690) / max (−22.900, 1.000, −64.470)；
- `ClassroomChalkDust`：min (−21.650, 0.010, −65.330) / max (−20.150, 0.014, −65.110)。

## 三、接线

`BuildClassroomPilot` 共享材质段之后一次实例化：

```csharp
var classroomProps = InstantiateSiteAsset(SiteAssetDir, "classroom_props", room,
    "Vis_ClassroomProps", Vector3.Zero);
if (classroomProps != null)
{
    OverrideSiteAssetMaterial(classroomProps, "ClassroomLessonPlan", paper);
    OverrideSiteAssetMaterial(classroomProps, "ClassroomChalkDust", dust);
}
```

- 原来内联的 `GeometryKit.Solid("ClassroomDust", …)` 提为局部 `dust`
  （同一个 GeometryKit 缓存键，材质实例不变）；
- 根名 `Vis_ClassroomProps` 不带任何审计前缀；
- 两处原 `room.AddChild(GeometryKit.Box(...))` 删除，注释改指向本资产。

## 四、计数

- 源码调用：**78 → 76**（−2）；运行时 MeshInstance：2 → 2（几何来源换成资产）。
- 分文件：`CampusSpike.cs` 71、`ClassroomPilot.cs` 6 → **4**、`PlayerAvatar.cs` 1。

## 五、门禁

| 门禁 | 结果 |
|---|---|
| `dotnet build` | 0 error |
| xUnit | **605/605** |
| `--headless` | `SPIKE_PASS built=1713`、`DORM2F_WALK 4/4`、`ROOM 2/2`、`WATER 2/2` |
| `P1A` | `P1A_PASS checks=1100`（新增 2 条：S37 资产在位、两份材质覆盖） |
| `--audit` | `SCENE_AUDIT_PASS checks=219 na=1 failures=0 groups=48/48` |
| `check_no_code_geom` | `hits=76 baseline=76` PASS |

## 六、风险

1. **无像素 A/B**：教室室内机位会被课桌/讲台遮挡（S30/S35 同一结论），
   未反复盲调；等价性以 GLB AABB 逐值 + P1a 新增 2 条断言为准。
2. 资产缺失时教案本与粉笔灰带消失（无代码 fallback），与 S25–S36 同口径；
   新增的 P1a 断言会把这种情况直接判红，不再静默。
3. 剩余候选更薄：`CampusSpike` 71 处几乎全是审计/P1a 钉死件、地面薄板、
   发光片与当前不可达的 `RoofAntenna_*` 死分支；`ClassroomPilot` 剩 4 处
   （壁灯 `Body`/`Glow` + 2 处 helper 传名）。继续降需要用户先拍板
   是否允许删死 fallback。
