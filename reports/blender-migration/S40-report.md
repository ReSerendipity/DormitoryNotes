# S40：教室南墙内衬并入 shell 资产 + `AddRoomWall` 死分支清理

日期：2026-12-04
基线：HEAD `1cee724`（P1-1 验收后）；工作树同时有并行线未提交 S39
提交：`284742a`（S40）

## 1. 目标与边界

把 `src/World/ClassroomPilot.cs` 最后 2 处 `GeometryKit.Box(` 清零：

| 原代码 | 源码调用 | 运行时盒 | 处理 |
|---|---:|---:|---|
| `ClassroomSouthLiner_W/M/E/Top`（局部 `Liner()`） | 1 | 4 | 并入 `classroom_shell_trim.glb`，新增 `ClassroomSouthLiner` mesh |
| `AddRoomWall` 的 `if (visual)` 视觉分支 | 1 | 0 | 6 个调用全部 `visual:false`，分支不可达，删除；只留 `_Body` 碰撞 |

边界：

- 只动视觉盒/死分支；`ClassroomWall_*_Body` 碰撞盒尺寸、位置、数量逐值不动。
- 南墙内衬原本无碰撞（2 cm 贴墙薄片），并入资产后仍无碰撞。
- `ClassroomSouthLiner_*` 细分名不参与 `SceneWiringAudit` / P1a 直接路径；合并后只保留
  `ClassroomSouthLiner` 一个 mesh 名。
- 不碰宿舍 2F 的 AUD-282/283/521、楼板/踏步/门套等钉死件。

## 2. 资产

- 源文件：`art/src/site/classroom_s40_shell.blend`（91,716 B）
- 构建脚本：`art/tools/build_classroom_shell_s40.py`（复制 S35 的吊顶/横梁/墙裙，再加内衬 4 段）
- 导出：`export_kit.py --out assets/art/models/site --only classroom_shell_trim --no-tex`
- 成品：`assets/art/models/site/classroom_shell_trim.glb`（**15,584 B，3 mesh，images=0，0 碰撞盒**）
- 节点：`ClassroomCeiling`、`ClassroomWainscot`（S35 原样）+ `ClassroomSouthLiner`（S40 新增）
- 位置：按教室世界坐标烘焙（`Teach1F_ClassroomPilot` 根在原点，局部=世界）

## 3. 接线

```csharp
var classroomShell = InstantiateSiteAsset(SiteAssetDir, "classroom_shell_trim", room,
    "Vis_ClassroomShellTrim", Vector3.Zero);
if (classroomShell != null)
{
    OverrideSiteAssetMaterial(classroomShell, "ClassroomCeiling", ceilingMat);
    OverrideSiteAssetMaterial(classroomShell, "ClassroomWainscot", greenPaint);
    OverrideSiteAssetMaterial(classroomShell, "ClassroomSouthLiner", plaster); // S40
}
```

`AddRoomWall` 签名改为 4 参（去掉 `Material mat, bool visual = true`），只建
`StaticBox(name + "_Body", size, pos)`。6 个调用点同步去掉 `plaster, visual:false`。

## 4. 等价证据（AABB 逐值）

`ClassroomSouthLiner` GLB 顶点包围盒：

- min `(-24.600000, 1.600000, -54.340000)`
- max `(-16.799999, 3.600000, -54.310001)`

与代码原值逐项一致：

| 段 | x 区间 | y 区间 | z 中心/厚 |
|---|---|---|---|
| W | -24.6 → -22.95 | 1.6 → 3.6 | -54.325 / 0.03 |
| M（窗间） | -21.05 → -20.35 | 1.6 → 3.6 | 同上 |
| E | -18.45 → -16.8 | 1.6 → 3.6 | 同上 |
| Top（窗上通长） | -22.95 → -18.45 | 3.2 → 3.6 | 同上 |

S35 的两个 mesh 顶点包围盒未变（吊顶/横梁、墙裙仍与 S35 报告一致）。

**无像素 A/B**：室内机位仍被课桌/讲台/黑板遮挡，按 skill 约定不反复盲调；等价性以
4 段尺寸逐值和 P1a 资产/材质断言为准。

## 5. 门禁

| 门禁 | 结果 |
|---|---|
| `dotnet build` | **0 error** |
| xUnit | **605/605** |
| `SPIKE_PASS` | `built=1713 waypoints=5 walked=101.3m on_floor=True` |
| `DORM2F_WALK` | **4/4** |
| `P1A_PASS` | **checks=1102**（S35 的两条断言扩成 3 mesh / 3 材质，不新增条数） |
| `SCENE_AUDIT_PASS` | **checks=219 na=1 failures=0 groups=48/48** |
| `CHECK_NO_CODE_GEOM` | 工作树 **hits=69 baseline=69**；按不含 S39 的 HEAD 线为 **72/72** |

## 6. 计数与基线

- `ClassroomPilot.cs`：**2 → 0** 处源码调用；运行时盒 **4 → 0**（另删 1 个零运行时死分支）。
- 工作树含并行 S39（`CampusSpike.cs` 71→68）时，全局 **71 → 69**，2 个文件。
- 不含 S39 的提交线：全局 **74 → 72**（`CampusSpike 71 + PlayerAvatar 1 + ClassroomPilot 0`）。
- `art/tools/code_geom_baseline.json` 的工作区是 `68/1/0 = 69`（配合 S39）；本批提交索引用
  `git show HEAD:` 版本改成 `71/1/0 = 72`，不把 S39 的 68 带进提交。
- S39 入库后，基线应随 S39 从 72 改成 69；本批不替并行线回填。

## 7. 风险

- 本批直接扩展 S35 的 `classroom_shell_trim.glb`，S35 报告里的“2 mesh / 9,528 B”成为历史值；
  资产名、前两个 mesh 名与几何未变。
- 合并后丢失 `ClassroomSouthLiner_W/M/E/Top` 细分名；当前审计/P1a 不依赖，未来若需按名取件
  要拆 mesh。
- 资产缺失时教室仍会少吊顶/墙裙/内衬，不保留代码 fallback（与既有 P1-2 批次一致）。
