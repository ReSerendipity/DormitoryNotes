# S38 — 教室门厅壁灯灯体 + 发光片资产化

> 批次：P1-2 第 38 批（S37 后续）
> 日期：2026-12-04
> 基线：`2ff8a2e`（S37 后，codegeom 76）
> 提交：`9bf71c9`

## 一、目标与边界

把 `src/World/ClassroomPilot.cs` 的 `AddClassroomWallLamp` 里 2 处 `GeometryKit.Box`
（灯根局部坐标）收进 `classroom_wall_trim.glb`（2 mesh / 0 collider）：

| 原代码盒 | 尺寸 | 灯根局部中心 | 材质 |
|---|---|---|---|
| `Body` | 0.16×0.12×0.30 | (0, 0, 0) | `ClassroomLampShell` |
| `Glow` | 0.03×0.06×0.26 | (0.09, −0.03, 0) | `ClassroomLampGlow` |

选件核查（只读调查结论，证据在 §三）：

- `DayNightLighting` 只按「节点名含 `教学楼`/`Lamp` 的灯根」递归找**精确名 `Light`
  的 `Light3D`**，收集后只写 `LightEnergy`，**不遍历子级改材质/可见性**；
  改发光/隐藏另有两条判据（`Lamp_*_Glass`、`WGlow*`），本壁灯两件都不命中。
- 全仓（`src/**`、`tests/**`）无人按名或按 `BoxMesh.Size` 取灯根的 `Body`/`Glow`
  （`SceneWiringAudit.cs:630` 那个 `"Body"` 是 HUD 对话面板的 `Label`）。
- 两件无碰撞（`GeometryKit.Box` 只产 `MeshInstance3D`），也不在行走/射线判据上。

## 二、资产

| 项 | 值 |
|---|---|
| 源文件 | `art/src/site/classroom_s38_wall_trim.blend` |
| 构建脚本 | `art/tools/build_classroom_wall_trim_s38.py` |
| 成品 | `assets/art/models/site/classroom_wall_trim.glb`（2 mesh / images=0） |
| 碰撞 | `classroom_wall_trim.colliders.json`（0 盒） |
| 导出 | `export_kit.py --only classroom_wall_trim --no-tex` |

按**灯根局部坐标**烘焙（根在原点），实例化到灯根下 `Vector3.Zero`，
世界位置与原代码一致。GLB 实测包围盒：

- `Body`：min (−0.080, −0.060, −0.150) / max (0.080, 0.060, 0.150)；
- `Glow`：min (0.075, −0.060, −0.130) / max (0.105, 0.000, 0.130)。

## 三、接线与红线

```csharp
var trim = InstantiateSiteAsset(SiteAssetDir, "classroom_wall_trim", lamp,
    "Vis_ClassroomWallTrim", Vector3.Zero);
if (trim != null)
{
    OverrideSiteAssetMaterial(trim, "Body", shell);
    OverrideSiteAssetMaterial(trim, "Glow", glow);
}
```

守住的三条：

1. **`Light` 不进 GLB**——`OmniLight3D` 名 `Light` 仍由代码直接挂在灯根下
   （`DayNightLighting` 的唯一取光路径）；P1a 新增断言把这条钉住。
2. 实例根名 `Vis_ClassroomWallTrim` 与 mesh 名 `Body`/`Glow` 都**避开**
   `Lamp` / `_Glass` / `Light` / `WGlow` / `教学楼_走廊灯_` 关键字，
   不被路灯/窗光/走廊灯的任何一条收集判据误命中。
3. 两个 mesh 必须显式 `MaterialOverride` 回 `GeometryKit` 缓存共享材质：
   不覆盖时 `MaterialOverride==null` → 审计退回 `Mesh.SurfaceGetMaterial` 读到
   glTF 导入材质 → 不在 `SolidCache` 引用集内 → **AUD-541 判红**
   （`SceneWiringAudit.cs:2130-2159` + `GeometryKit.cs:73-98` 按引用身份比对）。

配套改动：`CampusSpike.InstantiateSiteAsset` 改为 `private static`
（`AddClassroomWallLamp` 是静态方法；该方法本身只用 `GD.Load`，无实例状态）。

## 四、计数

- 源码调用：**76 → 74**（−2）；运行时 MeshInstance：2 → 2。
- 分文件：`CampusSpike.cs` 71、`ClassroomPilot.cs` 4 → **2**、`PlayerAvatar.cs` 1。
- `ClassroomPilot` 剩余 2 处是参数化 helper 传名（`AddRoomWall` 的视觉盒、
  `Liner` 局部函数）——尺寸由墙体/窗洞参数推导且与碰撞配套，按 skill 判定留代码。

## 五、门禁

| 门禁 | 结果 |
|---|---|
| `dotnet build` | 0 error |
| xUnit | **605/605** |
| `--headless` | `SPIKE_PASS built=1713 walked=101.3m on_floor=True`、`DORM2F_WALK 4/4` |
| `P1A` | `P1A_PASS checks=1102`（新增 2 条：资产在位、材质覆盖 + `Light` 仍在灯根下） |
| `--audit` | `SCENE_AUDIT_PASS checks=219 na=1 failures=0 groups=48/48` |
| `check_no_code_geom` | `hits=74 baseline=74` PASS |

## 六、风险

1. **无像素 A/B**：壁灯在门厅东墙外侧（`wx1+0.30, y=2.36`），室内机位视线被
   课桌/讲台与墙体遮挡，未反复盲调；等价性以 GLB 局部 AABB 逐值 + P1a 断言为准。
2. 夜景灯光本身未经真机复测：本批不改 `Light` 的任何参数，只换几何来源；
   重出包前不给真机帧时结论。
3. 资产缺失时灯体外露为「只有光没有灯体」，新增 P1a 断言会直接判红，不静默。
4. `CampusSpike.cs` 的 71 处基本是钉死件（203/水房墙与过梁、楼板、踏步、
   校门 fallback、地面薄板、亮窗玻璃、`BulbGlobe`）与**当前不可达的
   `RoofAntenna_*` 死分支 3 处**。继续下降需要用户先拍板是否允许删死代码。
