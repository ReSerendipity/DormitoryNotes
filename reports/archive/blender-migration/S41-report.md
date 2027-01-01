# S41：空调外机资产化 + facade GLB 子节点重挂修正

日期：2026-12-04
基线：HEAD `d39c79a`（S39 与 P3-4 回填后，工作树干净）
提交：`d94f199`（S41）

## 1. 目标与边界

把 `src/CampusSpike.cs` 的 `BuildFacadeEquipment` 局部函数 `Ac()` 里最后 2 处
`GeometryKit.Box(` 收进 `ac_unit.glb`：

| 原代码 | 源码调用 | 运行时件 | 处理 |
|---|---:|---:|---|
| `Body`（0.85×0.62×0.34 盒） | 1 | 6 台 × 1 | 进 `ac_unit.glb` 的 `AcBody` |
| `Bracket`（0.92×0.06×0.52 盒） | 1 | 6 台 × 1 | 进 `ac_unit.glb` 的 `AcBracket` |
| `Fan`（直径 0.44、厚 0.02 圆柱） | 0（不计入护栏） | 6 台 × 1 | 一并进 `ac_unit.glb` 的 `AcFan`，保持整件一致 |

边界：

- 6 台 `Vis_AC_*` 根的位置与 yaw 逐值不动；`AUD-711` 仍要求 6 台、零碰撞。
- 空调外机纯视觉、无碰撞；不新增碰撞体。
- 不碰 `BuildSchoolGate` 的 10 处 fallback（skill 明确要求资产缺失兜底保留）。
- 顺带修 S33/S34 的父级重挂：GLB 内部还有一层 `facade_name_plaques` /
  `facade_parapets` 根，原代码对**外层实例根** `RemoveChild` 未命中，导致
  `FacadeDetailsTeach/NamePlaque_Teach` 等直接路径没有建立、运行期报
  “already has a parent”。改为对 `GetParent()` 返回的真实父级摘除。

## 2. 资产

- 源文件：`art/src/site/ac_unit_s41.blend`（92,820 B）
- 构建脚本：`art/tools/build_ac_unit_s41.py`
- 导出：`blender -b art/src/site/ac_unit_s41.blend -P art/tools/export_kit.py -- --out assets/art/models/site --only ac_unit --no-tex`
- 成品：`assets/art/models/site/ac_unit.glb`
  **10,940 B / 3 mesh / images=0 / 0 碰撞盒**
  SHA-256 `DE93F6D740CBF6961769F25F043DEA09AAE1AC0DF42466EEEF6A8A9A7988E5AD`
- 节点：`AcBody`、`AcFan`、`AcBracket`，均在实例根局部坐标；根 `ac_unit`
- 网格顶点包围盒（glTF Y-up，逐值）：
  - `AcBody`：min `(-0.425000, -0.310000, -0.170000)` / max `(0.425000, 0.310000, 0.170000)`
  - `AcFan`：min `(-0.220000, -0.220000, 0.170000)` / max `(0.220000, 0.220000, 0.190000)`
  - `AcBracket`：min `(-0.460000, -0.390000, -0.200000)` / max `(0.460000, -0.330000, 0.320000)`
  - 合计局部 AABB：min `(-0.46, -0.39, -0.20)` / max `(0.46, 0.31, 0.32)`

## 3. 接线

```csharp
var kit = InstantiateSiteAsset(SiteAssetDir, "ac_unit", root, "AcUnitKit",
    Vector3.Zero);
if (kit == null)
    return;
OverrideSiteAssetMaterial(kit, "AcBody", body);
OverrideSiteAssetMaterial(kit, "AcFan", grille);
OverrideSiteAssetMaterial(kit, "AcBracket", bracket);
```

`root` 仍是 `Vis_AC_<tag>`，继续带原墙面坐标与 yaw（±90°），所以 GLB 局部坐标不需要
按六台分别烘焙。三份材质换回既有 `Vis_AcBody` / `Vis_AcGrille` / `Vis_AcBracket`
共享实例，不引新贴图。

## 4. 等价证据

运行期探针（临时 `reports/_s41_probe.gd`，已删除）实测：

| 实例 | 位置 | yaw | 网格数 |
|---|---|---:|---:|
| `Vis_AC_T_E` | `(1.2, 4.9, -61.5)` | 90° | 3 |
| `Vis_AC_T_W` | `(-29.2, 4.9, -58.5)` | -90° | 3 |
| `Vis_AC_C_E` | `(25.2, 4.0, -44.0)` | 90° | 3 |
| `Vis_AC_C_W` | `(10.8, 4.0, -44.0)` | -90° | 3 |
| `Vis_AC_D_E` | `(26.2, 4.6, -86.5)` | 90° | 3 |
| `Vis_AC_D_W` | `(5.8, 4.6, -86.5)` | -90° | 3 |

位置、yaw 与旧代码调用点逐值一致；每台 3 个 mesh 与旧代码 Body + Fan + Bracket
三件对应。**无像素 A/B**：机位在建筑外墙高处，未单独出截图；等价性以 GLB 顶点
包围盒逐值和运行期根变换为准。

父级重挂探针结果：

- `Campus/TeachingScaleRoot/FacadeDetailsTeach/NamePlaque_Teach` 存在
- `Campus/FacadeDetails/Parapet_Canteen_B`、`Parapet_Canteen_F` 存在
- headless 日志 `already has a parent` 计数 **0**

## 5. 门禁

| 门禁 | 结果 |
|---|---|
| `dotnet build` | **0 error** |
| xUnit | **605/605** |
| `SPIKE_PASS` | `built=1713 waypoints=5 walked=101.3m on_floor=True` |
| `DORM2F_WALK` | **4/4** |
| `P1A_PASS` | **checks=1102** |
| `SCENE_AUDIT_PASS` | **checks=219 na=1 failures=0 groups=48/48** |
| `CHECK_NO_CODE_GEOM` | **hits=67 baseline=67，2 个文件** |

## 6. 计数与基线

- `CampusSpike.cs`：**68 → 66** 处源码调用。
- 全局：**69 → 67**（`CampusSpike 66 + PlayerAvatar 1`）。
- 运行时：空调外机 **12 个盒 + 6 个圆柱 → 0 个代码几何**；GLB 侧仍是 6 台 × 3 mesh。
- `art/tools/code_geom_baseline.json` 同步改为 `66/1 = 67`。
- S39 已在 `fd2692f` 入库，工作树与提交线不再有 72/69 双口径。

## 7. 风险

- 资产缺失时 6 台空调外机会一起消失，不保留代码 fallback（与既有 P1-2 批次一致）。
- 合并后不再有 `Body`/`Fan`/`Bracket` 三个直接子节点名，改为 GLB 内
  `AcBody`/`AcFan`/`AcBracket`；当前审计/P1a 不按这三个旧名取件。
- 导出时圆柱曾有 “Could not calculate tangents” 警告；本件 `--no-tex`、无法线贴图，
  不影响使用。
- 本批未重出 Android 包、未做真机复测：空调外机是远景立面小件，三机位视野内不构成
  性能/视觉变量。
